#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Logging;
using LogBook.Tests.Import.TestSupport;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LogBook.Tests.Auth.TestSupport
{
    /// <summary>
    /// The real web host (Program.cs) on a SQLite in-memory database, with the Local provider and a known SuperAdmin.
    /// Hosted services (startup checks, legacy password conversion, bootstrap password) run against the same database.
    /// </summary>
    public sealed class LogBookWebApplicationFactory : WebApplicationFactory<Program>
    {
        public const long SuperAdminNumber = 985814;

        /// <summary>The one key the statistics API (Docs/StatisticsApi.md) accepts in this host.</summary>
        public const string StatisticsApiKey = "test-statistics-key";

        public TestDatabase Database { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSolutionRelativeContentRoot("LogBook.Client", solutionName: "*.slnx");
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Provider"] = "Local",
                ["Auth:SuperAdmins:0"] = SuperAdminNumber.ToString(),
                ["Auth:RevalidateMinutes"] = "5",
                ["Auth:Local:BootstrapPassword"] = "",
                ["Import:Source"] = "None",
                ["StatisticsApi:ApiKeys:0"] = StatisticsApiKey,
                ["StatisticsApi:CacheSeconds"] = "0",
            }));
            builder.ConfigureServices(services =>
            {
                // EF registers the options action as IDbContextOptionsConfiguration<T> and merges all of them, so the SQL Server
                // registration from Program.cs has to go, not just the DbContextOptions it produces.
                foreach (var descriptor in services.Where(d =>
                    d.ServiceType == typeof(DbContextOptions<LogBookContext>)
                    || d.ServiceType == typeof(DbContextOptions)
                    || d.ServiceType == typeof(IDbContextOptionsConfiguration<LogBookContext>)).ToList())
                {
                    services.Remove(descriptor);
                }
                services.AddDbContext<LogBookContext>(options => options.UseSqlite(Database.Connection));

                // The one in-memory connection cannot be used by a background writer and a request at the same time.
                services.Remove(services.Single(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(SystemLogWriter)));
                services.AddSingleton<SystemLogWriter>();
            });
        }

        /// <summary>Writes what the host has logged so far to the SystemLog table.</summary>
        public Task FlushSystemLogAsync() => Services.GetRequiredService<SystemLogWriter>().FlushAsync();

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) Database.Dispose();
        }
    }
}
