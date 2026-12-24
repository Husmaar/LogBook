
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatTypes;

using LogBook.Core.Data;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatTypes Item { get; private set; } = null!;

    public string DisplayName => BoatTypeRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatTypes.AsNoTracking().FirstOrDefaultAsync(t => t.BoatTypeId == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatTypes.FirstOrDefaultAsync(t => t.BoatTypeId == id);
        if (item is null) return NotFound();
        Item = item;

        Db.BoatTypes.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, L["BoatTypeDeleteBlocked"]);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
