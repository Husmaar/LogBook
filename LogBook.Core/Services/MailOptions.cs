#nullable enable
using System;
using System.Collections.Generic;

namespace LogBook.Core.Services
{
    /// <summary>The "Mail" section of appsettings.json (Docs/Configuration.md).</summary>
    public sealed class MailOptions
    {
        public const string SectionName = "Mail";

        /// <summary>Sender address of every mail the site sends.</summary>
        public string From { get; set; } = "";

        public string FromName { get; set; } = "";

        public SmtpOptions Smtp { get; set; } = new();

        public BoatDamageMailOptions BoatDamage { get; set; } = new();
    }

    public sealed class SmtpOptions
    {
        /// <summary>Empty means mail is off.</summary>
        public string Host { get; set; } = "";

        public int Port { get; set; } = 587;

        /// <summary>Empty means the server is used without a login.</summary>
        public string User { get; set; } = "";

        /// <summary>Secret; never in the committed file.</summary>
        public string Password { get; set; } = "";

        /// <summary>Encrypt with STARTTLS. Implicit TLS (port 465) is not supported by SmtpClient.</summary>
        public bool EnableSsl { get; set; } = true;

        public int TimeoutSeconds { get; set; } = 15;

        /// <summary>
        /// For development: write each mail as an .eml file in this folder instead of sending it. The other settings here are
        /// then ignored. Relative to the content root.
        /// </summary>
        public string PickupDirectory { get; set; } = "";
    }

    /// <summary>Who is told when a boat is reported damaged from the kiosk.</summary>
    public sealed class BoatDamageMailOptions
    {
        public string[] Recipients { get; set; } = Array.Empty<string>();

        /// <summary>Recipients for one boat category (key: BoatCategoryId), used instead of <see cref="Recipients"/>.</summary>
        public Dictionary<string, string[]> RecipientsByCategory { get; set; } = new();
    }
}
