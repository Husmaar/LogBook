#nullable enable
namespace LogBook.Core.Auth
{
    /// <summary>
    /// Claim types in the admin cookie (Docs/Concepts/Authorization.md, section 4.3). ClaimTypes.Name, ClaimTypes.Email and
    /// ClaimTypes.Role are the standard ones. Whichever provider signed the user in, the cookie holds the same claims.
    /// </summary>
    public static class LogBookClaims
    {
        public const string MemberNumber = "LogBook:membernumber";

        /// <summary>"Local" or "Oidc" (see <see cref="AuthProviders"/>).</summary>
        public const string Provider = "LogBook:provider";

        /// <summary>"{issuer}|{sub}" from the identity provider, when the provider is Oidc.</summary>
        public const string ExternalId = "LogBook:externalid";

        /// <summary>Set by the ApiKey scheme instead of the member claims; names the API the key opens (see <see cref="ApiClients"/>).</summary>
        public const string ApiClient = "LogBook:apiclient";
    }

    /// <summary>The values of the <see cref="LogBookClaims.ApiClient"/> claim.</summary>
    public static class ApiClients
    {
        public const string Statistics = "Statistics";
    }

    /// <summary>The values of Auth:Provider and of the <see cref="LogBookClaims.Provider"/> claim.</summary>
    public static class AuthProviders
    {
        public const string Local = "Local";
        public const string Oidc = "Oidc";
    }
}
