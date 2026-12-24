
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Destinations;

using LogBook.Core.Data;

public class EditModel : AdminPageModel
{
    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Destinations Item { get; private set; } = null!;

    public string DisplayName => DestinationRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.Destinations.AsNoTracking().FirstOrDefaultAsync(d => d.DestinationId == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.Destinations.FirstOrDefaultAsync(d => d.DestinationId == id);
        if (item is null) return NotFound();

        await TryUpdateModelAsync(item, DestinationRules.Prefix, DestinationRules.Bindable);
        DestinationRules.Validate(item, this);

        Item = item;
        if (!ModelState.IsValid) return Page();

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
