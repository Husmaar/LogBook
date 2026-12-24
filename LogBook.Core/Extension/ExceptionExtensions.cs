using System;

namespace LogBook.Core.Extensions
{
    public static class ExceptionExtensions
    {
        /// <summary>
        /// Gets exception message and all inner messages
        /// </summary>
        /// <param name="exception"></param>
        /// <returns></returns>
        public static string GetAllExceptionMessages(this Exception exception)
        {
            var err = "";
            var innerExcp = exception;
            while (innerExcp != null)
            {
                err += "\n" + innerExcp.Message;
                innerExcp = innerExcp.InnerException;
            }
            return err;
        }
    }
}
