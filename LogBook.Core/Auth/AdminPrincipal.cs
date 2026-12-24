#nullable enable
using System;
using System.Collections.Generic;
using System.Security.Claims;

using LogBook.Core.Data;

using Microsoft.AspNetCore.Authentication.Cookies;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// Builds and reads the ClaimsPrincipal that ends up in the admin cookie. Both identity providers go through
    /// <see cref="Create"/>, so the cookie contents are identical whichever one is active.
    /// </summary>
    public static class AdminPrincipal
    {
        public static ClaimsPrincipal Create(Rowers member, AdminRole role, string provider, string? externalId = null)
        {
            var claims = new List<Claim>
            {
                new(LogBookClaims.MemberNumber, member.MemberNumber.ToString(), ClaimValueTypes.Integer64),
                new(ClaimTypes.Name, AdminUserService.DisplayName(member)),
                new(ClaimTypes.Role, role.ToString()),
                new(LogBookClaims.Provider, provider),
            };
            if (!string.IsNullOrWhiteSpace(member.Email)) claims.Add(new Claim(ClaimTypes.Email, member.Email));
            if (!string.IsNullOrWhiteSpace(externalId)) claims.Add(new Claim(LogBookClaims.ExternalId, externalId));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
            return new ClaimsPrincipal(identity);
        }

        public static long? MemberNumber(ClaimsPrincipal? principal) =>
            long.TryParse(principal?.FindFirst(LogBookClaims.MemberNumber)?.Value, out var number) ? number : null;

        public static AdminRole? Role(ClaimsPrincipal? principal) =>
            Enum.TryParse<AdminRole>(principal?.FindFirst(ClaimTypes.Role)?.Value, out var role) ? role : null;

        public static string? Provider(ClaimsPrincipal? principal) => principal?.FindFirst(LogBookClaims.Provider)?.Value;

        public static string? ExternalId(ClaimsPrincipal? principal) => principal?.FindFirst(LogBookClaims.ExternalId)?.Value;

        public static string? Name(ClaimsPrincipal? principal) => principal?.FindFirst(ClaimTypes.Name)?.Value;
    }
}
