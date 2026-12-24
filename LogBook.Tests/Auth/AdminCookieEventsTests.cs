#nullable enable
using System;
using System.Security.Claims;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Enums;
using LogBook.Tests.Auth.TestSupport;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>Cookie revalidation (Docs/Concepts/Authorization.md, section 5.4).</summary>
    public sealed class AdminCookieEventsTests : IDisposable
    {
        private const long Peter = 1001;

        private readonly AuthHarness _h = new();
        private readonly StubAuthenticationService _authentication = new();

        public AdminCookieEventsTests()
        {
            _h.AddMember(Peter, "Peter", "Jensen", password: AuthHarness.GoodPassword);
            _h.AddAdmin(Peter);
            _h.Auth.CurrentValue.RevalidateMinutes = 5;
        }

        public void Dispose() => _h.Dispose();

        private CookieValidatePrincipalContext Context(ClaimsPrincipal principal, DateTimeOffset? validatedAt, DateTimeOffset? issuedUtc = null)
        {
            var services = new ServiceCollection();
            services.AddSingleton<IAuthenticationService>(_authentication);
            var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

            var properties = new AuthenticationProperties { IssuedUtc = issuedUtc ?? AuthHarness.Start.AddMinutes(-30) };
            if (validatedAt is { } at) properties.Items[AdminCookieEvents.ValidatedAtKey] = at.ToString("O");
            var ticket = new AuthenticationTicket(principal, properties, CookieAuthenticationDefaults.AuthenticationScheme);
            var scheme = new AuthenticationScheme(CookieAuthenticationDefaults.AuthenticationScheme, null, typeof(CookieAuthenticationHandler));
            return new CookieValidatePrincipalContext(http, scheme, new CookieAuthenticationOptions(), ticket);
        }

        private async Task<CookieValidatePrincipalContext> ValidateAsync(ClaimsPrincipal principal, DateTimeOffset? validatedAt = null, DateTimeOffset? issuedUtc = null)
        {
            var context = Context(principal, validatedAt, issuedUtc);
            using var db = _h.Database.CreateContext();
            await new AdminCookieEvents(db, _h.Users(db), _h.Auth, _h.Time).ValidatePrincipal(context);
            return context;
        }

        private ClaimsPrincipal PeterPrincipal(AdminRole role = AdminRole.Admin) =>
            AdminPrincipal.Create(_h.GetMember(Peter), role, AuthProviders.Local);

        [Fact]
        public async Task ValidCookie_IsRenewedAndStamped()
        {
            var context = await ValidateAsync(PeterPrincipal());

            Assert.NotNull(context.Principal);
            Assert.True(context.ShouldRenew);
            Assert.Equal(AuthHarness.Start.ToUniversalTime().ToString("O"), context.Properties.Items[AdminCookieEvents.ValidatedAtKey]);
            Assert.False(_authentication.SignedOut);
        }

        [Fact]
        public async Task WithinTheInterval_NothingIsChecked()
        {
            _h.Edit(Peter, m => m.MemberStatus = MedlemsStatus.Udmeldt);

            var context = await ValidateAsync(PeterPrincipal(), validatedAt: AuthHarness.Start.AddMinutes(-4));

            Assert.NotNull(context.Principal);
            Assert.False(context.ShouldRenew);
        }

        [Fact]
        public async Task AdminsRowRemoved_RejectsAfterTheInterval()
        {
            using (var db = _h.Database.CreateContext())
            {
                await _h.Users(db).RevokeAdminAsync(Peter);
            }

            var context = await ValidateAsync(PeterPrincipal(), validatedAt: AuthHarness.Start.AddMinutes(-6));

            Assert.Null(context.Principal);
            Assert.True(_authentication.SignedOut);
        }

        [Fact]
        public async Task AddedToSuperAdmins_UpgradesTheRoleInTheCookie()
        {
            _h.Auth.CurrentValue = new AuthOptions { SuperAdmins = new[] { Peter }, RevalidateMinutes = 5 };

            var context = await ValidateAsync(PeterPrincipal(AdminRole.Admin));

            Assert.Equal(AdminRole.SuperAdmin, AdminPrincipal.Role(context.Principal));
            Assert.True(context.ShouldRenew);
        }

        [Fact]
        public async Task ResignedMember_IsRejected()
        {
            _h.Edit(Peter, m => m.MemberStatus = MedlemsStatus.Udmeldt);
            var context = await ValidateAsync(PeterPrincipal());
            Assert.Null(context.Principal);
        }

        [Fact]
        public async Task PasswordChangedAfterTheCookieWasIssued_IsRejected_ForLocalOnly()
        {
            _h.Edit(Peter, m => m.PasswordSetAt = AuthHarness.Start.DateTime.AddMinutes(-10)); // cookie issued 30 minutes ago

            Assert.Null((await ValidateAsync(PeterPrincipal())).Principal);

            var oidc = AdminPrincipal.Create(_h.GetMember(Peter), AdminRole.Admin, AuthProviders.Oidc, "idp|abc");
            Assert.NotNull((await ValidateAsync(oidc)).Principal);
        }

        [Fact]
        public async Task CookieWithoutMemberNumber_IsRejected()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "x") }, "Cookies"));
            Assert.Null((await ValidateAsync(principal)).Principal);
        }

        private sealed class StubAuthenticationService : IAuthenticationService
        {
            public bool SignedOut { get; private set; }

            public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());

            public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

            public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

            public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;

            public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            {
                SignedOut = true;
                return Task.CompletedTask;
            }
        }
    }
}
