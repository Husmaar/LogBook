using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Reservations;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatReservations Item { get; private set; } = null!;

    public string DisplayName => ReservationRules.DisplayName(Item, this);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.BoatReservations.AsNoTracking().FirstOrDefaultAsync(r => r.ReservationId == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.BoatReservations.FirstOrDefaultAsync(r => r.ReservationId == id);
        if (item is null) return NotFound();
        Item = item;

        Db.BoatReservations.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, DeleteBlockedMessage);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
