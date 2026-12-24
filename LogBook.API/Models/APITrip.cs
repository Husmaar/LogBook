using System;
using System.Collections.Generic;

namespace LogBook.Models 
{
    public class APITrip
    {
        public long? TripId { get; set; }
        public APIBoat Boat { get; set; }
        public APIDestination Destination { get; set; }
        public List<APIRower> Participants { get; set; }
        public DateTime? StartTime { get; set; }
        public long? DistanceKm { get; set; }
        public int State { get; set; }
        public long? CreatedByMemberNumber { get; set; }
    }

}
