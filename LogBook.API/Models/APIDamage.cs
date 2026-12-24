using System;
using System.Collections.Generic;

namespace LogBook.Models 
{
    public class APIDamage
    {
        public long BoatId { get; set; }
        public string Message { get; set; }
        public string Description { get; set; }
        public long MemberNumber { get; set; }
        public int State { get; set; }
    }
}
