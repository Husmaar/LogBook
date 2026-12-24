namespace LogBook.Core.Data
{
    using System;

    using Microsoft.Extensions.Logging;

    /// <summary>One ILogger entry, written by LogBook.Core.Logging.SystemLogWriter (Docs/Concepts/Logging.md).</summary>
    public partial class SystemLog
    {
        public long SystemLogId { get; set; }
        public DateTime CreatedAt { get; set; }
        public LogLevel Level { get; set; }
        public string Category { get; set; } = string.Empty;
        public int EventId { get; set; }

        /// <summary>The LogStatusKoder name for LogBook's own events; the framework's event name, or null, otherwise.</summary>
        public string? EventName { get; set; }

        /// <summary>The {MemberNumber} value of the message template: the member the entry concerns.</summary>
        public long? MemberNumber { get; set; }
        public string Message { get; set; } = string.Empty;

        /// <summary>Exception types and stack traces. Exception messages are left out: they can quote personal data.</summary>
        public string? Exception { get; set; }
    }
}
