
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Destinations;

using LogBook.Core.Data;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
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
        Item = item;

        Db.Destinations.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, L["DestinationDeleteBlocked"]);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
