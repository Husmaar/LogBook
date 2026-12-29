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
    /// <summary>A member created under /Admin/Members is always active; the status is only changed on the edit page.</summary>
    public sealed class MemberStatusTests : IDisposable
    {
        private const string Password = "correct horse battery";
        private const long Admin = LogBookWebApplicationFactory.SuperAdminNumber;

        private readonly LogBookWebApplicationFactory _factory = new();
        private readonly HttpClient _client;

        public MemberStatusTests()
        {
            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            using var db = _factory.Database.CreateContext();
            var admin = new Rowers
            {
                MemberNumber = Admin, FirstName = "Klubben", LastName = "ARoK",
                MemberStatus = MedlemsStatus.Medlem, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
            };
            MemberPasswords.Set(admin, new PasswordHasher<Rowers>(), Password, DateTime.Now);
            db.Rowers.Add(admin);
            db.SaveChanges();
        }

        public void Dispose() => _factory.Dispose();

        private async Task PostAsync(string url, Dictionary<string, string> form)
        {
            var html = await _client.GetStringAsync(url);
            form["__RequestVerificationToken"] = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Assert.Equal(HttpStatusCode.Redirect, (await _client.PostAsync(url, new FormUrlEncodedContent(form))).StatusCode);
        }

        private Rowers Created()
        {
            using var db = _factory.Database.CreateContext();
            return db.Rowers.Single(m => m.FirstName == "Ny");
        }

        [Fact]
        public async Task NewMemberIsActive_AndTheStatusCanBeEdited()
        {
            await PostAsync("/Account/Login", new() { ["Login"] = Admin.ToString(), ["Password"] = Password });
            Assert.DoesNotContain("Item.MemberStatus", await _client.GetStringAsync("/Admin/Members/Create"));

            Dictionary<string, string> Form() => new()
            {
                ["Item.FirstName"] = "Ny", ["Item.LastName"] = "Roer", ["Item.PrivacyLevel"] = "0", ["Item.EmailOptInLevel"] = "1",
                ["Item.MemberStatus"] = ((int)MedlemsStatus.Passiv).ToString(),
            };
            await PostAsync("/Admin/Members/Create", Form());
            Assert.Equal(MedlemsStatus.Medlem, Created().MemberStatus);

            var edit = "/Admin/Members/Edit/" + Created().MemberNumber;
            Assert.Contains("Item.MemberStatus", await _client.GetStringAsync(edit));
            await PostAsync(edit, Form());
            Assert.Equal(MedlemsStatus.Passiv, Created().MemberStatus);
        }
    }
}
