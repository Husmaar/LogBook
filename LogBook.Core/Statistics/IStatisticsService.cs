#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Statistics
{
    /// <summary>
    /// The read-only statistics behind /api/statistics (Docs/StatisticsApi.md): completed trips only, members only (guest
    /// placeholders with a member number of 0 or below never appear in a ranking). Answers are cached for
    /// StatisticsApiOptions.CacheSeconds. A bad parameter throws <see cref="StatisticsArgumentException"/>.
    /// </summary>
    public interface IStatisticsService
    {
        Task<IReadOnlyList<BoatCategoryInfo>> GetBoatTypesAsync(CancellationToken cancellationToken = default);

        Task<KmByMemberResult> GetKmByMemberAsync(KmByMemberQuery query, CancellationToken cancellationToken = default);

        Task<KmByDestinationResult> GetKmByDestinationAsync(int year, CancellationToken cancellationToken = default);

        Task<TripsPage> GetTripsAsync(TripsQuery query, CancellationToken cancellationToken = default);

        Task<ImprovementResult> GetImprovementAsync(int year, int? top = null, CancellationToken cancellationToken = default);

        Task<KmByYearResult> GetKmByYearAsync(int from, int to, CancellationToken cancellationToken = default);
    }
}
