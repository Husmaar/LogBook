namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class BoatDifficulties
    {
        public BoatDifficulties()
        {
            Boats = new HashSet<Boats>();
        }

        public long DifficultyId { get; set; }
        public string? Title { get; set; }
        public string? Example { get; set; }
        public string? Description { get; set; }
        public long BoatTypeId { get; set; }

        public virtual ICollection<Boats> Boats { get; set; }
        public virtual BoatTypes BoatTypes { get; set; } = null!;
    }
}
