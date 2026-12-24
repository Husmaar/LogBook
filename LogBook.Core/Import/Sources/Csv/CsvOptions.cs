#nullable enable
using System.Collections.Generic;

using LogBook.Core.Enums;

namespace LogBook.Core.Import.Sources.Csv
{
    /// <summary>The "Import:Csv" section of appsettings.json: how an uploaded CSV export is read.</summary>
    public sealed class CsvOptions
    {
        public const string SectionName = "Csv";

        /// <summary>Field separator, one character. "\t" (or "tab") selects a tab.</summary>
        public string Delimiter { get; set; } = ";";

        /// <summary>
        /// Birthday format tried before the built-in ones (yyyy-MM-dd, dd-MM-yyyy, dd.MM.yyyy, dd/MM/yyyy and their
        /// single-digit variants). A .NET custom format string such as "ddMMyyyy".
        /// </summary>
        public string? DateFormat { get; set; }

        /// <summary>Header names in the file for each <see cref="ImportedMember"/> field. Compared ignoring case.</summary>
        public CsvColumns Columns { get; set; } = new();

        /// <summary>
        /// Status column value to <see cref="MedlemsStatus"/>, e.g. "Aktiv" to Medlem. Compared ignoring case.
        /// A value that is neither listed here nor a MedlemsStatus name becomes Ukendt with a warning.
        /// </summary>
        public Dictionary<string, MedlemsStatus> StatusValues { get; set; } = new();
    }

    /// <summary>
    /// Column names in the uploaded file. ExternalId, FirstName and LastName must be set; an empty name for one of
    /// the others means the file has no such column (the source then does not provide that field).
    /// </summary>
    public sealed class CsvColumns
    {
        public string? ExternalId { get; set; } = "Medlemsnr";
        public string? MemberNumber { get; set; } = "Medlemsnr";
        public string? FirstName { get; set; } = "Fornavn";
        public string? LastName { get; set; } = "Efternavn";
        public string? Mail { get; set; } = "Mail";
        public string? Birthday { get; set; } = "Foedselsdag";
        public string? Status { get; set; } = "Status";
        public string? Groups { get; set; } = "Grupper";
        public string? EppLicenseNumber { get; set; } = "EPPLicensNummer";
    }
}
