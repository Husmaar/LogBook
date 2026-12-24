#nullable enable
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

using LogBook.Core.Auth.ApiKey;
using LogBook.Tests.Auth.TestSupport;

using Xunit;

namespace LogBook.Tests.Statistics
{
    /// <summary>The HTTP face of /api/statistics (Docs/StatisticsApi.md): the X-Api-Key gate, camelCase JSON and 400 for bad parameters.</summary>
    public sealed class StatisticsApiTests : IClassFixture<LogBookWebApplicationFactory>
    {
        private readonly LogBookWebApplicationFactory _factory;

        public StatisticsApiTests(LogBookWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private HttpClient Client(string? apiKey)
        {
            var client = _factory.CreateClient();
            if (apiKey is not null) client.DefaultRequestHeaders.Add(ApiKeyDefaults.HeaderName, apiKey);
            return client;
        }

        [Fact]
        public async Task WithoutTheHeader_Is401WithAChallenge()
        {
            var response = await Client(null).GetAsync("/api/statistics/km-by-year");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(ApiKeyDefaults.Scheme, response.Headers.WwwAuthenticate.ToString());
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("")]
        [InlineData("wrong-key")]
        [InlineData("test-statistics-ke")]
        public async Task WrongKey_Is401(string key)
        {
            var response = await Client(key).GetAsync("/api/statistics/boat-types");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task RightKey_GetsCamelCaseJson()
        {
            var response = await Client(LogBookWebApplicationFactory.StatisticsApiKey).GetAsync("/api/statistics/km-by-year?from=2024&to=2025");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(2024, json.RootElement.GetProperty("from").GetInt32());
            Assert.Equal(2, json.RootElement.GetProperty("years").GetArrayLength());
            Assert.Equal(0, json.RootElement.GetProperty("years")[0].GetProperty("boatCategories").GetArrayLength());
        }

        [Fact]
        public async Task BadParameter_Is400NamingTheParameter()
        {
            var response = await Client(LogBookWebApplicationFactory.StatisticsApiKey).GetAsync("/api/statistics/km-by-member?year=1800");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("year", out _));
        }

        [Fact]
        public async Task UnparsableParameter_Is400Too()
        {
            var response = await Client(LogBookWebApplicationFactory.StatisticsApiKey).GetAsync("/api/statistics/trips?page=abc");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task TheKioskApi_IsNotBehindTheKey()
        {
            Assert.Equal(HttpStatusCode.OK, (await Client(null).GetAsync("/api/baadtyper")).StatusCode);
        }
    }
}
