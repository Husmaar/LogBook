#nullable enable
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

namespace LogBook.Core.Services
{
    /// <summary>Stands in for a real mail service until SMTP settings exist. Nothing is sent; the attempt is logged.</summary>
    public sealed class NoMailService : IMailService
    {
        private readonly ILogger<NoMailService> _logger;

        public NoMailService(ILogger<NoMailService> logger)
        {
            _logger = logger;
        }

        public bool IsConfigured => false;

        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            _logger.LogWarning("Mail is not configured; not sending '{Subject}'", subject);
            return Task.CompletedTask;
        }
    }
}
