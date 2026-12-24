using LogBook.Core.Data;
using System.Collections.Generic;

namespace LogBook.Core.Services.Interfaces
{
    /// <summary>
    /// Shared, cached queries used by the log book client and API.
    /// </summary>
    public interface ILogbookService
    {
        /// <summary>
        /// Participants of completed trips from the last six months (cached for ten minutes).
        /// </summary>
        List<TripParticipants> GetTripParticipants(bool recache = false);
    }
}
