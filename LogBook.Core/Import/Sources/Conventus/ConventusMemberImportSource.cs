#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

using LogBook.Core.Enums;

using Microsoft.Extensions.Options;

namespace LogBook.Core.Import.Sources.Conventus
{
    /// <summary>
    /// Maps the Conventus address book (get_medlemmer.php) to <see cref="ImportedMember"/>.
    /// Conventus id becomes ExternalId and, unless UseAltIdAsMemberNumber is set, the member number.
    /// "navn" is a single full name; the last word becomes LastName, the rest FirstName.
    /// Group ids under relationer/medlem (and relationer/leder) become Groups, which the pipeline matches
    /// against PermissionTypes.ConventusGruppe.
    /// </summary>
    public sealed class ConventusMemberImportSource : IMemberImportSource
    {
        public const string SourceName = "Conventus";

        private readonly ConventusClient _client;
        private readonly ConventusOptions _options;

        public ConventusMemberImportSource(ConventusClient client, IOptions<ConventusOptions> options)
        {
            _client = client;
            _options = options.Value;
        }

        public string Name => SourceName;

        public ImportSourceCapabilities Capabilities =>
            ImportSourceCapabilities.ProvidesGroups | ImportSourceCapabilities.ProvidesStatus;

        public async Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken)
        {
            var document = await _client.GetMembersAsync(cancellationToken);
            var fetchedAt = DateTime.Now;

            var list = document.Root?.Name.LocalName == "conventus" ? document.Root.Element("medlemmer") : null;
            if (list is null)
            {
                var text = document.Root?.Value.Trim() ?? string.Empty;
                throw new ImportSourceException("Conventus did not return a member list" + (text.Length > 0 ? ": " + Truncate(text, 200) : "."));
            }

            var activeGroups = _options.ActiveGroups
                .Select(g => g.Trim())
                .Where(g => g.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            var members = new List<ImportedMember>();
            var warnings = new List<ImportWarning>();

            foreach (var element in list.Elements("medlem"))
            {
                var id = Text(element, "id");
                if (string.IsNullOrEmpty(id))
                {
                    warnings.Add(new ImportWarning(null, "Medlem uden id sprunget over (" + Truncate(Text(element, "navn") ?? "?", 60) + ")"));
                    continue;
                }

                var fullName = Text(element, "navn") ?? string.Empty;
                var (firstName, lastName) = SplitName(fullName);
                var groups = Groups(element, _options.IncludeLeaderGroups);

                var status = Bool(element, "slettet")
                    ? MedlemsStatus.Udmeldt
                    : activeGroups.Count > 0 && !groups.Any(activeGroups.Contains)
                        ? MedlemsStatus.Passiv
                        : MedlemsStatus.Medlem;

                long? memberNumber = null;
                if (_options.UseAltIdAsMemberNumber && long.TryParse(Text(element, "alt_id"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var altId))
                    memberNumber = altId;
                else if (long.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                    memberNumber = number;

                DateTime? birthday = null;
                var birth = Text(element, "birth");
                if (!string.IsNullOrEmpty(birth))
                {
                    if (DateTime.TryParseExact(birth, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                        birthday = date;
                    else
                        warnings.Add(new ImportWarning(id, $"Ugyldig fødselsdag '{birth}' for {fullName}"));
                }

                var mail = Text(element, "email");
                mail = string.IsNullOrWhiteSpace(mail) ? null : mail.Trim().ToLowerInvariant();

                string? epp = null;
                if (!string.IsNullOrWhiteSpace(_options.EppLicenseField))
                {
                    epp = Text(element, _options.EppLicenseField.Trim());
                    epp = string.IsNullOrWhiteSpace(epp) ? null : epp.Trim();
                }

                members.Add(new ImportedMember
                {
                    ExternalId = id,
                    MemberNumber = memberNumber,
                    FirstName = firstName,
                    LastName = lastName,
                    Mail = mail,
                    Birthday = birthday,
                    Status = status,
                    EppLicenseNumber = epp,
                    Groups = groups,
                });
            }

            return new ImportBatch(SourceName, fetchedAt, members, warnings);
        }

        /// <summary>"Peter Hansen Jensen" becomes ("Peter Hansen", "Jensen"). A single word is a first name only.</summary>
        public static (string FirstName, string LastName) SplitName(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return parts.Length switch
            {
                0 => (string.Empty, string.Empty),
                1 => (parts[0], string.Empty),
                _ => (string.Join(' ', parts, 0, parts.Length - 1), parts[^1]),
            };
        }

        private static IReadOnlyCollection<string> Groups(XElement member, bool includeLeaderGroups)
        {
            var relations = member.Element("relationer");
            if (relations is null) return Array.Empty<string>();

            var groups = new HashSet<string>(StringComparer.Ordinal);
            AddGroups(relations.Element("medlem"), groups);
            if (includeLeaderGroups) AddGroups(relations.Element("leder"), groups);
            return groups;
        }

        private static void AddGroups(XElement? container, HashSet<string> groups)
        {
            if (container is null) return;
            foreach (var group in container.Elements("gruppe"))
            {
                var key = group.Value.Trim();
                if (key.Length > 0) groups.Add(key);
            }
        }

        private static string? Text(XElement element, string name)
        {
            var value = element.Element(name)?.Value.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static bool Bool(XElement element, string name) =>
            string.Equals(Text(element, name), "true", StringComparison.OrdinalIgnoreCase);

        private static string Truncate(string value, int max) =>
            value.Length <= max ? value : value.Substring(0, max) + "…";
    }
}
