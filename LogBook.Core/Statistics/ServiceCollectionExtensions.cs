#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Statistics
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the statistics queries behind /api/statistics and binds the StatisticsApi section (Docs/StatisticsApi.md).
        /// The API key scheme that guards the endpoints is registered by AddLogBookAuth.
        /// </summary>
        public static IServiceCollection AddStatisticsApi(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<StatisticsApiOptions>(configuration.GetSection(StatisticsApiOptions.SectionName));
            services.AddMemoryCache();
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<IStatisticsService, StatisticsService>();
            services.AddHostedService<StatisticsApiStartupCheckHostedService>();
            return services;
        }
    }

    /// <summary>Warns at startup when no key is configured, because every statistics request is then answered with 401.</summary>
    public sealed class StatisticsApiStartupCheckHostedService : IHostedService
    {
        private readonly IOptionsMonitor<StatisticsApiOptions> _options;
        private readonly ILogger<StatisticsApiStartupCheckHostedService> _logger;

        public StatisticsApiStartupCheckHostedService(IOptionsMonitor<StatisticsApiOptions> options, ILogger<StatisticsApiStartupCheckHostedService> logger)
        {
            _options = options;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            var keys = _options.CurrentValue.ApiKeys ?? Array.Empty<string>();
            if (!keys.Any(k => !string.IsNullOrWhiteSpace(k)))
            {
                _logger.LogWarning("StatisticsApi:ApiKeys is empty. Every request to /api/statistics is rejected until a key is configured (Docs/StatisticsApi.md).");
            }
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
