namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class BoatCategories
    {
        public BoatCategories()
        {
            BoatTypes = new HashSet<BoatTypes>();
        }

        public string? Title { get; set; }
        public long BoatCategoryId { get; set; }

        public virtual ICollection<BoatTypes> BoatTypes { get; set; }
    }
}
