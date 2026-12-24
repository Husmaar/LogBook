using LogBook.Core.Auth.Oidc;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LogBook.Client.Pages.Account;

/// <summary>
/// The cookie's AccessDeniedPath, and where a rejected OIDC login lands (Docs/Concepts/Authorization.md, section 5.2.1) with
/// the e-mail that was tried so an administrator can fix the member's mail. The old /Logbog/AccessDenied URL still maps here.
/// </summary>
[AllowAnonymous]
public class AccessDeniedModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Reason { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Email { get; set; }

    public bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    public OidcRejection? Rejection =>
        Enum.TryParse<OidcRejection>(Reason, ignoreCase: true, out var rejection) ? rejection : null;

    public void OnGet()
    {
    }
}
