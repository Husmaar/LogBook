namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class BoatTypes
    {
        public BoatTypes()
        {
            Boats = new HashSet<Boats>();
            BoatDifficulties = new HashSet<BoatDifficulties>();
        }

        public string? Title { get; set; }
        public string? Description { get; set; }
        public long? BoatCategoryId { get; set; }
        public long BoatTypeId { get; set; }
        public int SortOrder { get; set; }

        public virtual BoatCategories? BoatCategories { get; set; }
        public virtual ICollection<Boats> Boats { get; set; }
        public virtual ICollection<BoatDifficulties> BoatDifficulties { get; set; }
    }
}
