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
    /// <summary>The status filter on /Admin/Members and /Admin/Boats.</summary>
    public sealed class StatusFilterTests : IDisposable
    {
        private const string Password = "correct horse battery";
        private const long Admin = LogBookWebApplicationFactory.SuperAdminNumber;

        private readonly LogBookWebApplicationFactory _factory = new();
        private readonly HttpClient _client;

        public StatusFilterTests()
        {
            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            using var db = _factory.Database.CreateContext();
            var admin = Member(Admin, "Admin", MedlemsStatus.Medlem);
            MemberPasswords.Set(admin, new PasswordHasher<Rowers>(), Password, DateTime.Now);
            db.Rowers.Add(admin);
            foreach (var s in Enum.GetValues<MedlemsStatus>()) db.Rowers.Add(Member(100 + (int)s, "Row" + s, s));
            // More than one page of resigned members.
            for (var i = 0; i < 25; i++) db.Rowers.Add(Member(200 + i, "Extra", MedlemsStatus.Udmeldt));
            db.BoatCategories.Add(new BoatCategories { BoatCategoryId = 1, Title = "Kajak" });
            db.BoatTypes.Add(new BoatTypes { BoatTypeId = 2, Title = "Turkajak", BoatCategoryId = 1 });
            foreach (var s in Enum.GetValues<BaadTilstand>())
                db.Boats.Add(new Boats { BoatId = 1 + (int)s, Name = "Row" + s, BoatTypeId = 2, Seats = 1, OwnerMemberNumber = Admin, State = s });
            db.SaveChanges();
            // An insert with Ukendt (0) gets the column default, Medlem; an update keeps it.
            db.Rowers.Single(m => m.MemberNumber == 100).MemberStatus = MedlemsStatus.Ukendt;
            db.SaveChanges();
        }

        public void Dispose() => _factory.Dispose();

        private static Rowers Member(long number, string name, MedlemsStatus status) => new()
        {
            MemberNumber = number, FirstName = name, LastName = "Test",
            MemberStatus = status, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
        };

        private async Task LoginAsync()
        {
            var html = await _client.GetStringAsync("/Account/Login");
            var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            var response = await _client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Login"] = Admin.ToString(), ["Password"] = Password, ["__RequestVerificationToken"] = token,
            }));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Theory]
        [InlineData("/Admin/Members", "Medlem", "1")]
        [InlineData("/Admin/Members?status=0&status=3", "Ukendt,Passiv", "0,3")]
        [InlineData("/Admin/Members?q=Row&status=1&status=2", "Medlem,Udmeldt", "1,2")]
        [InlineData("/Admin/Members?status=99", "Medlem", "1")]
        [InlineData("/Admin/Boats", "Ukendt,Funktionsdygtig,Skadet,Ubrugbar", "0,1,2,3")]
        [InlineData("/Admin/Boats?status=4", "Afskaffet", "4")]
        [InlineData("/Admin/Boats?status=2&status=4", "Skadet,Afskaffet", "2,4")]
        public async Task ShowsOnlyTheChosenStatuses(string url, string expected, string expectedChecked)
        {
            await LoginAsync();

            var html = await _client.GetStringAsync(url);

            Assert.Equal(expected.Split(',').Order(), Regex.Matches(html, ">Row(\\w+)").Select(m => m.Groups[1].Value).Order());
            var boxes = Regex.Matches(html, "<input type=\"checkbox\" name=\"status\"[^>]*>").Select(m => m.Value);
            Assert.Equal(expectedChecked.Split(','), boxes.Where(b => b.Contains("checked")).Select(b => Regex.Match(b, "value=\"(\\d)\"").Groups[1].Value));
        }

        [Fact]
        public async Task PagingKeepsEveryChosenStatus()
        {
            await LoginAsync();

            var html = WebUtility.HtmlDecode(await _client.GetStringAsync("/Admin/Members?status=2&status=3"));

            var next = Regex.Match(html, "href=\"([^\"]*[?&]p=2[^\"]*)\"").Groups[1].Value;
            Assert.Contains("status=2&status=3", next);
            Assert.Contains(">Extra", await _client.GetStringAsync(next));
        }

        [Fact]
        public async Task EditingAndDeletingReturnsToTheFilteredList()
        {
            const string query = "q=Extra&status=2&status=3&p=2";
            await LoginAsync();

            var edit = Link(await _client.GetStringAsync("/Admin/Members?" + query), "/Admin/Members/Edit/220");
            Assert.EndsWith("?" + query, edit);
            var html = await _client.GetStringAsync(edit);
            Assert.Equal("/Admin/Members?" + query, Link(html, "/Admin/Members?")); // Cancel
            var delete = Link(html, "/Admin/Members/Delete/220");

            Assert.Equal("/Admin/Members?" + query, await PostAsync(edit, html, new()
            {
                ["Item.FirstName"] = "Extra", ["Item.LastName"] = "Rettet", ["Item.MemberStatus"] = "2",
                ["Item.PrivacyLevel"] = "0", ["Item.EmailOptInLevel"] = "1",
            }));
            Assert.Contains("Extra Rettet", await _client.GetStringAsync("/Admin/Members?" + query));

            html = await _client.GetStringAsync(delete);
            Assert.Equal(edit, Link(html, "/Admin/Members/Edit/220")); // Cancel
            Assert.Equal("/Admin/Members?" + query, await PostAsync(delete, html, new()));
        }

        [Theory]
        [InlineData("/Admin/Boats", "status=2&status=4")]
        [InlineData("/Admin/Destinations", "q=Lake")]
        [InlineData("/Admin/Reservations", "q=Lake")]
        public async Task CreatePageLinksBackToTheFilteredList(string list, string query)
        {
            await LoginAsync();

            var create = Link(await _client.GetStringAsync(list + "?" + query), list + "/Create");

            Assert.Equal(list + "?" + query, Link(await _client.GetStringAsync(create), list + "?"));
        }

        private static string Link(string html, string start) =>
            WebUtility.HtmlDecode(Regex.Match(html, "href=\"(" + Regex.Escape(start) + "[^\"]*)\"").Groups[1].Value);

        /// <summary>Posts the way the browser does, to the form's action or else the page's own URL; returns the redirect target.</summary>
        private async Task<string> PostAsync(string url, string html, Dictionary<string, string> fields)
        {
            var form = Regex.Match(html, "<form(?=[^>]*(?:panel|dialog))[^>]*>.*?</form>", RegexOptions.Singleline).Value;
            var action = Regex.Match(form, "^<form[^>]*action=\"([^\"]+)\"").Groups[1].Value;
            fields["__RequestVerificationToken"] = Regex.Match(form, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            var response = await _client.PostAsync(action.Length > 0 ? WebUtility.HtmlDecode(action) : url, new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return response.Headers.Location!.ToString();
        }
    }
}
