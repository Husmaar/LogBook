#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Import;
using LogBook.Core.Validation;
using LogBook.Tests.Import.TestSupport;

using Xunit;

namespace LogBook.Tests.Import
{
    /// <summary>The matching and diff rules of Docs/Import_architecture.md section 5, through MemberImportService.PreviewAsync.</summary>
    public sealed class MemberImportServicePreviewTests : IDisposable
    {
        private const string Stub = StubMemberImportSource.SourceName;

        private readonly ImportHarness _h = new();

        public void Dispose() => _h.Dispose();

        // Member numbers (5.2) --------------------------------------------------------------------------

        [Fact]
        public async Task NewMember_GetsTheNumberFromTheSource()
        {
            _h.AddMember(1001, "Eksisterende", "Medlem");
            _h.Source.Members.Add(ImportHarness.Incoming("ext-2", 2002, "Ny", "Roer", mail: "Ny@Example.dk"));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Create, change.Kind);
            Assert.Equal("ext-2", change.Key);
            Assert.Equal(2002L, change.MemberNumber);
            Assert.Equal("Ny Roer", change.DisplayName);
            Assert.Contains(change.Fields, f => f.Field == nameof(Rowers.Email) && f.After == "ny@example.dk");
            Assert.True(plan.HasWork);
        }

        [Fact]
        public async Task NewMemberWithoutNumber_GetsMaxPlusOne()
        {
            _h.AddMember(1001, "A", "A");
            _h.AddMember(1005, "B", "B");
            _h.Source.Members.Add(ImportHarness.Incoming("x", null, "Anna", "Første"));
            _h.Source.Members.Add(ImportHarness.Incoming("y", null, "Bent", "Anden"));

            var plan = await _h.PreviewAsync();

            Assert.Equal(1006L, Change(plan, "x").MemberNumber);
            Assert.Equal(1007L, Change(plan, "y").MemberNumber);
        }

        [Fact]
        public async Task NumberTakenByAnEarlierCreate_FallsBackToTheNextFreeNumber()
        {
            _h.AddMember(1005, "B", "B");
            _h.Source.Members.Add(ImportHarness.Incoming("x", null));   // gets 1006
            _h.Source.Members.Add(ImportHarness.Incoming("y", 1006));   // wants 1006, which x just took
            _h.Source.Members.Add(ImportHarness.Incoming("z", 1003));   // free, so it is kept

            var plan = await _h.PreviewAsync();

            Assert.All(plan.Changes, c => Assert.Equal(ImportChangeKind.Create, c.Kind));
            Assert.Equal(1006L, Change(plan, "x").MemberNumber);
            Assert.Equal(1007L, Change(plan, "y").MemberNumber);
            Assert.Equal(1003L, Change(plan, "z").MemberNumber);
        }

        [Fact]
        public async Task SourceNumberOfAnExistingMember_MatchesThatMemberAndWritesTheExternalId()
        {
            _h.AddMember(1001, "Peter", "Jensen");
            _h.Source.Members.Add(ImportHarness.Incoming("ext-1", 1001, "Peter", "Jensen"));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Update, change.Kind);
            Assert.Equal(1001L, change.MemberNumber);
            Assert.Equal(new[] { nameof(Rowers.ExternalSource), nameof(Rowers.ExternalId) }, change.Fields.Select(f => f.Field));
            Assert.Equal(Stub, change.Fields[0].After);
            Assert.Equal("ext-1", change.Fields[1].After);
        }

        // Protected rows (5.3) --------------------------------------------------------------------------

        [Fact]
        public async Task ProtectedNumbers_AreNeverCreatedUpdatedOrResigned()
        {
            _h.AddMember(ImportHarness.ClubNumber, "Klubben", "Selv", externalId: "club", source: Stub);
            _h.AddMember(-1, "Gæst", "Pladsholder", externalId: "guest", source: Stub);
            _h.Source.Members.Add(ImportHarness.Incoming("club", ImportHarness.ClubNumber, "Klubben", "Ændret"));
            _h.Source.Members.Add(ImportHarness.Incoming("new-guest", -2, "Ny", "Gæst"));

            var plan = await _h.PreviewAsync();

            Assert.Equal(2, plan.Changes.Count);
            Assert.All(plan.Changes, c =>
            {
                Assert.Equal(ImportChangeKind.Skipped, c.Kind);
                Assert.Equal(ImportReasons.Protected, c.Reason);
            });
            // -1 is missing from the source, but protected rows are not resigned either.
            Assert.False(plan.HasWork);
        }

        // Members missing from the source (5.6) ---------------------------------------------------------

        [Fact]
        public async Task MemberMissingFromTheSource_BecomesResign()
        {
            _h.AddMember(1001, "Væk", "Fra kilden", externalId: "a", source: Stub);
            _h.AddMember(1002, "Oprettet", "I hånden");
            _h.AddMember(1003, "Allerede", "Udmeldt", externalId: "c", source: Stub, status: MedlemsStatus.Udmeldt);
            _h.AddMember(1004, "Fra", "Anden kilde", externalId: "d", source: "Other");

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Resign, change.Kind);
            Assert.Equal("resign:1001", change.Key);
            Assert.Equal(1001L, change.MemberNumber);
            Assert.Null(change.Incoming);
            Assert.NotNull(change.ExistingUpdatedAt);
            var field = Assert.Single(change.Fields);
            Assert.Equal(nameof(Rowers.MemberStatus), field.Field);
            Assert.Equal(nameof(MedlemsStatus.Medlem), field.Before);
            Assert.Equal(nameof(MedlemsStatus.Udmeldt), field.After);
        }

        [Fact]
        public async Task MemberMissingFromTheSource_IsLeftAlone_WhenResigningIsOff()
        {
            _h.Options.MarkMissingAsResigned = false;
            _h.AddMember(1001, "Væk", "Fra kilden", externalId: "a", source: Stub);

            var plan = await _h.PreviewAsync();

            Assert.Empty(plan.Changes);
        }

        [Fact]
        public async Task ResignedMemberUnknownToLogBook_IsSkipped()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("gone", 1001, status: MedlemsStatus.Udmeldt));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Skipped, change.Kind);
            Assert.Equal(ImportReasons.AlreadyResigned, change.Reason);
        }

        [Fact]
        public async Task Status_IsLeftAlone_WhenTheSourceDoesNotProvideIt()
        {
            _h.Source.Capabilities = ImportSourceCapabilities.ProvidesGroups;
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, status: MedlemsStatus.Passiv);
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", status: MedlemsStatus.Medlem));

            var plan = await _h.PreviewAsync();

            Assert.Equal(ImportChangeKind.Unchanged, Assert.Single(plan.Changes).Kind);
        }

        // Repeatable (goal 1) ---------------------------------------------------------------------------

        [Fact]
        public async Task SecondRun_IsUnchanged()
        {
            _h.AddPermissionType(1, "Korttursstyrmand", "368439");
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, mail: "old@example.dk");
            _h.AddMember(1002, "Væk", "Fra kilden", externalId: "b", source: Stub);
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen",
                mail: "new@example.dk", birthday: new DateTime(1972, 7, 24), groups: new[] { "368439" }));
            _h.Source.Members.Add(ImportHarness.Incoming("c", 1003, "Ny", "Roer", groups: new[] { "368439" }));

            var first = await _h.PreviewAsync();
            Assert.True(first.HasWork);
            var result = await _h.ApplyAsync(first);
            Assert.False(result.Failed);
            Assert.Empty(result.Errors);

            var second = await _h.PreviewAsync();

            Assert.False(second.HasWork);
            Assert.Equal(2, second.Changes.Count);
            Assert.All(second.Changes, c => Assert.Equal(ImportChangeKind.Unchanged, c.Kind));
        }

        // Permissions (5.5) -----------------------------------------------------------------------------

        [Fact]
        public async Task Permissions_AddOnly_PlansAdditionsOnly()
        {
            SeedPermissionTypes();
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, permissionTypes: new long[] { 2, 3 });
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", groups: new[] { "368439", "ukendt-gruppe" }));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Update, change.Kind);
            Assert.Empty(change.Fields);
            var permission = Assert.Single(change.Permissions);
            Assert.Equal(new ImportPermissionChange(1, "Korttursstyrmand", true), permission);
        }

        [Fact]
        public async Task Permissions_Mirror_AlsoPlansRemovalOfTypesWithAnExternalKey()
        {
            _h.Options.PermissionMode = ImportPermissionMode.Mirror;
            SeedPermissionTypes();
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub, permissionTypes: new long[] { 2, 3 });
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", groups: new[] { "368439" }));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Update, change.Kind);
            // "IPP 1" (type 2) has no external key, so it is local and never removed.
            Assert.Equal(
                new[] { new ImportPermissionChange(1, "Korttursstyrmand", true), new ImportPermissionChange(3, "Langtursstyrmand", false) },
                change.Permissions.OrderBy(p => p.PermissionTypeId));
        }

        [Fact]
        public async Task Permissions_AreNotPlanned_WhenTheSourceHasNoGroups()
        {
            _h.Source.Capabilities = ImportSourceCapabilities.ProvidesStatus;
            SeedPermissionTypes();
            _h.AddMember(1001, "Peter", "Jensen", externalId: "a", source: Stub);
            _h.Source.Members.Add(ImportHarness.Incoming("a", 1001, "Peter", "Jensen", groups: new[] { "368439" }));

            var plan = await _h.PreviewAsync();

            Assert.Equal(ImportChangeKind.Unchanged, Assert.Single(plan.Changes).Kind);
        }

        // Validation (5.7) ------------------------------------------------------------------------------

        [Fact]
        public async Task RowsFailingValidation_AreSkippedWithTheReasonCode()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("x", null, "Madonna", ""));

            var plan = await _h.PreviewAsync();

            var change = Assert.Single(plan.Changes);
            Assert.Equal(ImportChangeKind.Skipped, change.Kind);
            Assert.Equal(MemberValidation.EfternavnMangler, change.Reason);
        }

        [Fact]
        public async Task DuplicateExternalIds_AreBothSkipped()
        {
            _h.Source.Members.Add(ImportHarness.Incoming("dup", 1, "A", "A"));
            _h.Source.Members.Add(ImportHarness.Incoming("dup", 2, "B", "B"));
            _h.Source.Members.Add(ImportHarness.Incoming("ok", 3, "C", "C"));

            var plan = await _h.PreviewAsync();

            Assert.Equal(2, plan.Changes.Count(c => c.Kind == ImportChangeKind.Skipped && c.Reason == ImportReasons.DuplicateExternalId));
            Assert.Equal(ImportChangeKind.Create, Change(plan, "ok").Kind);
        }

        [Fact]
        public async Task Preview_WritesNothing_AndPassesWarningsThrough()
        {
            _h.Source.Warnings.Add(new ImportWarning("x", "Noget at bemærke"));
            _h.Source.Members.Add(ImportHarness.Incoming("x", 1001));

            var plan = await _h.PreviewAsync();

            Assert.Equal(Stub, plan.SourceName);
            Assert.Single(plan.Warnings);
            Assert.Null(_h.FindMember(1001));
            Assert.All(_h.Log.Codes, Assert.Null); // counts only, no events
        }

        private void SeedPermissionTypes()
        {
            _h.AddPermissionType(1, "Korttursstyrmand", "368439");
            _h.AddPermissionType(2, "IPP 1", null);
            _h.AddPermissionType(3, "Langtursstyrmand", "999");
        }

        private static ImportChange Change(ImportPlan plan, string key) => plan.Changes.Single(c => c.Key == key);
    }
}
