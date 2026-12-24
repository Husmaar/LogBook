#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Import;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LogBook.Tests.Import.TestSupport
{
    /// <summary>
    /// Wires a <see cref="MemberImportService"/> to a stub source, a fresh SQLite database, a recording log and
    /// the real <see cref="ImportLock"/>, and offers seeding and lookup helpers. Each preview/apply uses its own
    /// context, like each web request does.
    /// </summary>
    public sealed class ImportHarness : IDisposable
    {
        /// <summary>The club's own member row, protected by default like in appsettings.json.</summary>
        public const long ClubNumber = 985814;

        private static readonly DateTime SeedTime = new(2020, 1, 1, 12, 0, 0);

        public TestDatabase Database { get; } = new();

        public StubMemberImportSource Source { get; } = new();

        public ImportOptions Options { get; } = new() { ProtectedMemberNumbers = new[] { ClubNumber } };

        public ImportLock Lock { get; } = new();

        public SystemLogRecorder Log { get; } = new();

        public MemoryCache Cache { get; } = new(new MemoryCacheOptions());

        public MemberImportService CreateService(LogBookContext db) =>
            new(Source, db, Microsoft.Extensions.Options.Options.Create(Options), Lock, Cache, Log.For<MemberImportService>());

        public async Task<ImportPlan> PreviewAsync()
        {
            using var db = Database.CreateContext();
            return await CreateService(db).PreviewAsync(ImportRequest.Empty, CancellationToken.None);
        }

        public async Task<ImportResult> ApplyAsync(ImportPlan plan, params string[] excludedKeys)
        {
            using var db = Database.CreateContext();
            var options = new ImportApplyOptions(new HashSet<string>(excludedKeys, StringComparer.Ordinal), ClubNumber);
            return await CreateService(db).ApplyAsync(plan, options, CancellationToken.None);
        }

        // Seeding -----------------------------------------------------------------------------------------

        public Rowers AddMember(
            long number,
            string firstName,
            string lastName,
            string? externalId = null,
            string? source = null,
            MedlemsStatus status = MedlemsStatus.Medlem,
            string? mail = null,
            DateTime? birthday = null,
            params long[] permissionTypes)
        {
            using var db = Database.CreateContext();
            var member = new Rowers
            {
                MemberNumber = number,
                FirstName = firstName,
                LastName = lastName,
                Email = mail,
                BirthDate = birthday,
                MemberStatus = status,
                PrivacyLevel = PrivatlivsNiveau.SkjulAlt,
                EmailOptInLevel = 1,
                CreatedAt = SeedTime,
                UpdatedAt = SeedTime,
                ExternalSource = source,
                ExternalId = externalId,
            };
            foreach (var type in permissionTypes)
            {
                member.Permissions.Add(new Permissions { PermissionTypeId = type, CreatedAt = SeedTime });
            }
            db.Rowers.Add(member);
            db.SaveChanges();
            return member;
        }

        public void AddPermissionType(long id, string name, string? externalGroup)
        {
            using var db = Database.CreateContext();
            db.PermissionTypes.Add(new PermissionTypes { PermissionTypeId = id, Name = name, ExternalGroup = externalGroup });
            db.SaveChanges();
        }

        /// <summary>Simulates an administrator editing the member after the preview was taken.</summary>
        public void EditMember(long number, Action<Rowers> edit)
        {
            using var db = Database.CreateContext();
            var member = db.Rowers.Single(m => m.MemberNumber == number);
            edit(member);
            member.UpdatedAt = DateTime.Now;
            db.SaveChanges();
        }

        // Lookups -----------------------------------------------------------------------------------------

        public Rowers? FindMember(long number)
        {
            using var db = Database.CreateContext();
            return db.Rowers.AsNoTracking().Include(m => m.Permissions).SingleOrDefault(m => m.MemberNumber == number);
        }

        public Rowers GetMember(long number) =>
            FindMember(number) ?? throw new InvalidOperationException($"Member {number} does not exist.");

        public IReadOnlyList<long> PermissionTypesOf(long number) =>
            GetMember(number).Permissions.Select(t => t.PermissionTypeId).OrderBy(t => t).ToList();

        public static ImportedMember Incoming(
            string externalId,
            long? number,
            string firstName = "Test",
            string lastName = "Person",
            MedlemsStatus status = MedlemsStatus.Medlem,
            string? mail = null,
            DateTime? birthday = null,
            string? eppLicenseNumber = null,
            params string[] groups) => new()
        {
            ExternalId = externalId,
            MemberNumber = number,
            FirstName = firstName,
            LastName = lastName,
            Status = status,
            Mail = mail,
            Birthday = birthday,
            EppLicenseNumber = eppLicenseNumber,
            Groups = groups,
        };

        public void Dispose()
        {
            Log.Dispose();
            Cache.Dispose();
            Database.Dispose();
        }
    }
}
