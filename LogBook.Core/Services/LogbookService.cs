using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Services.Interfaces;

namespace LogBook.Core.Services
{
    /// <summary>
    /// Shared, cached queries used by the log book client and API.
    /// </summary>
    public class LogbookService : ILogbookService
    {
        private const string TripParticipantsCacheKey = "TripParticipants";

        readonly IMemoryCache _cache;
        readonly LogBookContext _db;

        public LogbookService(IMemoryCache cache, LogBookContext db)
        {
            _cache = cache;
            _db = db;
        }

        public List<TripParticipants> GetTripParticipants(bool recache = false)
        {
            var participants = _cache.Get<List<TripParticipants>>(TripParticipantsCacheKey);

            if (participants == null || recache)
            {
                DateTime startTime = DateTime.Now.AddMonths(-6);

                participants = _db.TripParticipants
                    .Include("Rowers").Include("Trips").Include("Trips.Boats").Include("Rowers.Permissions")
                    .Where(td => td.Rowers.MemberNumber > 0
                        && td.Rowers.MemberStatus == MedlemsStatus.Medlem
                        && td.Trips.StartTime >= startTime
                        && td.Trips.DestinationId > 0
                        && td.Trips.State == TurTilstand.Afsluttet)
                    .ToList();
                _cache.Set(TripParticipantsCacheKey, participants, TimeSpan.FromMinutes(10));
            }
            return participants;
        }
    }
}
