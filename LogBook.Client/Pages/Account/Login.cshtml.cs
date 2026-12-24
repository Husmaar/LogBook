using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Auth.Oidc;
using LogBook.Core.Services;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Account;

/// <summary>
/// The cookie's LoginPath (Docs/Concepts/Authorization.md, section 5). With the Local provider this is the username/password
/// form; with Oidc an unauthenticated request is challenged straight to the identity provider and this page is only a
/// one-button "Log ind med …" for people who navigate to it by hand.
/// </summary>
[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly AuthProviderInfo _provider;
    private readonly IServiceProvider _services;
    private readonly IOptions<OidcAuthOptions> _oidc;
    private readonly IMailService _mail;
    private readonly IStringLocalizer<SharedResource> _l;

    public LoginModel(
        AuthProviderInfo provider,
        IServiceProvider services,
        IOptions<OidcAuthOptions> oidc,
        IMailService mail,
        IStringLocalizer<SharedResource> localizer)
    {
        _provider = provider;
        _services = services;
        _oidc = oidc;
        _mail = mail;
        _l = localizer;
    }

    public bool IsLocal => _provider.IsLocal;

    public string ProviderDisplayName => _oidc.Value.DisplayName;

    /// <summary>The reset-by-mail link is only offered once mail can actually be sent (section 5.1).</summary>
    public bool ShowForgotPassword => IsLocal && _mail.IsConfigured;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public string? Login { get; set; }

    [BindProperty]
    public string? Password { get; set; }

    [TempData]
    public string? Message { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(SafeReturnUrl());
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!IsLocal) return RedirectToPage();

        var signIn = _services.GetRequiredService<LocalSignInService>();
        var result = await signIn.SignInAsync(Login, Password, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Status == LocalSignInStatus.LockedOut ? _l["Auth_LockedOut"] : _l["Auth_LoginFailed"]);
            Password = null;
            return Page();
        }

        var properties = new AuthenticationProperties { IsPersistent = false };
        properties.Items[AdminCookieEvents.ValidatedAtKey] = DateTimeOffset.UtcNow.ToString("O");
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, result.Principal!, properties);
        return LocalRedirect(SafeReturnUrl());
    }

    /// <summary>The "Log ind med …" button of the Oidc provider.</summary>
    public IActionResult OnPostOidc()
    {
        if (_provider.IsLocal) return RedirectToPage();
        return Challenge(new AuthenticationProperties { RedirectUri = SafeReturnUrl() }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    private string SafeReturnUrl() =>
        !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : Url.Page("/Admin/Index")!;
}
