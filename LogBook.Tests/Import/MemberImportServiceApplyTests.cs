#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Enums;
using LogBook.Core.Import;
using LogBook.Tests.Import.TestSupport;

using Microsoft.Extensions.Caching.Memory;

using Xunit;

namespace LogBook.Tests.Import
{
    /// <summary>MemberImportService.ApplyAsync (Docs/Import_architecture.md section 6) against SQLite in-memory.</summary>
    public sealed class MemberImportServiceApplyTests : IDisposable
    {
        private const string Stub = StubMemberImportSource.SourceName;

        private readonly ImportHarness _h = new();

        public void Dispose() => _h.Dispose();

        [Fact]
        public async Task Apply_WritesCreatesUpdatesResignsAndPermissions()
        {
            _h.AddPermissionType(1, "Korttursstyrmand", "368439");
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, mail: "old@example.dk");
            _h.AddMember(1002, "Væk", "Fra kilden", externalId: "b", source: Stub);
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen",
                mail: "New@Example.dk", birthday: new DateTime(1972, 7, 24, 10, 30, 0), groups: new[] { "368439" }));
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer", eppLicenseNumber: "EPP-7", groups: new[] { "368439" }));
            _h.Cache.Set("Medlemmerklient", "cached");
            _h.Cache.Set("Medlemmeradmin", "cached");

            var plan = await _h.PreviewAsync();
            var result = await _h.ApplyAsync(plan);

            Assert.False(result.Failed);
            Assert.False(result.Busy);
            Assert.Empty(result.Errors);
            Assert.Equal(1, result.Created);
            Assert.Equal(1, result.Updated);
            Assert.Equal(1, result.Resigned);
            Assert.Equal(2, result.PermissionsAdded);
            Assert.Equal(0, result.PermissionsRemoved);

            var created = _h.GetMember(1003);
            Assert.Equal("Ny", created.FirstName);
            Assert.Equal("Roer", created.LastName);
            Assert.Equal(Stub, created.ExternalSource);
            Assert.Equal("c", created.ExternalId);
            Assert.Equal("EPP-7", created.EppLicenseNumber);
            Assert.Equal(MedlemsStatus.Medlem, created.MemberStatus);
            Assert.Equal(PrivatlivsNiveau.SkjulAlt, created.PrivacyLevel);
            Assert.Equal(new long[] { 1 }, _h.PermissionTypesOf(1003));

            var updated = _h.GetMember(1001);
            Assert.Equal("new@example.dk", updated.Email);
            Assert.Equal(new DateTime(1972, 7, 24), updated.BirthDate);
            Assert.Equal(new long[] { 1 }, _h.PermissionTypesOf(1001));
            Assert.True(updated.UpdatedAt > new DateTime(2020, 1, 2));

            Assert.Equal(MedlemsStatus.Udmeldt, _h.GetMember(1002).MemberStatus);

            var log = _h.Log.Entries.Where(l => l.EventName is not null).ToList();
            Assert.Equal(nameof(LogStatusKoder.MedlemsImportStartet), log[0].EventName);
            Assert.Contains(log, l => l.EventName == nameof(LogStatusKoder.NytMedlem) && l.MemberNumber == 1003);
            Assert.Contains(log, l => l.EventName == nameof(LogStatusKoder.DataRedigeret) && l.MemberNumber == 1001);
            Assert.Contains(log, l => l.EventName == nameof(LogStatusKoder.StatusSkift) && l.MemberNumber == 1002);
            Assert.Equal(nameof(LogStatusKoder.MedlemsImportAfsluttet), log[^1].EventName);
            Assert.Contains("1 oprettet, 1 opdateret, 1 udmeldt", log[^1].Message);

            Assert.False(_h.Cache.TryGetValue("Medlemmerklient", out _));
            Assert.False(_h.Cache.TryGetValue("Medlemmeradmin", out _));
        }

        [Fact]
        public async Task Apply_SkipsAMemberEditedSinceThePreview_AndAppliesTheRest()
        {
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, mail: "old@example.dk");
            _h.AddMember(1002, "Anne", "Larsen", externalId: "b", source: Stub, mail: "old@example.dk");
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", mail: "new@example.dk"));
            _h.Source.Members.Add(ImportHarness.Incoming("b", 1002, "Anne", "Larsen", mail: "new@example.dk"));

            var plan = await _h.PreviewAsync();
            _h.EditMember(1001, m => m.FirstName = "Redigeret");
            var result = await _h.ApplyAsync(plan);

            Assert.False(result.Failed);
            Assert.Equal(1, result.Updated);
            var error = Assert.Single(result.Errors);
            Assert.Contains("1001", error);
            var skipped = _h.GetMember(1001);
            Assert.Equal("Redigeret", skipped.FirstName);
            Assert.Equal("old@example.dk", skipped.Email);
            Assert.Equal("new@example.dk", _h.GetMember(1002).Email);
        }

        [Fact]
        public async Task Apply_SkipsAResignOfAMemberEditedSinceThePreview()
        {
            _h.AddMember(1001, "Væk", "Fra kilden", externalId: "a", source: Stub);

            var plan = await _h.PreviewAsync();
            Assert.Equal(ImportChangeKind.Resign, Assert.Single(plan.Changes).Kind);
            _h.EditMember(1001, m => m.Comment = "Ringet til medlemmet");
            var result = await _h.ApplyAsync(plan);

            Assert.Equal(0, result.Resigned);
            Assert.Single(result.Errors);
            Assert.Equal(MedlemsStatus.Medlem, _h.GetMember(1001).MemberStatus);
        }

        [Fact]
        public async Task Apply_LeavesExcludedChangesAlone()
        {
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, mail: "old@example.dk");
            _h.AddMember(1002, "Væk", "Fra kilden", externalId: "b", source: Stub);
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", mail: "new@example.dk"));
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer"));

            var plan = await _h.PreviewAsync();
            var result = await _h.ApplyAsync(plan, "c", "resign:1002");

            Assert.Empty(result.Errors);
            Assert.Equal(0, result.Created);
            Assert.Equal(1, result.Updated);
            Assert.Equal(0, result.Resigned);
            Assert.Null(_h.FindMember(1003));
            Assert.Equal(MedlemsStatus.Medlem, _h.GetMember(1002).MemberStatus);
            Assert.Equal("new@example.dk", _h.GetMember(1001).Email);
        }

        [Fact]
        public async Task Apply_ReportsBusy_WhileAnotherImportHoldsTheLock()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer"));
            var plan = await _h.PreviewAsync();

            Assert.True(_h.Lock.TryEnter());
            try
            {
                var result = await _h.ApplyAsync(plan);

                Assert.True(result.Busy);
                Assert.Equal(0, result.Created);
                Assert.Null(_h.FindMember(1003));
            }
            finally
            {
                _h.Lock.Exit();
            }
        }

        [Fact]
        public async Task Apply_ReportsACreateWhoseNumberWasTakenSinceThePreview()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer"));
            var plan = await _h.PreviewAsync();
            _h.AddMember(1003, "Oprettet", "Imens");

            var result = await _h.ApplyAsync(plan);

            Assert.False(result.Failed);
            Assert.Equal(0, result.Created);
            Assert.Contains(result.Errors, e => e.Contains("1003"));
            Assert.Equal("Oprettet", _h.GetMember(1003).FirstName);
        }

        [Fact]
        public async Task Apply_RollsBackEverything_WhenSavingFails()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer"));
            _h.Source.Members.Add(ImportHarness.Incoming("d", 1004, "Anden", "Roer"));
            var plan = await _h.PreviewAsync();

            // A permission type that does not exist makes SaveChanges fail on the foreign key for d only.
            var broken = plan with
            {
                Changes = plan.Changes
                    .Select(c => c.Key == "d" ? c with { Permissions = new[] { new ImportPermissionChange(999, "Findes ikke", true) } } : c)
                    .ToList(),
            };

            var result = await _h.ApplyAsync(broken);

            Assert.True(result.Failed);
            Assert.NotEmpty(result.Errors);
            Assert.Equal(0, result.Created);
            Assert.Null(_h.FindMember(1003));
            Assert.Null(_h.FindMember(1004));
            var log = _h.Log.Entries.Where(l => l.EventName is not null).ToList();
            Assert.Contains(log, l => l.EventName == nameof(LogStatusKoder.MedlemsImportFejlede));
            Assert.DoesNotContain(log, l => l.EventName == nameof(LogStatusKoder.NytMedlem)); // rolled back, so it did not happen
            Assert.DoesNotContain(log, l => l.EventName == nameof(LogStatusKoder.MedlemsImportAfsluttet));
        }
    }
}
