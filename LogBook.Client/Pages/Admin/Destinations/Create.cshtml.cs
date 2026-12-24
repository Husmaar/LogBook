
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Destinations;

using LogBook.Core.Data;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Destinations Item { get; private set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = new Destinations();
        await TryUpdateModelAsync(item, DestinationRules.Prefix, DestinationRules.Bindable);
        DestinationRules.Validate(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            return Page();
        }

        Db.Destinations.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
