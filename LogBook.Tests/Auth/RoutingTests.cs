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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>The redirect rules of the whole host (Docs/Concepts/Authorization.md, section 9, "Routing").</summary>
    public sealed class RoutingTests : IClassFixture<LogBookWebApplicationFactory>
    {
        private const string Password = "correct horse battery";

        private readonly LogBookWebApplicationFactory _factory;

        public RoutingTests(LogBookWebApplicationFactory factory)
        {
            _factory = factory;
            Seed();
        }

        private void Seed()
        {
            using var db = _factory.Database.CreateContext();
            if (db.Rowers.Any()) return;
            var hasher = new PasswordHasher<Rowers>();
            var admin = Member(1001, "Peter", "Jensen", "peterj");
            MemberPasswords.Set(admin, hasher, Password, DateTime.Now);
            var plain = Member(1002, "Anna", "Hansen", "annah");
            MemberPasswords.Set(plain, hasher, Password, DateTime.Now);
            var club = Member(LogBookWebApplicationFactory.SuperAdminNumber, "Klubben", "ARoK", null);
            MemberPasswords.Set(club, hasher, Password, DateTime.Now);
            db.Rowers.AddRange(admin, plain, club);
            db.Admins.Add(new Admins { MemberNumber = 1001, CreatedAt = DateTime.Now, CreatedBy = "seed" });
            db.SaveChanges();
        }

        private static Rowers Member(long number, string first, string last, string? username) => new()
        {
            MemberNumber = number, FirstName = first, LastName = last, Username = username,
            MemberStatus = MedlemsStatus.Medlem, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
        };

        private HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        private static async Task<string> AntiForgeryTokenAsync(HttpClient client, string url)
        {
            var html = await client.GetStringAsync(url);
            var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(match.Success, "no anti-forgery token on " + url);
            return match.Groups[1].Value;
        }

        private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string login, string password, string returnUrl = "/Admin/Members")
        {
            var token = await AntiForgeryTokenAsync(client, "/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl));
            var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["ReturnUrl"] = returnUrl,
                ["Login"] = login,
                ["Password"] = password,
            }));
            await FailOnServerErrorAsync(response);
            return response;
        }

        /// <summary>The developer exception page carries the exception; surface it instead of a bare 500.</summary>
        private static async Task FailOnServerErrorAsync(HttpResponseMessage response)
        {
            if (response.StatusCode != HttpStatusCode.InternalServerError) return;
            var body = await response.Content.ReadAsStringAsync();
            var text = Regex.Replace(body, "<[^>]+>", " ");
            text = Regex.Replace(WebUtility.HtmlDecode(text), @"\s+", " ");
            Assert.Fail("500 from " + response.RequestMessage?.RequestUri + ": " + text[..Math.Min(1500, text.Length)]);
        }

        private static string Path(HttpResponseMessage response) =>
            response.Headers.Location is { } location
                ? (location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString)
                : string.Empty;

        [Fact]
        public async Task AnonymousAdminRequest_RedirectsToLoginWithReturnUrl()
        {
            var response = await Client().GetAsync("/Admin/Members");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var location = Path(response);
            Assert.StartsWith("/Account/Login", location);
            Assert.Contains("returnUrl=%2FAdmin%2FMembers", location, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task PublicPagesAndApiReads_StayAnonymous()
        {
            var client = Client();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Client")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/medlemmer")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account/Login")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Logbog/AccessDenied")).StatusCode);
        }

        [Fact]
        public async Task LogbookClient_LivesAtClient_AndOldUrlsStillWork()
        {
            var client = Client();

            var root = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.Redirect, root.StatusCode);
            Assert.Equal("/Client", Path(root));
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Logbog/Klient")).StatusCode);
            Assert.Contains("href=\"/Client\"", await client.GetStringAsync("/Account/Login"));
        }

        [Fact]
        public async Task AdminLogin_OpensTheAdminArea_AndLogoutClosesIt()
        {
            var client = Client();

            var login = await LoginAsync(client, "peterj", Password);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Equal("/Admin/Members", Path(login));

            var members = await client.GetAsync("/Admin/Members");
            Assert.Equal(HttpStatusCode.OK, members.StatusCode);
            var html = await members.Content.ReadAsStringAsync();
            Assert.Contains("Peter Jensen", html);

            var admins = await client.GetAsync("/Admin/Admins");
            Assert.Equal(HttpStatusCode.OK, admins.StatusCode);

            await _factory.FlushSystemLogAsync();
            using (var db = _factory.Database.CreateContext())
            {
                var entries = db.SystemLog.AsNoTracking().ToList();
                Assert.Contains(entries, r => r.EventName == nameof(LogStatusKoder.LoginSucceeded) && r.MemberNumber == 1001);
                Assert.DoesNotContain(entries, r => r.Level < LogLevel.Warning && !r.Category.StartsWith("LogBook.")); // framework: warnings and up
            }

            var token = await AntiForgeryTokenAsync(client, "/Admin/Members");
            var logout = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
            Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);

            var afterLogout = await client.GetAsync("/Admin/Members");
            Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
            Assert.StartsWith("/Account/Login", Path(afterLogout));
        }

        [Fact]
        public async Task MemberWithoutRole_CannotLogIn()
        {
            var client = Client();
            var login = await LoginAsync(client, "annah", Password);

            Assert.Equal(HttpStatusCode.OK, login.StatusCode); // the form again, with the generic error
            Assert.Contains("forkert", await login.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Admin/Members")).StatusCode);
        }

        [Fact]
        public async Task SystemLog_IsForSuperAdminsOnly()
        {
            var admin = Client();
            await LoginAsync(admin, "peterj", Password);
            var denied = await admin.GetAsync("/Admin/Site/Log");
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            Assert.StartsWith("/Account/AccessDenied", Path(denied));
            Assert.DoesNotContain("/Admin/Site/Log", await admin.GetStringAsync("/Admin/Members"));

            using (var db = _factory.Database.CreateContext())
            {
                for (var i = 0; i < 60; i++)
                {
                    db.SystemLog.Add(new SystemLog { CreatedAt = DateTime.Now, Level = LogLevel.Information, Category = "Test", Message = "routing test entry " + i, EventName = nameof(LogStatusKoder.Backup) });
                }
                db.SaveChanges();
            }

            var super = Client();
            var login = await LoginAsync(super, LogBookWebApplicationFactory.SuperAdminNumber.ToString(), Password);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            var response = await super.GetAsync("/Admin/Site/Log?q=routing+test&code=21");
            await FailOnServerErrorAsync(response);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("routing test entry 59", html); // newest first
            Assert.DoesNotContain("routing test entry 9<", html); // on page 2
            Assert.Matches("href=\"/Admin/Site/Log\\?(q=routing%20test&amp;code=21|code=21&amp;q=routing%20test)&amp;p=2\"", html);
        }

        [Fact]
        public async Task WrongPassword_ShowsTheFormAgain()
        {
            var client = Client();
            var login = await LoginAsync(client, "peterj", "definitely wrong");
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Admin/Members")).StatusCode);
        }
    }
}
