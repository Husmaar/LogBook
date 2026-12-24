using LogBook.Core.Data;
using LogBook.Core.Models;
using LogBook.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LogBook.Controllers.Client
{
    [Route("api/destinationer")]
    public class DestinationsController : ControllerBase
    {
        private readonly ILogger<DestinationsController> _logger;
        private readonly LogBookContext _db;
        private readonly TimeSpan CACHE_DURATION = TimeSpan.FromDays(1);

        public DestinationsController(ILogger<DestinationsController> logger, LogBookContext db)
        {
            _logger = logger;
            _db = db;
        }

        // GET api/destinationer (route kept for the TypeScript client)
        [HttpGet]
        public JSONResponse Get(string type = "klient")
        {
            type = type.ToLower();
            JSONResponse js = new JSONResponse();

            List<APIDestination> data = new List<APIDestination>();
            try
            {
                if (type == "klient")
                    {
                        data = _db.Destinations.Where(d => d.DestinationId > 0).Select(bt => new APIDestination { Name = bt.Name, DestinationId = bt.DestinationId, DistanceKm = bt.DistanceKm, Deletable = false }).OrderBy(d => d.Name).ToList();

                    }
                    else
                    {
                        data = _db.Destinations.Where(d => d.DestinationId > -2).Select(bt => new APIDestination { Name = bt.Name, DestinationId = bt.DestinationId, DistanceKm = bt.DistanceKm, Deletable = (bt.Trips.Count() == 0) }).OrderBy(d => d.Name).ToList();
                    }
                js.data = data;
            }
            catch (Exception exp)
            {
                _logger.LogError(exp, "Building the destination list failed");
                // Collect every inner exception message
                while (exp != null)
                {
                    js.errorDescription += exp.Message;
                    exp = exp.InnerException;
                }
                js.errorCode = 1;
            }

            return js;
        }


    }
}