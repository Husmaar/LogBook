#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Enums;
using LogBook.Tests.Auth.TestSupport;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>The Local provider (Docs/Concepts/Authorization.md, section 5.1) against SQLite in-memory.</summary>
    public sealed class LocalSignInServiceTests : IDisposable
    {
        private const long Peter = 1001;

        private readonly AuthHarness _h = new();

        public LocalSignInServiceTests()
        {
            _h.AddMember(Peter, "Peter", "Jensen", username: "peterj", mail: "peter@example.dk", password: AuthHarness.GoodPassword);
            _h.AddAdmin(Peter);
        }

        public void Dispose() => _h.Dispose();

        private async Task<LocalSignInResult> SignInAsync(string login, string password)
        {
            using var db = _h.Database.CreateContext();
            return await _h.SignIn(db).SignInAsync(login, password);
        }

        [Fact]
        public async Task CorrectPassword_SignsIn_StampsLastLogin_AndLogs()
        {
            var result = await SignInAsync("peterj", AuthHarness.GoodPassword);

            Assert.True(result.Succeeded);
            Assert.Equal(Peter, AdminPrincipal.MemberNumber(result.Principal));
            Assert.Equal(AdminRole.Admin, AdminPrincipal.Role(result.Principal));
            Assert.Equal(AuthProviders.Local, AdminPrincipal.Provider(result.Principal));
            Assert.Equal("Peter Jensen", result.Principal!.Identity!.Name);

            var member = _h.GetMember(Peter);
            Assert.Equal(AuthHarness.Start.DateTime, member.LastLoginAt);
            Assert.Equal(0, member.FailedLoginAttempts);
            var row = Assert.Single(_h.Log.Entries);
            Assert.Equal(nameof(LogStatusKoder.LoginSucceeded), row.EventName);
            Assert.Equal(Peter, row.MemberNumber);
            Assert.DoesNotContain("Jensen", row.Message);
        }

        [Fact]
        public async Task MailWorksAsLoginName()
        {
            Assert.True((await SignInAsync("PETER@example.dk", AuthHarness.GoodPassword)).Succeeded);
        }

        [Fact]
        public async Task WrongPassword_Fails_CountsAttempt_AndLogs()
        {
            var result = await SignInAsync("peterj", "not the password");

            Assert.Equal(LocalSignInStatus.Failed, result.Status);
            Assert.Null(result.Principal);
            Assert.Equal(1, _h.GetMember(Peter).FailedLoginAttempts);
            Assert.Equal(new LogStatusKoder?[] { LogStatusKoder.LoginFailed }, _h.Log.Codes);
        }

        [Fact]
        public async Task UnknownUser_Fails_WithTheSameStatus()
        {
            var result = await SignInAsync("nobody", AuthHarness.GoodPassword);

            Assert.Equal(LocalSignInStatus.Failed, result.Status);
            var row = Assert.Single(_h.Log.Entries);
            Assert.Equal(nameof(LogStatusKoder.LoginFailed), row.EventName);
            Assert.Null(row.MemberNumber);
            Assert.DoesNotContain("nobody", row.Message); // what was typed can be a mail address or a password
        }

        [Fact]
        public async Task LockoutAfterMaxAttempts_AndUnlockAfterTheWindow()
        {
            _h.Local.MaxFailedAttempts = 3;
            _h.Local.LockoutMinutes = 15;

            Assert.Equal(LocalSignInStatus.Failed, (await SignInAsync("peterj", "wrong")).Status);
            Assert.Equal(LocalSignInStatus.Failed, (await SignInAsync("peterj", "wrong")).Status);
            Assert.Equal(LocalSignInStatus.LockedOut, (await SignInAsync("peterj", "wrong")).Status);
            Assert.Equal(AuthHarness.Start.DateTime.AddMinutes(15), _h.GetMember(Peter).LockedOutUntil);

            // The right password is refused while locked, and the attempt is logged as such.
            Assert.Equal(LocalSignInStatus.LockedOut, (await SignInAsync("peterj", AuthHarness.GoodPassword)).Status);
            Assert.Equal(LogStatusKoder.LoginLockedOut, _h.Log.Codes.Last());

            _h.Time.Advance(TimeSpan.FromMinutes(16));
            var result = await SignInAsync("peterj", AuthHarness.GoodPassword);
            Assert.True(result.Succeeded);
            Assert.Null(_h.GetMember(Peter).LockedOutUntil);
        }

        [Fact]
        public async Task ResignedMember_IsRejected()
        {
            _h.Edit(Peter, m => m.MemberStatus = MedlemsStatus.Udmeldt);
            Assert.Equal(LocalSignInStatus.Failed, (await SignInAsync("peterj", AuthHarness.GoodPassword)).Status);
        }

        [Fact]
        public async Task MemberWithoutRole_IsRejectedLikeAWrongPassword()
        {
            _h.AddMember(1002, "Anna", "Hansen", username: "annah", password: AuthHarness.GoodPassword);

            var result = await SignInAsync("annah", AuthHarness.GoodPassword);

            Assert.Equal(LocalSignInStatus.Failed, result.Status);
            Assert.Equal(1, _h.GetMember(1002).FailedLoginAttempts);
            Assert.Equal(LogStatusKoder.LoginFailed, _h.Log.Codes.Single());
        }

        [Fact]
        public async Task MemberWithoutPassword_IsRejected()
        {
            _h.AddMember(1002, "Anna", "Hansen", username: "annah");
            _h.AddAdmin(1002);
            Assert.Equal(LocalSignInStatus.Failed, (await SignInAsync("annah", "anything at all")).Status);
        }

        [Fact]
        public async Task SuperAdmin_SignsInWithTheConfiguredRole()
        {
            _h.AddMember(AuthHarness.SuperAdminNumber, "Super", "Admin", username: "super", password: AuthHarness.GoodPassword);
            var result = await SignInAsync("super", AuthHarness.GoodPassword);
            Assert.True(result.Succeeded);
            Assert.Equal(AdminRole.SuperAdmin, AdminPrincipal.Role(result.Principal));
        }

        [Fact]
        public async Task ResetToken_RoundTrips_ExpiresAndIsInvalidatedByAPasswordChange()
        {
            _h.Local.ResetTokenHours = 2;
            string token;
            using (var db = _h.Database.CreateContext())
            {
                token = _h.SignIn(db).CreateResetToken(await _h.Users(db).FindByNumberAsync(Peter) ?? throw new InvalidOperationException());
            }

            using (var db = _h.Database.CreateContext())
            {
                var member = await _h.SignIn(db).ValidateResetTokenAsync(token);
                Assert.Equal(Peter, member?.MemberNumber);
                Assert.Null(await _h.SignIn(db).ValidateResetTokenAsync("not-a-token"));
                Assert.Null(await _h.SignIn(db).ValidateResetTokenAsync(null));
            }

            // Completing the reset changes PasswordSetAt, which kills the token; the new password works.
            using (var db = _h.Database.CreateContext())
            {
                var signIn = _h.SignIn(db);
                var member = (await signIn.ValidateResetTokenAsync(token))!;
                await signIn.ResetPasswordAsync(member, "a brand new password");
            }
            using (var db = _h.Database.CreateContext())
            {
                Assert.Null(await _h.SignIn(db).ValidateResetTokenAsync(token));
            }
            Assert.True((await SignInAsync("peterj", "a brand new password")).Succeeded);
            Assert.Equal(LocalSignInStatus.Failed, (await SignInAsync("peterj", AuthHarness.GoodPassword)).Status);
            Assert.Contains(LogStatusKoder.PasswordReset, _h.Log.Codes);

            // A fresh token expires after ResetTokenHours.
            using (var db = _h.Database.CreateContext())
            {
                token = _h.SignIn(db).CreateResetToken((await _h.Users(db).FindByNumberAsync(Peter))!);
            }
            _h.Time.Advance(TimeSpan.FromHours(2).Add(TimeSpan.FromMinutes(1)));
            using (var db = _h.Database.CreateContext())
            {
                Assert.Null(await _h.SignIn(db).ValidateResetTokenAsync(token));
            }
        }

        [Fact]
        public async Task LegacyPlaintextPassword_IsConvertedToAHash_Once()
        {
            _h.AddMember(1002, "Anna", "Hansen", username: "annah");
            _h.Edit(1002, m => m.Password = "old plaintext pw");
            _h.Edit(Peter, m => m.Password = "stale copy"); // already hashed; the plaintext just goes away
            _h.AddAdmin(1002);

            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDbContext<LogBook.Core.Data.LogBookContext>(o => o.UseSqlite(_h.Database.Connection));
            services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<LogBook.Core.Data.Rowers>, Microsoft.AspNetCore.Identity.PasswordHasher<LogBook.Core.Data.Rowers>>();
            using var provider = services.BuildServiceProvider();
            var job = new LegacyPasswordMigrationHostedService(
                provider.GetRequiredService<Microsoft.Extensions.DependencyInjection.IServiceScopeFactory>(), _h.Time,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<LegacyPasswordMigrationHostedService>.Instance);

            Assert.Equal(1, await job.ApplyAsync(default));
            Assert.Equal(0, await job.ApplyAsync(default));

            var anna = _h.GetMember(1002);
            Assert.Null(anna.Password);
            Assert.NotNull(anna.PasswordHash);
            Assert.Equal(AuthHarness.Start.DateTime, anna.PasswordSetAt);
            Assert.Null(_h.GetMember(Peter).Password);
            Assert.True((await SignInAsync("annah", "old plaintext pw")).Succeeded);
            Assert.True((await SignInAsync("peterj", AuthHarness.GoodPassword)).Succeeded);
        }

        [Fact]
        public async Task BootstrapPassword_OnlyReachesSuperAdminsWithoutAHash()
        {
            _h.AddMember(AuthHarness.SuperAdminNumber, "Super", "Admin", username: "super");
            _h.AddMember(1002, "Anna", "Hansen", username: "annah"); // not a SuperAdmin, no hash
            _h.Local.BootstrapPassword = "bootstrap me please";

            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDbContext<LogBook.Core.Data.LogBookContext>(o => o.UseSqlite(_h.Database.Connection));
            services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<LogBook.Core.Data.Rowers>, Microsoft.AspNetCore.Identity.PasswordHasher<LogBook.Core.Data.Rowers>>();
            using var provider = services.BuildServiceProvider();
            var job = new BootstrapPasswordHostedService(
                provider.GetRequiredService<Microsoft.Extensions.DependencyInjection.IServiceScopeFactory>(),
                Microsoft.Extensions.Options.Options.Create(_h.Local), _h.Auth, _h.Time,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<BootstrapPasswordHostedService>.Instance);

            await job.StartAsync(default);

            Assert.True((await SignInAsync("super", "bootstrap me please")).Succeeded);
            Assert.Null(_h.GetMember(1002).PasswordHash);
            Assert.True((await SignInAsync("peterj", AuthHarness.GoodPassword)).Succeeded); // Peter's own hash untouched
            Assert.Equal(0, await job.ApplyAsync("bootstrap me please", default)); // second start changes nothing
        }
    }
}
