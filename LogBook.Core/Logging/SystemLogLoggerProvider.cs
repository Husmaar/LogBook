#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

using LogBook.Core.Data;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace LogBook.Core.Logging
{
    /// <summary>
    /// ILogger provider for the SystemLog table (Docs/Concepts/Logging.md). Levels are configured under
    /// Logging:SystemLog:LogLevel. Exception messages are never stored, because database and parser errors quote the
    /// values they failed on.
    /// </summary>
    [ProviderAlias("SystemLog")]
    public sealed class SystemLogLoggerProvider : ILoggerProvider
    {
        public const int MaxMessageLength = 2000;
        public const int MaxCategoryLength = 256;
        public const int MaxEventNameLength = 100;

        private static readonly AsyncLocal<bool> Suppressed = new();

        private readonly SystemLogQueue _queue;
        private readonly TimeProvider _time;

        public SystemLogLoggerProvider(SystemLogQueue queue, TimeProvider time)
        {
            _queue = queue;
            _time = time;
        }

        /// <summary>
        /// Keeps everything the current async flow logs out of the table. The writer uses it, so a failing database does
        /// not produce entries about failing to write entries; the other providers still get them.
        /// </summary>
        public static void SuppressCurrentFlow() => Suppressed.Value = true;

        public ILogger CreateLogger(string categoryName) => new SystemLogLogger(this, Truncate(categoryName, MaxCategoryLength));

        public void Dispose()
        {
        }

        private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

        private static IEnumerable<Exception> Flatten(Exception exception)
        {
            yield return exception;
            var inner = exception is AggregateException aggregate
                ? aggregate.InnerExceptions
                : exception.InnerException is { } single ? new[] { single } : Enumerable.Empty<Exception>();
            foreach (var e in inner.SelectMany(Flatten)) yield return e;
        }

        private static string Describe(IEnumerable<Exception> exceptions)
        {
            var text = new StringBuilder();
            foreach (var e in exceptions)
            {
                if (text.Length > 0) text.AppendLine();
                text.Append(e.GetType().FullName);
                if (e is SqlException sql) text.Append(CultureInfo.InvariantCulture, $" (SQL error {sql.Number})");
                if (e.StackTrace is { } stack) text.AppendLine().Append(stack);
            }
            return text.ToString();
        }

        /// <summary>Some framework messages (EF Core's among them) repeat the exception text; replace it with the type.</summary>
        private static string WithoutExceptionText(string message, IEnumerable<Exception> exceptions)
        {
            foreach (var e in exceptions)
            {
                message = message.Replace(e.ToString(), e.GetType().Name, StringComparison.Ordinal);
                if (e.Message.Length > 0) message = message.Replace(e.Message, e.GetType().Name, StringComparison.Ordinal);
            }
            return message;
        }

        private static long? MemberNumber<TState>(TState state)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> values) return null;
            return values.FirstOrDefault(v => v.Key == nameof(SystemLog.MemberNumber)).Value is long number and > 0 ? number : null;
        }

        private sealed class SystemLogLogger : ILogger
        {
            private readonly SystemLogLoggerProvider _provider;
            private readonly string _category;

            public SystemLogLogger(SystemLogLoggerProvider provider, string category)
            {
                _provider = provider;
                _category = category;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && !Suppressed.Value;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel)) return;

                var message = formatter(state, exception);
                string? details = null;
                if (exception is not null)
                {
                    var exceptions = Flatten(exception).ToList();
                    message = WithoutExceptionText(message, exceptions);
                    details = Describe(exceptions);
                }

                _provider._queue.Enqueue(new SystemLog
                {
                    CreatedAt = _provider._time.GetLocalNow().DateTime,
                    Level = logLevel,
                    Category = _category,
                    EventId = eventId.Id,
                    EventName = eventId.Name is { } name ? Truncate(name, MaxEventNameLength) : null,
                    MemberNumber = MemberNumber(state),
                    Message = Truncate(message, MaxMessageLength),
                    Exception = details,
                });
            }
        }
    }
}
