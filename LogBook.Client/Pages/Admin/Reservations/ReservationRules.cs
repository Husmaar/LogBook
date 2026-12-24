using LogBook.Client.Infrastructure;
using LogBook.Core.Data;

using Microsoft.EntityFrameworkCore;

namespace LogBook.Client.Pages.Admin.Reservations;

internal static class ReservationRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<BoatReservations, object?>>[] Bindable =
    [
        x => x.BoatId, x => x.Title, x => x.StartTime, x => x.EndTime, x => x.Display, x => x.Message,
    ];

    public static async Task ValidateAsync(BoatReservations r, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        if (!await page.Db.Boats.AnyAsync(b => b.BoatId == r.BoatId))
            modelState.SetError($"{Prefix}.{nameof(r.BoatId)}", L["ChooseBoatValidation"]);
        if (r.StartTime == default)
            modelState.AddModelError($"{Prefix}.{nameof(r.StartTime)}", L["FieldRequired", L["StartTime"].Value]);
        if (r.EndTime == default)
            modelState.AddModelError($"{Prefix}.{nameof(r.EndTime)}", L["FieldRequired", L["EndTime"].Value]);
        if (r.StartTime != default && r.EndTime != default && r.EndTime <= r.StartTime)
            modelState.AddModelError($"{Prefix}.{nameof(r.EndTime)}", L["EndAfterStart"]);
        if (r.Title?.Length > 255)
            modelState.AddModelError($"{Prefix}.{nameof(r.Title)}", L["MaxLength", 255]);
    }

    public static async Task LoadLookupsAsync(AdminPageModel page)
    {
        page.ViewData["Boats"] = await Lookups.BoatsAsync(page.Db, page.L);
    }

    public static string DisplayName(BoatReservations r, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(r.Title) ? page.L["ReservationFallbackName", r.ReservationId] : r.Title;
}
