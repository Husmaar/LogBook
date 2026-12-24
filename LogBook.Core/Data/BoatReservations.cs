namespace LogBook.Core.Data
{
    using System;

    public partial class BoatReservations
    {
        public long ReservationId { get; set; }
        public long BoatId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? Message { get; set; }
        public string? Title { get; set; }
        public int Display { get; set; }

        public virtual Boats Boats { get; set; } = null!;
    }
}
