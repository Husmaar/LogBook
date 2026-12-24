#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Auth.ApiKey;
using LogBook.Core.Auth.Local;
using LogBook.Core.Auth.Oidc;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace LogBook.Core.Auth
{
    /// <summary>Which identity provider AddLogBookAuth registered; injected so the Account pages can adapt.</summary>
    public sealed record AuthProviderInfo(string Provider)
    {
        public bool IsLocal => Provider == AuthProviders.Local;

        public bool IsOidc => Provider == AuthProviders.Oidc;
    }

    public static class ServiceCollectionExtensions
    {
        public const string CookieName = ".LogBook.Admin";

        /// <summary>
        /// Registers cookie authentication, the two policies and the one identity provider named by Auth:Provider
        /// (Docs/Concepts/Authorization.md, section 6), mirroring the Import:Source switch. An unknown value fails at startup.
        /// </summary>
        public static IServiceCollection AddLogBookAuth(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection(AuthOptions.SectionName);
            services.Configure<AuthOptions>(section);
            services.Configure<LocalAuthOptions>(section.GetSection(LocalAuthOptions.SectionName));
            services.Configure<OidcAuthOptions>(section.GetSection(OidcAuthOptions.SectionName));

            services.TryAddSingleton(TimeProvider.System);
            services.AddHttpContextAccessor();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAdminUser, HttpContextAdminUser>();
            services.AddScoped<IPasswordHasher<Rowers>, PasswordHasher<Rowers>>();
            services.AddScoped<AdminCookieEvents>();
            services.AddHostedService<AuthStartupChecksHostedService>();
            services.AddHostedService<LegacyPasswordMigrationHostedService>();

            services.AddAuthorizationBuilder()
                .AddPolicy(Policies.AdminArea, p => p.RequireRole(nameof(AdminRole.Admin), nameof(AdminRole.SuperAdmin)))
                .AddPolicy(Policies.SuperAdmin, p => p.RequireRole(nameof(AdminRole.SuperAdmin)))
                // Only the ApiKey scheme is consulted, so an admin cookie does not open the statistics API and vice versa.
                .AddPolicy(Policies.StatisticsApi, p => p
                    .AddAuthenticationSchemes(ApiKeyDefaults.Scheme)
                    .RequireAuthenticatedUser()
                    .RequireClaim(LogBookClaims.ApiClient, ApiClients.Statistics));

            var provider = ParseProvider(section[nameof(AuthOptions.Provider)]);
            services.AddSingleton(new AuthProviderInfo(provider));

            var auth = services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                if (provider == AuthProviders.Oidc)
                {
                    // Unauthenticated requests go straight to the identity provider; the cookie is still what authorization sees.
                    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                }
            });

            auth.AddCookie();
            // The statistics API for the club's website (Docs/StatisticsApi.md); keys come from StatisticsApi:ApiKeys.
            auth.AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, displayName: null, configureOptions: null);
            services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
                .Configure<IOptions<AuthOptions>, IHostEnvironment>((options, authOptions, environment) =>
                {
                    options.Cookie.Name = CookieName;
                    options.Cookie.HttpOnly = true;
                    // HTTPS-only everywhere except the http://localhost development profile.
                    options.Cookie.SecurePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax; // Strict breaks the OIDC return trip
                    options.LoginPath = "/Account/Login";
                    options.LogoutPath = "/Account/Logout";
                    options.AccessDeniedPath = "/Account/AccessDenied";
                    options.ReturnUrlParameter = "returnUrl";
                    options.ExpireTimeSpan = authOptions.Value.SessionLifetime;
                    options.SlidingExpiration = true;
                    options.EventsType = typeof(AdminCookieEvents);
                });

            switch (provider)
            {
                case AuthProviders.Local:
                    services.AddScoped<LocalSignInService>();
                    services.AddHostedService<BootstrapPasswordHostedService>();
                    break;

                case AuthProviders.Oidc:
                    services.AddScoped<OidcClaimsMapper>();
                    auth.AddOpenIdConnect();
                    services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
                        .Configure<IOptions<OidcAuthOptions>>(ConfigureOidc);
                    break;
            }

            return services;
        }

        private static string ParseProvider(string? value) => value?.Trim().ToLowerInvariant() switch
        {
            null or "" or "local" => AuthProviders.Local,
            "oidc" => AuthProviders.Oidc,
            _ => throw new InvalidOperationException(
                $"Unsupported Auth:Provider '{value}'. Supported values are 'Local' and 'Oidc'."),
        };

        private static void ConfigureOidc(OpenIdConnectOptions options, IOptions<OidcAuthOptions> oidcOptions)
        {
            var oidc = oidcOptions.Value;
            if (string.IsNullOrWhiteSpace(oidc.Authority) || string.IsNullOrWhiteSpace(oidc.ClientId))
            {
                throw new InvalidOperationException("Auth:Provider is 'Oidc' but Auth:Oidc:Authority or Auth:Oidc:ClientId is empty.");
            }

            options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.Authority = oidc.Authority;
            options.ClientId = oidc.ClientId;
            options.ClientSecret = oidc.ClientSecret;
            options.ResponseType = OpenIdConnectResponseType.Code; // code flow + PKCE
            options.UsePkce = true;
            options.CallbackPath = "/signin-oidc";
            options.SignedOutCallbackPath = "/signout-callback-oidc";
            options.SignedOutRedirectUri = "/Account/Login";
            options.Scope.Clear();
            foreach (var scope in new[] { "openid", "profile", "email" }.Concat(oidc.ExtraScopes ?? Array.Empty<string>()).Distinct())
            {
                options.Scope.Add(scope);
            }
            options.GetClaimsFromUserInfoEndpoint = true;
            options.SaveTokens = false; // nothing calls the IdP afterwards
            options.MapInboundClaims = false;
            options.TokenValidationParameters.NameClaimType = "name";
            options.TokenValidationParameters.RoleClaimType = "LogBook:ignored-role"; // IdP roles never reach authorization

            options.Events.OnTokenValidated = context =>
                context.HttpContext.RequestServices.GetRequiredService<OidcClaimsMapper>().OnTokenValidatedAsync(context);

            // A rejected mapping lands on AccessDenied with the e-mail that was tried, so an administrator can fix the member's mail.
            options.Events.OnRemoteFailure = context =>
            {
                if (context.Failure is OidcLoginRejectedException rejected)
                {
                    var query = QueryString.Create("reason", rejected.Rejection.ToString());
                    if (!string.IsNullOrEmpty(rejected.Email)) query = query.Add("email", rejected.Email);
                    context.Response.Redirect("/Account/AccessDenied" + query.ToUriComponent());
                    context.HandleResponse();
                }
                return Task.CompletedTask;
            };
        }
    }
}
