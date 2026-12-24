namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class Boats
    {
        public Boats()
        {
            Trips = new HashSet<Trips>();
            BoatReservations = new HashSet<BoatReservations>();
        }

        public long BoatId { get; set; }
        public long? Seats { get; set; }
        public string? Name { get; set; }
        public long? SortOrder { get; set; }
        public long BoatTypeId { get; set; }
        public LogBook.Core.Enums.BaadTilstand State { get; set; }
        public int Coxswain { get; set; }
        public string? Message { get; set; }
        public string? Comment { get; set; }
        public int? AcquisitionYear { get; set; }
        public int? LifetimeYears { get; set; }
        public decimal? Price { get; set; }
        public string? Supplier { get; set; }
        public string? Manufacturer { get; set; }
        public string? Product { get; set; }
        public string? History { get; set; }
        public int Permission { get; set; }
        public string? Description { get; set; }
        public long OwnerMemberNumber { get; set; }
        public int? MinWeightKg { get; set; }
        public int? MaxWeightKg { get; set; }
        public string? Location { get; set; }
        public long DifficultyId { get; set; }
        public float? LengthM { get; set; }

        public virtual Rowers Rowers { get; set; } = null!;
        public virtual BoatDifficulties BoatDifficulties { get; set; } = null!;
        public virtual ICollection<Trips> Trips { get; set; }
        public virtual BoatTypes BoatTypes { get; set; } = null!;
        public virtual ICollection<BoatReservations> BoatReservations { get; set; }
    }
}
