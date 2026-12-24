using System.Collections.Generic;

namespace LogBook.Models
{
    public class APIRower
    {
        public long MemberNumber { get; set; }
        public string Name { get; set; }
        public long Rank { get; set; }
        public List<APIDestination> Destinations { get; set; }
        public List<APIBoatType> BoatTypes { get; set; }
        public long Coxswain { get; set; }
        public string PictureURL { get; set; }
    }
}
