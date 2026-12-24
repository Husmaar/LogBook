#nullable enable
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>The AdminArea and SuperAdmin policies registered by AddLogBookAuth (Docs/Concepts/Authorization.md, section 4.2).</summary>
    public sealed class PolicyTests
    {
        private static IAuthorizationService Authorization(string provider = "Local")
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:Provider"] = provider })
                .Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });
            services.AddLogBookAuth(configuration);
            return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
        }

        private static ClaimsPrincipal Principal(AdminRole? role)
        {
            var member = new Rowers { MemberNumber = 1001, FirstName = "Peter", LastName = "Jensen" };
            if (role is null) return new ClaimsPrincipal(new ClaimsIdentity("Cookies"));
            return AdminPrincipal.Create(member, role.Value, AuthProviders.Local);
        }

        [Theory]
        [InlineData(AdminRole.Admin, true, false)]
        [InlineData(AdminRole.SuperAdmin, true, true)]
        [InlineData(null, false, false)]
        public async Task Policies_FollowTheRoles(AdminRole? role, bool adminArea, bool superAdmin)
        {
            var authorization = Authorization();
            var principal = Principal(role);

            Assert.Equal(adminArea, (await authorization.AuthorizeAsync(principal, null, Policies.AdminArea)).Succeeded);
            Assert.Equal(superAdmin, (await authorization.AuthorizeAsync(principal, null, Policies.SuperAdmin)).Succeeded);
        }

        [Fact]
        public void Principal_CarriesTheFiveClaims()
        {
            var member = new Rowers { MemberNumber = 1001, FirstName = "Peter", LastName = "Jensen", Email = "p@example.dk" };
            var principal = AdminPrincipal.Create(member, AdminRole.Admin, AuthProviders.Oidc, "https://idp|abc");

            Assert.True(principal.Identity!.IsAuthenticated);
            Assert.Equal("Peter Jensen", principal.Identity.Name);
            Assert.True(principal.IsInRole("Admin"));
            Assert.Equal(1001, AdminPrincipal.MemberNumber(principal));
            Assert.Equal(AdminRole.Admin, AdminPrincipal.Role(principal));
            Assert.Equal(AuthProviders.Oidc, AdminPrincipal.Provider(principal));
            Assert.Equal("https://idp|abc", AdminPrincipal.ExternalId(principal));
            Assert.Equal("p@example.dk", principal.FindFirst(ClaimTypes.Email)?.Value);
        }

        [Fact]
        public void UnknownProvider_FailsAtStartup()
        {
            var ex = Assert.Throws<System.InvalidOperationException>(() => Authorization("Saml"));
            Assert.Contains("Auth:Provider", ex.Message);
        }
    }
}
