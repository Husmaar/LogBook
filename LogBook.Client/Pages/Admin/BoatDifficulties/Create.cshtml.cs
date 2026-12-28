using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatDifficulties;

using LogBook.Core.Data;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatDifficulties Item { get; private set; } = new();

    public long NextId { get; private set; }

    public async Task OnGetAsync()
    {
        NextId = await NextIdAsync();
        await DifficultyRules.LoadLookupsAsync(this);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = new BoatDifficulties();
        await TryUpdateModelAsync(item, DifficultyRules.Prefix, DifficultyRules.Bindable);
        await DifficultyRules.ValidateAsync(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            NextId = await NextIdAsync();
            await DifficultyRules.LoadLookupsAsync(this);
            return Page();
        }

        // DifficultyId is not database-generated (ValueGeneratedNever); hand out the next free id.
        item.DifficultyId = await NextIdAsync();
        Db.BoatDifficulties.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private async Task<long> NextIdAsync() =>
        (await Db.BoatDifficulties.MaxAsync(t => (long?)t.DifficultyId) ?? 0) + 1;
}
