using LogBook.Client.Infrastructure;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Admin;

public class IndexModel : AdminPageModel
{
    private readonly AdminFeatures _features;

    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer, IOptions<FeaturesOptions> options) : base(db, localizer)
    {
        _features = options.Value.Admin;
    }

    /// <summary>Admin landing page: Members, or Boats when Features:Admin:Menu:Members hides the Members entry.</summary>
    public IActionResult OnGet() => RedirectToPage(_features.Menu.Members ? "/Admin/Members/Index" : "/Admin/Boats/Index");
}
