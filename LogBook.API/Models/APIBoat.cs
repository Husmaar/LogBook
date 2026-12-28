using System;
using System.Collections.Generic;

namespace LogBook.Models 
{
    public class APIBoat : APIData
    {
        public long? BoatId { get; set; }
        public string Name { get; set; }
        public long? Seats { get; set; }
        public long? DifficultyId { get; set; }
        public string DifficultyTitle { get; set; }
        public string DifficultyDescription { get; set; }
        public long BoatTypeId { get; set; }

        public int Coxswain { get; set; }
        public int State { get; set; }

        public int? MaxWeightKg { get; set; }
        public int? MinWeightKg { get; set; }

        public string Message { get; set; }
        public string Description { get; set; }
        public long OwnerMemberNumber { get; set; }

        public int Permission { get; set; }
        public string Location { get; set; }

        public List<APIReservation> Reservations { get; set; }

        public List<APIRower> Rowers { get; set; }
        public APIRower LastRower { get; set; }
    }
}
