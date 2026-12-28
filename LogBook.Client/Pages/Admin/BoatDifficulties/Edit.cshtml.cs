using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatDifficulties;

using LogBook.Core.Data;

public class EditModel : AdminPageModel
{
    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatDifficulties Item { get; private set; } = null!;

    public string DisplayName => DifficultyRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatDifficulties.AsNoTracking().FirstOrDefaultAsync(t => t.DifficultyId == id);
        if (item is null) return NotFound();
        Item = item;
        await DifficultyRules.LoadLookupsAsync(this);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatDifficulties.FirstOrDefaultAsync(t => t.DifficultyId == id);
        if (item is null) return NotFound();

        await TryUpdateModelAsync(item, DifficultyRules.Prefix, DifficultyRules.Bindable);
        await DifficultyRules.ValidateAsync(item, this);

        Item = item;
        if (!ModelState.IsValid)
        {
            await DifficultyRules.LoadLookupsAsync(this);
            return Page();
        }

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
