using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Models;
using LogBook.Core.Services.Interfaces;
using LogBook.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LogBook.Controllers.Client
{
    [Route("api/baadtyper")]
    public class BoatTypesController : ControllerBase
    {
        readonly ILogger<BoatTypesController> _logger;
        private readonly ILogbookService _logbook;
        private readonly IMemoryCache _cache;
        private readonly LogBookContext _db;

        private readonly TimeSpan CACHE_DURATION = TimeSpan.FromHours(1);

        public BoatTypesController(ILogger<BoatTypesController> logger, ILogbookService logbook, IMemoryCache cache, LogBookContext db)
        {
            _logger = logger;
            _logbook = logbook;
            _cache = cache;
            _db = db;
        }

        //http://ark.test/api/BoatTypes?type=klient
        // GET api/baadtyper (route kept for the TypeScript client)
        [HttpGet]
        public JSONResponse Get(string type = "klient")
        {
            type = type.ToLowerInvariant();
            JSONResponse js = _cache.Get<JSONResponse>("BoatTypes" + type);

            if (js == null)
            {
                js = new JSONResponse();

                try
                {
                    var typer = _db.BoatTypes
                        .AsNoTracking()
                        .Where(bt => bt.Boats.Any(b => b.State != BaadTilstand.Afskaffet))
                        .OrderBy(bt => bt.SortOrder)
                        .ThenBy(bt => bt.Title)
                        .ToList();

                    List<APIBoatType> data;
                    if (type == "klient")
                    {
                        DateTime starttidspunkt = DateTime.Now.AddMonths(-6);
                        var baadtyper = typer.Where(bt => bt.BoatTypeId != 6 && bt.BoatTypeId != 8).ToList();
                        var baadtypeIds = baadtyper.Select(bt => bt.BoatTypeId).ToList();
                        var turDeltagere = _logbook.GetTripParticipants();

                        var medlemmerByBaadtype = turDeltagere
                            .Where(td => baadtypeIds.Contains(td.Trips.Boats.BoatTypeId))
                            .GroupBy(td => new { TypeID = td.Trips.Boats.BoatTypeId, td.MemberNumber })
                            .Select(group => new
                            {
                                group.Key.TypeID,
                                Medlem = new APIRower
                                {
                                    Name = (group.First().Rowers.FirstName + " " + group.First().Rowers.LastName).Trim(),
                                    MemberNumber = group.Key.MemberNumber,
                                    Coxswain = group.First().Rowers.Permissions.Count(t => t.PermissionTypeId == 1 || t.PermissionTypeId == 2),
                                    Rank = group.Sum(td => td.Trips.DistanceKm) ?? 0
                                }
                            })
                            .GroupBy(result => result.TypeID)
                            .ToDictionary(
                                group => group.Key,
                                group => group.Select(result => result.Medlem).OrderByDescending(medlem => medlem.Rank).ToList());

                        var destinationer = _db.Trips
                            .AsNoTracking()
                            .Where(t => baadtypeIds.Contains(t.Boats.BoatTypeId) && t.DestinationId > 0 && t.StartTime > starttidspunkt)
                            .GroupBy(t => new { TypeID = t.Boats.BoatTypeId, t.DestinationId })
                            .Select(group => new
                            {
                                group.Key.TypeID,
                                group.Key.DestinationId,
                                Name = group.Select(t => t.Destinations.Name).FirstOrDefault(),
                                Rank = group.Count()
                            })
                            .ToList();

                        var destinationerByBaadtype = destinationer
                            .GroupBy(destination => destination.TypeID)
                            .ToDictionary(
                                group => group.Key,
                                group => group
                                    .Select(destination => new APIDestination
                                    {
                                        DestinationId = destination.DestinationId,
                                        Name = destination.Name,
                                        Rank = destination.Rank
                                    })
                                    .OrderByDescending(destination => destination.Rank)
                                    .ToList());

                        data = baadtyper
                            .Select(bt => new APIBoatType
                            {
                                Title = bt.Title,
                                BoatTypeId = bt.BoatTypeId,
                                Rowers = medlemmerByBaadtype.TryGetValue(bt.BoatTypeId, out var medlemmer) ? medlemmer : new List<APIRower>(),
                                Destinations = destinationerByBaadtype.TryGetValue(bt.BoatTypeId, out var destinationerForBaadtype) ? destinationerForBaadtype : new List<APIDestination>()
                            })
                            .ToList();
                    }
                    else if (type == "admin")
                    {
                        data = typer.Select(bt => new APIBoatType { Title = bt.Title, BoatTypeId = bt.BoatTypeId }).ToList();
                    }
                    else
                    {
                        data = typer.Where(bt => bt.BoatTypeId != 12).Select(bt => new APIBoatType { Title = bt.Title, BoatTypeId = bt.BoatTypeId }).ToList();
                    }

                    js.data = data;
                    _cache.Set("BoatTypes" + type, js, CACHE_DURATION);
                }
                catch (Exception exp)
                {
                    _logger.LogError(exp, "Building the boat type list failed");
                    js.errorDescription = exp.Message + " - "+ exp.InnerException?.Message;
                    js.errorCode = 1;
                }
            }

            return js;
        }

    }
}
