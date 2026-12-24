#nullable enable
using LogBook.Core.Enums;

using Microsoft.Extensions.Logging;

namespace LogBook.Core.Logging
{
    public static class LogEvents
    {
        /// <summary>The ILogger event id for a LogBook event. The name is what SystemLog queries filter on.</summary>
        public static EventId ToEventId(this LogStatusKoder code) => new((int)code, code.ToString());
    }
}
