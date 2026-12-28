#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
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
    /// <summary>Create, edit and delete under /Admin/BoatDifficulties, through the real host.</summary>
    public sealed class BoatDifficultyPagesTests : IDisposable
    {
        private const string Password = "correct horse battery";
        private const long Member = LogBookWebApplicationFactory.SuperAdminNumber;

        private readonly LogBookWebApplicationFactory _factory = new();
        private readonly HttpClient _client;

        public BoatDifficultyPagesTests()
        {
            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            using var db = _factory.Database.CreateContext();
            var admin = new Rowers
            {
                MemberNumber = Member, FirstName = "Klubben", LastName = "ARoK",
                MemberStatus = MedlemsStatus.Medlem, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
            };
            MemberPasswords.Set(admin, new PasswordHasher<Rowers>(), Password, DateTime.Now);
            db.Rowers.Add(admin);
            db.BoatCategories.Add(new BoatCategories { BoatCategoryId = 1, Title = "Kajak" });
            db.BoatTypes.AddRange(
                new BoatTypes { BoatTypeId = 0, Title = "Semikapkajak", BoatCategoryId = 1 },
                new BoatTypes { BoatTypeId = 2, Title = "Turkajak", BoatCategoryId = 1 });
            db.BoatDifficulties.Add(new BoatDifficulties { DifficultyId = 4, Title = "8 - Hurtig", BoatTypeId = 2 });
            db.SaveChanges();
        }

        public void Dispose() => _factory.Dispose();

        private async Task<HttpResponseMessage> PostAsync(string url, params (string Key, string Value)[] fields)
        {
            var html = await _client.GetStringAsync(url);
            var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            var form = fields.ToDictionary(f => f.Key, f => f.Value);
            form["__RequestVerificationToken"] = token;
            return await _client.PostAsync(url, new FormUrlEncodedContent(form));
        }

        private async Task LoginAsync() =>
            Assert.Equal(HttpStatusCode.Redirect, (await PostAsync("/Account/Login", ("Login", Member.ToString()), ("Password", Password))).StatusCode);

        private List<BoatDifficulties> Rows()
        {
            using var db = _factory.Database.CreateContext();
            return db.BoatDifficulties.OrderBy(d => d.DifficultyId).ToList();
        }

        [Fact]
        public async Task CreateEditAndDelete()
        {
            await LoginAsync();

            // Boat type 0 is a real row and must be accepted.
            var created = await PostAsync("/Admin/BoatDifficulties/Create",
                ("Item.Title", "7 - Stabil"), ("Item.BoatTypeId", "0"), ("Item.Example", "Tracer"), ("Item.Description", ""));
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
            var row = Rows().Single(d => d.DifficultyId == 5);
            Assert.Equal(("7 - Stabil", 0L, "Tracer"), (row.Title, row.BoatTypeId, row.Example));

            var list = await _client.GetStringAsync("/Admin/BoatDifficulties?q=Tracer");
            Assert.Contains("7 - Stabil", list);
            Assert.DoesNotContain("8 - Hurtig", list);
            Assert.Contains("Tracer", await _client.GetStringAsync("/Admin/BoatDifficulties?handler=Details&id=5"));

            var edited = await PostAsync("/Admin/BoatDifficulties/Edit/5", ("Item.Title", "6 - Stabil"), ("Item.BoatTypeId", "2"));
            Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
            row = Rows().Single(d => d.DifficultyId == 5);
            Assert.Equal(("6 - Stabil", 2L), (row.Title, row.BoatTypeId));

            Assert.Equal(HttpStatusCode.Redirect, (await PostAsync("/Admin/BoatDifficulties/Delete/5")).StatusCode);
            Assert.DoesNotContain(Rows(), d => d.DifficultyId == 5);
        }

        [Fact]
        public async Task InvalidInput_IsNotSaved()
        {
            await LoginAsync();

            foreach (var (title, type) in new[] { ("", "2"), ("Let", "99"), ("Let", ""), (new string('x', 46), "2") })
            {
                var response = await PostAsync("/Admin/BoatDifficulties/Create", ("Item.Title", title), ("Item.BoatTypeId", type));
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }

            Assert.Single(Rows());
        }

        [Fact]
        public async Task DeletingADifficultyInUse_ClearsItOnItsBoats()
        {
            using (var db = _factory.Database.CreateContext())
            {
                db.Boats.Add(new Boats { BoatId = 1, Name = "Viper", BoatTypeId = 2, DifficultyId = 4, Seats = 1, OwnerMemberNumber = Member });
                db.SaveChanges();
            }
            await LoginAsync();

            Assert.Matches("<p>[^<]*: 1\\.", await _client.GetStringAsync("/Admin/BoatDifficulties/Delete/4"));

            var response = await PostAsync("/Admin/BoatDifficulties/Delete/4");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Empty(Rows());
            using var after = _factory.Database.CreateContext();
            Assert.Null(after.Boats.Single(b => b.BoatId == 1).DifficultyId);
        }
    }
}
