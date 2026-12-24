using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Newtonsoft.Json;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Models;
using LogBook.Models;

namespace LogBook.Socket
{
    public class LogbookWebSockets
    {
        private static readonly ConcurrentDictionary<Guid, WebSocket> _clients = new();

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<LogbookWebSockets> _logger;

        public LogbookWebSockets(IServiceScopeFactory scopeFactory, ILogger<LogbookWebSockets> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <summary>
        /// Handles an accepted WebSocket connection until it closes.
        /// </summary>
        public async Task HandleAsync(WebSocket webSocket, CancellationToken cancellationToken)
        {
            var id = Guid.NewGuid();
            _clients.TryAdd(id, webSocket);
            try
            {
                await BroadcastAsync(await BuildTripsInProgressAsync(), cancellationToken);
                await ReceiveLoopAsync(webSocket, cancellationToken);
            }
            finally
            {
                _clients.TryRemove(id, out _);
            }
        }

        private async Task ReceiveLoopAsync(WebSocket webSocket, CancellationToken cancellationToken)
        {
            var buffer = new byte[4096];
            var messageBuilder = new StringBuilder();

            while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                WebSocketReceiveResult result;
                try
                {
                    result = await webSocket.ReceiveAsync(buffer, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Close && webSocket.State == WebSocketState.Open)
                {                    
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", cancellationToken);
                    break;
                }

                messageBuilder.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));

                if (result.EndOfMessage && webSocket.State == WebSocketState.Open)
                {
                    await OnMessageAsync(messageBuilder.ToString(), cancellationToken);
                    messageBuilder.Clear();
                }
            }
        }

        private async Task OnMessageAsync(string message, CancellationToken cancellationToken)
        {
            try
            {
                JSONData<APITrip> tur = JsonConvert.DeserializeObject<JSONData<APITrip>>(message);
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();

                APITrip td = tur.data;

                switch (tur.action)
                {
                    case 1: // Create trip
                        Trips t = new Trips
                        {
                            DistanceKm = td.Destination.DistanceKm,
                            BoatId = td.Boat.BoatId.Value,
                            State = TurTilstand.Igang,
                            StartTime = td.StartTime.Value.AddHours(2),
                            DestinationText = td.Destination.Name,
                            DestinationId = td.Destination.DestinationId
                        };

                        if (td.CreatedByMemberNumber.HasValue)
                        {
                            t.CreatedByMemberNumber = td.CreatedByMemberNumber.Value;
                        }

                        // Check that the user did not rename the destination while finishing the trip
                        Destinations dest = await db.Destinations
                            .Where(d => d.DestinationId == t.DestinationId)
                            .FirstOrDefaultAsync(cancellationToken);
                        if (dest != null && dest.Name != td.Destination.Name)
                        {
                            t.DestinationId = -2;
                        }

                        foreach (APIRower participant in td.Participants)
                        {
                            t.TripParticipants.Add(new TripParticipants
                            {
                                MemberNumber = participant.MemberNumber
                            });
                        }
                        db.Trips.Add(t);
                        break;

                    case 2: // Finish trip
                        Trips finishTrip = await db.Trips
                            .Where(at => at.TripId == td.TripId)
                            .FirstOrDefaultAsync(cancellationToken);
                        if (finishTrip != null)
                        {
                            finishTrip.State = TurTilstand.Afsluttet;
                            finishTrip.DistanceKm = td.Destination.DistanceKm;
                            finishTrip.DestinationText = td.Destination.Name;
                            finishTrip.DestinationId = td.Destination.DestinationId;
                        }
                        break;

                    case 3: // Delete trip
                        Trips deleteTrip = await db.Trips
                            .Where(at => at.TripId == td.TripId)
                            .FirstOrDefaultAsync(cancellationToken);
                        if (deleteTrip != null)
                        {
                            deleteTrip.State = TurTilstand.Slettet;
                        }
                        break;
                }

                await db.SaveChangesAsync(cancellationToken);
                await BroadcastAsync(await BuildTripsInProgressAsync(), cancellationToken);
            }
            catch (Exception excp)
            {
                if (excp is not OperationCanceledException) _logger.LogError(excp, "Handling a trip message from the kiosk failed");
                JSONResponse js = new JSONResponse();
                js.errorDescription = excp.Message + excp.InnerException?.Message;
                await BroadcastAsync(JsonConvert.SerializeObject(js), cancellationToken);
            }
        }

        private async Task BroadcastAsync(string message, CancellationToken cancellationToken)
        {
            var data = new ArraySegment<byte>(Encoding.UTF8.GetBytes(message));
            foreach (var (_, socket) in _clients)
            {
                if (socket.State == WebSocketState.Open)
                {
                    await socket.SendAsync(data, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
                }
            }
        }

        private async Task<string> BuildTripsInProgressAsync()
        {
            JSONResponse js = new JSONResponse();
            List<APITrip> data = new List<APITrip>();
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();

                var trips = await db.Trips
                    .Include(t => t.TripParticipants).ThenInclude(td => td.Rowers)
                    .Include(t => t.Boats)
                    .Where(t => t.State == TurTilstand.Igang)
                    .OrderBy(t => t.StartTime)
                    .ToListAsync();

                foreach (Trips t in trips)
                {
                    APITrip lt = new APITrip
                    {
                        Boat = new APIBoat { BoatId = t.Boats.BoatId, Name = t.Boats.Name },
                        Destination = new APIDestination { DestinationId = t.DestinationId, Name = t.DestinationText, DistanceKm = t.DistanceKm.Value },
                        TripId = t.TripId,
                        StartTime = t.StartTime,
                        State = (int)t.State,
                        CreatedByMemberNumber = t.CreatedByMemberNumber
                    };

                    lt.Participants = t.TripParticipants
                        .Select(td => new APIRower { MemberNumber = td.Rowers.MemberNumber, Name = (td.Rowers.FirstName + " " + td.Rowers.LastName).Trim() })
                        .ToList();

                    data.Add(lt);
                }
            }
            catch (Exception exp)
            {
                _logger.LogError(exp, "Building the list of trips in progress failed");
                js.errorDescription = exp.Message;
                js.errorCode = 1;
            }

            js.data = data;
            return JsonConvert.SerializeObject(js);
        }
    }
}