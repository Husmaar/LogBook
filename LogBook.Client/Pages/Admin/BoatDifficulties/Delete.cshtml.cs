using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatDifficulties;

using LogBook.Core.Data;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatDifficulties Item { get; private set; } = null!;

    /// <summary>Boats that lose their difficulty when it is deleted.</summary>
    public int BoatCount { get; private set; }

    public string DisplayName => DifficultyRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatDifficulties.AsNoTracking().FirstOrDefaultAsync(t => t.DifficultyId == id);
        if (item is null) return NotFound();
        Item = item;
        BoatCount = await Db.Boats.CountAsync(b => b.DifficultyId == id);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatDifficulties.FirstOrDefaultAsync(t => t.DifficultyId == id);
        if (item is null) return NotFound();

        // A boat's difficulty is optional, so its boats are kept without one. One SaveChanges is one transaction.
        foreach (var boat in await Db.Boats.Where(b => b.DifficultyId == id).ToListAsync())
            boat.DifficultyId = null;
        Db.BoatDifficulties.Remove(item);
        await Db.SaveChangesAsync();

        return RedirectToPage("Index");
    }
}
