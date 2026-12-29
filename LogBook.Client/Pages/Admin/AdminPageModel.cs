using LogBook.Client.Infrastructure;
using LogBook.Core.Auth;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin;

/// <summary>
/// Shared base for every page under Pages/Admin. The folder is protected by AuthorizeFolder("/Admin") in Program.cs;
/// the attribute here is belt-and-braces for an admin page mounted elsewhere (Docs/Concepts/Authorization.md, section 4.2).
/// A SuperAdmin-only page (e.g. Site/Log) adds [Authorize(Policy = Policies.SuperAdmin)] to its own model.
/// </summary>
[Authorize(Policy = Policies.AdminArea)]
public abstract class AdminPageModel : PageModel
{
    protected const int PageSize = 20;

    protected AdminPageModel(LogBookContext db, IStringLocalizer<SharedResource> localizer)
    {
        Db = db;
        L = localizer;
    }

    protected internal LogBookContext Db { get; }

    /// <summary>Shared resource strings (Resources/SharedResource.*.resx).</summary>
    protected internal IStringLocalizer<SharedResource> L { get; }

    /// <summary>"FirstName LastName" of the signed-in administrator, for audit columns.</summary>
    protected string ActingUserName => User.Identity?.Name ?? "admin";

    /// <summary>Back to the folder's list with the search, filter and page it was left with.</summary>
    protected RedirectToPageResult RedirectToList() => RedirectToPage("Index", ListQuery.Values(Request));

    protected static int NormalizePage(int? p) => p is > 0 ? p.Value : 1;

    /// <summary>Text shown when a delete is blocked by a foreign key (all relations use DeleteBehavior.Restrict).</summary>
    protected string DeleteBlockedMessage => L["DeleteBlocked"];
}
