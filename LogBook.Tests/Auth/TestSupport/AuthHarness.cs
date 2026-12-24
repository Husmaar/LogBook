#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Auth.Oidc;
using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Tests.Import.TestSupport;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LogBook.Tests.Auth.TestSupport
{
    /// <summary>
    /// Wires the Core auth services to a fresh SQLite database, a hand-driven clock, replaceable Auth options and the
    /// recording log, like <see cref="ImportHarness"/> does for the import. Each service call uses its own context, like
    /// each web request does.
    /// </summary>
    public sealed class AuthHarness : IDisposable
    {
        public const long SuperAdminNumber = 985814;
        public const string GoodPassword = "correct horse battery";

        public static readonly DateTimeOffset Start = new(2026, 10, 24, 12, 0, 0, TimeSpan.FromHours(2));

        public TestDatabase Database { get; } = new();

        public TestTimeProvider Time { get; } = new(Start);

        public TestOptionsMonitor<AuthOptions> Auth { get; } = new(new AuthOptions { SuperAdmins = new[] { SuperAdminNumber } });

        public LocalAuthOptions Local { get; } = new();

        public OidcAuthOptions Oidc { get; } = new();

        public SystemLogRecorder Log { get; } = new();

        public IPasswordHasher<Rowers> Hasher { get; } = new PasswordHasher<Rowers>();

        public IDataProtectionProvider DataProtection { get; } = new EphemeralDataProtectionProvider();

        public AdminUserService Users(LogBookContext db) => new(db, Auth, Log.For<AdminUserService>(), Time);

        public LocalSignInService SignIn(LogBookContext db) =>
            new(db, Users(db), Hasher, Options.Create(Local), Log.For<LocalSignInService>(), Time, DataProtection);

        public OidcClaimsMapper Mapper(LogBookContext db) =>
            new(db, Users(db), Options.Create(Oidc), Log.For<OidcClaimsMapper>(), Time);

        // Seeding -----------------------------------------------------------------------------------------

        public Rowers AddMember(
            long number,
            string firstName = "Test",
            string lastName = "Person",
            string? username = null,
            string? mail = null,
            string? password = null,
            MedlemsStatus status = MedlemsStatus.Medlem,
            string? externalLoginId = null)
        {
            using var db = Database.CreateContext();
            var member = new Rowers
            {
                MemberNumber = number,
                FirstName = firstName,
                LastName = lastName,
                Username = username,
                Email = mail,
                MemberStatus = status,
                PrivacyLevel = PrivatlivsNiveau.SkjulAlt,
                EmailOptInLevel = 1,
                CreatedAt = Start.DateTime.AddYears(-1),
                UpdatedAt = Start.DateTime.AddYears(-1),
                ExternalLoginId = externalLoginId,
            };
            if (password is not null)
            {
                MemberPasswords.Set(member, Hasher, password, Start.DateTime.AddDays(-1));
            }
            db.Rowers.Add(member);
            db.SaveChanges();
            return member;
        }

        public void AddAdmin(long number, string by = "seed")
        {
            using var db = Database.CreateContext();
            db.Admins.Add(new Admins { MemberNumber = number, CreatedAt = Start.DateTime.AddDays(-1), CreatedBy = by });
            db.SaveChanges();
        }

        public void Edit(long number, Action<Rowers> edit)
        {
            using var db = Database.CreateContext();
            var member = db.Rowers.Single(m => m.MemberNumber == number);
            edit(member);
            db.SaveChanges();
        }

        // Lookups -----------------------------------------------------------------------------------------

        public Rowers GetMember(long number)
        {
            using var db = Database.CreateContext();
            return db.Rowers.AsNoTracking().Single(m => m.MemberNumber == number);
        }

        public bool HasAdminRow(long number)
        {
            using var db = Database.CreateContext();
            return db.Admins.Any(a => a.MemberNumber == number);
        }

        public void Dispose()
        {
            Log.Dispose();
            Database.Dispose();
        }
    }
}
