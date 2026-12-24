using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Data;
using LogBook.Core.Validation;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Account;

/// <summary>
/// Reset-by-mail, step 2 (Docs/Concepts/Authorization.md, section 5.1, step 5): validates the token from the mail link,
/// enforces the password rules and stores a new hash, which also invalidates the token because PasswordSetAt changes.
/// </summary>
[AllowAnonymous]
public class ResetPasswordModel : PageModel
{
    private readonly AuthProviderInfo _provider;
    private readonly IServiceProvider _services;
    private readonly IOptions<AuthOptions> _auth;
    private readonly IStringLocalizer<SharedResource> _l;

    public ResetPasswordModel(AuthProviderInfo provider, IServiceProvider services, IOptions<AuthOptions> auth, IStringLocalizer<SharedResource> localizer)
    {
        _provider = provider;
        _services = services;
        _auth = auth;
        _l = localizer;
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public string? Password { get; set; }

    [BindProperty]
    public string? Repeat { get; set; }

    public bool TokenValid { get; private set; }

    public string? MemberName { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var member = await ValidateAsync(cancellationToken);
        TokenValid = member is not null;
        MemberName = member is null ? null : AdminUserService.DisplayName(member);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var member = await ValidateAsync(cancellationToken);
        if (member is null)
        {
            TokenValid = false;
            return Page();
        }
        TokenValid = true;
        MemberName = AdminUserService.DisplayName(member);

        var error = PasswordValidation.Validate(Password, member, _auth.Value.ClubName);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(Password), error == PasswordValidation.PasswordTooShort
                ? _l[error, PasswordValidation.MinLength]
                : _l[error]);
        }
        else if (Password != Repeat)
        {
            ModelState.AddModelError(nameof(Repeat), _l["Auth_PasswordsDiffer"]);
        }
        if (!ModelState.IsValid) return Page();

        var signIn = _services.GetRequiredService<LocalSignInService>();
        await signIn.ResetPasswordAsync(member, Password!, cancellationToken);

        TempData["Message"] = _l["Auth_PasswordChanged"].Value;
        return RedirectToPage("Login");
    }

    private async Task<Rowers?> ValidateAsync(CancellationToken cancellationToken)
    {
        if (!_provider.IsLocal) return null;
        var signIn = _services.GetRequiredService<LocalSignInService>();
        return await signIn.ValidateResetTokenAsync(Token, cancellationToken);
    }
}
