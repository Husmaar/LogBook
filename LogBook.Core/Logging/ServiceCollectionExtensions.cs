#nullable enable
using System;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace LogBook.Core.Logging
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Sends ILogger entries to the SystemLog table, next to the default providers (Docs/Concepts/Logging.md). Call it
        /// before other hosted services are registered: they stop in reverse order, so the writer then stops last.
        /// </summary>
        public static IServiceCollection AddSystemLog(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<SystemLogQueue>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, SystemLogLoggerProvider>());
            services.AddHostedService<SystemLogWriter>();
            return services;
        }
    }
}
