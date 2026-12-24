#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LogBook.Core.Logging
{
    /// <summary>
    /// Moves queued entries into the SystemLog table in batches, on its own context, and empties the queue at shutdown.
    /// A batch the database refuses is reported to the other log providers and given up.
    /// </summary>
    public sealed class SystemLogWriter : BackgroundService
    {
        private const int BatchSize = 100;

        private readonly SystemLogQueue _queue;
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<SystemLogWriter> _logger;

        public SystemLogWriter(SystemLogQueue queue, IServiceScopeFactory scopes, ILogger<SystemLogWriter> logger)
        {
            _queue = queue;
            _scopes = scopes;
            _logger = logger;
        }

        // Runs until the queue is completed rather than until the token fires, so entries logged during shutdown are kept.
        // The host's shutdown timeout still bounds the wait.
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (await _queue.WaitToReadAsync(CancellationToken.None))
            {
                await FlushAsync();
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _queue.Complete();
            return base.StopAsync(cancellationToken);
        }

        /// <summary>Writes everything queued right now.</summary>
        public async Task FlushAsync()
        {
            SystemLogLoggerProvider.SuppressCurrentFlow(); // reverts when this async method returns

            while (_queue.Take(BatchSize) is { Count: > 0 } entries)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();
                    db.SystemLog.AddRange(entries);
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not write {Count} log entries to the SystemLog table", entries.Count);
                }
            }

            if (_queue.TakeDropped() is > 0 and var dropped)
            {
                _logger.LogError("The SystemLog queue was full; {Count} log entries were dropped", dropped);
            }
        }
    }
}
