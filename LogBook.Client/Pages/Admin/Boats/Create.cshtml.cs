using LogBook.Core.Enums;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Boats;

using LogBook.Core.Data;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Boats Item { get; private set; } = NewDefault();

    public async Task OnGetAsync()
    {
        await BoatRules.LoadLookupsAsync(this);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = NewDefault();
        await TryUpdateModelAsync(item, BoatRules.Prefix, BoatRules.Bindable);
        await BoatRules.ValidateAsync(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            await BoatRules.LoadLookupsAsync(this);
            return Page();
        }

        Db.Boats.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private static Boats NewDefault() => new()
    {
        State = BaadTilstand.Funktionsdygtig,
        Permission = 1,
        Seats = 1,
    };
}
