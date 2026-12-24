using System.Text.Encodings.Web;

using LogBook.Core.Data;
using LogBook.Core.Services;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Infrastructure;

/// <summary>Mails a damage report from the kiosk to the recipients in Mail:BoatDamage.</summary>
public sealed class BoatDamageMail : IBoatDamageNotifier
{
    private readonly IMailService _mail;
    private readonly IOptionsMonitor<MailOptions> _options;
    private readonly IStringLocalizer<SharedResource> _l;
    private readonly ILogger<BoatDamageMail> _logger;

    public BoatDamageMail(
        IMailService mail,
        IOptionsMonitor<MailOptions> options,
        IStringLocalizer<SharedResource> localizer,
        ILogger<BoatDamageMail> logger)
    {
        _mail = mail;
        _options = options;
        _l = localizer;
        _logger = logger;
    }

    public async Task NotifyAsync(Boats boat, long? boatCategoryId, Rowers reportedBy, string? description, string? message)
    {
        if (!_mail.IsConfigured) return;

        var subject = _l["DamageMail_Subject", boat.Name ?? ""].Value;
        var body = _l["DamageMail_Body",
            Encode($"{reportedBy.FirstName} {reportedBy.LastName}".Trim()),
            Encode(boat.Name),
            Encode(EnumText.Name(_l, boat.State)),
            Encode(description),
            Encode(message)].Value;

        foreach (var recipient in Recipients(boatCategoryId))
        {
            try
            {
                await _mail.SendAsync(recipient, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sending the damage mail failed for boat {BoatId}", boat.BoatId);
            }
        }
    }

    private IEnumerable<string> Recipients(long? boatCategoryId)
    {
        var options = _options.CurrentValue.BoatDamage;
        var recipients = boatCategoryId is { } id
            && options.RecipientsByCategory.TryGetValue(id.ToString(), out var forCategory)
            && forCategory is { Length: > 0 }
                ? forCategory
                : options.Recipients;
        return recipients.Where(r => !string.IsNullOrWhiteSpace(r));
    }

    // The texts come from the kiosk, which needs no login.
    private static string Encode(string? text) =>
        HtmlEncoder.Default.Encode((text ?? "").ReplaceLineEndings("\n")).Replace("&#xA;", "<br/>");
}
