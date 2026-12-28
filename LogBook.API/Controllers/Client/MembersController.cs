using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Extensions;
using LogBook.Core.Models;
using LogBook.Models;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using LogBook.Core.Services.Interfaces;

namespace LogBook.Controllers.Client
{
    [Route("api/medlemmer")]
    public class MembersController : ControllerBase
    {
        readonly ILogger<MembersController> _logger;
        private readonly ILogbookService _logbook;
        private readonly IMemoryCache _cache;
        private readonly LogBookContext _db;

        public MembersController(ILogger<MembersController> logger, ILogbookService logbook, IMemoryCache cache, LogBookContext db)
        {
            _logger = logger;
            _logbook = logbook;
            _cache = cache;
            _db = db;
        }


        private static readonly TimeSpan CACHE_DURATION = TimeSpan.FromSeconds(1);

        // GET api/medlemmer (route kept for the TypeScript client)
        [HttpGet]
        public JSONResponse Get(string type = "klient", bool recache = false)
        {
            type = type.ToLowerInvariant();
            JSONResponse js = _cache.Get<JSONResponse>("Rowers" + type);

            if (js == null || recache)
            {
                js = new JSONResponse();

                try
                {
                    List<APIRowerRanking> rateListe = type == "klient"
                        ? RankByTripsYearMonth(DateTime.Now, 24)
                        : AddRemainingMembers(new List<APIRowerRanking>());

                    if (type == "admin")
                    {
                        var ark = _db.Rowers
                            .AsNoTracking()
                            .FirstOrDefault(me => me.MemberNumber == 985814 && me.MemberStatus == MedlemsStatus.Medlem);
                        if (ark != null && !rateListe.Any(r => r.Rower.MemberNumber == ark.MemberNumber))
                            rateListe.Add(new APIRowerRanking { Rower = ark, Value = 0 });
                    }

                    var medlemsnumre = rateListe.Select(r => r.Rower.MemberNumber).ToList();
                    var styrmaendByMedlemsnr = _db.Rowers
                        .AsNoTracking()
                        .Where(me => medlemsnumre.Contains(me.MemberNumber))
                        .Select(me => new
                        {
                            me.MemberNumber,
                            Styrmand = me.Permissions.Count(t => t.PermissionTypeId == 1 || t.PermissionTypeId == 2)
                        })
                        .ToDictionary(me => me.MemberNumber, me => (long)me.Styrmand);

                    var data = new List<APIRower>(rateListe.Count);
                    foreach (APIRowerRanking r in rateListe)
                    {
                        data.Add(new APIRower
                        {
                            Name = $"{r.Rower.FirstName} {r.Rower.LastName}".Trim(),
                            MemberNumber = r.Rower.MemberNumber,
                            Rank = r.Value,
                            Coxswain = styrmaendByMedlemsnr[r.Rower.MemberNumber]
                        });
                    }

                    if (type == "klient")
                    {
                        AddDestinations(data);
                        js.data = data;
                    }
                    else
                    {
                        js.data = data.OrderBy(m => m.Name).ToList();
                    }
                    _cache.Set("Rowers" + type, js, CACHE_DURATION);
                }
                catch (Exception exp)
                {
                    _logger.LogError(exp, "Building the member list failed");
                    js.errorDescription = exp.GetAllExceptionMessages();
                    js.errorCode = 1;
                }
            }

            return js;
        }

        private List<APIRowerRanking> RankByTripsYearMonth(DateTime end, int mFactor)
        {
            DateTime yearStart = end.AddYears(-1);
            DateTime monthStart = end.AddMonths(-1);

            var rankingCounts = _db.TripParticipants
                .AsNoTracking()
                // Current members are picked below, not here: with Rowers in this join the database may start from the
                // members and read all their trips of all years, which is ten times slower than starting from the year's trips.
                .Where(td => td.Trips.StartTime >= yearStart
                    && td.Trips.StartTime < end
                    && td.MemberNumber > 0)
                .GroupBy(td => td.MemberNumber)
                .Select(group => new
                {
                    Medlemsnr = group.Key,
                    YearCount = group.LongCount(),
                    MonthCount = group.LongCount(td => td.Trips.StartTime >= monthStart)
                })
                .ToList();

            var medlemsnumre = rankingCounts.Select(count => count.Medlemsnr).ToList();
            var medlemmerByMedlemsnr = _db.Rowers
                .AsNoTracking()
                .Where(medlem => medlemsnumre.Contains(medlem.MemberNumber) && medlem.MemberStatus == MedlemsStatus.Medlem)
                .ToDictionary(medlem => medlem.MemberNumber);

            var rankedMembers = rankingCounts
                .Where(count => medlemmerByMedlemsnr.ContainsKey(count.Medlemsnr))
                .Select(count => new APIRowerRanking
                {
                    Rower = medlemmerByMedlemsnr[count.Medlemsnr],
                    Value = count.YearCount + (count.MonthCount * mFactor)
                })
                .OrderByDescending(member => member.Value)
                .ToList();

            return AddRemainingMembers(rankedMembers);
        }


        private List<APIRowerRanking> AddRemainingMembers(List<APIRowerRanking> list)
        {
            DateTime otteAar = DateTime.Now.AddYears(-6);
            var existingMedlemsnumre = list.Select(r => r.Rower.MemberNumber).ToHashSet();
            var medlemmer = _db.Rowers
                .AsNoTracking()
                .Where(m => m.MemberStatus == MedlemsStatus.Medlem &&
                    (m.BirthDate < otteAar || m.MemberNumber == -1 || m.MemberNumber == -2) &&
                    !existingMedlemsnumre.Contains(m.MemberNumber))
                .OrderBy(m => m.CreatedAt)
                .ToList();

            list.EnsureCapacity(list.Count + medlemmer.Count);
            foreach (Rowers medlem in medlemmer)
            {
                list.Add(new APIRowerRanking { Rower = medlem, Value = 0 });
            }

            return list;
        }


        private void AddDestinations(List<APIRower> list)
        {
            var typer = _db.BoatTypes
                .AsNoTracking()
                .ToList();
            var medlemsnumre = list.Select(medlem => medlem.MemberNumber).ToHashSet();
            var destinationerByMedlemOgBaadtype = _logbook.GetTripParticipants()
                .Where(td => medlemsnumre.Contains(td.MemberNumber))
                .GroupBy(td => (Medlemsnr: td.MemberNumber, TypeID: td.Trips.Boats.BoatTypeId))
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .GroupBy(td => td.Trips.DestinationId)
                        .Select(destinationGroup => new APIDestination
                        {
                            DestinationId = destinationGroup.Key,
                            Name = destinationGroup.First().Trips.DestinationText,
                            DistanceKm = destinationGroup.First().Trips.DistanceKm,
                            Rank = destinationGroup.Count()
                        })
                        .OrderByDescending(destination => destination.Rank)
                        .ToList());

            foreach (APIRower medlem in list)
            {
                medlem.Destinations = new List<APIDestination>();
                var baadTyper = new List<APIBoatType>();

                foreach (BoatTypes type in typer)
                {
                    if (destinationerByMedlemOgBaadtype.TryGetValue((medlem.MemberNumber, type.BoatTypeId), out var destinationer))
                    {
                        baadTyper.Add(new APIBoatType
                        {
                            Destinations = destinationer,
                            BoatTypeId = type.BoatTypeId,
                            Title = type.Title
                        });
                    }
                }

                medlem.BoatTypes = baadTyper;
            }
        }
    }
}
