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
using LogBook.Core.Validation;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Import
{
    /// <summary>
    /// The source-independent part of the member import. See Docs/Import_architecture.md, sections 5 and 6:
    /// match by external id then member number, write only the import-owned columns, never delete.
    /// </summary>
    public sealed class MemberImportService : IMemberImportService
    {
        /// <summary>Cache keys MembersController uses for the member lists; evicted after a successful apply.</summary>
        private static readonly string[] MemberListCacheKeys = { "Medlemmerklient", "Medlemmeradmin" };

        /// <summary>
        /// Danish field names for the log text ("Import fra Conventus: Mail, Foedselsdag"). The field ids are the
        /// English Rowers property names; the log keeps the names it used before the columns were renamed.
        /// </summary>
        private static readonly Dictionary<string, string> LogFieldNames = new()
        {
            [nameof(Rowers.FirstName)] = "Fornavn",
            [nameof(Rowers.LastName)] = "Efternavn",
            [nameof(Rowers.Email)] = "Mail",
            [nameof(Rowers.BirthDate)] = "Foedselsdag",
            [nameof(Rowers.MemberStatus)] = "MedlemsStatus",
            [nameof(Rowers.EppLicenseNumber)] = "EPPLicensNummer",
            [nameof(Rowers.ExternalSource)] = "EksternKilde",
            [nameof(Rowers.ExternalId)] = "EksterntID",
        };

        private readonly IMemberImportSource _source;
        private readonly LogBookContext _db;
        private readonly ImportOptions _options;
        private readonly HashSet<long> _protectedNumbers;
        private readonly ImportLock _lock;
        private readonly IMemoryCache _cache;
        private readonly ILogger<MemberImportService> _logger;

        /// <summary>What happened to each member, logged once the transaction is committed: a rollback undoes it all.</summary>
        private readonly List<(LogStatusKoder Code, long MemberNumber, string Description)> _memberEvents = new();

        public MemberImportService(
            IMemberImportSource source,
            LogBookContext db,
            IOptions<ImportOptions> options,
            ImportLock importLock,
            IMemoryCache cache,
            ILogger<MemberImportService> logger)
        {
            _source = source;
            _db = db;
            _options = options.Value;
            _protectedNumbers = new HashSet<long>(_options.ProtectedMemberNumbers);
            _lock = importLock;
            _cache = cache;
            _logger = logger;
        }

        // Preview ---------------------------------------------------------------------------------------

        public async Task<ImportPlan> PreviewAsync(ImportRequest request, CancellationToken cancellationToken)
        {
            var batch = await _source.FetchAsync(request, cancellationToken);
            var capabilities = _source.Capabilities;

            var existing = await _db.Rowers.AsNoTracking().Include(m => m.Permissions).ToListAsync(cancellationToken);
            var groupMap = new PermissionGroupMap(await _db.PermissionTypes.AsNoTracking().ToListAsync(cancellationToken));

            var byExternalId = new Dictionary<string, Rowers>(StringComparer.Ordinal);
            foreach (var member in existing)
            {
                if (member.ExternalSource == _source.Name && !string.IsNullOrEmpty(member.ExternalId))
                    byExternalId.TryAdd(member.ExternalId, member);
            }
            var byNumber = existing.ToDictionary(m => m.MemberNumber);

            var duplicateIds = Duplicates(batch.Members.Select(m => m.ExternalId), StringComparer.Ordinal);
            var duplicateNumbers = Duplicates(
                batch.Members.Where(m => m.MemberNumber is not null).Select(m => m.MemberNumber!.Value),
                EqualityComparer<long>.Default);

            var changes = new List<ImportChange>(batch.Members.Count);
            var matched = new HashSet<long>();
            var usedNumbers = new HashSet<long>(byNumber.Keys);
            var nextNumber = (usedNumbers.Count == 0 ? 0 : usedNumbers.Max()) + 1;

            foreach (var incoming in batch.Members)
            {
                if (string.IsNullOrWhiteSpace(incoming.ExternalId))
                {
                    changes.Add(Skipped(incoming, null, ImportReasons.MissingExternalId));
                    continue;
                }
                if (duplicateIds.Contains(incoming.ExternalId))
                {
                    changes.Add(Skipped(incoming, incoming.MemberNumber, ImportReasons.DuplicateExternalId));
                    continue;
                }
                if (incoming.MemberNumber is { } incomingNumber && duplicateNumbers.Contains(incomingNumber))
                {
                    changes.Add(Skipped(incoming, incomingNumber, ImportReasons.DuplicateMemberNumber));
                    continue;
                }
                if (incoming.MemberNumber is { } protectedNumber && IsProtected(protectedNumber))
                {
                    changes.Add(Skipped(incoming, protectedNumber, ImportReasons.Protected));
                    continue;
                }

                var errors = MemberValidation.Validate(incoming.FirstName, incoming.LastName, incoming.Mail, null, incoming.EppLicenseNumber);
                if (errors.Count > 0)
                {
                    changes.Add(Skipped(incoming, incoming.MemberNumber, string.Join(", ", errors.Select(e => e.Code))));
                    continue;
                }

                if (!byExternalId.TryGetValue(incoming.ExternalId, out var current) && incoming.MemberNumber is { } number)
                    byNumber.TryGetValue(number, out current);

                if (current is not null)
                {
                    if (IsProtected(current.MemberNumber))
                    {
                        changes.Add(Skipped(incoming, current.MemberNumber, ImportReasons.Protected));
                        continue;
                    }
                    if (!matched.Add(current.MemberNumber))
                    {
                        // Two source rows map to the same LogBook member (e.g. one by external id, one by number).
                        changes.Add(Skipped(incoming, current.MemberNumber, ImportReasons.DuplicateMemberNumber));
                        continue;
                    }

                    var fields = ApplyFields(current, incoming, capabilities, apply: false);
                    var permissions = PermissionChanges(current, incoming, capabilities, groupMap);
                    var kind = fields.Count == 0 && permissions.Count == 0 ? ImportChangeKind.Unchanged : ImportChangeKind.Update;
                    changes.Add(new ImportChange(incoming.ExternalId, kind, current.MemberNumber, incoming.DisplayName,
                        fields, permissions, null, incoming, current.UpdatedAt));
                }
                else
                {
                    if (incoming.Status == MedlemsStatus.Udmeldt)
                    {
                        // Someone the source already lists as resigned and LogBook has never seen: nothing to create.
                        changes.Add(Skipped(incoming, incoming.MemberNumber, ImportReasons.AlreadyResigned));
                        continue;
                    }

                    long newNumber;
                    if (incoming.MemberNumber is { } wanted && wanted > 0 && usedNumbers.Add(wanted))
                    {
                        newNumber = wanted;
                    }
                    else
                    {
                        while (!usedNumbers.Add(nextNumber)) nextNumber++;
                        newNumber = nextNumber;
                    }

                    var template = NewMember(newNumber, incoming.ExternalId);
                    var fields = ApplyFields(template, incoming, capabilities, apply: true);
                    var permissions = PermissionChanges(template, incoming, capabilities, groupMap);
                    changes.Add(new ImportChange(incoming.ExternalId, ImportChangeKind.Create, newNumber, incoming.DisplayName,
                        fields, permissions, null, incoming, null));
                }
            }

            if (_options.MarkMissingAsResigned)
            {
                foreach (var member in existing)
                {
                    if (member.ExternalSource != _source.Name || matched.Contains(member.MemberNumber) || IsProtected(member.MemberNumber)) continue;
                    if (member.MemberStatus is not (MedlemsStatus.Medlem or MedlemsStatus.Passiv)) continue;

                    changes.Add(new ImportChange(ResignKey(member.MemberNumber), ImportChangeKind.Resign, member.MemberNumber, DisplayName(member),
                        new[] { new ImportFieldChange(nameof(Rowers.MemberStatus), member.MemberStatus.ToString(), MedlemsStatus.Udmeldt.ToString()) },
                        Array.Empty<ImportPermissionChange>(), null, null, member.UpdatedAt));
                }
            }

            var ordered = changes
                .OrderBy(c => Order(c.Kind))
                .ThenBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            var plan = new ImportPlan(_source.Name, batch.FetchedAt, ordered, batch.Warnings);
            _logger.LogInformation("Member import preview from {Source}: {Members} members, {Create} create, {Update} update, {Resign} resign, {Skipped} skipped",
                _source.Name, batch.Members.Count, plan.Count(ImportChangeKind.Create), plan.Count(ImportChangeKind.Update),
                plan.Count(ImportChangeKind.Resign), plan.Count(ImportChangeKind.Skipped));
            return plan;
        }

        // Apply -----------------------------------------------------------------------------------------

        public async Task<ImportResult> ApplyAsync(ImportPlan plan, ImportApplyOptions options, CancellationToken cancellationToken)
        {
            var result = new ImportResult();
            if (!_lock.TryEnter())
            {
                result.Busy = true;
                return result;
            }

            try
            {
                var now = DateTime.Now;
                var capabilities = _source.Capabilities;

                _memberEvents.Clear();
                _logger.LogInformation(LogStatusKoder.MedlemsImportStartet.ToEventId(), "Import fra {Source} startet af {ActingMemberNumber}", plan.SourceName, options.PerformedByMemberNumber);

                await using (var transaction = await _db.Database.BeginTransactionAsync(cancellationToken))
                {
                    foreach (var change in plan.Changes)
                    {
                        if (!ImportPlan.IsWrite(change.Kind) || options.ExcludedKeys.Contains(change.Key)) continue;

                        switch (change.Kind)
                        {
                            case ImportChangeKind.Create:
                                await CreateAsync(change, capabilities, now, result, cancellationToken);
                                break;
                            case ImportChangeKind.Update:
                                await UpdateAsync(change, capabilities, now, result, cancellationToken);
                                break;
                            case ImportChangeKind.Resign:
                                await ResignAsync(change, now, result, cancellationToken);
                                break;
                        }
                    }

                    await _db.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }

                foreach (var key in MemberListCacheKeys) _cache.Remove(key);

                foreach (var (code, memberNumber, description) in _memberEvents)
                {
                    _logger.LogInformation(code.ToEventId(), "Import fra {Source}: {MemberNumber} {Description}", plan.SourceName, memberNumber, description);
                }
                _logger.LogInformation(LogStatusKoder.MedlemsImportAfsluttet.ToEventId(),
                    "Import fra {Source} afsluttet: {Created} oprettet, {Updated} opdateret, {Resigned} udmeldt, {PermissionsAdded} tilladelser tilføjet, {PermissionsRemoved} fjernet, {Errors} fejl",
                    plan.SourceName, result.Created, result.Updated, result.Resigned, result.PermissionsAdded, result.PermissionsRemoved, result.Errors.Count);
                return result;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(LogStatusKoder.MedlemsImportFejlede.ToEventId(), ex, "Import fra {Source} fejlede og blev rullet tilbage", plan.SourceName);
                _db.ChangeTracker.Clear();

                var failed = new ImportResult { Failed = true };
                failed.Errors.Add(ex.GetBaseException().Message);
                return failed;
            }
            finally
            {
                _lock.Exit();
            }
        }

        private async Task CreateAsync(ImportChange change, ImportSourceCapabilities capabilities, DateTime now, ImportResult result, CancellationToken cancellationToken)
        {
            var incoming = change.Incoming!;
            var number = change.MemberNumber!.Value;

            if (await _db.Rowers.AnyAsync(m => m.MemberNumber == number, cancellationToken))
            {
                result.Errors.Add($"{number} {change.DisplayName}: medlemsnummeret er taget i brug siden forhåndsvisningen");
                return;
            }

            var member = NewMember(number, incoming.ExternalId);
            member.CreatedAt = member.UpdatedAt = now;
            ApplyFields(member, incoming, capabilities, apply: true);

            foreach (var permission in change.Permissions)
            {
                if (!permission.Add) continue;
                member.Permissions.Add(new Permissions { PermissionTypeId = permission.PermissionTypeId, MemberNumber = number, CreatedAt = now });
                result.PermissionsAdded++;
            }

            _db.Rowers.Add(member);
            result.Created++;
            _memberEvents.Add((LogStatusKoder.NytMedlem, number, "oprettet"));
        }

        private async Task UpdateAsync(ImportChange change, ImportSourceCapabilities capabilities, DateTime now, ImportResult result, CancellationToken cancellationToken)
        {
            var incoming = change.Incoming!;
            var number = change.MemberNumber!.Value;

            var member = await _db.Rowers.Include(m => m.Permissions).FirstOrDefaultAsync(m => m.MemberNumber == number, cancellationToken);
            if (member is null)
            {
                result.Errors.Add($"{number} {change.DisplayName}: medlemmet findes ikke længere");
                return;
            }
            if (change.ExistingUpdatedAt is { } seen && member.UpdatedAt != seen)
            {
                result.Errors.Add($"{number} {change.DisplayName}: medlemmet er ændret siden forhåndsvisningen og blev sprunget over");
                return;
            }

            var fields = ApplyFields(member, incoming, capabilities, apply: true);
            var permissionChanges = 0;
            foreach (var permission in change.Permissions)
            {
                if (permission.Add)
                {
                    if (member.Permissions.Any(t => t.PermissionTypeId == permission.PermissionTypeId)) continue;
                    member.Permissions.Add(new Permissions { PermissionTypeId = permission.PermissionTypeId, MemberNumber = number, CreatedAt = now });
                    result.PermissionsAdded++;
                    permissionChanges++;
                }
                else
                {
                    var row = member.Permissions.FirstOrDefault(t => t.PermissionTypeId == permission.PermissionTypeId);
                    if (row is null) continue;
                    _db.Permissions.Remove(row);
                    result.PermissionsRemoved++;
                    permissionChanges++;
                }
            }

            if (fields.Count == 0 && permissionChanges == 0) return;

            member.UpdatedAt = now;
            result.Updated++;

            var description = string.Join(", ", fields.Select(f => LogFieldNames.GetValueOrDefault(f.Field, f.Field)));
            if (permissionChanges > 0) description += (description.Length > 0 ? "; " : string.Empty) + permissionChanges + " tilladelser";
            var statusChanged = fields.Any(f => f.Field == nameof(Rowers.MemberStatus));
            _memberEvents.Add((statusChanged ? LogStatusKoder.StatusSkift : LogStatusKoder.DataRedigeret, number, "opdateret: " + description));
        }

        private async Task ResignAsync(ImportChange change, DateTime now, ImportResult result, CancellationToken cancellationToken)
        {
            var number = change.MemberNumber!.Value;

            var member = await _db.Rowers.FirstOrDefaultAsync(m => m.MemberNumber == number, cancellationToken);
            if (member is null)
            {
                result.Errors.Add($"{number} {change.DisplayName}: medlemmet findes ikke længere");
                return;
            }
            if (change.ExistingUpdatedAt is { } seen && member.UpdatedAt != seen)
            {
                result.Errors.Add($"{number} {change.DisplayName}: medlemmet er ændret siden forhåndsvisningen og blev sprunget over");
                return;
            }
            if (member.MemberStatus == MedlemsStatus.Udmeldt) return;

            member.MemberStatus = MedlemsStatus.Udmeldt;
            member.UpdatedAt = now;
            result.Resigned++;
            _memberEvents.Add((LogStatusKoder.StatusSkift, number, "udmeldt, findes ikke længere i kilden"));
        }

        // Rules shared by preview and apply --------------------------------------------------------------

        /// <summary>
        /// Compares the import-owned columns with the incoming member and returns what differs.
        /// With <paramref name="apply"/> the differences are also written to <paramref name="target"/>,
        /// so preview and apply cannot drift apart.
        /// </summary>
        private IReadOnlyList<ImportFieldChange> ApplyFields(Rowers target, ImportedMember incoming, ImportSourceCapabilities capabilities, bool apply)
        {
            var changes = new List<ImportFieldChange>();

            Text(changes, nameof(Rowers.FirstName), target.FirstName, incoming.FirstName.Trim(), v => target.FirstName = v ?? string.Empty, apply);
            Text(changes, nameof(Rowers.LastName), target.LastName, incoming.LastName.Trim(), v => target.LastName = v ?? string.Empty, apply);
            Text(changes, nameof(Rowers.Email), target.Email, NormalizeMail(incoming.Mail), v => target.Email = v, apply);
            Date(changes, nameof(Rowers.BirthDate), target.BirthDate, incoming.Birthday, v => target.BirthDate = v, apply);

            if (capabilities.HasFlag(ImportSourceCapabilities.ProvidesStatus) && target.MemberStatus != incoming.Status)
            {
                changes.Add(new ImportFieldChange(nameof(Rowers.MemberStatus), target.MemberStatus.ToString(), incoming.Status.ToString()));
                if (apply) target.MemberStatus = incoming.Status;
            }

            // The licence number is only written when the source has one; a missing value never clears it.
            if (!string.IsNullOrWhiteSpace(incoming.EppLicenseNumber))
                Text(changes, nameof(Rowers.EppLicenseNumber), target.EppLicenseNumber, incoming.EppLicenseNumber.Trim(), v => target.EppLicenseNumber = v, apply);

            Text(changes, nameof(Rowers.ExternalSource), target.ExternalSource, _source.Name, v => target.ExternalSource = v, apply);
            Text(changes, nameof(Rowers.ExternalId), target.ExternalId, incoming.ExternalId, v => target.ExternalId = v, apply);

            return changes;
        }

        private IReadOnlyList<ImportPermissionChange> PermissionChanges(Rowers current, ImportedMember incoming, ImportSourceCapabilities capabilities, PermissionGroupMap groupMap)
        {
            if (!capabilities.HasFlag(ImportSourceCapabilities.ProvidesGroups) || groupMap.IsEmpty)
                return Array.Empty<ImportPermissionChange>();

            var has = new HashSet<long>(current.Permissions.Select(t => t.PermissionTypeId));
            var wanted = new HashSet<long>();
            foreach (var group in incoming.Groups)
            {
                if (groupMap.TryGetType(group, out var typeId)) wanted.Add(typeId);
            }

            var changes = new List<ImportPermissionChange>();
            foreach (var typeId in wanted)
            {
                if (!has.Contains(typeId)) changes.Add(new ImportPermissionChange(typeId, groupMap.Name(typeId), true));
            }

            if (_options.PermissionMode == ImportPermissionMode.Mirror)
            {
                foreach (var typeId in has)
                {
                    if (groupMap.HasGroup(typeId) && !wanted.Contains(typeId))
                        changes.Add(new ImportPermissionChange(typeId, groupMap.Name(typeId), false));
                }
            }

            return changes;
        }

        private Rowers NewMember(long number, string externalId) => new()
        {
            MemberNumber = number,
            MemberStatus = MedlemsStatus.Medlem,
            PrivacyLevel = PrivatlivsNiveau.SkjulAlt,
            EmailOptInLevel = 1,
            ExternalSource = _source.Name,
            ExternalId = externalId,
        };

        private bool IsProtected(long memberNumber) => memberNumber <= 0 || _protectedNumbers.Contains(memberNumber);

        private static ImportChange Skipped(ImportedMember incoming, long? memberNumber, string reason) =>
            new(string.IsNullOrEmpty(incoming.ExternalId) ? "skip:" + Guid.NewGuid().ToString("N") : incoming.ExternalId,
                ImportChangeKind.Skipped, memberNumber, incoming.DisplayName,
                Array.Empty<ImportFieldChange>(), Array.Empty<ImportPermissionChange>(), reason, incoming, null);

        private static string ResignKey(long memberNumber) => "resign:" + memberNumber.ToString(CultureInfo.InvariantCulture);

        private static string DisplayName(Rowers member) => $"{member.FirstName} {member.LastName}".Trim();

        private static string? NormalizeMail(string? mail) =>
            string.IsNullOrWhiteSpace(mail) ? null : mail.Trim().ToLowerInvariant();

        private static int Order(ImportChangeKind kind) => kind switch
        {
            ImportChangeKind.Create => 0,
            ImportChangeKind.Update => 1,
            ImportChangeKind.Resign => 2,
            ImportChangeKind.Skipped => 3,
            _ => 4,
        };

        private static HashSet<T> Duplicates<T>(IEnumerable<T> values, IEqualityComparer<T> comparer) where T : notnull
        {
            var seen = new HashSet<T>(comparer);
            var duplicates = new HashSet<T>(comparer);
            foreach (var value in values)
            {
                if (!seen.Add(value)) duplicates.Add(value);
            }
            return duplicates;
        }

        private static void Text(List<ImportFieldChange> changes, string field, string? before, string? after, Action<string?> set, bool apply)
        {
            if (string.Equals(before ?? string.Empty, after ?? string.Empty, StringComparison.Ordinal)) return;
            changes.Add(new ImportFieldChange(field, before, after));
            if (apply) set(after);
        }

        private static void Date(List<ImportFieldChange> changes, string field, DateTime? before, DateTime? after, Action<DateTime?> set, bool apply)
        {
            var b = before?.Date;
            var a = after?.Date;
            if (b == a) return;
            changes.Add(new ImportFieldChange(field,
                b?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                a?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            if (apply) set(a);
        }

        /// <summary>PermissionTypes indexed by their external group key (the ExternalGroup column).</summary>
        private sealed class PermissionGroupMap
        {
            private readonly Dictionary<string, long> _typeByGroup = new(StringComparer.Ordinal);
            private readonly Dictionary<long, string> _names = new();
            private readonly HashSet<long> _withGroup = new();

            public PermissionGroupMap(IEnumerable<PermissionTypes> types)
            {
                foreach (var type in types)
                {
                    _names[type.PermissionTypeId] = type.Name ?? type.PermissionTypeId.ToString(CultureInfo.InvariantCulture);
                    var key = type.ExternalGroup?.Trim();
                    if (string.IsNullOrEmpty(key)) continue;
                    if (_typeByGroup.TryAdd(key, type.PermissionTypeId)) _withGroup.Add(type.PermissionTypeId);
                }
            }

            public bool IsEmpty => _typeByGroup.Count == 0;

            public bool TryGetType(string group, out long typeId) => _typeByGroup.TryGetValue(group.Trim(), out typeId);

            public bool HasGroup(long typeId) => _withGroup.Contains(typeId);

            public string Name(long typeId) => _names.TryGetValue(typeId, out var name) ? name : typeId.ToString(CultureInfo.InvariantCulture);
        }
    }
}
