namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class Destinations
    {
        public Destinations()
        {
            Trips = new HashSet<Trips>();
        }

        public long DestinationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DistanceKm { get; set; }

        public virtual ICollection<Trips> Trips { get; set; }
    }
}
