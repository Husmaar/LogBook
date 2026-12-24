#nullable enable
using System;

namespace LogBook.Core.Statistics
{
    /// <summary>
    /// The "StatisticsApi" section of appsettings.json (Docs/StatisticsApi.md). The keys are secrets and belong in
    /// appsettings.Development.json, environment variables or the host's secret store, never in git. Read through
    /// IOptionsMonitor so a key added to the reloadable settings file works without a restart.
    /// </summary>
    public sealed class StatisticsApiOptions
    {
        public const string SectionName = "StatisticsApi";

        /// <summary>
        /// Keys accepted in the X-Api-Key header. Several keys let one consumer rotate without breaking another. An empty
        /// list means every request to /api/statistics is rejected with 401.
        /// </summary>
        public string[] ApiKeys { get; set; } = Array.Empty<string>();

        /// <summary>How long a computed statistics answer is served from memory before the database is asked again. 0 disables caching.</summary>
        public int CacheSeconds { get; set; } = 300;

        public TimeSpan CacheDuration => TimeSpan.FromSeconds(Math.Max(0, CacheSeconds));
    }
}
