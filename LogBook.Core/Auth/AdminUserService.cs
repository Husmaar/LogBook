#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Logging;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth
{
    public sealed class AdminUserService : IAdminUserService
    {
        private readonly LogBookContext _db;
        private readonly IOptionsMonitor<AuthOptions> _options;
        private readonly ILogger<AdminUserService> _logger;
        private readonly TimeProvider _time;

        public AdminUserService(LogBookContext db, IOptionsMonitor<AuthOptions> options, ILogger<AdminUserService> logger, TimeProvider time)
        {
            _db = db;
            _options = options;
            _logger = logger;
            _time = time;
        }

        public IReadOnlyCollection<long> SuperAdmins => _options.CurrentValue.SuperAdmins ?? Array.Empty<long>();

        public bool IsSuperAdmin(long memberNumber) => SuperAdmins.Contains(memberNumber);

        public async Task<AdminRole?> ResolveRoleAsync(long memberNumber, CancellationToken cancellationToken = default)
        {
            if (IsSuperAdmin(memberNumber)) return AdminRole.SuperAdmin;
            if (await _db.Admins.AsNoTracking().AnyAsync(a => a.MemberNumber == memberNumber, cancellationToken)) return AdminRole.Admin;
            return null;
        }

        public async Task<Rowers?> FindByLoginAsync(string login, CancellationToken cancellationToken = default)
        {
            var value = login.Trim().ToLowerInvariant();
            if (value.Length == 0) return null;
            // The member number also works, so a configured SuperAdmin can log in before anyone has given the row a
            // username or mail. ToLower() on both sides keeps the comparison case-insensitive on every provider.
            var isNumber = long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number);
            var matches = await _db.Rowers
                .Where(m => (m.Username != null && m.Username.ToLower() == value)
                         || (m.Email != null && m.Email.ToLower() == value)
                         || (isNumber && m.MemberNumber == number))
                .Take(3)
                .ToListAsync(cancellationToken);
            // A username hit beats a number hit beats a mail hit; two members sharing a mail is ambiguous and matches nobody.
            return matches.FirstOrDefault(m => string.Equals(m.Username, value, StringComparison.OrdinalIgnoreCase))
                ?? (isNumber ? matches.FirstOrDefault(m => m.MemberNumber == number) : null)
                ?? (matches.Count == 1 ? matches[0] : null);
        }

        public async Task<Rowers?> FindByMailAsync(string mail, CancellationToken cancellationToken = default)
        {
            var value = mail.Trim().ToLowerInvariant();
            if (value.Length == 0) return null;
            var matches = await _db.Rowers
                .Where(m => m.Email != null && m.Email.ToLower() == value)
                .Take(2)
                .ToListAsync(cancellationToken);
            return matches.Count == 1 ? matches[0] : null;
        }

        public Task<Rowers?> FindByExternalLoginIdAsync(string externalLoginId, CancellationToken cancellationToken = default) =>
            _db.Rowers.FirstOrDefaultAsync(m => m.ExternalLoginId == externalLoginId, cancellationToken);

        public Task<Rowers?> FindByNumberAsync(long memberNumber, CancellationToken cancellationToken = default) =>
            _db.Rowers.FirstOrDefaultAsync(m => m.MemberNumber == memberNumber, cancellationToken);

        public async Task<IReadOnlyList<Administrator>> ListAdministratorsAsync(CancellationToken cancellationToken = default)
        {
            var superAdmins = SuperAdmins.Distinct().OrderBy(n => n).ToList();
            var rows = await _db.Admins.AsNoTracking()
                .Include(a => a.Member)
                .OrderBy(a => a.Member.FirstName).ThenBy(a => a.Member.LastName)
                .ToListAsync(cancellationToken);
            var superMembers = await _db.Rowers.AsNoTracking()
                .Where(m => superAdmins.Contains(m.MemberNumber))
                .ToDictionaryAsync(m => m.MemberNumber, cancellationToken);

            var list = new List<Administrator>();
            foreach (var number in superAdmins)
            {
                var row = rows.FirstOrDefault(r => r.MemberNumber == number);
                superMembers.TryGetValue(number, out var member);
                list.Add(new Administrator(
                    number,
                    member is null ? string.Empty : DisplayName(member),
                    member?.Email,
                    AdminRole.SuperAdmin,
                    row?.CreatedAt,
                    row?.CreatedBy,
                    RedundantRow: row is not null,
                    MemberExists: member is not null));
            }
            foreach (var row in rows.Where(r => !superAdmins.Contains(r.MemberNumber)))
            {
                list.Add(new Administrator(row.MemberNumber, DisplayName(row.Member), row.Member.Email, AdminRole.Admin,
                    row.CreatedAt, row.CreatedBy, RedundantRow: false));
            }
            return list;
        }

        public async Task<bool> GrantAdminAsync(long memberNumber, string grantedBy, long? grantedByMemberNumber = null, CancellationToken cancellationToken = default)
        {
            var member = await FindByNumberAsync(memberNumber, cancellationToken);
            if (member is null) return false;
            if (await _db.Admins.AnyAsync(a => a.MemberNumber == memberNumber, cancellationToken)) return false;

            _db.Admins.Add(new Admins
            {
                MemberNumber = memberNumber,
                CreatedAt = _time.GetLocalNow().DateTime,
                CreatedBy = Truncate(grantedBy, 100),
            });
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(LogStatusKoder.AdminChanged.ToEventId(), "Admin granted to {MemberNumber} by {ActingMemberNumber}", memberNumber, grantedByMemberNumber);
            return true;
        }

        public async Task<bool> RevokeAdminAsync(long memberNumber, long? revokedByMemberNumber = null, CancellationToken cancellationToken = default)
        {
            var row = await _db.Admins.FirstOrDefaultAsync(a => a.MemberNumber == memberNumber, cancellationToken);
            if (row is null) return false;

            _db.Admins.Remove(row);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(LogStatusKoder.AdminChanged.ToEventId(), "Admin revoked from {MemberNumber} by {ActingMemberNumber}", memberNumber, revokedByMemberNumber);
            return true;
        }

        public static string DisplayName(Rowers member) => $"{member.FirstName} {member.LastName}".Trim();

        private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
    }
}
