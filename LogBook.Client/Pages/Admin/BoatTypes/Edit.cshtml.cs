
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatTypes;

using LogBook.Core.Data;

public class EditModel : AdminPageModel
{
    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatTypes Item { get; private set; } = null!;

    public string DisplayName => BoatTypeRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatTypes.AsNoTracking().FirstOrDefaultAsync(t => t.BoatTypeId == id);
        if (item is null) return NotFound();
        Item = item;
        await BoatTypeRules.LoadLookupsAsync(this);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatTypes.FirstOrDefaultAsync(t => t.BoatTypeId == id);
        if (item is null) return NotFound();

        await TryUpdateModelAsync(item, BoatTypeRules.Prefix, BoatTypeRules.Bindable);
        BoatTypeRules.Validate(item, this);

        Item = item;
        if (!ModelState.IsValid)
        {
            await BoatTypeRules.LoadLookupsAsync(this);
            return Page();
        }

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
