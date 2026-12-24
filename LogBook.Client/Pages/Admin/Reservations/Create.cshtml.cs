using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Reservations;

public class CreateModel : AdminPageModel
{
    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public BoatReservations Item { get; private set; } = NewDefault();

    public async Task OnGetAsync()
    {
        await ReservationRules.LoadLookupsAsync(this);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = NewDefault();
        await TryUpdateModelAsync(item, ReservationRules.Prefix, ReservationRules.Bindable);
        await ReservationRules.ValidateAsync(item, this);

        if (!ModelState.IsValid)
        {
            Item = item;
            await ReservationRules.LoadLookupsAsync(this);
            return Page();
        }

        Db.BoatReservations.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private static BoatReservations NewDefault()
    {
        var start = DateTime.Today.AddDays(1).AddHours(10);
        return new BoatReservations { Display = 1, StartTime = start, EndTime = start.AddHours(2) };
    }
}
