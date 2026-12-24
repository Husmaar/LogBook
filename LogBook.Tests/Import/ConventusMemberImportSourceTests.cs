#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Enums;
using LogBook.Core.Import;
using LogBook.Core.Import.Sources.Conventus;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Xunit;

namespace LogBook.Tests.Import
{
    /// <summary>The Conventus adapter against a recorded get_medlemmer.php response (Import/Fixtures/Conventus).</summary>
    public sealed class ConventusMemberImportSourceTests
    {
        private const string Key = "secret-api-key";

        private static readonly string RecordedXml =
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Import", "Fixtures", "Conventus", "get_medlemmer.xml"));

        [Fact]
        public async Task Fetch_MapsTheRecordedMembers()
        {
            var (source, _) = Create();

            var batch = await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            Assert.Equal("Conventus", batch.SourceName);
            Assert.Equal(3, batch.Members.Count);

            var peter = batch.Members[0];
            Assert.Equal("546345", peter.ExternalId);
            Assert.Equal(546345L, peter.MemberNumber);
            Assert.Equal("Peter Hansen", peter.FirstName);
            Assert.Equal("Jensen", peter.LastName);
            Assert.Equal("peter@jensen.dk", peter.Mail);
            Assert.Equal(new DateTime(1972, 7, 24), peter.Birthday);
            Assert.Equal(MedlemsStatus.Medlem, peter.Status);
            Assert.Null(peter.EppLicenseNumber);
            // medlem and leder groups; the waiting list (987) is ignored.
            Assert.Equal(new[] { "321", "654", "789" }, peter.Groups.OrderBy(g => g));

            var madonna = batch.Members[1];
            Assert.Equal("Madonna", madonna.FirstName);
            Assert.Equal(string.Empty, madonna.LastName);
            Assert.Null(madonna.Mail);
            Assert.Null(madonna.Birthday);
            Assert.Equal(new[] { "789" }, madonna.Groups);

            var anne = batch.Members[2];
            Assert.Equal("Anne Sofie", anne.FirstName);
            Assert.Equal("Kjær-Larsen", anne.LastName);
            Assert.Equal("anne@example.dk", anne.Mail);
            Assert.Equal(MedlemsStatus.Udmeldt, anne.Status);
            Assert.Empty(anne.Groups);

            Assert.Equal(2, batch.Warnings.Count);
            Assert.Contains(batch.Warnings, w => w.ExternalId == "546346" && w.Message.Contains("24/07/1972"));
            Assert.Contains(batch.Warnings, w => w.ExternalId is null && w.Message.Contains("Uden Id"));
        }

        [Fact]
        public async Task Fetch_LeavesOutLeaderGroups_WhenConfigured()
        {
            var (source, _) = Create(o => o.IncludeLeaderGroups = false);

            var batch = await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            Assert.Equal(new[] { "321", "789" }, batch.Members[0].Groups.OrderBy(g => g));
        }

        [Fact]
        public async Task Fetch_UsesAltIdAsMemberNumber_WhenConfigured()
        {
            var (source, _) = Create(o => o.UseAltIdAsMemberNumber = true);

            var batch = await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            Assert.Equal(1001L, batch.Members[0].MemberNumber);
            Assert.Equal("546345", batch.Members[0].ExternalId);   // the external id stays the Conventus id
            Assert.Equal(546346L, batch.Members[1].MemberNumber);  // no alt_id: the id is used
        }

        [Fact]
        public async Task Fetch_MarksMembersOutsideTheActiveGroupsAsPassive()
        {
            var (source, _) = Create(o => o.ActiveGroups = new[] { "321" });

            var batch = await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            Assert.Equal(MedlemsStatus.Medlem, batch.Members[0].Status);
            Assert.Equal(MedlemsStatus.Passiv, batch.Members[1].Status);
            Assert.Equal(MedlemsStatus.Udmeldt, batch.Members[2].Status);   // slettet wins
        }

        [Fact]
        public async Task Fetch_ReadsTheLicenceNumberFromTheConfiguredField()
        {
            var (source, _) = Create(o => o.EppLicenseField = "individuel1");

            var batch = await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            Assert.Equal("EPP-4711", batch.Members[0].EppLicenseNumber);
            Assert.Null(batch.Members[1].EppLicenseNumber);
        }

        [Fact]
        public async Task Fetch_RequestsTheMemberListWithActiveRelations()
        {
            var (source, handler) = Create();

            await source.FetchAsync(ImportRequest.Empty, CancellationToken.None);

            var uri = Assert.Single(handler.Requests);
            Assert.Equal("/dataudv/api/adressebog/get_medlemmer.php", uri.AbsolutePath);
            Assert.Contains("forening=12345", uri.Query);
            Assert.Contains("key=" + Key, uri.Query);
            Assert.Contains("relationer=true", uri.Query);
            Assert.Contains("relationer_aktiv=true", uri.Query);
            Assert.Contains("type=medlem", uri.Query);
        }

        [Fact]
        public async Task Fetch_ThrowsAReadableErrorWithoutTheKey_OnAnHttpError()
        {
            var (source, _) = Create(respond: _ => new HttpResponseMessage(HttpStatusCode.NotFound) { ReasonPhrase = "Not Found" });

            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => source.FetchAsync(ImportRequest.Empty, CancellationToken.None));

            Assert.Contains("404", ex.Message);
            Assert.DoesNotContain(Key, ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenTheResponseIsNotAMemberList()
        {
            var (source, _) = Create(respond: _ => Xml("<error>Ugyldig key</error>"));

            var ex = await Assert.ThrowsAsync<ImportSourceException>(() => source.FetchAsync(ImportRequest.Empty, CancellationToken.None));

            Assert.Contains("Ugyldig key", ex.Message);
        }

        [Fact]
        public async Task Fetch_Throws_WhenNotConfigured()
        {
            var (source, handler) = Create(o => o.Key = "");

            await Assert.ThrowsAsync<ImportSourceException>(() => source.FetchAsync(ImportRequest.Empty, CancellationToken.None));

            Assert.Empty(handler.Requests);
        }

        [Theory]
        [InlineData("Peter Hansen Jensen", "Peter Hansen", "Jensen")]
        [InlineData("Madonna", "Madonna", "")]
        [InlineData("  Anne   Larsen ", "Anne", "Larsen")]
        [InlineData("", "", "")]
        public void SplitName_TakesTheLastWordAsTheSurname(string fullName, string firstName, string lastName)
        {
            Assert.Equal((firstName, lastName), ConventusMemberImportSource.SplitName(fullName));
        }

        private static (ConventusMemberImportSource Source, FakeHandler Handler) Create(
            Action<ConventusOptions>? configure = null,
            Func<HttpRequestMessage, HttpResponseMessage>? respond = null)
        {
            var options = new ConventusOptions { Forening = "12345", Key = Key };
            configure?.Invoke(options);

            var handler = new FakeHandler(respond ?? (_ => Xml(RecordedXml)));
            var http = new HttpClient(handler) { BaseAddress = new Uri(options.BaseUrl) };
            var client = new ConventusClient(http, Options.Create(options), NullLogger<ConventusClient>.Instance);
            return (new ConventusMemberImportSource(client, Options.Create(options)), handler);
        }

        private static HttpResponseMessage Xml(string xml) =>
            new(HttpStatusCode.OK) { Content = new StringContent(xml, Encoding.UTF8, "text/xml") };

        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

            public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

            public List<Uri> Requests { get; } = new();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.RequestUri!);
                return Task.FromResult(_respond(request));
            }
        }
    }
}
