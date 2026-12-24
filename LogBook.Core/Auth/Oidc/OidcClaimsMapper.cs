#nullable enable
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Logging;

using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth.Oidc
{
    public enum OidcRejection
    {
        MissingSubject,
        MissingEmail,
        DomainNotAllowed,
        UnverifiedEmail,
        UnknownMember,
        NoRole,
    }

    public sealed record OidcMappingResult(ClaimsPrincipal? Principal, OidcRejection? Rejection, string? Email)
    {
        public bool Succeeded => Principal is not null;

        public static OidcMappingResult Success(ClaimsPrincipal principal, string? email) => new(principal, null, email);

        public static OidcMappingResult Rejected(OidcRejection reason, string? email) => new(null, reason, email);
    }

    /// <summary>Carries the rejection to the OIDC handler's RemoteFailure event, which redirects to AccessDenied.</summary>
    public sealed class OidcLoginRejectedException : Exception
    {
        public OidcLoginRejectedException(OidcRejection rejection, string? email)
            : base($"OIDC login rejected: {rejection}") // without the e-mail: the OIDC handler logs this message
        {
            Rejection = rejection;
            Email = email;
        }

        public OidcRejection Rejection { get; }

        public string? Email { get; }
    }

    /// <summary>
    /// Where the external user becomes a LogBook user (Docs/Concepts/Authorization.md, section 5.2.1). Matches by
    /// ExternalLoginId first, then by verified e-mail for members who already have an admin role, and binds the external id
    /// on that first hit. Group and role claims from the identity provider are ignored.
    /// </summary>
    public sealed class OidcClaimsMapper
    {
        private static readonly string[] TrustedIssuerHosts = { "login.microsoftonline.com", "sts.windows.net", "accounts.google.com" };

        private readonly LogBookContext _db;
        private readonly IAdminUserService _users;
        private readonly IOptions<OidcAuthOptions> _options;
        private readonly ILogger<OidcClaimsMapper> _logger;
        private readonly TimeProvider _time;

        public OidcClaimsMapper(LogBookContext db, IAdminUserService users, IOptions<OidcAuthOptions> options, ILogger<OidcClaimsMapper> logger, TimeProvider time)
        {
            _db = db;
            _users = users;
            _options = options;
            _logger = logger;
            _time = time;
        }

        /// <summary>OpenIdConnectEvents.OnTokenValidated: replaces the incoming principal or fails the login.</summary>
        public async Task OnTokenValidatedAsync(TokenValidatedContext context)
        {
            var result = await MapAsync(context.Principal, context.HttpContext.RequestAborted);
            if (result.Succeeded)
            {
                context.Principal = result.Principal;
            }
            else
            {
                context.Fail(new OidcLoginRejectedException(result.Rejection!.Value, result.Email));
            }
        }

        public async Task<OidcMappingResult> MapAsync(ClaimsPrincipal? external, CancellationToken cancellationToken = default)
        {
            var subject = Value(external, "sub", ClaimTypes.NameIdentifier);
            var issuer = Value(external, "iss") ?? external?.FindFirst("sub")?.Issuer ?? external?.FindFirst(ClaimTypes.NameIdentifier)?.Issuer;
            var email = Email(external);

            if (string.IsNullOrEmpty(subject))
            {
                return Reject(OidcRejection.MissingSubject, email);
            }

            // 1. Already bound: stable even if the member changes e-mail.
            var externalId = $"{issuer}|{subject}";
            var member = await _users.FindByExternalLoginIdAsync(externalId, cancellationToken);
            if (member is not null)
            {
                return await AcceptAsync(member, externalId, email, cancellationToken);
            }

            // 2. First login: match by verified e-mail, and only for members who already have an admin role.
            if (string.IsNullOrEmpty(email))
            {
                return Reject(OidcRejection.MissingEmail, null);
            }
            if (!DomainAllowed(email))
            {
                return Reject(OidcRejection.DomainNotAllowed, email);
            }
            if (!EmailVerified(external, issuer))
            {
                return Reject(OidcRejection.UnverifiedEmail, email);
            }

            member = await _users.FindByMailAsync(email, cancellationToken);
            if (member is null || member.MemberStatus == MedlemsStatus.Udmeldt)
            {
                return Reject(OidcRejection.UnknownMember, email, member?.MemberNumber);
            }

            return await AcceptAsync(member, externalId, email, cancellationToken);
        }

        private async Task<OidcMappingResult> AcceptAsync(Rowers member, string externalId, string? email, CancellationToken cancellationToken)
        {
            if (member.MemberStatus == MedlemsStatus.Udmeldt)
            {
                return Reject(OidcRejection.UnknownMember, email, member.MemberNumber);
            }

            var role = await _users.ResolveRoleAsync(member.MemberNumber, cancellationToken);
            if (role is null)
            {
                return Reject(OidcRejection.NoRole, email, member.MemberNumber);
            }

            var now = _time.GetLocalNow().DateTime;
            if (member.ExternalLoginId != externalId)
            {
                member.ExternalLoginId = externalId;
                member.UpdatedAt = now;
            }
            member.LastLoginAt = now;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(LogStatusKoder.LoginSucceeded.ToEventId(), "Login succeeded for {MemberNumber} ({Role}) via OIDC", member.MemberNumber, role);

            return OidcMappingResult.Success(AdminPrincipal.Create(member, role.Value, AuthProviders.Oidc, externalId), email);
        }

        /// <summary>The e-mail goes back to the user on the AccessDenied page, never to the log.</summary>
        private OidcMappingResult Reject(OidcRejection reason, string? email, long? memberNumber = null)
        {
            if (memberNumber is null)
                _logger.LogWarning(LogStatusKoder.LoginRejected.ToEventId(), "OIDC login rejected: {Reason}", reason);
            else
                _logger.LogWarning(LogStatusKoder.LoginRejected.ToEventId(), "OIDC login rejected for {MemberNumber}: {Reason}", memberNumber, reason);
            return OidcMappingResult.Rejected(reason, email);
        }

        private bool DomainAllowed(string email)
        {
            var allowed = _options.Value.AllowedDomains;
            if (allowed is null || allowed.Length == 0) return true;
            var at = email.LastIndexOf('@');
            if (at < 0) return false;
            var domain = email[(at + 1)..];
            return allowed.Any(d => string.Equals(d.Trim().TrimStart('@'), domain, StringComparison.OrdinalIgnoreCase));
        }

        private bool EmailVerified(ClaimsPrincipal? external, string? issuer)
        {
            var verified = Value(external, "email_verified");
            if (verified is not null) return string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase);
            if (_options.Value.TrustEmail) return true;
            return Uri.TryCreate(issuer, UriKind.Absolute, out var uri)
                && TrustedIssuerHosts.Any(h => uri.Host.Equals(h, StringComparison.OrdinalIgnoreCase));
        }

        private static string? Email(ClaimsPrincipal? external)
        {
            var email = Value(external, "email", ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email))
            {
                var upn = Value(external, "preferred_username", ClaimTypes.Upn);
                if (upn?.Contains('@') == true) email = upn;
            }
            return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        }

        private static string? Value(ClaimsPrincipal? principal, params string[] types)
        {
            if (principal is null) return null;
            foreach (var type in types)
            {
                var value = principal.FindFirst(type)?.Value;
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }
            return null;
        }
    }
}
