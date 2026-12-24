#nullable enable
using System;
using System.Collections.Generic;

namespace LogBook.Core.Statistics
{
    // The answers of the statistics API (Docs/StatisticsApi.md). Records, so they are immutable, cacheable and compare by value.
    //
    // Two kinds of kilometres appear throughout:
    //   Km     = person-kilometres: every participant in a trip is credited with the trip's distance. A member's Km in
    //            KmByMember sums up to the Km of the year in KmByYear.
    //   BoatKm = trip-kilometres: each trip counted once, whatever the crew size.

    /// <summary>A parameter the caller got wrong; the API answers 400 with the parameter name and message.</summary>
    public sealed class StatisticsArgumentException : Exception
    {
        public StatisticsArgumentException(string parameter, string message) : base(message)
        {
            Parameter = parameter;
        }

        public string Parameter { get; }
    }

    public sealed record BoatCategoryInfo(long BoatCategoryId, string? Name, IReadOnlyList<BoatTypeInfo> BoatTypes);

    public sealed record BoatTypeInfo(long BoatTypeId, string? Name, long? BoatCategoryId);

    // km-by-member ---------------------------------------------------------------------------------------------

    /// <param name="MinAge">Age reached in <paramref name="Year"/> (year minus birth year), inclusive.</param>
    /// <param name="MaxAge">Age reached in <paramref name="Year"/> (year minus birth year), inclusive.</param>
    /// <param name="Top">At most this many members, best first; null for everyone.</param>
    public sealed record KmByMemberQuery(int Year, long? BoatCategoryId = null, long? BoatTypeId = null, int? MinAge = null, int? MaxAge = null, int? Top = null);

    public sealed record KmByMemberResult(int Year, KmByMemberFilter Filter, IReadOnlyList<MemberKm> Members);

    public sealed record KmByMemberFilter(BoatCategoryInfo? BoatCategory, BoatTypeInfo? BoatType, int? MinAge, int? MaxAge);

    /// <param name="Rank">Competition ranking: members with the same Km share a rank, and the next rank is skipped.</param>
    public sealed record MemberKm(int Rank, long MemberNumber, string FirstName, string LastName, long Km, int Trips);

    // km-by-destination ----------------------------------------------------------------------------------------

    public sealed record KmByDestinationResult(int Year, IReadOnlyList<DestinationKm> Destinations);

    /// <param name="DestinationId">Null for trips logged without a destination.</param>
    /// <param name="DistanceKm">The destination's registered distance, as the kiosk suggests it.</param>
    public sealed record DestinationKm(long? DestinationId, string? Name, int? DistanceKm, int Trips, long BoatKm, long Km);

    // trips ----------------------------------------------------------------------------------------------------

    public sealed record TripsQuery(int Page = 1, int PageSize = 50, long? MemberNumber = null);

    public sealed record TripsPage(int Page, int PageSize, int TotalCount, int TotalPages, IReadOnlyList<TripInfo> Trips);

    public sealed record TripInfo(long TripId, DateTime? Start, DateTime? End, long Km, TripBoat Boat, TripDestination? Destination, IReadOnlyList<TripParticipant> Participants);

    public sealed record TripBoat(long BoatId, string? Name, long BoatTypeId, string? BoatType, long? BoatCategoryId, string? BoatCategory);

    public sealed record TripDestination(long DestinationId, string? Name);

    public sealed record TripParticipant(long MemberNumber, string FirstName, string LastName);

    // improvement ----------------------------------------------------------------------------------------------

    /// <param name="Period">The days of <paramref name="Year"/> that were counted; for the running year it ends today.</param>
    /// <param name="PreviousPeriod">The same days one year earlier, so a mid-season comparison is like for like.</param>
    public sealed record ImprovementResult(int Year, int PreviousYear, DatePeriod Period, DatePeriod PreviousPeriod, IReadOnlyList<MemberImprovement> Members);

    /// <summary>A span of whole days, both ends inclusive.</summary>
    public sealed record DatePeriod(DateOnly From, DateOnly To);

    /// <param name="ImprovementPercent">Null when the member rowed nothing in the previous period.</param>
    public sealed record MemberImprovement(int Rank, long MemberNumber, string FirstName, string LastName, long Km, long PreviousKm, long ImprovementKm, double? ImprovementPercent);

    // km-by-year -----------------------------------------------------------------------------------------------

    public sealed record KmByYearResult(int From, int To, IReadOnlyList<YearKm> Years);

    /// <param name="Trips">Total for the year; the sum of the categories.</param>
    public sealed record YearKm(int Year, int Trips, long BoatKm, long Km, IReadOnlyList<BoatCategoryKm> BoatCategories);

    /// <param name="BoatCategoryId">Null for boats whose type has no category.</param>
    public sealed record BoatCategoryKm(long? BoatCategoryId, string? Name, int Trips, long BoatKm, long Km);
}
