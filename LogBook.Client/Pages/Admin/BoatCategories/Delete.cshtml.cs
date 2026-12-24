
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatCategories;

using LogBook.Core.Data;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatCategories Item { get; private set; } = null!;

    public string DisplayName => BoatCategoryRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatCategories.AsNoTracking().FirstOrDefaultAsync(k => k.BoatCategoryId == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatCategories.FirstOrDefaultAsync(k => k.BoatCategoryId == id);
        if (item is null) return NotFound();
        Item = item;

        Db.BoatCategories.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, L["BoatCategoryDeleteBlocked"]);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
