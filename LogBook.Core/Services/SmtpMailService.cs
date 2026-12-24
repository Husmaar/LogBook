#nullable enable
using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Services
{
    /// <summary>
    /// Sends mail through the SMTP server in Mail:Smtp, or writes it to Mail:Smtp:PickupDirectory when that is set. Without a
    /// sender and one of the two nothing is sent; the attempt is logged.
    /// </summary>
    public sealed class SmtpMailService : IMailService
    {
        private readonly IOptionsMonitor<MailOptions> _options;
        private readonly ILogger<SmtpMailService> _logger;

        public SmtpMailService(IOptionsMonitor<MailOptions> options, ILogger<SmtpMailService> logger)
        {
            _options = options;
            _logger = logger;
        }

        public bool IsConfigured
        {
            get
            {
                var options = _options.CurrentValue;
                return !string.IsNullOrWhiteSpace(options.From)
                    && (!string.IsNullOrWhiteSpace(options.Smtp.Host) || !string.IsNullOrWhiteSpace(options.Smtp.PickupDirectory));
            }
        }

        public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                _logger.LogWarning("Mail is not configured; nothing was sent");
                return;
            }

            var options = _options.CurrentValue;
            var smtp = options.Smtp;

            using var message = new MailMessage
            {
                From = new MailAddress(options.From, options.FromName, Encoding.UTF8),
                // Line breaks are not allowed in a subject, and it can hold a boat name.
                Subject = subject.ReplaceLineEndings(" "),
                SubjectEncoding = Encoding.UTF8,
                Body = htmlBody,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true,
            };
            message.To.Add(new MailAddress(to));

            using var client = string.IsNullOrWhiteSpace(smtp.PickupDirectory) ? NetworkClient(smtp) : PickupClient(smtp.PickupDirectory);

            // SmtpClient.Timeout does not apply to SendMailAsync.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(smtp.TimeoutSeconds));
            await client.SendMailAsync(message, timeout.Token);
        }

        private static SmtpClient NetworkClient(SmtpOptions smtp)
        {
            var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                EnableSsl = smtp.EnableSsl,
                UseDefaultCredentials = false,
            };
            if (!string.IsNullOrEmpty(smtp.User)) client.Credentials = new NetworkCredential(smtp.User, smtp.Password);
            return client;
        }

        private static SmtpClient PickupClient(string directory)
        {
            // SmtpClient wants an absolute path to a folder that exists.
            var folder = Directory.CreateDirectory(directory);
            return new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = folder.FullName };
        }
    }
}
