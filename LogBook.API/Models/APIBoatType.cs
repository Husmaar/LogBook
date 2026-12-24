using System;
using System.Collections.Generic;

namespace LogBook.Models 
{
    public class APIBoatType
    {
        public long BoatTypeId { get; set; }
        public string Title { get; set; }
        public List<APIRower> Rowers { get; set; }
        public List<APIDestination> Destinations { get; set; }
    }
}
