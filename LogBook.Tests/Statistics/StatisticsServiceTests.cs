#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Statistics;

using Xunit;

using static LogBook.Tests.Statistics.StatisticsHarness;

namespace LogBook.Tests.Statistics
{
    /// <summary>The numbers behind /api/statistics (Docs/StatisticsApi.md), computed on the club in <see cref="StatisticsHarness"/>.</summary>
    public sealed class StatisticsServiceTests : IDisposable
    {
        private readonly StatisticsHarness _h = new();

        public void Dispose() => _h.Dispose();

        // boat-types -----------------------------------------------------------------------------------------

        [Fact]
        public async Task BoatTypes_GroupsTypesUnderTheirCategory()
        {
            var categories = await _h.Service().GetBoatTypesAsync();

            Assert.Equal(new[] { Kajak, Inrigger }, categories.Select(c => c.BoatCategoryId));
            Assert.Equal("Turkajak", Assert.Single(categories[0].BoatTypes).Name);
            Assert.Equal(InriggerType, Assert.Single(categories[1].BoatTypes).BoatTypeId);
        }

        // km-by-member ---------------------------------------------------------------------------------------

        [Fact]
        public async Task KmByMember_CreditsEveryParticipantWithTheTripKm_AndRanksBestFirst()
        {
            var result = await _h.Service().GetKmByMemberAsync(new KmByMemberQuery(2026));

            Assert.Equal(2026, result.Year);
            Assert.Collection(result.Members,
                m => { Assert.Equal((1, Anders, 40L, 3), (m.Rank, m.MemberNumber, m.Km, m.Trips)); Assert.Equal("Anders", m.FirstName); Assert.Equal("Nielsen", m.LastName); },
                m => Assert.Equal((2, Carsten, 35L, 2), (m.Rank, m.MemberNumber, m.Km, m.Trips)),
                m => Assert.Equal((3, Birgitte, 25L, 1), (m.Rank, m.MemberNumber, m.Km, m.Trips)));
            Assert.DoesNotContain(result.Members, m => m.MemberNumber <= 0); // the guest never ranks
        }

        [Fact]
        public async Task KmByMember_FiltersOnBoatCategory_AndReportsTheFilter()
        {
            var result = await _h.Service().GetKmByMemberAsync(new KmByMemberQuery(2026, BoatCategoryId: Kajak));

            Assert.Equal("Kajak", result.Filter.BoatCategory?.Name);
            Assert.Null(result.Filter.BoatType);
            Assert.Equal(new[] { (Birgitte, 25L), (Anders, 15L), (Carsten, 10L) }, result.Members.Select(m => (m.MemberNumber, m.Km)));
        }

        [Fact]
        public async Task KmByMember_FiltersOnBoatType_AndSharesRankOnTies()
        {
            var result = await _h.Service().GetKmByMemberAsync(new KmByMemberQuery(2026, BoatTypeId: InriggerType));

            Assert.Equal("Inrigger", result.Filter.BoatType?.Name);
            Assert.Equal(2, result.Members.Count);
            Assert.All(result.Members, m => Assert.Equal((1, 25L), (m.Rank, m.Km)));
            Assert.Equal(new[] { Anders, Carsten }, result.Members.Select(m => m.MemberNumber)); // ties are listed by name
        }

        [Theory]
        [InlineData(40, null, new[] { Anders, Carsten })]   // 41 and 48
        [InlineData(null, 40, new[] { Birgitte })]          // 36
        [InlineData(36, 41, new[] { Anders, Birgitte })]
        [InlineData(60, null, new long[0])]
        public async Task KmByMember_FiltersOnTheAgeReachedInTheYear(int? minAge, int? maxAge, long[] expected)
        {
            var result = await _h.Service().GetKmByMemberAsync(new KmByMemberQuery(2026, MinAge: minAge, MaxAge: maxAge));

            Assert.Equal(expected, result.Members.Select(m => m.MemberNumber).OrderBy(n => n));
            Assert.Equal((minAge, maxAge), (result.Filter.MinAge, result.Filter.MaxAge));
        }

        [Fact]
        public async Task KmByMember_Top_CutsTheList()
        {
            var result = await _h.Service().GetKmByMemberAsync(new KmByMemberQuery(2026, Top: 1));

            Assert.Equal(Anders, Assert.Single(result.Members).MemberNumber);
        }

        [Theory]
        [InlineData(1899, null, null, null, null, null, "year")]
        [InlineData(2027, null, null, null, null, null, "year")]
        [InlineData(2026, 99L, null, null, null, null, "boatCategoryId")]
        [InlineData(2026, null, 99L, null, null, null, "boatTypeId")]
        [InlineData(2026, 3L, 2L, null, null, null, "boatTypeId")] // Turkajak is not an Inrigger
        [InlineData(2026, null, null, 50, 40, null, "minAge")]
        [InlineData(2026, null, null, null, null, 0, "top")]
        public async Task KmByMember_RejectsBadParameters(int year, long? category, long? type, int? minAge, int? maxAge, int? top, string parameter)
        {
            var ex = await Assert.ThrowsAsync<StatisticsArgumentException>(() =>
                _h.Service().GetKmByMemberAsync(new KmByMemberQuery(year, category, type, minAge, maxAge, top)));

            Assert.Equal(parameter, ex.Parameter);
        }

        // km-by-destination ----------------------------------------------------------------------------------

        [Fact]
        public async Task KmByDestination_CountsTripKmOnce_AndPersonKmPerParticipantIncludingGuests()
        {
            var result = await _h.Service().GetKmByDestinationAsync(2026);

            Assert.Collection(result.Destinations,
                d => Assert.Equal((South, "Syd på", 25, 2, 50L, 100L), (d.DestinationId, d.Name, d.DistanceKm, d.Trips, d.BoatKm, d.Km)),
                d => Assert.Equal((North, "Nord på", 10, 2, 20L, 20L), (d.DestinationId, d.Name, d.DistanceKm, d.Trips, d.BoatKm, d.Km)),
                d => Assert.Equal((NoDestination, "Ingen", 0, 1, 5L, 5L), (d.DestinationId, d.Name, d.DistanceKm, d.Trips, d.BoatKm, d.Km)));
        }

        // trips ----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Trips_AreCompletedTripsNewestFirst_WithPaging()
        {
            var service = _h.Service();

            var first = await service.GetTripsAsync(new TripsQuery(Page: 1, PageSize: 3));
            Assert.Equal((1, 3, 8, 3), (first.Page, first.PageSize, first.TotalCount, first.TotalPages));
            Assert.Equal(new long[] { 6, 4, 3 }, first.Trips.Select(t => t.TripId));

            var last = await service.GetTripsAsync(new TripsQuery(Page: 3, PageSize: 3));
            Assert.Equal(new long[] { 9, 7 }, last.Trips.Select(t => t.TripId));

            var beyond = await service.GetTripsAsync(new TripsQuery(Page: 4, PageSize: 3));
            Assert.Empty(beyond.Trips);
        }

        [Fact]
        public async Task Trips_CarryBoatDestinationAndEveryParticipant()
        {
            var page = await _h.Service().GetTripsAsync(new TripsQuery(PageSize: 3));
            var trip = page.Trips.Single(t => t.TripId == 3);

            Assert.Equal(new DateTime(2026, 5, 1, 10, 0, 0), trip.Start);
            Assert.Equal(new DateTime(2026, 5, 1, 12, 0, 0), trip.End);
            Assert.Equal(25, trip.Km);
            Assert.Equal((InriggerBoat, "Inrigger B", InriggerType, "Inrigger", Inrigger, "Inrigger"),
                (trip.Boat.BoatId, trip.Boat.Name, trip.Boat.BoatTypeId, trip.Boat.BoatType, trip.Boat.BoatCategoryId, trip.Boat.BoatCategory));
            Assert.Equal((South, "Syd på"), (trip.Destination?.DestinationId, trip.Destination?.Name));
            Assert.Equal(new[] { Anders, Carsten, Guest }, trip.Participants.Select(p => p.MemberNumber));
            Assert.Equal("Gæst", trip.Participants[2].FirstName);

            Assert.Equal(NoDestination, page.Trips.Single(t => t.TripId == 4).Destination?.DestinationId);
        }

        [Fact]
        public async Task Trips_CanBeLimitedToOneMember()
        {
            var page = await _h.Service().GetTripsAsync(new TripsQuery(MemberNumber: Carsten));

            Assert.Equal(3, page.TotalCount);
            Assert.Equal(new long[] { 6, 3, 8 }, page.Trips.Select(t => t.TripId));
        }

        [Theory]
        [InlineData(0, 50, null, "page")]
        [InlineData(1, 0, null, "pageSize")]
        [InlineData(1, 201, null, "pageSize")]
        [InlineData(1, 50, 9999L, "memberNumber")]
        [InlineData(1, 50, -1L, "memberNumber")]
        public async Task Trips_RejectsBadParameters(int page, int pageSize, long? member, string parameter)
        {
            var ex = await Assert.ThrowsAsync<StatisticsArgumentException>(() => _h.Service().GetTripsAsync(new TripsQuery(page, pageSize, member)));

            Assert.Equal(parameter, ex.Parameter);
        }

        // improvement ----------------------------------------------------------------------------------------

        [Fact]
        public async Task Improvement_ComparesTheRunningYearWithTheSameDaysOfLastYear()
        {
            var result = await _h.Service().GetImprovementAsync(2026);

            Assert.Equal((2026, 2025), (result.Year, result.PreviousYear));
            Assert.Equal(new DatePeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 15)), result.Period);
            Assert.Equal(new DatePeriod(new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 15)), result.PreviousPeriod);

            var anders = result.Members.Single(m => m.MemberNumber == Anders);
            Assert.Equal((1, 40L, 10L, 30L, 300.0), (anders.Rank, anders.Km, anders.PreviousKm, anders.ImprovementKm, anders.ImprovementPercent));

            // Birgitte and Carsten both went from nothing to 25 km (Carsten's trip on 20 June is after "today"): shared rank 2, no percentage.
            foreach (var number in new[] { Birgitte, Carsten })
            {
                var member = result.Members.Single(m => m.MemberNumber == number);
                Assert.Equal((2, 25L, 0L, 25L, (double?)null), (member.Rank, member.Km, member.PreviousKm, member.ImprovementKm, member.ImprovementPercent));
            }

            // Dorte rowed last spring and not this spring; she is still listed, at the bottom.
            var dorte = result.Members.Single(m => m.MemberNumber == Dorte);
            Assert.Equal((4, 0L, 25L, -25L, -100.0), (dorte.Rank, dorte.Km, dorte.PreviousKm, dorte.ImprovementKm, dorte.ImprovementPercent));
            Assert.Equal("Dorte", dorte.FirstName);
            Assert.Equal(4, result.Members.Count);
        }

        [Fact]
        public async Task Improvement_ForAPastYear_UsesWholeYears()
        {
            var result = await _h.Service().GetImprovementAsync(2025, top: 3);

            Assert.Equal(new DatePeriod(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31)), result.Period);
            Assert.Equal(new DatePeriod(new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31)), result.PreviousPeriod);
            // Birgitte, Carsten and Dorte all went from 0 to 25 km: a three-way tie at rank 1, listed by name; Anders (10 km) is cut.
            Assert.Equal(new[] { Birgitte, Carsten, Dorte }, result.Members.Select(m => m.MemberNumber));
            Assert.All(result.Members, m => Assert.Equal((1, 25L, 0L), (m.Rank, m.Km, m.PreviousKm)));
        }

        // km-by-year -----------------------------------------------------------------------------------------

        [Fact]
        public async Task KmByYear_GivesEveryYearATotalAndACategoryBreakdown()
        {
            var result = await _h.Service().GetKmByYearAsync(2024, 2026);

            Assert.Equal((2024, 2026), (result.From, result.To));
            Assert.Equal(new[] { 2024, 2025, 2026 }, result.Years.Select(y => y.Year));

            var empty = result.Years[0];
            Assert.Equal((0, 0L, 0L), (empty.Trips, empty.BoatKm, empty.Km));
            Assert.Empty(empty.BoatCategories);

            var y2025 = result.Years[1];
            Assert.Equal((3, 60L, 85L), (y2025.Trips, y2025.BoatKm, y2025.Km));
            Assert.Collection(y2025.BoatCategories,
                c => Assert.Equal((Kajak, "Kajak", 2, 35L, 35L), (c.BoatCategoryId, c.Name, c.Trips, c.BoatKm, c.Km)),
                c => Assert.Equal((Inrigger, "Inrigger", 1, 25L, 50L), (c.BoatCategoryId, c.Name, c.Trips, c.BoatKm, c.Km)));

            var y2026 = result.Years[2];
            Assert.Equal((5, 75L, 125L), (y2026.Trips, y2026.BoatKm, y2026.Km));
            Assert.Collection(y2026.BoatCategories,
                c => Assert.Equal((Kajak, 4, 50L, 50L), (c.BoatCategoryId, c.Trips, c.BoatKm, c.Km)),
                c => Assert.Equal((Inrigger, 1, 25L, 75L), (c.BoatCategoryId, c.Trips, c.BoatKm, c.Km)));
        }

        [Theory]
        [InlineData(2026, 2025, "from")]
        [InlineData(1950, 2026, "to")]
        [InlineData(2020, 2027, "to")]
        public async Task KmByYear_RejectsBadSpans(int from, int to, string parameter)
        {
            var ex = await Assert.ThrowsAsync<StatisticsArgumentException>(() => _h.Service().GetKmByYearAsync(from, to));

            Assert.Equal(parameter, ex.Parameter);
        }

        // caching --------------------------------------------------------------------------------------------

        [Fact]
        public async Task Answers_AreCachedForCacheSeconds()
        {
            _h.Options.CurrentValue = new StatisticsApiOptions { CacheSeconds = 300 };
            var before = await _h.Service().GetKmByDestinationAsync(2026);

            using (var db = _h.Database.CreateContext())
            {
                db.Trips.Add(new Trips
                {
                    TripId = 11, BoatId = KajakBoat, StartTime = new DateTime(2026, 6, 10), DestinationId = North, DistanceKm = 10,
                    State = TurTilstand.Afsluttet, TripParticipants = { new TripParticipants { MemberNumber = Anders } },
                });
                db.SaveChanges();
            }

            var cached = await _h.Service().GetKmByDestinationAsync(2026);
            Assert.Same(before, cached);

            _h.Options.CurrentValue = new StatisticsApiOptions { CacheSeconds = 0 };
            var fresh = await _h.Service().GetKmByDestinationAsync(2026);
            Assert.Equal(3, fresh.Destinations.Single(d => d.DestinationId == North).Trips);
        }
    }
}
