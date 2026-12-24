using LogBook.Core.Auth;
using LogBook.Core.Auth.Oidc;
using LogBook.Core.Enums;
using LogBook.Core.Logging;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Account;

/// <summary>
/// Signs out of the cookie (POST only, anti-forgery protected). With the Oidc provider and Auth:Oidc:SignOutOfProvider the
/// browser is also sent to the identity provider's end-session endpoint.
/// </summary>
[AllowAnonymous]
public class LogoutModel : PageModel
{
    private readonly AuthProviderInfo _provider;
    private readonly IOptions<OidcAuthOptions> _oidc;
    private readonly ILogger<LogoutModel> _logger;

    public LogoutModel(AuthProviderInfo provider, IOptions<OidcAuthOptions> oidc, ILogger<LogoutModel> logger)
    {
        _provider = provider;
        _oidc = oidc;
        _logger = logger;
    }

    public bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    public IActionResult OnGet() => IsSignedIn ? Page() : RedirectToPage("Login");

    public IActionResult OnPost()
    {
        if (IsSignedIn)
        {
            _logger.LogInformation(LogStatusKoder.Logout.ToEventId(), "Logout {MemberNumber}", AdminPrincipal.MemberNumber(User));
        }

        var properties = new AuthenticationProperties { RedirectUri = Url.Page("Login") };
        if (_provider.IsOidc && _oidc.Value.SignOutOfProvider)
        {
            return SignOut(properties, CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme);
        }
        return SignOut(properties, CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
