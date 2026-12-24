#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Statistics;
using LogBook.Tests.Auth.TestSupport;
using LogBook.Tests.Import.TestSupport;

using Microsoft.Extensions.Caching.Memory;

namespace LogBook.Tests.Statistics
{
    /// <summary>
    /// A small club on a SQLite database: two boat categories, two boats, four members, a guest and ten trips over 2025 and
    /// 2026, with the clock stopped on 15 June 2026. The numbers the tests expect are worked out in the comments below.
    /// </summary>
    public sealed class StatisticsHarness : IDisposable
    {
        public static readonly DateTimeOffset Today = new(2026, 6, 15, 12, 0, 0, TimeSpan.FromHours(2));

        public const long Anders = 1001;   // born 1985: 41 in 2026
        public const long Birgitte = 1002; // born 1990: 36 in 2026
        public const long Carsten = 1003;  // born 1978: 48 in 2026
        public const long Dorte = 1004;    // no birthday
        public const long Guest = -1;
        public const long Club = 985814;

        public const long Kajak = 2;
        public const long Inrigger = 3;
        public const long Turkajak = 2;
        public const long InriggerType = 5;
        public const long KajakBoat = 10;
        public const long InriggerBoat = 20;
        public const long North = 1; // 10 km
        public const long South = 2; // 25 km
        public const long NoDestination = -1; // the placeholder row Trips.DestinationId defaults to

        public TestDatabase Database { get; } = new();

        public TestTimeProvider Time { get; } = new(Today);

        public TestOptionsMonitor<StatisticsApiOptions> Options { get; } = new(new StatisticsApiOptions { CacheSeconds = 0 });

        public IMemoryCache Cache { get; } = new MemoryCache(new MemoryCacheOptions());

        public StatisticsHarness()
        {
            Seed();
        }

        public StatisticsService Service() => new(Database.CreateContext(), Cache, Options, Time);

        private void Seed()
        {
            using var db = Database.CreateContext();

            db.BoatCategories.AddRange(
                new BoatCategories { BoatCategoryId = Kajak, Title = "Kajak" },
                new BoatCategories { BoatCategoryId = Inrigger, Title = "Inrigger" });
            db.BoatTypes.AddRange(
                new BoatTypes { BoatTypeId = Turkajak, Title = "Turkajak", BoatCategoryId = Kajak, SortOrder = 1 },
                new BoatTypes { BoatTypeId = InriggerType, Title = "Inrigger", BoatCategoryId = Inrigger, SortOrder = 2 });
            db.BoatDifficulties.AddRange(
                new BoatDifficulties { DifficultyId = 1, Title = "Let", BoatTypeId = Turkajak },
                new BoatDifficulties { DifficultyId = 2, Title = "Let", BoatTypeId = InriggerType });
            db.Destinations.AddRange(
                new Destinations { DestinationId = NoDestination, Name = "Ingen", DistanceKm = 0 },
                new Destinations { DestinationId = North, Name = "Nord på", DistanceKm = 10 },
                new Destinations { DestinationId = South, Name = "Syd på", DistanceKm = 25 });

            db.Rowers.AddRange(
                Member(Club, "Klubben", "ARoK", null),
                Member(Anders, "Anders", "Nielsen", new DateTime(1985, 6, 12)),
                Member(Birgitte, "Birgitte", "Hansen", new DateTime(1990, 2, 28)),
                Member(Carsten, "Carsten", "Pedersen", new DateTime(1978, 11, 3)),
                Member(Dorte, "Dorte", "Larsen", null),
                Member(Guest, "Gæst", "", null));

            db.Boats.AddRange(
                new Boats { BoatId = KajakBoat, Name = "Kajak A", BoatTypeId = Turkajak, Seats = 1, OwnerMemberNumber = Club, DifficultyId = 1, State = BaadTilstand.Funktionsdygtig },
                new Boats { BoatId = InriggerBoat, Name = "Inrigger B", BoatTypeId = InriggerType, Seats = 3, OwnerMemberNumber = Club, DifficultyId = 2, State = BaadTilstand.Funktionsdygtig });
            db.SaveChanges();

            // 2026 (the running year; "today" is 15 June)
            Trip(db, 1, KajakBoat, new DateTime(2026, 3, 1, 10, 0, 0), North, 10, Anders);
            Trip(db, 2, KajakBoat, new DateTime(2026, 4, 1, 10, 0, 0), South, 25, Birgitte);
            Trip(db, 3, InriggerBoat, new DateTime(2026, 5, 1, 10, 0, 0), South, 25, Anders, Carsten, Guest);
            Trip(db, 4, KajakBoat, new DateTime(2026, 5, 10, 10, 0, 0), NoDestination, 5, Anders);
            Trip(db, 5, KajakBoat, new DateTime(2026, 6, 1, 10, 0, 0), North, 0, TurTilstand.Igang, Birgitte);                    // never counted
            Trip(db, 6, KajakBoat, new DateTime(2026, 6, 20, 10, 0, 0), North, 10, Carsten);                           // after "today"
            // 2025
            Trip(db, 7, KajakBoat, new DateTime(2025, 3, 1, 10, 0, 0), North, 10, Anders);
            Trip(db, 8, InriggerBoat, new DateTime(2025, 9, 1, 10, 0, 0), South, 25, Birgitte, Carsten);               // after 15 June
            Trip(db, 9, KajakBoat, new DateTime(2025, 5, 1, 10, 0, 0), South, 25, Dorte);
            Trip(db, 10, KajakBoat, new DateTime(2025, 4, 1, 10, 0, 0), North, 10, TurTilstand.Slettet, Anders);                  // never counted
            db.SaveChanges();

            // Whole-year person-km 2026: Anders 10+25+5 = 40 (3 trips), Carsten 25+10 = 35 (2), Birgitte 25 (1).
            // Through 15 June 2026: Anders 40, Birgitte 25, Carsten 25. Through 15 June 2025: Anders 10, Dorte 25.
        }

        private static Rowers Member(long number, string first, string last, DateTime? birthday) => new()
        {
            MemberNumber = number, FirstName = first, LastName = last, BirthDate = birthday,
            MemberStatus = MedlemsStatus.Medlem, CreatedAt = Today.DateTime.AddYears(-3), UpdatedAt = Today.DateTime.AddYears(-1),
        };

        private static void Trip(LogBookContext db, long id, long boat, DateTime start, long? destination, long km, params long[] members) =>
            Trip(db, id, boat, start, destination, km, TurTilstand.Afsluttet, members);

        private static void Trip(LogBookContext db, long id, long boat, DateTime start, long? destination, long km, TurTilstand state, params long[] members)
        {
            db.Trips.Add(new Trips
            {
                TripId = id, BoatId = boat, StartTime = start, EndTime = state == TurTilstand.Afsluttet ? start.AddHours(2) : null,
                DestinationId = destination, DistanceKm = km, State = state,
                TripParticipants = members.Select(m => new TripParticipants { MemberNumber = m }).ToList(),
            });
        }

        public void Dispose()
        {
            Cache.Dispose();
            Database.Dispose();
        }
    }
}
