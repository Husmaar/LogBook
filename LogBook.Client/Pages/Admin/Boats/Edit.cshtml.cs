
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Boats;

using LogBook.Core.Data;

public class EditModel : AdminPageModel
{
    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Boats Item { get; private set; } = null!;

    public string DisplayName => BoatRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.Boats.AsNoTracking().FirstOrDefaultAsync(b => b.BoatId == id);
        if (item is null) return NotFound();
        Item = item;
        await BoatRules.LoadLookupsAsync(this);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.Boats.FirstOrDefaultAsync(b => b.BoatId == id);
        if (item is null) return NotFound();

        await TryUpdateModelAsync(item, BoatRules.Prefix, BoatRules.Bindable);
        await BoatRules.ValidateAsync(item, this);

        Item = item;
        if (!ModelState.IsValid)
        {
            await BoatRules.LoadLookupsAsync(this);
            return Page();
        }

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
