namespace LogBook.Core.Data
{
    using System;
    using System.Collections.Generic;

    public partial class Trips
    {
        public Trips()
        {
            TripParticipants = new HashSet<TripParticipants>();
        }

        public long TripId { get; set; }
        public long BoatId { get; set; }
        public long? DistanceKm { get; set; }
        public DateTime? StartTime { get; set; }
        public LogBook.Core.Enums.TurTilstand State { get; set; }
        public string? DestinationText { get; set; }
        public long? DestinationId { get; set; }
        public DateTime? EndTime { get; set; }
        public long? CreatedByMemberNumber { get; set; }

        public virtual Boats Boats { get; set; } = null!;
        public virtual ICollection<TripParticipants> TripParticipants { get; set; }
        public virtual Destinations? Destinations { get; set; }
    }
}
