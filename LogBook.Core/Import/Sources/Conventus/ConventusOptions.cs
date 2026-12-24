#nullable enable
using System;

namespace LogBook.Core.Import.Sources.Conventus
{
    /// <summary>The "Import:Conventus" section of appsettings.json. Key is a secret: use user-secrets or the Import__Conventus__Key environment variable.</summary>
    public sealed class ConventusOptions
    {
        public const string SectionName = "Conventus";

        /// <summary>Must end with "/". The members endpoint is adressebog/get_medlemmer.php below it.</summary>
        public string BaseUrl { get; set; } = "https://www.conventus.dk/dataudv/api/";

        /// <summary>The club's Conventus id ("forening" in the API).</summary>
        public string? Forening { get; set; }

        /// <summary>The API key ("key" in the API).</summary>
        public string? Key { get; set; }

        /// <summary>Comma-separated address book types to fetch: person, medlem, virksomhed. Empty fetches all.</summary>
        public string Types { get; set; } = "medlem";

        /// <summary>Also count groups the member leads (relationer/leder) as memberships.</summary>
        public bool IncludeLeaderGroups { get; set; } = true;

        /// <summary>Use alt_id instead of id as the LogBook member number (for clubs that keep their own numbering there).</summary>
        public bool UseAltIdAsMemberNumber { get; set; }

        /// <summary>When set, a member in none of these group ids is imported as Passiv instead of Medlem.</summary>
        public string[] ActiveGroups { get; set; } = Array.Empty<string>();

        /// <summary>Name of the element that holds the EPP licence number, e.g. "individuel1". Empty: not imported.</summary>
        public string? EppLicenseField { get; set; }

        public int TimeoutSeconds { get; set; } = 60;
    }
}
