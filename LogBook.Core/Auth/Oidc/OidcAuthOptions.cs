#nullable enable
using System;

namespace LogBook.Core.Auth.Oidc
{
    /// <summary>The "Auth:Oidc" section (Docs/Concepts/Authorization.md, sections 5.2 and 6).</summary>
    public sealed class OidcAuthOptions
    {
        public const string SectionName = "Oidc";

        /// <summary>E.g. https://login.microsoftonline.com/{tenantId}/v2.0, https://accounts.google.com or a Keycloak realm URL.</summary>
        public string Authority { get; set; } = string.Empty;

        public string ClientId { get; set; } = string.Empty;

        /// <summary>From user-secrets or the environment (Auth__Oidc__ClientSecret), never the committed file.</summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>Scopes beyond openid, profile and email.</summary>
        public string[] ExtraScopes { get; set; } = Array.Empty<string>();

        /// <summary>When set, only e-mail addresses in these domains are accepted (needed for Google, which issues tokens for any account).</summary>
        public string[] AllowedDomains { get; set; } = Array.Empty<string>();

        /// <summary>Also sign out at the identity provider on /Account/Logout. Default false: board members want to stay signed in to Microsoft 365.</summary>
        public bool SignOutOfProvider { get; set; }

        /// <summary>Shown on the "Log ind med …" button.</summary>
        public string DisplayName { get; set; } = "Microsoft 365";

        /// <summary>
        /// Treat the e-mail as verified even without an email_verified claim. Entra ID and Google Workspace are trusted
        /// automatically because they own their domains; set this for another IdP that does not send the claim.
        /// </summary>
        public bool TrustEmail { get; set; }
    }
}
