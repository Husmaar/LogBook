
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatTypes;

using LogBook.Core.Data;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatTypes Item { get; private set; } = new();

    public long NextId { get; private set; }

    public async Task OnGetAsync()
    {
        NextId = await NextIdAsync();
        await BoatTypeRules.LoadLookupsAsync(this);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = new BoatTypes();
        await TryUpdateModelAsync(item, BoatTypeRules.Prefix, BoatTypeRules.Bindable);
        BoatTypeRules.Validate(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            NextId = await NextIdAsync();
            await BoatTypeRules.LoadLookupsAsync(this);
            return Page();
        }

        // BoatTypeId is not database-generated (ValueGeneratedNever); hand out the next free id.
        item.BoatTypeId = await NextIdAsync();
        Db.BoatTypes.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private async Task<long> NextIdAsync() =>
        (await Db.BoatTypes.MaxAsync(t => (long?)t.BoatTypeId) ?? 0) + 1;
}
