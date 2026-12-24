#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Logging;

using Microsoft.Extensions.Logging;

namespace LogBook.Tests.Import.TestSupport
{
    /// <summary>Loggers on the real SystemLog provider, with the entries kept here instead of written to the database.</summary>
    public sealed class SystemLogRecorder : IDisposable
    {
        private readonly SystemLogQueue _queue = new();
        private readonly LoggerFactory _factory;
        private readonly List<SystemLog> _entries = new();

        public SystemLogRecorder(TimeProvider? time = null)
        {
            _factory = new LoggerFactory(new[] { new SystemLogLoggerProvider(_queue, time ?? TimeProvider.System) });
        }

        public ILogger<T> For<T>() => _factory.CreateLogger<T>();

        public IReadOnlyList<SystemLog> Entries
        {
            get
            {
                _entries.AddRange(_queue.Take(int.MaxValue));
                return _entries;
            }
        }

        /// <summary>The LogBook event of each entry; null for entries without one.</summary>
        public IReadOnlyList<LogStatusKoder?> Codes =>
            Entries.Select(e => Enum.TryParse<LogStatusKoder>(e.EventName, out var code) ? code : (LogStatusKoder?)null).ToList();

        public void Dispose() => _factory.Dispose();
    }
}
