#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Tests.Import.TestSupport;

using Xunit;

namespace LogBook.Tests.Import
{
    /// <summary>Docs/Concepts/Authorization.md, section 5.5: the import only writes the columns it owns.</summary>
    public sealed class MemberImportLeavesLoginColumnsTests : IDisposable
    {
        private const string Stub = StubMemberImportSource.SourceName;

        private readonly ImportHarness _h = new();

        public void Dispose() => _h.Dispose();

        [Fact]
        public async Task Apply_LeavesAdminsAndLoginColumnsUntouched()
        {
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, mail: "old@example.dk");
            _h.EditMember(1001, m =>
            {
                m.PasswordHash = "HASH";
                m.PasswordSetAt = new DateTime(2026, 1, 1);
                m.ExternalLoginId = "idp|abc";
                m.FailedLoginAttempts = 2;
                m.LastLoginAt = new DateTime(2026, 2, 1);
            });
            using (var db = _h.Database.CreateContext())
            {
                db.Admins.Add(new Admins { MemberNumber = 1001, CreatedAt = DateTime.Now, CreatedBy = "seed" });
                db.SaveChanges();
            }
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", mail: "new@example.dk", groups: new[] { "368439" }));

            var plan = await _h.PreviewAsync();
            var result = await _h.ApplyAsync(plan);

            Assert.False(result.Failed);
            Assert.Equal(1, result.Updated);
            var member = _h.GetMember(1001);
            Assert.Equal("new@example.dk", member.Email);
            Assert.Equal("HASH", member.PasswordHash);
            Assert.Equal(new DateTime(2026, 1, 1), member.PasswordSetAt);
            Assert.Equal("idp|abc", member.ExternalLoginId);
            Assert.Equal(2, member.FailedLoginAttempts);
            Assert.Equal(new DateTime(2026, 2, 1), member.LastLoginAt);
            using var verify = _h.Database.CreateContext();
            Assert.Single(verify.Admins.Where(a => a.MemberNumber == 1001));
        }
    }
}
