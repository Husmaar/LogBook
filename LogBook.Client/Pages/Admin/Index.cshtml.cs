using LogBook.Client.Infrastructure;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Admin;

public class IndexModel : AdminPageModel
{
    private readonly AdminOptions _options;

    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer, IOptions<AdminOptions> options) : base(db, localizer)
    {
        _options = options.Value;
    }

    /// <summary>Admin landing page: Members, or Boats when Admin:ShowMembersMenu hides the Members entry.</summary>
    public IActionResult OnGet() => RedirectToPage(_options.ShowMembersMenu ? "/Admin/Members/Index" : "/Admin/Boats/Index");
}
