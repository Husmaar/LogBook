#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Services
{
    /// <summary>
    /// Outgoing mail. The password-reset flow is the first consumer (Docs/Concepts/Authorization.md, section 5.1); until SMTP
    /// is configured the registered implementation is <see cref="NoMailService"/>, which only logs.
    /// </summary>
    public interface IMailService
    {
        /// <summary>True when a mail can actually be delivered; pages hide mail-dependent features otherwise.</summary>
        bool IsConfigured { get; }

        Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
    }
}
