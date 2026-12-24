#nullable enable
namespace LogBook.Core.Auth.Local
{
    /// <summary>The "Auth:Local" section (Docs/Concepts/Authorization.md, sections 5.1 and 6).</summary>
    public sealed class LocalAuthOptions
    {
        public const string SectionName = "Local";

        /// <summary>Failed logins before the account is locked.</summary>
        public int MaxFailedAttempts { get; set; } = 5;

        public int LockoutMinutes { get; set; } = 15;

        /// <summary>Lifetime of the password-reset link.</summary>
        public int ResetTokenHours { get; set; } = 2;

        /// <summary>
        /// Set through user-secrets or the environment, never the committed file. On startup every configured SuperAdmin
        /// without a PasswordHash gets this password; members that already have a hash are never touched.
        /// </summary>
        public string? BootstrapPassword { get; set; }
    }
}
