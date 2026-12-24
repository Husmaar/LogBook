
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatCategories;

using LogBook.Core.Data;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatCategories Item { get; private set; } = new();

    public long NextId { get; private set; }

    public async Task OnGetAsync()
    {
        NextId = await NextIdAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = new BoatCategories();
        await TryUpdateModelAsync(item, BoatCategoryRules.Prefix, BoatCategoryRules.Bindable);
        BoatCategoryRules.Validate(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            NextId = await NextIdAsync();
            return Page();
        }

        // BoatCategoryId is not database-generated (ValueGeneratedNever); hand out the next free id.
        item.BoatCategoryId = await NextIdAsync();
        Db.BoatCategories.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private async Task<long> NextIdAsync() =>
        (await Db.BoatCategories.MaxAsync(k => (long?)k.BoatCategoryId) ?? 0) + 1;
}
