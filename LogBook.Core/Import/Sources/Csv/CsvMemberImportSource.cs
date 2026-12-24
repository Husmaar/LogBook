#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Enums;

using Microsoft.Extensions.Options;

namespace LogBook.Core.Import.Sources.Csv
{
    /// <summary>
    /// Reads a CSV export uploaded on the import page (Docs/Import_architecture.md, section 9.2). The first row is a
    /// header; the columns named in <see cref="CsvOptions.Columns"/> are mapped to <see cref="ImportedMember"/> and
    /// every other column is ignored. The bytes are decoded as UTF-8 when the file has a byte order mark or is valid
    /// UTF-8 throughout, otherwise as Windows-1252, which is what Danish Excel writes.
    /// Rows are never dropped here: a missing id or name is left to the validation in the pipeline, so the
    /// administrator sees the row as Skipped with a reason instead of losing it silently.
    /// </summary>
    public sealed class CsvMemberImportSource : IMemberImportSource
    {
        public const string SourceName = "CSV";

        /// <summary>Tried in order after <see cref="CsvOptions.DateFormat"/>.</summary>
        private static readonly string[] DefaultDateFormats =
        {
            "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy", "dd/MM/yyyy", "d-M-yyyy", "d.M.yyyy", "d/M/yyyy",
            "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss",
        };

        /// <summary>The MedlemsStatus names are accepted as status values after the configured dictionary.</summary>
        private static readonly Dictionary<string, MedlemsStatus> StatusNames =
            Enum.GetValues<MedlemsStatus>().ToDictionary(s => s.ToString(), s => s, StringComparer.OrdinalIgnoreCase);

        private static readonly char[] GroupSeparators = { '|', ',' };

        private readonly CsvOptions _options;
        private readonly Dictionary<string, MedlemsStatus> _statusValues;

        static CsvMemberImportSource()
        {
            // Windows-1252 is not enabled by default on .NET; the provider ships in the shared framework.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public CsvMemberImportSource(IOptions<CsvOptions> options)
        {
            _options = options.Value;
            _statusValues = new Dictionary<string, MedlemsStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (var (value, status) in _options.StatusValues)
            {
                var key = value.Trim();
                if (key.Length > 0) _statusValues.TryAdd(key, status);
            }
        }

        public string Name => SourceName;

        /// <summary>Groups and status are only delivered when Import:Csv:Columns names a column for them.</summary>
        public ImportSourceCapabilities Capabilities
        {
            get
            {
                var capabilities = ImportSourceCapabilities.NeedsUpload;
                if (!string.IsNullOrWhiteSpace(_options.Columns.Groups)) capabilities |= ImportSourceCapabilities.ProvidesGroups;
                if (!string.IsNullOrWhiteSpace(_options.Columns.Status)) capabilities |= ImportSourceCapabilities.ProvidesStatus;
                return capabilities;
            }
        }

        public async Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken)
        {
            if (request.UploadedFile is null)
                throw new ImportSourceException("No file was uploaded. Choose the CSV export from the member system.");

            var delimiter = ParseDelimiter(_options.Delimiter);
            var columns = _options.Columns;
            if (string.IsNullOrWhiteSpace(columns.ExternalId) || string.IsNullOrWhiteSpace(columns.FirstName) || string.IsNullOrWhiteSpace(columns.LastName))
                throw new ImportSourceException("Import:Csv:Columns must name the ExternalId, FirstName and LastName columns.");

            byte[] bytes;
            using (var buffer = new MemoryStream())
            {
                await request.UploadedFile.CopyToAsync(buffer, cancellationToken);
                bytes = buffer.ToArray();
            }
            var fetchedAt = DateTime.Now;

            var rows = Parse(Decode(bytes), delimiter);
            var headerRow = rows.FindIndex(row => !row.All(string.IsNullOrWhiteSpace));
            if (headerRow < 0)
                throw new ImportSourceException("The file is empty.");

            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < rows[headerRow].Length; i++)
            {
                var name = rows[headerRow][i].Trim();
                if (name.Length > 0) header.TryAdd(name, i);
            }

            var missing = new List<string>();
            var externalId = Column(header, columns.ExternalId, missing);
            var memberNumber = Column(header, columns.MemberNumber, missing);
            var firstName = Column(header, columns.FirstName, missing);
            var lastName = Column(header, columns.LastName, missing);
            var mail = Column(header, columns.Mail, missing);
            var birthday = Column(header, columns.Birthday, missing);
            var status = Column(header, columns.Status, missing);
            var groups = Column(header, columns.Groups, missing);
            var epp = Column(header, columns.EppLicenseNumber, missing);
            if (missing.Count > 0)
            {
                throw new ImportSourceException(
                    $"The file has no column named {Quote(missing)}. Columns found: {Quote(header.Keys)}. " +
                    $"Check Import:Csv:Columns and that the file is separated by {Quote(delimiter.ToString())} (Import:Csv:Delimiter).");
            }

            var dateFormats = string.IsNullOrWhiteSpace(_options.DateFormat)
                ? DefaultDateFormats
                : new[] { _options.DateFormat.Trim() }.Concat(DefaultDateFormats).ToArray();

            var members = new List<ImportedMember>(Math.Max(0, rows.Count - headerRow - 1));
            var warnings = new List<ImportWarning>();

            for (var r = headerRow + 1; r < rows.Count; r++)
            {
                var row = rows[r];
                if (row.All(string.IsNullOrWhiteSpace)) continue;

                var id = Cell(row, externalId);
                var first = Cell(row, firstName);
                var last = Cell(row, lastName);
                var name = $"{first} {last}".Trim();
                var where = "række " + (r + 1).ToString(CultureInfo.InvariantCulture) + (name.Length > 0 ? " (" + name + ")" : string.Empty);

                long? number = null;
                var numberText = Cell(row, memberNumber);
                if (numberText.Length > 0)
                {
                    if (long.TryParse(numberText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                        number = parsed;
                    else
                        warnings.Add(new ImportWarning(id, $"Ugyldigt medlemsnummer {Quote(numberText)} i {where}"));
                }

                DateTime? birth = null;
                var birthText = Cell(row, birthday);
                if (birthText.Length > 0)
                {
                    if (DateTime.TryParseExact(birthText, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                        birth = date.Date;
                    else
                        warnings.Add(new ImportWarning(id, $"Ugyldig fødselsdag {Quote(birthText)} i {where}"));
                }

                var memberStatus = MedlemsStatus.Medlem;
                if (status is not null)
                {
                    var statusText = Cell(row, status);
                    if (!_statusValues.TryGetValue(statusText, out memberStatus) && !StatusNames.TryGetValue(statusText, out memberStatus))
                    {
                        memberStatus = MedlemsStatus.Ukendt;
                        warnings.Add(new ImportWarning(id, $"Ukendt status {Quote(statusText)} i {where}; sat til Ukendt"));
                    }
                }

                var mailText = Cell(row, mail);
                var eppText = Cell(row, epp);

                members.Add(new ImportedMember
                {
                    ExternalId = id,
                    MemberNumber = number,
                    FirstName = first,
                    LastName = last,
                    Mail = mailText.Length > 0 ? mailText.ToLowerInvariant() : null,
                    Birthday = birth,
                    Status = memberStatus,
                    EppLicenseNumber = eppText.Length > 0 ? eppText : null,
                    Groups = Groups(Cell(row, groups)),
                });
            }

            return new ImportBatch(SourceName, fetchedAt, members, warnings);
        }

        // Decoding and parsing ----------------------------------------------------------------------------

        /// <summary>UTF-8 or UTF-16 by byte order mark, otherwise UTF-8 when every byte sequence is valid, otherwise Windows-1252.</summary>
        private static string Decode(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

            try
            {
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(1252).GetString(bytes);
            }
        }

        /// <summary>
        /// Splits the text into rows and fields: the delimiter separates fields, a field may be wrapped in double quotes
        /// to contain the delimiter, quotes (doubled) or line breaks, and rows end with CRLF or LF.
        /// </summary>
        private static List<string[]> Parse(string text, char delimiter)
        {
            var rows = new List<string[]>();
            var row = new List<string>();
            var field = new StringBuilder();
            var quoted = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted)
                {
                    if (c != '"')
                    {
                        field.Append(c);
                    }
                    else if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                    continue;
                }

                if (c == '"' && field.Length == 0)
                {
                    quoted = true;
                }
                else if (c == delimiter)
                {
                    row.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row.ToArray());
                    row.Clear();
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                }
                else
                {
                    field.Append(c);
                }
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                rows.Add(row.ToArray());
            }

            return rows;
        }

        private static char ParseDelimiter(string? value)
        {
            if (string.IsNullOrEmpty(value)) return ';';
            if (value == "\\t" || string.Equals(value, "tab", StringComparison.OrdinalIgnoreCase)) return '\t';
            if (value.Length != 1 || value[0] is '"' or '\r' or '\n')
                throw new ImportSourceException($"Import:Csv:Delimiter must be a single character such as ';' or ',', not {Quote(value)}.");
            return value[0];
        }

        private static int? Column(Dictionary<string, int> header, string? name, List<string> missing)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (header.TryGetValue(name.Trim(), out var index)) return index;
            missing.Add(name.Trim());
            return null;
        }

        private static string Cell(string[] row, int? index) =>
            index is { } i && i < row.Length ? row[i].Trim() : string.Empty;

        private static IReadOnlyCollection<string> Groups(string value)
        {
            if (value.Length == 0) return Array.Empty<string>();
            return new HashSet<string>(
                value.Split(GroupSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.Ordinal);
        }

        private static string Quote(string value) => "'" + value + "'";

        private static string Quote(IEnumerable<string> values) => string.Join(", ", values.Select(Quote));
    }
}
