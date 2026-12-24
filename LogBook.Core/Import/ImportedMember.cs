#nullable enable
using System;
using System.Collections.Generic;

using LogBook.Core.Enums;

namespace LogBook.Core.Import
{
    /// <summary>
    /// A member as delivered by an import source, independent of the source's own format.
    /// Holds only what LogBook stores; everything else is dropped in the adapter.
    /// </summary>
    public sealed record ImportedMember
    {
        /// <summary>Stable identifier in the source system. Never shown to members.</summary>
        public required string ExternalId { get; init; }

        /// <summary>The member number members know and type in the logbook. Becomes MemberNumber when present and free.</summary>
        public long? MemberNumber { get; init; }

        public required string FirstName { get; init; }
        public required string LastName { get; init; }
        public string? Mail { get; init; }
        public DateTime? Birthday { get; init; }
        public MedlemsStatus Status { get; init; } = MedlemsStatus.Medlem;
        public string? EppLicenseNumber { get; init; }

        /// <summary>Group keys in the source (ids or names). Matched against PermissionTypes.ConventusGruppe.</summary>
        public IReadOnlyCollection<string> Groups { get; init; } = Array.Empty<string>();

        public string DisplayName => $"{FirstName} {LastName}".Trim();
    }

    /// <summary>Something the adapter noticed but did not stop on, e.g. a row it had to skip.</summary>
    public sealed record ImportWarning(string? ExternalId, string Message);

    /// <summary>Everything one fetch from the source produced.</summary>
    public sealed record ImportBatch(
        string SourceName,
        DateTime FetchedAt,
        IReadOnlyList<ImportedMember> Members,
        IReadOnlyList<ImportWarning> Warnings);
}
