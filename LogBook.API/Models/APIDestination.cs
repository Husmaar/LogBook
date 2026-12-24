using System;
using System.Collections.Generic;

namespace LogBook.Models
{
    public class APIDestination : APIData
    {
        public long? DestinationId { get; set; }
        public string Name { get; set; }
        public long? DistanceKm { get; set; }
        public int Rank { get; set; }
    }
}
