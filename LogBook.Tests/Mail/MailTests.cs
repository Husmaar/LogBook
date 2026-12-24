#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Services;
using LogBook.Tests.Auth.TestSupport;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace LogBook.Tests.Mail
{
    /// <summary>The Mail settings, and the two mails sent with them: forgotten password and damaged boat.</summary>
    public sealed class MailTests : IDisposable
    {
        private const string AdminMail = "admin@example.dk";

        private readonly LogBookWebApplicationFactory _factory = new();
        private readonly RecordingMail _mail = new();

        public MailTests()
        {
            using var db = _factory.Database.CreateContext();
            db.Rowers.Add(new Rowers
            {
                MemberNumber = LogBookWebApplicationFactory.SuperAdminNumber, FirstName = "Peter", LastName = "Jensen", Email = AdminMail,
                MemberStatus = MedlemsStatus.Medlem, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now,
            });
            db.BoatCategories.AddRange(new BoatCategories { BoatCategoryId = 2, Title = "Kajak" }, new BoatCategories { BoatCategoryId = 3, Title = "Inrigger" });
            db.BoatTypes.AddRange(
                new BoatTypes { BoatTypeId = 2, Title = "Turkajak", BoatCategoryId = 2 },
                new BoatTypes { BoatTypeId = 5, Title = "Inrigger", BoatCategoryId = 3 });
            db.BoatDifficulties.AddRange(
                new BoatDifficulties { DifficultyId = 1, Title = "Let", BoatTypeId = 2 },
                new BoatDifficulties { DifficultyId = 2, Title = "Let", BoatTypeId = 5 });
            db.Boats.AddRange(Boat(10, "Havørn", 2, 1), Boat(20, "Freja", 5, 2));
            db.SaveChanges();
        }

        private static Boats Boat(long id, string name, long type, long difficulty) => new()
        {
            BoatId = id, Name = name, BoatTypeId = type, DifficultyId = difficulty, Seats = 1,
            OwnerMemberNumber = LogBookWebApplicationFactory.SuperAdminNumber, State = BaadTilstand.Funktionsdygtig,
        };

        private HttpClient Client() => _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IMailService>(_mail);
            services.Configure<MailOptions>(o => o.BoatDamage = new BoatDamageMailOptions
            {
                Recipients = new[] { "boats@example.dk" },
                RecipientsByCategory = { ["2"] = new[] { "kayaks@example.dk" } },
            });
        })).CreateClient();

        private static Task<HttpResponseMessage> ReportAsync(HttpClient client, long boatId) =>
            client.PostAsJsonAsync("/api/baade/SkadetBaad", new
            {
                data = new { BoatId = boatId, Message = "Pas på", Description = "<b>Hul</b>", MemberNumber = LogBookWebApplicationFactory.SuperAdminNumber, State = 3 },
            });

        [Theory]
        [InlineData(10, "kayaks@example.dk", "Havørn")]
        [InlineData(20, "boats@example.dk", "Freja")]
        public async Task A_damage_report_is_mailed_to_the_recipients_of_the_boat_category(long boatId, string recipient, string boatName)
        {
            (await ReportAsync(Client(), boatId)).EnsureSuccessStatusCode();

            var sent = Assert.Single(_mail.Sent);
            Assert.Equal(recipient, sent.To);
            Assert.Contains(boatName, sent.Subject);
            Assert.Contains("Peter Jensen", sent.Body);
            Assert.Contains("&lt;b&gt;Hul&lt;/b&gt;", sent.Body);
        }

        [Fact]
        public async Task A_damage_report_is_saved_when_the_mail_fails()
        {
            _mail.Fails = true;

            var response = await ReportAsync(Client(), 10);

            Assert.DoesNotContain("smtp down", await response.Content.ReadAsStringAsync());
            using var db = _factory.Database.CreateContext();
            Assert.Equal(BaadTilstand.Ubrugbar, db.Boats.Single(b => b.BoatId == 10).State);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Forgot_password_mails_a_reset_link_and_answers_the_same_when_that_fails(bool fails)
        {
            _mail.Fails = fails;
            var client = Client();
            var token = Regex.Match(await client.GetStringAsync("/Account/ForgotPassword"),
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

            var response = await client.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Mail"] = AdminMail,
            }));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var sent = Assert.Single(_mail.Sent);
            Assert.Equal(AdminMail, sent.To);
            Assert.Contains("/Account/ResetPassword?token=", sent.Body);
        }

        [Theory]
        [InlineData("", "a@example.dk", false)]
        [InlineData("smtp.example.dk", "", false)]
        [InlineData("smtp.example.dk", "a@example.dk", true)]
        public void Mail_is_configured_with_a_host_and_a_sender(string host, string from, bool expected) =>
            Assert.Equal(expected, Smtp(new MailOptions { From = from, Smtp = { Host = host } }).IsConfigured);

        [Fact]
        public async Task The_smtp_settings_are_used_to_send()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var server = ReceiveAsync(listener);

            await Smtp(new MailOptions
            {
                From = "logbook@example.dk",
                Smtp = { Host = "127.0.0.1", Port = ((IPEndPoint)listener.LocalEndpoint).Port, User = "user", Password = "test", EnableSsl = false },
            }).SendAsync("to@example.dk", "Linje 1\r\nLinje 2", "<p>Hej</p>");

            var commands = await server.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Contains(commands, c => c.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(commands, c => c.StartsWith("MAIL FROM:<logbook@example.dk>", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(commands, c => c.StartsWith("RCPT TO:<to@example.dk>", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task With_a_pickup_directory_the_mail_is_written_to_a_file()
        {
            var folder = Path.Combine(Path.GetTempPath(), "logbook-mail-" + Guid.NewGuid().ToString("N"));
            try
            {
                var mail = Smtp(new MailOptions { From = "logbook@example.dk", Smtp = { PickupDirectory = folder } });
                Assert.True(mail.IsConfigured);

                await mail.SendAsync("to@example.dk", "Hej", "<p>Hej</p>");

                Assert.Contains("to@example.dk", await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(folder, "*.eml"))));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
        }

        private static SmtpMailService Smtp(MailOptions options) =>
            new(new TestOptionsMonitor<MailOptions>(options), NullLogger<SmtpMailService>.Instance);

        /// <summary>A minimal SMTP server for one mail; returns the lines it received.</summary>
        private static async Task<List<string>> ReceiveAsync(TcpListener listener)
        {
            using var connection = await listener.AcceptTcpClientAsync();
            listener.Stop();
            using var reader = new StreamReader(connection.GetStream(), Encoding.ASCII);
            using var writer = new StreamWriter(connection.GetStream(), Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
            var lines = new List<string>();
            await writer.WriteLineAsync("220 test");
            var inData = false;
            while (await reader.ReadLineAsync() is { } line)
            {
                lines.Add(line);
                if (inData)
                {
                    if (line != ".") continue;
                    inData = false;
                    await writer.WriteLineAsync("250 OK");
                    return lines;
                }
                if (line.StartsWith("EHLO")) await writer.WriteLineAsync("250-test\r\n250 AUTH LOGIN");
                else if (line.StartsWith("AUTH")) await writer.WriteLineAsync(line.Split(' ').Length > 2 ? "334 UGFzc3dvcmQ6" : "334 VXNlcm5hbWU6");
                else if (line.StartsWith("MAIL") || line.StartsWith("RCPT")) await writer.WriteLineAsync("250 OK");
                else if (line == "DATA") { inData = true; await writer.WriteLineAsync("354 go"); }
                else await writer.WriteLineAsync("235 OK"); // the password
            }
            return lines;
        }

        public void Dispose() => _factory.Dispose();

        private sealed class RecordingMail : IMailService
        {
            public List<(string To, string Subject, string Body)> Sent { get; } = new();

            public bool Fails { get; set; }

            public bool IsConfigured => true;

            public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
            {
                Sent.Add((to, subject, htmlBody));
                return Fails ? throw new InvalidOperationException("smtp down") : Task.CompletedTask;
            }
        }
    }
}
