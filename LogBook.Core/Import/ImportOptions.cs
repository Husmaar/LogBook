#nullable enable
using System;

namespace LogBook.Core.Import
{
    /// <summary>The "Import" section of appsettings.json.</summary>
    public sealed class ImportOptions
    {
        public const string SectionName = "Import";

        /// <summary>Which adapter is active: "Conventus" or "None" (empty). See ServiceCollectionExtensions.AddMemberImport.</summary>
        public string? Source { get; set; }
        /// <summary>Members created by this source that are no longer in the source become Udmeldt.</summary>
        public bool MarkMissingAsResigned { get; set; } = true;

        public ImportPermissionMode PermissionMode { get; set; } = ImportPermissionMode.AddOnly;

        /// <summary>
        /// Member numbers the import never creates, updates or resigns, e.g. the club itself (985814) that owns the club boats.
        /// Numbers &lt;= 0 (the guest placeholders) are always protected.
        /// </summary>
        public long[] ProtectedMemberNumbers { get; set; } = Array.Empty<long>();
    }

    public enum ImportPermissionMode
    {
        /// <summary>Only add permissions the source grants. Safe when instructors grant permissions in LogBook first.</summary>
        AddOnly,

        /// <summary>Also remove permissions whose type has an external group key when the member is no longer in that group.</summary>
        Mirror,
    }
}
