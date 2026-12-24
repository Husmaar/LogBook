using System;

namespace LogBook.Core.Models
{
    /// <summary>
    /// Super klasse til brug for de forskellige jsondata typer JSONDataBase
    /// </summary>
    public class JSONDataBase
    {
        public Boolean succes { get; set; }
        public int errorCode { get; set; }
        public int action { get; set; }

        private string _errorDescription = "";
        public string errorDescription
        {
            set
            {
                _errorDescription = value;
                succes = false;
                if (String.IsNullOrWhiteSpace(value))
                {
                    errorCode = 0;
                    succes = true;
                }
                else
                {
                    if (errorCode == 0) errorCode = 100;
                    succes = false;
                }
            }
            get
            {
                return _errorDescription;
            }
        }

        public JSONDataBase()
        {
            errorDescription = "";
            errorCode = 0;
            succes = true;
        }
    }

}