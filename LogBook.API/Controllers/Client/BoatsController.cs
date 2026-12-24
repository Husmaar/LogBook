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
    [Route("api/baade")]
    public sealed class BoatsController : ControllerBase
    {
        private readonly ILogger<BoatsController> _logger;
        private readonly ILogbookService _logbook;
        private readonly LogBookContext _db;

        public BoatsController(ILogger<BoatsController> logger, ILogbookService logbook, IMemoryCache cache, LogBookContext db)
        {
            _logger = logger;
            _logbook = logbook;
            _db = db;
        }

        // GET api/baade (route kept for the TypeScript client)
        [HttpGet]
        public JSONResponse Get()
        {
            var js = new JSONResponse();

            try
            {
                List<Boats> baadList;

                    baadList = _db.Boats.AsNoTracking()
                        .Where(b => b.State == BaadTilstand.Ukendt || b.State == BaadTilstand.Funktionsdygtig || b.State == BaadTilstand.Skadet || b.State == BaadTilstand.Ubrugbar)
                        .OrderBy(b => b.SortOrder)
                        .ThenBy(b => b.Seats)
                        .ThenBy(b => b.Name)
                        .ToList();
               
                //else
                //{
                //    baadList = _db.Boats.AsNoTracking()
                //        .Where(b => b.BoatId > 0 && b.State != BaadTilstand.Afskaffet && b.BoatTypeId != 12)
                //        .OrderBy(b => b.Name)
                //        .ToList();
                //}

                var data = new List<APIBoat>(baadList.Count);
                var baadIds = baadList.Select(b => b.BoatId).ToList();

            
                    var turDeltagereByBaad = _logbook.GetTripParticipants(false)
                        .ToLookup(td => td.Trips.BoatId);

                    var now = DateTime.Now;
                    var reservationerByBaad = _db.BoatReservations.AsNoTracking()
                        .Where(r => baadIds.Contains(r.BoatId) && r.StartTime < r.EndTime && now > r.StartTime.AddHours(-3) && now < r.EndTime)
                        .OrderBy(r => r.StartTime)
                        .Select(r => new { r.BoatId, Reservation = new APIReservation { Title = r.Title, Message = r.Message, EndTime = r.EndTime, StartTime = r.StartTime } })
                        .ToList()
                        .GroupBy(r => r.BoatId)
                        .ToDictionary(group => group.Key, group => group.Select(r => r.Reservation).ToList());

                    foreach (var b in baadList)
                    {
                        var baadMedlemmer = new List<APIRower>();
                        APIRower seneste = null;

                        if (b.State == BaadTilstand.Funktionsdygtig || b.State == BaadTilstand.Skadet)
                        {
                            var baadTur = turDeltagereByBaad[b.BoatId];

                            baadMedlemmer = baadTur
                                .Select(td => new { medlem = td.Rowers, km = td.Trips.DistanceKm })
                                .GroupBy(kmt => kmt.medlem)
                                .Select(mt => new APIKMRower { Rower = mt.Key, DistanceKm = mt.Sum(kmx => kmx.km) })
                                .Select(mtx => new APIRower { Name = (mtx.Rower.FirstName + " " + mtx.Rower.LastName).Trim(), MemberNumber = mtx.Rower.MemberNumber, Coxswain = mtx.Rower.Permissions.Count(t => t.PermissionTypeId == 1 || t.PermissionTypeId == 2), Rank = mtx.DistanceKm.Value })
                                .OrderByDescending(kmo => kmo.Rank)
                                .ToList();

                            if (b.Seats == 1)
                            {
                                var s = baadTur.Where(td => td.Trips.State == TurTilstand.Afsluttet).OrderByDescending(td => td.TripId).FirstOrDefault();
                                if (s != null) seneste = new APIRower { MemberNumber = s.MemberNumber, Name = (s.Rowers.FirstName + " " + s.Rowers.LastName).Trim() };
                            }
                        }

                        reservationerByBaad.TryGetValue(b.BoatId, out var reservationer);
                        var typeId = b.BoatTypeId == 6 || b.BoatTypeId == 8 ? 7 : b.BoatTypeId;
                        data.Add(new APIBoat { Name = b.Name, BoatId = b.BoatId, BoatTypeId = typeId, Seats = b.Seats, Coxswain = b.Coxswain, Message = b.Message, Rowers = baadMedlemmer, LastRower = seneste, State = (int)b.State, Deletable = false, Permission = b.Permission, Location = b.Location, Reservations = reservationer ?? new List<APIReservation>() });
                    }
               

                js.data = data;
            }
            catch (Exception exp)
            {
                _logger.LogError(exp, "Building the boat list failed");
                js.errorDescription = exp.Message;
                js.errorCode = 1;
            }

            return js;
        }


        [HttpPost("SkadetBaad")] // URL kept for the TypeScript client
        public JSONResponse ReportDamage([FromBody] JSONData<APIDamage> skade)
        {
            JSONResponse js = new JSONResponse();
            try
            {
                var baad = _db.Boats.Where(b => b.BoatId == skade.data.BoatId).FirstOrDefault();
                var medlem = _db.Rowers.Where(m => m.MemberNumber == skade.data.MemberNumber).FirstOrDefault();
                baad.Message = skade.data.Message;
                baad.State = (BaadTilstand)skade.data.State;

                string beskrivelse = skade.data.Description;
                if (String.IsNullOrWhiteSpace(beskrivelse)) beskrivelse = skade.data.Message;

                baad.History = "<p><strong>" + DateTime.Now.ToString("d'/'M yyyy") + "</strong> " + beskrivelse + "<br/><em>" + medlem.FirstName + "</em></p>" + baad.History;

                _db.SaveChanges();

                //_cache.Remove("Baadeklient");
                //_cache.Remove("Baadeadmin");

                //string modtagere = "romateriel@arok.dk";

                //if (baad.BoatTypes.baadKategoriID == 2)
                //{
                //    modtagere = "kajakmateriel@arok.dk";
                //}
                //string body = "<a href=\"https://" + ConfigurationManager.AppSettings["DefaultDomain"] + "/Medlemmer/Medlemoversigt/Se/" + medlem.Medlemsnr + "\"> " + medlem.Fornavn + "</a> har meldt <a href=\"https://" + ConfigurationManager.AppSettings["DefaultDomain"] + "/Medlemmer/LogBook/Baadliste/Baad/" + baad.BoatId + "\">" + baad.Name + "</a> skadet, med følgende beskrivelse:<br/><br/>" + skade.data.Beskrivelse + "<br/><br/>Og følgende besked til kommende brugere:<br/><br/>" + skade.data.Besked + "";

                //_mails.Send(ConfigurationManager.AppSettings["AfsenderEmail"], modtagere, body, "", baad.Name + " er meldt skadet!", false);
            }
            catch (Exception exp)
            {
                _logger.LogError(exp, "Registering boat damage failed for boat {BoatId}", skade?.data?.BoatId);
                js.errorDescription = exp.Message;
            }
            return js;
        }


    }
}