
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Boats;

using LogBook.Core.Data;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Boats Item { get; private set; } = null!;

    public string DisplayName => BoatRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.Boats.AsNoTracking().FirstOrDefaultAsync(b => b.BoatId == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.Boats.FirstOrDefaultAsync(b => b.BoatId == id);
        if (item is null) return NotFound();
        Item = item;

        Db.Boats.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, L["BoatDeleteBlocked"]);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
