using System.Dynamic;

namespace LogBook.Core.Models
{

    /// <summary>
    /// Generel JSONData type med dynamisk indhold af data noden
    /// </summary>
    public class JSONResponse : JSONDataBase
    {
        public dynamic data { get; set; }

        public JSONResponse() : base()
        {
            data = new ExpandoObject();
        }
    }

}