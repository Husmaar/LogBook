#nullable enable
using System;

using LogBook.Core.Data;

using Microsoft.AspNetCore.Identity;

namespace LogBook.Core.Auth.Local
{
    /// <summary>
    /// The one way a password gets onto a member row. Hashes with PasswordHasher (PBKDF2, salted, versioned), stamps
    /// PasswordSetAt so older cookies and reset tokens stop working, clears the lockout and blanks the legacy Password.
    /// </summary>
    public static class MemberPasswords
    {
        public static void Set(Rowers member, IPasswordHasher<Rowers> hasher, string password, DateTime now)
        {
            member.PasswordHash = hasher.HashPassword(member, password);
            member.PasswordSetAt = now;
            member.FailedLoginAttempts = 0;
            member.LockedOutUntil = null;
            member.Password = null;
        }

        public static void Clear(Rowers member, DateTime now)
        {
            member.PasswordHash = null;
            member.PasswordSetAt = now;
            member.FailedLoginAttempts = 0;
            member.LockedOutUntil = null;
            member.Password = null;
        }
    }
}
