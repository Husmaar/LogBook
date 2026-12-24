#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Auth.Oidc;
using LogBook.Core.Enums;
using LogBook.Tests.Auth.TestSupport;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>OidcClaimsMapper with hand-built principals (Docs/Concepts/Authorization.md, section 5.2.1).</summary>
    public sealed class OidcClaimsMapperTests : IDisposable
    {
        private const long Peter = 1001;
        private const string Issuer = "https://idp.example.org/realms/club";

        private readonly AuthHarness _h = new();

        public OidcClaimsMapperTests()
        {
            _h.AddMember(Peter, "Peter", "Jensen", mail: "peter@example.dk");
            _h.AddAdmin(Peter);
        }

        public void Dispose() => _h.Dispose();

        private static ClaimsPrincipal External(string? sub, string? email, string? verified = "true", string issuer = Issuer, params (string Type, string Value)[] extra)
        {
            var claims = new List<Claim> { new("iss", issuer) };
            if (sub is not null) claims.Add(new Claim("sub", sub, ClaimValueTypes.String, issuer));
            if (email is not null) claims.Add(new Claim("email", email));
            if (verified is not null) claims.Add(new Claim("email_verified", verified));
            claims.Add(new Claim("name", "Someone Else"));
            claims.AddRange(extra.Select(e => new Claim(e.Type, e.Value)));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "oidc"));
        }

        private async Task<OidcMappingResult> MapAsync(ClaimsPrincipal external)
        {
            using var db = _h.Database.CreateContext();
            return await _h.Mapper(db).MapAsync(external);
        }

        [Fact]
        public async Task FirstLogin_MatchesByVerifiedMail_AndBindsTheExternalId()
        {
            var result = await MapAsync(External("abc", "Peter@Example.dk"));

            Assert.True(result.Succeeded);
            Assert.Equal(Peter, AdminPrincipal.MemberNumber(result.Principal));
            Assert.Equal(AdminRole.Admin, AdminPrincipal.Role(result.Principal));
            Assert.Equal(AuthProviders.Oidc, AdminPrincipal.Provider(result.Principal));
            Assert.Equal($"{Issuer}|abc", AdminPrincipal.ExternalId(result.Principal));
            Assert.Equal("Peter Jensen", result.Principal!.Identity!.Name); // LogBook's name, not the IdP's
            Assert.Equal($"{Issuer}|abc", _h.GetMember(Peter).ExternalLoginId);
            Assert.Equal(LogStatusKoder.LoginSucceeded, _h.Log.Codes.Single());
        }

        [Fact]
        public async Task LaterLogin_MatchesByExternalId_EvenAfterAMailChange()
        {
            _h.Edit(Peter, m => m.ExternalLoginId = $"{Issuer}|abc");

            var result = await MapAsync(External("abc", "new-address@example.dk"));

            Assert.True(result.Succeeded);
            Assert.Equal(Peter, AdminPrincipal.MemberNumber(result.Principal));
        }

        [Fact]
        public async Task UnverifiedMail_IsRejected()
        {
            var result = await MapAsync(External("abc", "peter@example.dk", verified: "false"));

            Assert.False(result.Succeeded);
            Assert.Equal(OidcRejection.UnverifiedEmail, result.Rejection);
            Assert.Equal("peter@example.dk", result.Email);
            Assert.Null(_h.GetMember(Peter).ExternalLoginId);
            Assert.Equal(LogStatusKoder.LoginRejected, _h.Log.Codes.Single());
            Assert.DoesNotContain("example.dk", _h.Log.Entries.Single().Message);
        }

        [Fact]
        public async Task MissingVerifiedClaim_IsTrustedForEntraId_OrWhenConfigured()
        {
            var entra = External("abc", "peter@example.dk", verified: null, issuer: "https://login.microsoftonline.com/tenant-id/v2.0");
            Assert.True((await MapAsync(entra)).Succeeded);

            _h.Edit(Peter, m => m.ExternalLoginId = null);
            var other = External("abc", "peter@example.dk", verified: null);
            Assert.Equal(OidcRejection.UnverifiedEmail, (await MapAsync(other)).Rejection);

            _h.Oidc.TrustEmail = true;
            Assert.True((await MapAsync(other)).Succeeded);
        }

        [Fact]
        public async Task NoRole_IsRejected()
        {
            _h.AddMember(1002, "Anna", "Hansen", mail: "anna@example.dk");

            var result = await MapAsync(External("anna", "anna@example.dk"));

            Assert.Equal(OidcRejection.NoRole, result.Rejection);
            Assert.Null(_h.GetMember(1002).ExternalLoginId);
        }

        [Fact]
        public async Task UnknownMail_AndMissingClaims_AreRejected()
        {
            Assert.Equal(OidcRejection.UnknownMember, (await MapAsync(External("x", "stranger@example.dk"))).Rejection);
            Assert.Equal(OidcRejection.MissingEmail, (await MapAsync(External("x", null))).Rejection);
            Assert.Equal(OidcRejection.MissingSubject, (await MapAsync(External(null, "peter@example.dk"))).Rejection);
        }

        [Fact]
        public async Task AllowedDomains_IsEnforced()
        {
            _h.Oidc.AllowedDomains = new[] { "club.dk" };
            Assert.Equal(OidcRejection.DomainNotAllowed, (await MapAsync(External("abc", "peter@example.dk"))).Rejection);

            _h.Oidc.AllowedDomains = new[] { "Example.dk" };
            Assert.True((await MapAsync(External("abc", "peter@example.dk"))).Succeeded);
        }

        [Fact]
        public async Task GroupAndRoleClaimsFromTheIdp_AreIgnored()
        {
            _h.AddMember(1002, "Anna", "Hansen", mail: "anna@example.dk");

            var result = await MapAsync(External("anna", "anna@example.dk", extra: new[] { ("roles", "SuperAdmin"), ("groups", "board"), (ClaimTypes.Role, "SuperAdmin") }));
            Assert.Equal(OidcRejection.NoRole, result.Rejection);

            var peter = await MapAsync(External("abc", "peter@example.dk", extra: new[] { ("roles", "SuperAdmin"), (ClaimTypes.Role, "SuperAdmin") }));
            Assert.Equal(AdminRole.Admin, AdminPrincipal.Role(peter.Principal));
            Assert.False(peter.Principal!.IsInRole("SuperAdmin"));
        }

        [Fact]
        public async Task ResignedMember_IsRejectedEvenWhenBound()
        {
            _h.Edit(Peter, m => { m.ExternalLoginId = $"{Issuer}|abc"; m.MemberStatus = MedlemsStatus.Udmeldt; });
            Assert.Equal(OidcRejection.UnknownMember, (await MapAsync(External("abc", "peter@example.dk"))).Rejection);
        }
    }
}
