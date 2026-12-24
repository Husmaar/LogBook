#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Statistics
{
    /// <summary>
    /// Statistics over the log book for the club's website (Docs/StatisticsApi.md). Every query is a handful of GROUP BY
    /// statements that run on the database; nothing is loaded row by row. The LINQ stays within what SQL Server, MySQL and
    /// SQLite (the tests) all translate: date ranges rather than DATEPART where a range will do, and no aggregate over a
    /// subquery inside a GROUP BY.
    /// </summary>
    public sealed class StatisticsService : IStatisticsService
    {
        private const int MinYear = 1900;
        private const int MaxYearSpan = 50;
        public const int MaxPageSize = 200;
        public const int MaxTop = 1000;

        private readonly LogBookContext _db;
        private readonly IMemoryCache _cache;
        private readonly IOptionsMonitor<StatisticsApiOptions> _options;
        private readonly TimeProvider _time;

        public StatisticsService(LogBookContext db, IMemoryCache cache, IOptionsMonitor<StatisticsApiOptions> options, TimeProvider time)
        {
            _db = db;
            _cache = cache;
            _options = options;
            _time = time;
        }

        private DateTime Today => _time.GetLocalNow().Date;

        // Boat types -----------------------------------------------------------------------------------------

        public Task<IReadOnlyList<BoatCategoryInfo>> GetBoatTypesAsync(CancellationToken cancellationToken = default) =>
            CachedAsync("boat-types", async () =>
            {
                var types = await _db.BoatTypes.AsNoTracking()
                    .OrderBy(t => t.SortOrder).ThenBy(t => t.Title)
                    .Select(t => new BoatTypeInfo(t.BoatTypeId, t.Title, t.BoatCategoryId))
                    .ToListAsync(cancellationToken);
                var categories = await _db.BoatCategories.AsNoTracking()
                    .OrderBy(c => c.BoatCategoryId)
                    .Select(c => new { c.BoatCategoryId, c.Title })
                    .ToListAsync(cancellationToken);

                var result = categories
                    .Select(c => new BoatCategoryInfo(c.BoatCategoryId, c.Title, types.Where(t => t.BoatCategoryId == c.BoatCategoryId).ToList()))
                    .ToList();
                var uncategorised = types.Where(t => t.BoatCategoryId is null || categories.All(c => c.BoatCategoryId != t.BoatCategoryId)).ToList();
                if (uncategorised.Count > 0) result.Add(new BoatCategoryInfo(0, null, uncategorised));
                return (IReadOnlyList<BoatCategoryInfo>)result;
            });

        // km-by-member ---------------------------------------------------------------------------------------

        public Task<KmByMemberResult> GetKmByMemberAsync(KmByMemberQuery query, CancellationToken cancellationToken = default)
        {
            ValidateYear(query.Year, "year");
            ValidateTop(query.Top);
            if (query.MinAge is < 0) throw new StatisticsArgumentException("minAge", "minAge must be 0 or more.");
            if (query.MaxAge is < 0) throw new StatisticsArgumentException("maxAge", "maxAge must be 0 or more.");
            if (query.MinAge is { } min && query.MaxAge is { } max && min > max)
            {
                throw new StatisticsArgumentException("minAge", "minAge must not be greater than maxAge.");
            }

            return CachedAsync("km-by-member:" + query, async () =>
            {
                var category = await ResolveCategoryAsync(query.BoatCategoryId, cancellationToken);
                var type = await ResolveTypeAsync(query.BoatTypeId, cancellationToken);
                if (category is not null && type is not null && type.BoatCategoryId != category.BoatCategoryId)
                {
                    throw new StatisticsArgumentException("boatTypeId", $"Boat type {type.BoatTypeId} does not belong to boat category {category.BoatCategoryId}.");
                }

                var (from, to) = YearRange(query.Year);
                var participants = MemberParticipants(from, to);
                if (type is not null) participants = participants.Where(td => td.Trips.Boats.BoatTypeId == type.BoatTypeId);
                else if (category is not null) participants = participants.Where(td => td.Trips.Boats.BoatTypes.BoatCategoryId == category.BoatCategoryId);
                if (query.MinAge is not null || query.MaxAge is not null)
                {
                    // Age reached in the year (year minus birth year), as age classes in rowing are defined.
                    var youngestBirthYear = query.Year - (query.MinAge ?? 0);
                    participants = participants.Where(td => td.Rowers.BirthDate != null && td.Rowers.BirthDate < new DateTime(youngestBirthYear + 1, 1, 1));
                    if (query.MaxAge is { } maxAge)
                    {
                        var oldestBirthYear = query.Year - maxAge;
                        participants = participants.Where(td => td.Rowers.BirthDate >= new DateTime(oldestBirthYear, 1, 1));
                    }
                }

                var rows = await SumByMemberAsync(participants, cancellationToken);
                var members = Ranked(rows, r => r.Km, r => r, (rank, r) => new MemberKm(rank, r.MemberNumber, r.FirstName, r.LastName, r.Km, r.Trips))
                    .ToList();
                if (query.Top is { } top) members = members.Take(top).ToList();

                return new KmByMemberResult(query.Year, new KmByMemberFilter(category, type, query.MinAge, query.MaxAge), members);
            });
        }

        // km-by-destination ----------------------------------------------------------------------------------

        public Task<KmByDestinationResult> GetKmByDestinationAsync(int year, CancellationToken cancellationToken = default)
        {
            ValidateYear(year, "year");

            return CachedAsync("km-by-destination:" + year, async () =>
            {
                var (from, to) = YearRange(year);

                var trips = await CompletedTrips(from, to)
                    .GroupBy(t => new { t.DestinationId, Name = t.Destinations!.Name, Distance = (int?)t.Destinations!.DistanceKm })
                    .Select(g => new { g.Key.DestinationId, g.Key.Name, g.Key.Distance, Trips = g.Count(), BoatKm = g.Sum(t => t.DistanceKm ?? 0) })
                    .ToListAsync(cancellationToken);

                var personKm = await AllParticipants(from, to)
                    .GroupBy(td => td.Trips.DestinationId)
                    .Select(g => new { DestinationId = g.Key, Km = g.Sum(td => td.Trips.DistanceKm ?? 0) })
                    .ToDictionaryAsync(g => g.DestinationId ?? long.MinValue, g => g.Km, cancellationToken);

                var destinations = trips
                    .Select(t => new DestinationKm(t.DestinationId, t.Name, t.Distance, t.Trips, t.BoatKm, personKm.GetValueOrDefault(t.DestinationId ?? long.MinValue)))
                    .OrderByDescending(d => d.Km).ThenByDescending(d => d.Trips).ThenBy(d => d.Name)
                    .ToList();

                return new KmByDestinationResult(year, destinations);
            });
        }

        // trips ----------------------------------------------------------------------------------------------

        public Task<TripsPage> GetTripsAsync(TripsQuery query, CancellationToken cancellationToken = default)
        {
            if (query.Page < 1) throw new StatisticsArgumentException("page", "page must be 1 or more.");
            if (query.PageSize < 1 || query.PageSize > MaxPageSize) throw new StatisticsArgumentException("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");

            return CachedAsync("trips:" + query, async () =>
            {
                var trips = _db.Trips.AsNoTracking().Where(t => t.State == TurTilstand.Afsluttet);
                if (query.MemberNumber is { } memberNumber)
                {
                    if (memberNumber <= 0 || !await _db.Rowers.AnyAsync(m => m.MemberNumber == memberNumber, cancellationToken))
                    {
                        throw new StatisticsArgumentException("memberNumber", $"Unknown member number {memberNumber}.");
                    }
                    trips = trips.Where(t => t.TripParticipants.Any(td => td.MemberNumber == memberNumber));
                }

                var totalCount = await trips.CountAsync(cancellationToken);
                var page = await trips
                    .OrderByDescending(t => t.StartTime).ThenByDescending(t => t.TripId)
                    .Skip((query.Page - 1) * query.PageSize)
                    .Take(query.PageSize)
                    .Select(t => new TripInfo(
                        t.TripId,
                        t.StartTime,
                        t.EndTime,
                        t.DistanceKm ?? 0,
                        new TripBoat(t.BoatId, t.Boats.Name, t.Boats.BoatTypeId, t.Boats.BoatTypes.Title,
                            t.Boats.BoatTypes.BoatCategoryId, t.Boats.BoatTypes.BoatCategories!.Title),
                        t.Destinations == null ? null : new TripDestination(t.Destinations.DestinationId, t.Destinations.Name),
                        t.TripParticipants
                            .OrderBy(td => td.TripParticipantId)
                            .Select(td => new TripParticipant(td.MemberNumber, td.Rowers.FirstName, td.Rowers.LastName))
                            .ToList()))
                    .ToListAsync(cancellationToken);

                var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);
                return new TripsPage(query.Page, query.PageSize, totalCount, totalPages, page);
            });
        }

        // improvement ----------------------------------------------------------------------------------------

        public Task<ImprovementResult> GetImprovementAsync(int year, int? top = null, CancellationToken cancellationToken = default)
        {
            ValidateYear(year, "year");
            ValidateTop(top);

            // The running year is compared with the same days of last year, so the list is fair in the middle of the season.
            var (from, to) = YearRange(year);
            var cutoff = Today.AddDays(1);
            if (cutoff < to) to = cutoff;
            var previousFrom = from.AddYears(-1);
            var previousTo = to.AddYears(-1);

            return CachedAsync($"improvement:{year}:{top}:{to:yyyyMMdd}", async () =>
            {
                var current = await SumByMemberAsync(MemberParticipants(from, to), cancellationToken);
                var previous = (await SumByMemberAsync(MemberParticipants(previousFrom, previousTo), cancellationToken))
                    .ToDictionary(r => r.MemberNumber);

                var rows = current.Select(r => (Row: r, PreviousKm: previous.TryGetValue(r.MemberNumber, out var p) ? p.Km : 0)).ToList();
                foreach (var p in previous.Values.Where(p => current.All(c => c.MemberNumber != p.MemberNumber)))
                {
                    rows.Add((p with { Km = 0, Trips = 0 }, p.Km));
                }

                var members = Ranked(rows, r => r.Row.Km - r.PreviousKm, r => r.Row, (rank, r) => new MemberImprovement(
                        rank, r.Row.MemberNumber, r.Row.FirstName, r.Row.LastName, r.Row.Km, r.PreviousKm, r.Row.Km - r.PreviousKm,
                        r.PreviousKm == 0 ? null : Math.Round((r.Row.Km - r.PreviousKm) * 100.0 / r.PreviousKm, 1)))
                    .ToList();
                if (top is { } limit) members = members.Take(limit).ToList();

                return new ImprovementResult(year, year - 1, Period(from, to), Period(previousFrom, previousTo), members);
            });
        }

        // km-by-year -----------------------------------------------------------------------------------------

        public Task<KmByYearResult> GetKmByYearAsync(int from, int to, CancellationToken cancellationToken = default)
        {
            ValidateYear(from, "from");
            ValidateYear(to, "to");
            if (from > to) throw new StatisticsArgumentException("from", "from must not be after to.");
            if (to - from + 1 > MaxYearSpan) throw new StatisticsArgumentException("to", $"At most {MaxYearSpan} years can be asked for at once.");

            return CachedAsync($"km-by-year:{from}:{to}", async () =>
            {
                var start = new DateTime(from, 1, 1);
                var end = new DateTime(to + 1, 1, 1);

                var trips = await CompletedTrips(start, end)
                    .GroupBy(t => new { Year = t.StartTime!.Value.Year, CategoryId = t.Boats.BoatTypes.BoatCategoryId })
                    .Select(g => new { g.Key.Year, g.Key.CategoryId, Trips = g.Count(), BoatKm = g.Sum(t => t.DistanceKm ?? 0) })
                    .ToListAsync(cancellationToken);

                var personKm = await AllParticipants(start, end)
                    .GroupBy(td => new { Year = td.Trips.StartTime!.Value.Year, CategoryId = td.Trips.Boats.BoatTypes.BoatCategoryId })
                    .Select(g => new { g.Key.Year, g.Key.CategoryId, Km = g.Sum(td => td.Trips.DistanceKm ?? 0) })
                    .ToDictionaryAsync(g => (g.Year, g.CategoryId ?? long.MinValue), g => g.Km, cancellationToken);

                var categoryNames = await _db.BoatCategories.AsNoTracking()
                    .ToDictionaryAsync(c => c.BoatCategoryId, c => c.Title, cancellationToken);

                var years = new List<YearKm>();
                for (var year = from; year <= to; year++)
                {
                    var categories = trips
                        .Where(t => t.Year == year)
                        .Select(t => new BoatCategoryKm(
                            t.CategoryId,
                            t.CategoryId is { } id ? categoryNames.GetValueOrDefault(id) : null,
                            t.Trips,
                            t.BoatKm,
                            personKm.GetValueOrDefault((year, t.CategoryId ?? long.MinValue))))
                        .OrderBy(c => c.BoatCategoryId ?? long.MaxValue)
                        .ToList();
                    years.Add(new YearKm(year, categories.Sum(c => c.Trips), categories.Sum(c => c.BoatKm), categories.Sum(c => c.Km), categories));
                }

                return new KmByYearResult(from, to, years);
            });
        }

        // Building blocks ------------------------------------------------------------------------------------

        private sealed record MemberRow(long MemberNumber, string FirstName, string LastName, long Km, int Trips);

        /// <summary>Completed trips that started in [from, to).</summary>
        private IQueryable<Trips> CompletedTrips(DateTime from, DateTime to) =>
            _db.Trips.AsNoTracking()
                .Where(t => t.State == TurTilstand.Afsluttet && t.StartTime >= from && t.StartTime < to);

        /// <summary>Every participant row of the completed trips in [from, to), guests included (for club totals).</summary>
        private IQueryable<TripParticipants> AllParticipants(DateTime from, DateTime to) =>
            _db.TripParticipants.AsNoTracking()
                .Where(td => td.Trips.State == TurTilstand.Afsluttet && td.Trips.StartTime >= from && td.Trips.StartTime < to);

        /// <summary>Participant rows of real members only (for rankings).</summary>
        private IQueryable<TripParticipants> MemberParticipants(DateTime from, DateTime to) =>
            AllParticipants(from, to).Where(td => td.MemberNumber > 0);

        private static async Task<List<MemberRow>> SumByMemberAsync(IQueryable<TripParticipants> participants, CancellationToken cancellationToken) =>
            await participants
                .GroupBy(td => new { td.MemberNumber, td.Rowers.FirstName, td.Rowers.LastName })
                .Select(g => new MemberRow(g.Key.MemberNumber, g.Key.FirstName, g.Key.LastName, g.Sum(td => td.Trips.DistanceKm ?? 0), g.Count()))
                .ToListAsync(cancellationToken);

        /// <summary>
        /// Orders by the value, best first, and assigns competition ranks (1, 2, 2, 4). Ties are listed by name and member
        /// number so the order is stable between calls and "top" cuts the same way every time.
        /// </summary>
        private static IEnumerable<TResult> Ranked<T, TResult>(IEnumerable<T> rows, Func<T, long> value, Func<T, MemberRow> member, Func<int, T, TResult> create)
        {
            var ordered = rows.OrderByDescending(value)
                .ThenBy(r => member(r).FirstName).ThenBy(r => member(r).LastName).ThenBy(r => member(r).MemberNumber)
                .ToList();
            var rank = 0;
            long? previous = null;
            for (var i = 0; i < ordered.Count; i++)
            {
                var current = value(ordered[i]);
                if (current != previous) rank = i + 1;
                previous = current;
                yield return create(rank, ordered[i]);
            }
        }

        private static (DateTime From, DateTime To) YearRange(int year) => (new DateTime(year, 1, 1), new DateTime(year + 1, 1, 1));

        private static DatePeriod Period(DateTime from, DateTime toExclusive) =>
            new(DateOnly.FromDateTime(from), DateOnly.FromDateTime(toExclusive.AddDays(-1)));

        private void ValidateYear(int year, string parameter)
        {
            var thisYear = Today.Year;
            if (year < MinYear || year > thisYear)
            {
                throw new StatisticsArgumentException(parameter, $"{parameter} must be between {MinYear} and {thisYear}.");
            }
        }

        private static void ValidateTop(int? top)
        {
            if (top is { } t && (t < 1 || t > MaxTop)) throw new StatisticsArgumentException("top", $"top must be between 1 and {MaxTop}.");
        }

        private async Task<BoatCategoryInfo?> ResolveCategoryAsync(long? id, CancellationToken cancellationToken)
        {
            if (id is null) return null;
            var category = await _db.BoatCategories.AsNoTracking()
                .Where(c => c.BoatCategoryId == id)
                .Select(c => new BoatCategoryInfo(c.BoatCategoryId, c.Title, Array.Empty<BoatTypeInfo>()))
                .FirstOrDefaultAsync(cancellationToken);
            return category ?? throw new StatisticsArgumentException("boatCategoryId", $"Unknown boat category {id}.");
        }

        private async Task<BoatTypeInfo?> ResolveTypeAsync(long? id, CancellationToken cancellationToken)
        {
            if (id is null) return null;
            var type = await _db.BoatTypes.AsNoTracking()
                .Where(t => t.BoatTypeId == id)
                .Select(t => new BoatTypeInfo(t.BoatTypeId, t.Title, t.BoatCategoryId))
                .FirstOrDefaultAsync(cancellationToken);
            return type ?? throw new StatisticsArgumentException("boatTypeId", $"Unknown boat type {id}.");
        }

        /// <summary>
        /// Serves the answer from memory for CacheSeconds. A StatisticsArgumentException is thrown before anything is cached, so
        /// a bad id is checked again next time (an admin may just have created it).
        /// </summary>
        private async Task<T> CachedAsync<T>(string key, Func<Task<T>> compute)
        {
            var duration = _options.CurrentValue.CacheDuration;
            var cacheKey = "Statistics:" + key;
            if (duration > TimeSpan.Zero && _cache.TryGetValue(cacheKey, out T? cached) && cached is not null) return cached;

            var value = await compute();
            if (duration > TimeSpan.Zero) _cache.Set(cacheKey, value, duration);
            return value;
        }
    }
}
