using System;
using System.Collections.Generic;

namespace LogBook.Models
{
    public class APIReservation : APIData
    {
        public long? ReservationId { get; set; }
        public long BoatId { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int Display { get; set; }
    }
}
