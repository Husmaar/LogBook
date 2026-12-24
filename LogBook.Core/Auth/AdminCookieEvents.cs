#nullable enable
using System;
using System.Globalization;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// Keeps the cookie honest (Docs/Concepts/Authorization.md, section 5.4). The role is copied into the cookie at login;
    /// every Auth:RevalidateMinutes the principal is re-resolved against configuration and the Admins table, rewritten if
    /// the role changed, and rejected (forcing a fresh login) if the member lost the role, resigned, or changed password
    /// after the cookie was issued.
    /// </summary>
    public sealed class AdminCookieEvents : CookieAuthenticationEvents
    {
        /// <summary>AuthenticationProperties item holding the time of the last successful revalidation.</summary>
        public const string ValidatedAtKey = "LogBook:validated";

        private readonly LogBookContext _db;
        private readonly IAdminUserService _users;
        private readonly IOptionsMonitor<AuthOptions> _options;
        private readonly TimeProvider _time;

        public AdminCookieEvents(LogBookContext db, IAdminUserService users, IOptionsMonitor<AuthOptions> options, TimeProvider time)
        {
            _db = db;
            _users = users;
            _options = options;
            _time = time;
        }

        public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
        {
            var memberNumber = AdminPrincipal.MemberNumber(context.Principal);
            if (memberNumber is null)
            {
                await RejectAsync(context);
                return;
            }

            var now = _time.GetUtcNow();
            if (context.Properties.Items.TryGetValue(ValidatedAtKey, out var stamp)
                && DateTimeOffset.TryParse(stamp, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var validatedAt)
                && now - validatedAt < _options.CurrentValue.RevalidateInterval)
            {
                return;
            }

            var member = await _db.Rowers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNumber == memberNumber.Value);
            if (member is null || member.MemberStatus == MedlemsStatus.Udmeldt)
            {
                await RejectAsync(context);
                return;
            }

            var provider = AdminPrincipal.Provider(context.Principal) ?? AuthProviders.Local;
            if (provider == AuthProviders.Local
                && member.PasswordSetAt is { } passwordSetAt
                && context.Properties.IssuedUtc is { } issued
                && ToUtc(passwordSetAt) > issued)
            {
                await RejectAsync(context);
                return;
            }

            var role = await _users.ResolveRoleAsync(memberNumber.Value);
            if (role is null)
            {
                await RejectAsync(context);
                return;
            }

            if (role != AdminPrincipal.Role(context.Principal)
                || AdminPrincipal.Name(context.Principal) != AdminUserService.DisplayName(member))
            {
                context.ReplacePrincipal(AdminPrincipal.Create(member, role.Value, provider, AdminPrincipal.ExternalId(context.Principal)));
            }

            context.Properties.Items[ValidatedAtKey] = now.ToString("O", CultureInfo.InvariantCulture);
            context.ShouldRenew = true;
        }

        private static DateTimeOffset ToUtc(DateTime value) =>
            new(value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime() : value.ToUniversalTime());

        private static async Task RejectAsync(CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
