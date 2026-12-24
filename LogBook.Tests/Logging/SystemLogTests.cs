#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Logging;
using LogBook.Tests.Import.TestSupport;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Xunit;

namespace LogBook.Tests.Logging
{
    /// <summary>The ILogger provider and writer behind the SystemLog table (Docs/Concepts/Logging.md).</summary>
    public sealed class SystemLogTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        public void Dispose() => _database.Dispose();

        private ServiceProvider Services(bool brokenDatabase = false)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSystemLog();
            services.AddDbContext<LogBookContext>(o =>
            {
                if (brokenDatabase) o.UseSqlite("Data Source=:memory:"); // no tables
                else o.UseSqlite(_database.Connection);
            });
            return services.BuildServiceProvider();
        }

        private static SystemLogWriter Writer(IServiceProvider services) => services.GetServices<IHostedService>().OfType<SystemLogWriter>().Single();

        [Fact]
        public async Task Entries_AreWritten_IncludingThoseStillQueuedAtShutdown()
        {
            await using var services = Services();
            var writer = Writer(services);
            var logger = services.GetRequiredService<ILogger<SystemLogTests>>();

            await writer.StartAsync(CancellationToken.None);
            for (var i = 0; i < 250; i++)
            {
                logger.LogWarning(LogStatusKoder.LoginFailed.ToEventId(), "Login failed for {MemberNumber}: {Reason}", 1001L, "wrong password");
            }
            await writer.StopAsync(CancellationToken.None);

            using var db = _database.CreateContext();
            var rows = db.SystemLog.AsNoTracking().Where(l => l.EventName == "LoginFailed").ToList();
            Assert.Equal(250, rows.Count);
            var row = rows[0];
            Assert.Equal(LogLevel.Warning, row.Level);
            Assert.Equal(typeof(SystemLogTests).FullName, row.Category);
            Assert.Equal((int)LogStatusKoder.LoginFailed, row.EventId);
            Assert.Equal(1001, row.MemberNumber);
            Assert.Equal("Login failed for 1001: wrong password", row.Message);
            Assert.Null(row.Exception);
        }

        [Fact]
        public void ExceptionMessages_AreNotStored()
        {
            using var log = new SystemLogRecorder();
            try
            {
                try { throw new FormatException("duplicate key (peter@example.dk)"); }
                catch (Exception inner) { throw new InvalidOperationException("saving peter@example.dk failed", inner); }
            }
            catch (Exception ex)
            {
                log.For<SystemLogTests>().LogError(ex, "Saving failed");
                log.For<SystemLogTests>().LogError(ex, "Like EF Core: {Error}", ex); // the exception text inside the message
                log.For<SystemLogTests>().LogError(ex, "Only the inner message: {Error}", ex.InnerException!.Message);
            }

            Assert.Equal(3, log.Entries.Count);
            Assert.All(log.Entries, e =>
            {
                Assert.DoesNotContain("peter", e.Message);
                Assert.DoesNotContain("peter", e.Exception);
                Assert.Contains("System.InvalidOperationException", e.Exception);
                Assert.Contains("System.FormatException", e.Exception);
                Assert.Contains(nameof(ExceptionMessages_AreNotStored), e.Exception); // the stack trace is kept
            });
        }

        [Fact]
        public void LongMessages_AreCutToTheColumn()
        {
            using var log = new SystemLogRecorder();
            log.For<SystemLogTests>().LogInformation("{Text}", new string('x', 5000));
            Assert.Equal(SystemLogLoggerProvider.MaxMessageLength, log.Entries.Single().Message.Length);
        }

        [Fact]
        public async Task ABrokenDatabase_NeitherThrowsNorFeedsTheLogItself()
        {
            await using var services = Services(brokenDatabase: true);
            services.GetRequiredService<ILogger<SystemLogTests>>().LogError("Something");

            await Writer(services).FlushAsync();

            Assert.Empty(services.GetRequiredService<SystemLogQueue>().Take(10));
        }
    }
}
