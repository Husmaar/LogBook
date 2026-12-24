namespace LogBook.Core.Models
{
    public class JSONData<T> : JSONDataBase
    {
        /// <summary>
        /// Data 
        /// </summary>
        public T data { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public JSONData(): base()
        {
        }
    }
}