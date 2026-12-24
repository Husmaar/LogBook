#nullable enable
using System;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// The "Auth" section of appsettings.json (Docs/Concepts/Authorization.md, section 6). Read through IOptionsMonitor so a
    /// change to SuperAdmins in the reloadable settings file takes effect at the next cookie revalidation.
    /// </summary>
    public sealed class AuthOptions
    {
        public const string SectionName = "Auth";

        /// <summary>Which identity provider is active: "Local" (default) or "Oidc". See ServiceCollectionExtensions.AddLogBookAuth.</summary>
        public string? Provider { get; set; }

        /// <summary>Rowers.MemberNumber values that hold the SuperAdmin role. Not a secret; lives in the committed settings file.</summary>
        public long[] SuperAdmins { get; set; } = Array.Empty<long>();

        /// <summary>Lifetime of the admin cookie (sliding).</summary>
        public int SessionHours { get; set; } = 8;

        /// <summary>How often the cookie's role is re-resolved against configuration and the Admins table.</summary>
        public int RevalidateMinutes { get; set; } = 5;

        /// <summary>Used by the password rules: a password may not contain the club's name.</summary>
        public string ClubName { get; set; } = string.Empty;

        public TimeSpan SessionLifetime => TimeSpan.FromHours(Math.Max(1, SessionHours));

        public TimeSpan RevalidateInterval => TimeSpan.FromMinutes(Math.Max(0, RevalidateMinutes));
    }
}
