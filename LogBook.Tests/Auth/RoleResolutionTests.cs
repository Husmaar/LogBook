#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Auth;
using LogBook.Core.Enums;
using LogBook.Tests.Auth.TestSupport;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>IAdminUserService.ResolveRole and the Administrators list (Docs/Concepts/Authorization.md, section 4.1).</summary>
    public sealed class RoleResolutionTests : IDisposable
    {
        private readonly AuthHarness _h = new();

        public void Dispose() => _h.Dispose();

        [Fact]
        public async Task SuperAdminFromConfiguration_WinsOverAdminsRow()
        {
            _h.AddMember(AuthHarness.SuperAdminNumber, "Super", "Admin");
            _h.AddAdmin(AuthHarness.SuperAdminNumber);

            using var db = _h.Database.CreateContext();
            Assert.Equal(AdminRole.SuperAdmin, await _h.Users(db).ResolveRoleAsync(AuthHarness.SuperAdminNumber));
        }

        [Fact]
        public async Task AdminsRow_GivesAdmin_AndNothingGivesNull()
        {
            _h.AddMember(1001);
            _h.AddMember(1002);
            _h.AddAdmin(1001);

            using var db = _h.Database.CreateContext();
            var users = _h.Users(db);
            Assert.Equal(AdminRole.Admin, await users.ResolveRoleAsync(1001));
            Assert.Null(await users.ResolveRoleAsync(1002));
            Assert.Null(await users.ResolveRoleAsync(4711)); // no such member
        }

        [Fact]
        public async Task ChangeToSuperAdmins_IsPickedUpWithoutRestart()
        {
            _h.AddMember(1001);
            using var db = _h.Database.CreateContext();
            var users = _h.Users(db);
            Assert.Null(await users.ResolveRoleAsync(1001));

            _h.Auth.CurrentValue = new AuthOptions { SuperAdmins = new[] { 1001L } };

            Assert.Equal(AdminRole.SuperAdmin, await users.ResolveRoleAsync(1001));
            Assert.Null(await users.ResolveRoleAsync(AuthHarness.SuperAdminNumber));
        }

        [Fact]
        public async Task FindByLogin_MatchesUsernameOrMailCaseInsensitively()
        {
            _h.AddMember(1001, "Peter", "Jensen", username: "peterj", mail: "Peter@Example.dk");
            _h.AddMember(1002, "Anna", "Hansen", mail: "shared@example.dk");
            _h.AddMember(1003, "Bo", "Hansen", mail: "shared@example.dk");

            using var db = _h.Database.CreateContext();
            var users = _h.Users(db);
            Assert.Equal(1001, (await users.FindByLoginAsync("PeterJ"))?.MemberNumber);
            Assert.Equal(1001, (await users.FindByLoginAsync("peter@example.dk"))?.MemberNumber);
            Assert.Equal(1003, (await users.FindByLoginAsync(" 1003 "))?.MemberNumber); // member number
            Assert.Null(await users.FindByLoginAsync("nobody"));
            Assert.Null(await users.FindByLoginAsync("4711"));
            Assert.Null(await users.FindByLoginAsync("shared@example.dk")); // ambiguous mail matches nobody
            Assert.Null(await users.FindByLoginAsync("   "));
        }

        [Fact]
        public async Task GrantAndRevoke_WriteAdminsRowAndLog()
        {
            _h.AddMember(1001, "Peter", "Jensen");

            using (var db = _h.Database.CreateContext())
            {
                var users = _h.Users(db);
                Assert.True(await users.GrantAdminAsync(1001, "Super Admin", AuthHarness.SuperAdminNumber));
                Assert.False(await users.GrantAdminAsync(1001, "Super Admin")); // already there
                Assert.False(await users.GrantAdminAsync(4711, "Super Admin")); // no such member
            }
            Assert.True(_h.HasAdminRow(1001));

            using (var db = _h.Database.CreateContext())
            {
                Assert.True(await _h.Users(db).RevokeAdminAsync(1001, AuthHarness.SuperAdminNumber));
                Assert.False(await _h.Users(db).RevokeAdminAsync(1001, AuthHarness.SuperAdminNumber));
            }
            Assert.False(_h.HasAdminRow(1001));

            var rows = _h.Log.Entries;
            Assert.Equal(2, rows.Count);
            Assert.All(rows, r => Assert.Equal(nameof(LogStatusKoder.AdminChanged), r.EventName));
            Assert.All(rows, r => Assert.Equal(1001, r.MemberNumber));
            Assert.Equal("Admin granted to 1001 by 985814", rows[0].Message);
            Assert.Equal("Admin revoked from 1001 by 985814", rows[1].Message);
        }

        [Fact]
        public async Task ListAdministrators_ShowsSuperAdminsFirst_AndMarksRedundantRows()
        {
            _h.AddMember(AuthHarness.SuperAdminNumber, "Super", "Admin", mail: "super@example.dk");
            _h.AddMember(1001, "Peter", "Jensen");
            _h.AddAdmin(1001, "Super Admin");
            _h.AddAdmin(AuthHarness.SuperAdminNumber, "Super Admin");
            _h.Auth.CurrentValue = new AuthOptions { SuperAdmins = new[] { AuthHarness.SuperAdminNumber, 7777L } };

            using var db = _h.Database.CreateContext();
            var list = await _h.Users(db).ListAdministratorsAsync();

            Assert.Equal(new long[] { 7777, AuthHarness.SuperAdminNumber, 1001 }, list.Select(a => a.MemberNumber));
            var missing = list[0];
            Assert.Equal(AdminRole.SuperAdmin, missing.Role);
            Assert.False(missing.MemberExists);
            var super = list[1];
            Assert.Equal(AdminRole.SuperAdmin, super.Role);
            Assert.True(super.RedundantRow);
            Assert.Equal("Super Admin", super.Name);
            var admin = list[2];
            Assert.Equal(AdminRole.Admin, admin.Role);
            Assert.False(admin.RedundantRow);
            Assert.Equal("Super Admin", admin.GrantedBy);
        }
    }
}
