using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Reservations;

public class EditModel : AdminPageModel
{
    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatReservations Item { get; private set; } = null!;

    public string DisplayName => ReservationRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatReservations.AsNoTracking().FirstOrDefaultAsync(r => r.ReservationId == id);
        if (item is null) return NotFound();
        Item = item;
        await ReservationRules.LoadLookupsAsync(this);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatReservations.FirstOrDefaultAsync(r => r.ReservationId == id);
        if (item is null) return NotFound();

        await TryUpdateModelAsync(item, ReservationRules.Prefix, ReservationRules.Bindable);
        await ReservationRules.ValidateAsync(item, this);

        Item = item;
        if (!ModelState.IsValid)
        {
            await ReservationRules.LoadLookupsAsync(this);
            return Page();
        }

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
