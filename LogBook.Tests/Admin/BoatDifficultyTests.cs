#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using LogBook.Core.Auth.Local;
using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Tests.Auth.TestSupport;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;

using Xunit;

namespace LogBook.Tests.Admin
{
    /// <summary>A boat's difficulty is optional: in the admin form and in the kiosk's boat list.</summary>
    public sealed class BoatDifficultyTests : IClassFixture<LogBookWebApplicationFactory>
    {
        private const string Password = "correct horse battery";
        private const long AdminNumber = LogBookWebApplicationFactory.SuperAdminNumber;

        private readonly LogBookWebApplicationFactory _factory;

        public BoatDifficultyTests(LogBookWebApplicationFactory factory)
        {
            _factory = factory;
            using var db = _factory.Database.CreateContext();
            if (db.Rowers.Any()) return;
            var admin = new Rowers
            {
                MemberNumber = AdminNumber, FirstName = "Klubben", LastName = "ARoK",
                MemberStatus = MedlemsStatus.Medlem, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
            };
            MemberPasswords.Set(admin, new PasswordHasher<Rowers>(), Password, DateTime.Now);
            db.Rowers.Add(admin);
            db.BoatCategories.Add(new BoatCategories { BoatCategoryId = 1, Title = "Kajak" });
            db.BoatTypes.Add(new BoatTypes { BoatTypeId = 2, Title = "Turkajak", BoatCategoryId = 1 });
            db.BoatDifficulties.Add(new BoatDifficulties { DifficultyId = 3, Title = "9 - Stabil", Description = "Til let øvede", BoatTypeId = 2 });
            db.SaveChanges();
        }

        [Theory]
        [InlineData("Uden", "", null, null)]
        [InlineData("Med", "3", 3L, "9 - Stabil")]
        public async Task CreatedBoat_KeepsItsOptionalDifficulty(string name, string posted, long? expectedId, string? expectedTitle)
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            await PostAsync(client, "/Account/Login", new() { ["Login"] = AdminNumber.ToString(), ["Password"] = Password });

            await PostAsync(client, "/Admin/Boats/Create", new()
            {
                ["Item.Name"] = name, ["Item.BoatTypeId"] = "2", ["Item.DifficultyId"] = posted,
                ["Item.OwnerMemberNumber"] = AdminNumber.ToString(), ["Item.State"] = ((int)BaadTilstand.Funktionsdygtig).ToString(),
            });

            using (var db = _factory.Database.CreateContext())
                Assert.Equal(expectedId, db.Boats.Single(b => b.Name == name).DifficultyId);

            using var json = JsonDocument.Parse(await client.GetStringAsync("/api/baade"));
            var boat = json.RootElement.GetProperty("data").EnumerateArray().Single(b => b.GetProperty("Name").GetString() == name);
            Assert.Equal(expectedTitle, boat.GetProperty("DifficultyTitle").GetString());
            Assert.Equal(expectedId is null ? null : "Til let øvede", boat.GetProperty("DifficultyDescription").GetString());
        }

        /// <summary>Posts a form with its anti-forgery token; both forms redirect when they succeed.</summary>
        private static async Task PostAsync(HttpClient client, string url, Dictionary<string, string> fields)
        {
            var match = Regex.Match(await client.GetStringAsync(url), "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(match.Success, "no anti-forgery token on " + url);
            fields["__RequestVerificationToken"] = match.Groups[1].Value;
            var response = await client.PostAsync(url, new FormUrlEncodedContent(fields));
            var errors = Regex.Matches(await response.Content.ReadAsStringAsync(), "field-validation-error[^>]*>([^<]+)").Select(m => m.Groups[1].Value);
            Assert.True(response.StatusCode == HttpStatusCode.Redirect, url + ": " + response.StatusCode + " " + string.Join("; ", errors));
        }
    }
}
