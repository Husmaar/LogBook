#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Enums;
using LogBook.Core.Import;
using LogBook.Core.Import.Sources.Csv;

using Microsoft.Extensions.Options;

using Xunit;

namespace LogBook.Tests.Import
{
    /// <summary>The CSV adapter against the fixtures in Import/Fixtures/Csv and a few inline files.</summary>
    public sealed class CsvMemberImportSourceTests
    {
        [Theory]
        [InlineData("members-semicolon-utf8-bom.csv", ";")]
        [InlineData("members-comma-utf8.csv", ",")]
        [InlineData("members-semicolon-cp1252.csv", ";")]
        public async Task Fetch_ReadsEveryFixtureToTheSameMembers(string fixture, string delimiter)
        {
            var source = Create(o => o.Delimiter = delimiter);

            var batch = await FetchFixture(source, fixture);

            Assert.Equal("CSV", batch.SourceName);
            Assert.Equal(6, batch.Members.Count);

            var soeren = batch.Members[0];
            Assert.Equal("1001", soeren.ExternalId);
            Assert.Equal(1001L, soeren.MemberNumber);
            Assert.Equal("Søren", soeren.FirstName);
            Assert.Equal("Kjær", soeren.LastName);
            Assert.Equal("soeren@example.dk", soeren.Mail);
            Assert.Equal(new DateTime(1980, 5, 17), soeren.Birthday);
            Assert.Equal(MedlemsStatus.Medlem, soeren.Status);
            Assert.Equal(new[] { "368439", "999" }, soeren.Groups.OrderBy(g => g));
            Assert.Equal("EPP-1", soeren.EppLicenseNumber);

            var aase = batch.Members[1];
            Assert.Equal("Åse", aase.FirstName);
            Assert.Equal("Østergaard", aase.LastName);
            Assert.Null(aase.Mail);
            Assert.Equal(new DateTime(1972, 7, 24), aase.Birthday);
            Assert.Equal(MedlemsStatus.Passiv, aase.Status);
            Assert.Equal(new[] { "123", "368439" }, aase.Groups.OrderBy(g => g));
            Assert.Null(aase.EppLicenseNumber);

            var peter = batch.Members[2];
            Assert.Equal("Hansen" + delimiter + " Jensen", peter.LastName);   // a quoted field may contain the delimiter
            Assert.Null(peter.Birthday);                                       // 31-13-1980 is not a date
            Assert.Equal(MedlemsStatus.Udmeldt, peter.Status);

            var mette = batch.Members[3];
            Assert.Equal(MedlemsStatus.Ukendt, mette.Status);                  // "Æresmedlem" is not mapped
            Assert.Null(mette.Birthday);                                       // empty, so no warning

            var noFirstName = batch.Members[4];
            Assert.Equal(string.Empty, noFirstName.FirstName);                 // left to the pipeline's validation
            Assert.Equal("Jensen", noFirstName.LastName);
            Assert.Equal(1005L, noFirstName.MemberNumber);

            var ole = batch.Members[5];
            Assert.Equal("abc", ole.ExternalId);
            Assert.Null(ole.MemberNumber);                                     // not a number
            Assert.Equal(MedlemsStatus.Medlem, ole.Status);                    // "aktiv": the mapping ignores case
            Assert.Equal(new DateTime(1999, 3, 5), ole.Birthday);              // dd.MM.yyyy

            Assert.Equal(3, batch.Warnings.Count);
            Assert.Contains(batch.Warnings, w => w.ExternalId == "1003" && w.Message.Contains("31-13-1980"));
            Assert.Contains(batch.Warnings, w => w.ExternalId == "1004" && w.Message.Contains("Æresmedlem"));
            Assert.Contains(batch.Warnings, w => w.ExternalId == "abc" && w.Message.Contains("abc"));
        }

        [Fact]
        public void Capabilities_FollowTheConfiguredColumns()
        {
            const ImportSourceCapabilities all = ImportSourceCapabilities.NeedsUpload | ImportSourceCapabilities.ProvidesGroups | ImportSourceCapabilities.ProvidesStatus;

            Assert.Equal(all, Create().Capabilities);
            Assert.Equal(ImportSourceCapabilities.NeedsUpload | ImportSourceCapabilities.ProvidesStatus, Create(o => o.Columns.Groups = "").Capabilities);
            Assert.Equal(ImportSourceCapabilities.NeedsUpload | ImportSourceCapabilities.ProvidesGroups, Create(o => o.Columns.Status = null).Capabilities);
        }

        [Fact]
        public async Task Fetch_Throws_WithoutAFile()
        {
            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => Create().FetchAsync(ImportRequest.Empty, CancellationToken.None));

            Assert.Contains("file", ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenAConfiguredColumnIsMissing()
        {
            var source = Create(o => o.Columns.Status = "Medlemsstatus");

            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => FetchFixture(source, "members-semicolon-utf8-bom.csv"));

            Assert.Contains("'Medlemsstatus'", ex.Message);
            Assert.Contains("Import:Csv:Columns", ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenTheDelimiterDoesNotMatchTheFile()
        {
            var source = Create(o => o.Delimiter = ",");

            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => FetchFixture(source, "members-semicolon-utf8-bom.csv"));

            Assert.Contains("Import:Csv:Delimiter", ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenTheDelimiterIsNotOneCharacter()
        {
            var source = Create(o => o.Delimiter = ";;");

            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => Fetch(source, "Medlemsnr;Fornavn;Efternavn\n"));

            Assert.Contains("Import:Csv:Delimiter", ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenTheFileIsEmpty()
        {
            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => Fetch(Create(), string.Empty));

            Assert.Contains("empty", ex.Message);
        }

        [Fact]
        public async Task Fetch_MapsRenamedColumns_AndIgnoresTheRest()
        {
            var source = Create(o =>
            {
                o.Delimiter = ",";
                o.Columns = new CsvColumns
                {
                    ExternalId = "Id",
                    MemberNumber = null,
                    FirstName = "Navn",
                    LastName = "Efternavn",
                    Mail = "",
                    Birthday = "",
                    Status = "",
                    Groups = "",
                    EppLicenseNumber = "",
                };
            });

            var batch = await Fetch(source, "Id,Navn,Efternavn,Telefon\n7,Ole,Olsen,12345678\n");

            var member = Assert.Single(batch.Members);
            Assert.Equal("7", member.ExternalId);
            Assert.Null(member.MemberNumber);
            Assert.Equal("Ole", member.FirstName);
            Assert.Equal("Olsen", member.LastName);
            Assert.Null(member.Mail);
            Assert.Equal(MedlemsStatus.Medlem, member.Status);
            Assert.Empty(member.Groups);
            Assert.Empty(batch.Warnings);
            Assert.Equal(ImportSourceCapabilities.NeedsUpload, source.Capabilities);
        }

        [Fact]
        public async Task Fetch_AcceptsStatusNames_WhenNoMappingIsConfigured()
        {
            var source = Create(o =>
            {
                Minimal(o);
                o.Columns.Status = "Status";
                o.StatusValues.Clear();
            });

            var batch = await Fetch(source, "Medlemsnr;Fornavn;Efternavn;Status\n1;A;B;passiv\n2;C;D;Aktiv\n3;E;F;\n");

            Assert.Equal(MedlemsStatus.Passiv, batch.Members[0].Status);
            Assert.Equal(MedlemsStatus.Ukendt, batch.Members[1].Status);
            Assert.Equal(MedlemsStatus.Ukendt, batch.Members[2].Status);
            Assert.Equal(2, batch.Warnings.Count);
        }

        [Fact]
        public async Task Fetch_TriesTheConfiguredDateFormatFirst()
        {
            var source = Create(o =>
            {
                Minimal(o);
                o.Columns.Birthday = "Foedselsdag";
                o.DateFormat = "ddMMyyyy";
            });

            var batch = await Fetch(source, "Medlemsnr;Fornavn;Efternavn;Foedselsdag\n1;A;B;17051980\n2;C;D;1972-07-24\n");

            Assert.Equal(new DateTime(1980, 5, 17), batch.Members[0].Birthday);
            Assert.Equal(new DateTime(1972, 7, 24), batch.Members[1].Birthday);
            Assert.Empty(batch.Warnings);
        }

        [Fact]
        public async Task Fetch_HandlesQuotedFieldsWithQuotesAndLineBreaks()
        {
            var source = Create(Minimal);

            var batch = await Fetch(source, "Medlemsnr;Fornavn;Efternavn\r\n1;\"Ole \"\"Bo\"\"\";\"Olsen\r\nJensen\"\r\n");

            var member = Assert.Single(batch.Members);
            Assert.Equal("Ole \"Bo\"", member.FirstName);
            Assert.Equal("Olsen\r\nJensen", member.LastName);
        }

        [Fact]
        public async Task Fetch_UsesTab_WhenConfigured()
        {
            var source = Create(o =>
            {
                Minimal(o);
                o.Delimiter = "\\t";
            });

            var batch = await Fetch(source, "Medlemsnr\tFornavn\tEfternavn\n1\tOle\tOlsen\n");

            Assert.Equal("Olsen", Assert.Single(batch.Members).LastName);
        }

        private static CsvMemberImportSource Create(Action<CsvOptions>? configure = null)
        {
            var options = new CsvOptions();
            options.StatusValues["Aktiv"] = MedlemsStatus.Medlem;
            options.StatusValues["Passiv"] = MedlemsStatus.Passiv;
            options.StatusValues["Udmeldt"] = MedlemsStatus.Udmeldt;
            configure?.Invoke(options);
            return new CsvMemberImportSource(Options.Create(options));
        }

        /// <summary>Only the id, number and name columns, so small inline files need no others.</summary>
        private static void Minimal(CsvOptions options)
        {
            options.Columns.Mail = "";
            options.Columns.Birthday = "";
            options.Columns.Status = "";
            options.Columns.Groups = "";
            options.Columns.EppLicenseNumber = "";
        }

        private static async Task<ImportBatch> FetchFixture(CsvMemberImportSource source, string fixture)
        {
            await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Import", "Fixtures", "Csv", fixture));
            return await source.FetchAsync(new ImportRequest(stream, fixture), CancellationToken.None);
        }

        private static async Task<ImportBatch> Fetch(CsvMemberImportSource source, string text)
        {
            using var stream = new MemoryStream(new UTF8Encoding(false).GetBytes(text));
            return await source.FetchAsync(new ImportRequest(stream, "upload.csv"), CancellationToken.None);
        }
    }
}
