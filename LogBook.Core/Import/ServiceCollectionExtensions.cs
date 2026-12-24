#nullable enable
using System;

using LogBook.Core.Import.Sources.Conventus;
using LogBook.Core.Import.Sources.Csv;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Import
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the member import pipeline and the one adapter named by Import:Source, mirroring the
        /// Database:Provider switch in Program.cs. An unknown value fails at startup.
        /// </summary>
        public static IServiceCollection AddMemberImport(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection(ImportOptions.SectionName);
            services.Configure<ImportOptions>(section);
            services.AddSingleton<ImportLock>();
            services.AddScoped<IMemberImportService, MemberImportService>();

            var source = section[nameof(ImportOptions.Source)]?.Trim().ToLowerInvariant();
            switch (source)
            {
                case "conventus":
                    services.Configure<ConventusOptions>(section.GetSection(ConventusOptions.SectionName));
                    services.AddHttpClient<ConventusClient>((provider, http) =>
                    {
                        var options = provider.GetRequiredService<IOptions<ConventusOptions>>().Value;
                        http.BaseAddress = new Uri(options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/");
                        http.Timeout = TimeSpan.FromSeconds(Math.Max(5, options.TimeoutSeconds));
                    });
                    services.AddScoped<IMemberImportSource, ConventusMemberImportSource>();
                    break;

                case "csv":
                    services.Configure<CsvOptions>(section.GetSection(CsvOptions.SectionName));
                    services.AddScoped<IMemberImportSource, CsvMemberImportSource>();
                    break;

                case null or "" or "none":
                    services.AddScoped<IMemberImportSource, NoMemberImportSource>();
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unsupported import source '{section[nameof(ImportOptions.Source)]}'. Supported values are 'Conventus', 'Csv' and 'None'.");
            }

            return services;
        }
    }
}
