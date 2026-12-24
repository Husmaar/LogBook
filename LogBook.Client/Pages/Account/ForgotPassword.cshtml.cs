using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Enums;
using LogBook.Core.Logging;
using LogBook.Core.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Account;

/// <summary>
/// Reset-by-mail, step 1 (Docs/Concepts/Authorization.md, section 5.1, step 5). The response is the same whether or not the
/// mail matched an administrator. Only meaningful with the Local provider and a configured mail service; otherwise the page
/// says so and points to an administrator, who can set a password from Members/Edit.
/// </summary>
[AllowAnonymous]
public class ForgotPasswordModel : PageModel
{
    private readonly AuthProviderInfo _provider;
    private readonly IServiceProvider _services;
    private readonly IAdminUserService _users;
    private readonly IMailService _mail;
    private readonly ILogger<ForgotPasswordModel> _logger;
    private readonly IOptions<LocalAuthOptions> _local;
    private readonly IStringLocalizer<SharedResource> _l;

    public ForgotPasswordModel(
        AuthProviderInfo provider,
        IServiceProvider services,
        IAdminUserService users,
        IMailService mail,
        ILogger<ForgotPasswordModel> logger,
        IOptions<LocalAuthOptions> local,
        IStringLocalizer<SharedResource> localizer)
    {
        _provider = provider;
        _services = services;
        _users = users;
        _mail = mail;
        _logger = logger;
        _local = local;
        _l = localizer;
    }

    public bool IsAvailable => _provider.IsLocal && _mail.IsConfigured;

    [BindProperty]
    public string? Mail { get; set; }

    public bool Sent { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!IsAvailable) return Page();

        if (!string.IsNullOrWhiteSpace(Mail))
        {
            var member = await _users.FindByMailAsync(Mail, cancellationToken);
            if (member is not null && member.MemberStatus != MedlemsStatus.Udmeldt
                && await _users.ResolveRoleAsync(member.MemberNumber, cancellationToken) is not null)
            {
                var signIn = _services.GetRequiredService<LocalSignInService>();
                var token = signIn.CreateResetToken(member);
                var link = Url.Page("ResetPassword", null, new { token }, Request.Scheme)!;
                try
                {
                    await _mail.SendAsync(member.Email!, _l["Auth_ResetMailSubject"], _l["Auth_ResetMailBody", link, _local.Value.ResetTokenHours], cancellationToken);
                    _logger.LogInformation(LogStatusKoder.PasswordReset.ToEventId(), "Password reset mail sent to {MemberNumber}", member.MemberNumber);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // An error page here would reveal that the address belongs to an administrator.
                    _logger.LogError(ex, "Sending the password reset mail failed for {MemberNumber}", member.MemberNumber);
                }
            }
        }

        Sent = true;
        return Page();
    }
}
