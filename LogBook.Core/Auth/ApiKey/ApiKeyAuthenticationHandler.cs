#nullable enable
using System;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

using LogBook.Core.Statistics;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth.ApiKey
{
    public static class ApiKeyDefaults
    {
        /// <summary>The authentication scheme name. Only the StatisticsApi policy asks for it; the admin cookie stays the default.</summary>
        public const string Scheme = "ApiKey";

        public const string HeaderName = "X-Api-Key";
    }

    public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
    {
    }

    /// <summary>
    /// Authenticates a request by the X-Api-Key header against StatisticsApi:ApiKeys (Docs/StatisticsApi.md). The key is
    /// never accepted from the query string, so it does not end up in access logs. A request without the header yields no
    /// result (so it is simply not authenticated by this scheme); a wrong or empty key fails. Both end as 401 for a
    /// protected endpoint. The comparison is constant-time.
    /// </summary>
    public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
    {
        private readonly IOptionsMonitor<StatisticsApiOptions> _keys;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<ApiKeyAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IOptionsMonitor<StatisticsApiOptions> keys)
            : base(options, logger, encoder)
        {
            _keys = keys;
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var values)) return Task.FromResult(AuthenticateResult.NoResult());

            var presented = values.ToString().Trim();
            if (presented.Length == 0) return Task.FromResult(AuthenticateResult.Fail("Empty " + ApiKeyDefaults.HeaderName + " header."));

            var presentedBytes = Encoding.UTF8.GetBytes(presented);
            var configured = (_keys.CurrentValue.ApiKeys ?? Array.Empty<string>())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => Encoding.UTF8.GetBytes(k.Trim()));
            var valid = false;
            foreach (var key in configured)
            {
                // Evaluate every key so the time taken does not reveal which one (if any) matched.
                valid |= CryptographicOperations.FixedTimeEquals(presentedBytes, key);
            }
            if (!valid)
            {
                Logger.LogWarning("Rejected {Header} for {Path}", ApiKeyDefaults.HeaderName, Request.Path);
                return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
            }

            var identity = new ClaimsIdentity(new[] { new Claim(LogBookClaims.ApiClient, ApiClients.Statistics) }, Scheme.Name);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = ApiKeyDefaults.Scheme;
            Response.ContentType = "application/problem+json";
            return Response.WriteAsync("{\"status\":401,\"title\":\"A valid " + ApiKeyDefaults.HeaderName + " header is required.\"}");
        }
    }
}
