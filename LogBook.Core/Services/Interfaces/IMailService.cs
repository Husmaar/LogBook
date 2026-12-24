#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace LogBook.Core.Services
{
    /// <summary>
    /// Outgoing mail: the password-reset flow (Docs/Concepts/Authorization.md, section 5.1) and reports of damaged boats.
    /// Implemented by <see cref="SmtpMailService"/>, which sends nothing until the Mail section is filled in.
    /// </summary>
    public interface IMailService
    {
        /// <summary>True when a mail can actually be delivered; pages hide mail-dependent features otherwise.</summary>
        bool IsConfigured { get; }

        Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
    }
}
