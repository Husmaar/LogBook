namespace LogBook.Core.Data
{
    public partial class TripParticipants
    {
        public long TripParticipantId { get; set; }
        public long TripId { get; set; }
        public long MemberNumber { get; set; }

        public virtual Rowers Rowers { get; set; } = null!;
        public virtual Trips Trips { get; set; } = null!;
    }
}
