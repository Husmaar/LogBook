#nullable enable
using System;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Logging;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth.Local
{
    public enum LocalSignInStatus
    {
        Succeeded,

        /// <summary>Unknown user, wrong password, no password, resigned member or no admin role: one generic message.</summary>
        Failed,

        LockedOut,
    }

    public sealed record LocalSignInResult(LocalSignInStatus Status, ClaimsPrincipal? Principal = null, Rowers? Member = null)
    {
        public bool Succeeded => Status == LocalSignInStatus.Succeeded;
    }

    /// <summary>
    /// The Local provider (Docs/Concepts/Authorization.md, section 5.1): password check against Rowers.PasswordHash,
    /// lockout counters, and the data-protected reset token. The caller (the login page) issues the cookie.
    /// </summary>
    public sealed class LocalSignInService
    {
        private const string ResetPurpose = "LogBook.Auth.PasswordReset";

        private readonly LogBookContext _db;
        private readonly IAdminUserService _users;
        private readonly IPasswordHasher<Rowers> _hasher;
        private readonly IOptions<LocalAuthOptions> _options;
        private readonly ILogger<LocalSignInService> _logger;
        private readonly TimeProvider _time;
        private readonly IDataProtector _protector;

        public LocalSignInService(
            LogBookContext db,
            IAdminUserService users,
            IPasswordHasher<Rowers> hasher,
            IOptions<LocalAuthOptions> options,
            ILogger<LocalSignInService> logger,
            TimeProvider time,
            IDataProtectionProvider dataProtection)
        {
            _db = db;
            _users = users;
            _hasher = hasher;
            _options = options;
            _logger = logger;
            _time = time;
            _protector = dataProtection.CreateProtector(ResetPurpose);
        }

        private DateTime Now => _time.GetLocalNow().DateTime;

        public async Task<LocalSignInResult> SignInAsync(string? login, string? password, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                return new LocalSignInResult(LocalSignInStatus.Failed);
            }

            var member = await _users.FindByLoginAsync(login, cancellationToken);
            if (member is null)
            {
                // What was typed stays out of the log: it is often a mail address, and sometimes a password.
                _logger.LogWarning(LogStatusKoder.LoginFailed.ToEventId(), "Login failed for an unknown user");
                return new LocalSignInResult(LocalSignInStatus.Failed);
            }

            if (member.LockedOutUntil is { } until && until > Now)
            {
                _logger.LogWarning(LogStatusKoder.LoginLockedOut.ToEventId(), "Login attempt against locked account {MemberNumber}", member.MemberNumber);
                return new LocalSignInResult(LocalSignInStatus.LockedOut, Member: member);
            }

            if (member.PasswordHash is null || member.MemberStatus == MedlemsStatus.Udmeldt)
            {
                return await FailAsync(member, "no password or resigned", cancellationToken);
            }

            var verification = _hasher.VerifyHashedPassword(member, member.PasswordHash, password);
            if (verification == PasswordVerificationResult.Failed)
            {
                return await FailAsync(member, "wrong password", cancellationToken);
            }

            var role = await _users.ResolveRoleAsync(member.MemberNumber, cancellationToken);
            if (role is null)
            {
                return await FailAsync(member, "no admin role", cancellationToken);
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                // Hasher defaults changed since the hash was made; upgrade in place without touching PasswordSetAt.
                member.PasswordHash = _hasher.HashPassword(member, password);
            }
            member.FailedLoginAttempts = 0;
            member.LockedOutUntil = null;
            member.LastLoginAt = Now;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(LogStatusKoder.LoginSucceeded.ToEventId(), "Login succeeded for {MemberNumber} ({Role})", member.MemberNumber, role);

            return new LocalSignInResult(LocalSignInStatus.Succeeded, AdminPrincipal.Create(member, role.Value, AuthProviders.Local), member);
        }

        private async Task<LocalSignInResult> FailAsync(Rowers member, string reason, CancellationToken cancellationToken)
        {
            member.FailedLoginAttempts++;
            var status = LocalSignInStatus.Failed;
            if (member.FailedLoginAttempts >= Math.Max(1, _options.Value.MaxFailedAttempts))
            {
                member.LockedOutUntil = Now.AddMinutes(Math.Max(1, _options.Value.LockoutMinutes));
                member.FailedLoginAttempts = 0;
                status = LocalSignInStatus.LockedOut;
            }
            await _db.SaveChangesAsync(cancellationToken);
            if (status == LocalSignInStatus.LockedOut)
                _logger.LogWarning(LogStatusKoder.LoginLockedOut.ToEventId(), "Login failed for {MemberNumber}: {Reason} (account locked)", member.MemberNumber, reason);
            else
                _logger.LogWarning(LogStatusKoder.LoginFailed.ToEventId(), "Login failed for {MemberNumber}: {Reason}", member.MemberNumber, reason);
            return new LocalSignInResult(status, Member: member);
        }

        /// <summary>Sets a new password on a tracked member row; the caller saves.</summary>
        public void SetPassword(Rowers member, string password) => MemberPasswords.Set(member, _hasher, password, Now);

        // Reset tokens ------------------------------------------------------------------------------------

        /// <summary>
        /// A URL-safe token bound to the member and the current PasswordSetAt, valid for Auth:Local:ResetTokenHours. Changing
        /// the password invalidates every earlier token because PasswordSetAt changes.
        /// </summary>
        public string CreateResetToken(Rowers member)
        {
            var expires = _time.GetUtcNow().AddHours(Math.Max(1, _options.Value.ResetTokenHours));
            var payload = string.Join('|', member.MemberNumber, Stamp(member.PasswordSetAt), expires.UtcTicks);
            return WebEncoders.Base64UrlEncode(_protector.Protect(Encoding.UTF8.GetBytes(payload)));
        }

        /// <summary>The member a valid, unexpired token belongs to, or null.</summary>
        public async Task<Rowers?> ValidateResetTokenAsync(string? token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            string payload;
            try
            {
                payload = Encoding.UTF8.GetString(_protector.Unprotect(WebEncoders.Base64UrlDecode(token.Trim())));
            }
            catch (Exception)
            {
                return null;
            }

            var parts = payload.Split('|');
            if (parts.Length != 3
                || !long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var memberNumber)
                || !long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var expiresTicks))
            {
                return null;
            }
            if (new DateTimeOffset(expiresTicks, TimeSpan.Zero) < _time.GetUtcNow()) return null;

            var member = await _users.FindByNumberAsync(memberNumber, cancellationToken);
            if (member is null || Stamp(member.PasswordSetAt) != parts[1]) return null;
            if (member.MemberStatus == MedlemsStatus.Udmeldt) return null;
            return member;
        }

        /// <summary>Completes a reset: new hash, saved, logged.</summary>
        public async Task ResetPasswordAsync(Rowers member, string password, CancellationToken cancellationToken = default)
        {
            SetPassword(member, password);
            member.UpdatedAt = Now;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(LogStatusKoder.PasswordReset.ToEventId(), "Password reset completed for {MemberNumber}", member.MemberNumber);
        }

        private static string Stamp(DateTime? passwordSetAt) =>
            (passwordSetAt?.Ticks ?? 0L).ToString(CultureInfo.InvariantCulture);
    }
}
