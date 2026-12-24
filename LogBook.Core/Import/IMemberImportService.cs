#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Import
{
    /// <summary>
    /// The source-independent pipeline: fetch, match against Rowers, build a plan, apply the plan.
    /// </summary>
    public interface IMemberImportService
    {
        /// <summary>Fetches from the active source and compares with the database. Writes nothing.</summary>
        Task<ImportPlan> PreviewAsync(ImportRequest request, CancellationToken cancellationToken);

        /// <summary>Applies a plan from <see cref="PreviewAsync"/> in one transaction. Never throws for a failed import; see <see cref="ImportResult.Failed"/>.</summary>
        Task<ImportResult> ApplyAsync(ImportPlan plan, ImportApplyOptions options, CancellationToken cancellationToken);
    }

    public enum ImportChangeKind
    {
        Create,
        Update,
        Resign,
        Unchanged,
        Skipped,
    }

    /// <summary>One Rowers property that will change. Before/After are display strings (dates as yyyy-MM-dd, enums by name).</summary>
    public sealed record ImportFieldChange(string Field, string? Before, string? After);

    /// <summary>A Permissions row to add (<paramref name="Add"/> true) or remove.</summary>
    public sealed record ImportPermissionChange(long PermissionTypeId, string Name, bool Add);

    public sealed record ImportChange(
        /// <summary>Stable across preview and apply: the external id, or "resign:{MemberNumber}" for members missing from the source.</summary>
        string Key,
        ImportChangeKind Kind,
        /// <summary>The existing MemberNumber, or the number a Create will get.</summary>
        long? MemberNumber,
        string DisplayName,
        IReadOnlyList<ImportFieldChange> Fields,
        IReadOnlyList<ImportPermissionChange> Permissions,
        /// <summary>Why the row was skipped: comma-separated codes from <see cref="ImportReasons"/> or Validation.MemberValidation.</summary>
        string? Reason,
        /// <summary>The source data, kept so Apply can write without fetching again. Null for Resign.</summary>
        ImportedMember? Incoming,
        /// <summary>Rowers.UpdatedAt when the plan was built; Apply refuses to overwrite a row edited since.</summary>
        DateTime? ExistingUpdatedAt);

    public sealed record ImportPlan(
        string SourceName,
        DateTime FetchedAt,
        IReadOnlyList<ImportChange> Changes,
        IReadOnlyList<ImportWarning> Warnings)
    {
        public int Count(ImportChangeKind kind)
        {
            var n = 0;
            foreach (var change in Changes)
            {
                if (change.Kind == kind) n++;
            }
            return n;
        }

        /// <summary>True when applying the plan would write something.</summary>
        public bool HasWork
        {
            get
            {
                foreach (var change in Changes)
                {
                    if (IsWrite(change.Kind)) return true;
                }
                return false;
            }
        }

        public static bool IsWrite(ImportChangeKind kind) =>
            kind is ImportChangeKind.Create or ImportChangeKind.Update or ImportChangeKind.Resign;
    }

    /// <param name="ExcludedKeys">Keys of changes the administrator unticked in the preview.</param>
    /// <param name="PerformedByMemberNumber">The administrator, for the log.</param>
    public sealed record ImportApplyOptions(IReadOnlySet<string> ExcludedKeys, long? PerformedByMemberNumber);

    public sealed class ImportResult
    {
        public int Created { get; set; }
        public int Updated { get; set; }
        public int Resigned { get; set; }
        public int PermissionsAdded { get; set; }
        public int PermissionsRemoved { get; set; }

        /// <summary>Rows that could not be applied (e.g. edited since the preview). The rest of the plan was still applied.</summary>
        public List<string> Errors { get; } = new();

        /// <summary>Another import holds the lock; nothing was done.</summary>
        public bool Busy { get; set; }

        /// <summary>The transaction was rolled back; Errors holds the cause and the counts are zero.</summary>
        public bool Failed { get; set; }
    }

    /// <summary>Reason codes for skipped rows. The admin page localises them with the resource key "ImportReason_{code}".</summary>
    public static class ImportReasons
    {
        public const string Protected = "Protected";
        public const string MissingExternalId = "MissingExternalId";
        public const string DuplicateExternalId = "DuplicateExternalId";
        public const string DuplicateMemberNumber = "DuplicateMemberNumber";
        public const string AlreadyResigned = "AlreadyResigned";
    }
}
