#nullable enable
using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Statistics;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogBook.Controllers.Statistics
{
    /// <summary>
    /// The statistics API for the club's website (Docs/StatisticsApi.md). It is a different API from the kiosk client's
    /// controllers in Controllers/Client: every endpoint needs an X-Api-Key header, only reads, and answers plain camelCase
    /// JSON instead of the JSONSvar envelope. The numbers come from <see cref="IStatisticsService"/>.
    /// </summary>
    [ApiController]
    [Route("api/statistics")]
    [Authorize(Policy = Policies.StatisticsApi)]
    [Produces("application/json")]
    public sealed class StatisticsController : ControllerBase
    {
        // Danish letters go out as they are instead of å escapes; HTML-sensitive characters are still escaped.
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement, UnicodeRanges.LatinExtendedA),
        };

        private readonly IStatisticsService _statistics;
        private readonly TimeProvider _time;

        public StatisticsController(IStatisticsService statistics, TimeProvider time)
        {
            _statistics = statistics;
            _time = time;
        }

        private int ThisYear => _time.GetLocalNow().Year;

        /// <summary>GET api/statistics/boat-types: the boat categories and their types, for building the filters of km-by-member.</summary>
        [HttpGet("boat-types")]
        public Task<IActionResult> BoatTypes(CancellationToken cancellationToken) =>
            AnswerAsync(() => _statistics.GetBoatTypesAsync(cancellationToken));

        /// <summary>GET api/statistics/km-by-member?year=&amp;boatCategoryId=&amp;boatTypeId=&amp;minAge=&amp;maxAge=&amp;top=</summary>
        [HttpGet("km-by-member")]
        public Task<IActionResult> KmByMember(int? year, long? boatCategoryId, long? boatTypeId, int? minAge, int? maxAge, int? top, CancellationToken cancellationToken) =>
            AnswerAsync(() => _statistics.GetKmByMemberAsync(new KmByMemberQuery(year ?? ThisYear, boatCategoryId, boatTypeId, minAge, maxAge, top), cancellationToken));

        /// <summary>GET api/statistics/km-by-destination?year=</summary>
        [HttpGet("km-by-destination")]
        public Task<IActionResult> KmByDestination(int? year, CancellationToken cancellationToken) =>
            AnswerAsync(() => _statistics.GetKmByDestinationAsync(year ?? ThisYear, cancellationToken));

        /// <summary>GET api/statistics/trips?page=&amp;pageSize=&amp;memberNumber=</summary>
        [HttpGet("trips")]
        public Task<IActionResult> Trips(int page = 1, int pageSize = 50, long? memberNumber = null, CancellationToken cancellationToken = default) =>
            AnswerAsync(() => _statistics.GetTripsAsync(new TripsQuery(page, pageSize, memberNumber), cancellationToken));

        /// <summary>GET api/statistics/improvement?year=&amp;top=</summary>
        [HttpGet("improvement")]
        public Task<IActionResult> Improvement(int? year, int? top, CancellationToken cancellationToken) =>
            AnswerAsync(() => _statistics.GetImprovementAsync(year ?? ThisYear, top, cancellationToken));

        /// <summary>GET api/statistics/km-by-year?from=&amp;to= (default: the last five years).</summary>
        [HttpGet("km-by-year")]
        public Task<IActionResult> KmByYear(int? from, int? to, CancellationToken cancellationToken)
        {
            var toYear = to ?? ThisYear;
            var fromYear = from ?? toYear - 4;
            return AnswerAsync(() => _statistics.GetKmByYearAsync(fromYear, toYear, cancellationToken));
        }

        /// <summary>camelCase JSON (the host's default for the kiosk API is PascalCase), or 400 with the parameter that was wrong.</summary>
        private async Task<IActionResult> AnswerAsync<T>(Func<Task<T>> compute)
        {
            try
            {
                return new JsonResult(await compute(), Json);
            }
            catch (StatisticsArgumentException ex)
            {
                ModelState.AddModelError(ex.Parameter, ex.Message);
                return ValidationProblem(ModelState);
            }
        }
    }
}
