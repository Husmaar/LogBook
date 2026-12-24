using LogBook.Client.Infrastructure;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Reservations;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public Paged<BoatReservations> Reservations { get; private set; } = Paged<BoatReservations>.Empty;

    public async Task OnGetAsync(int? p)
    {
        var query = Db.BoatReservations.AsNoTracking().Include(r => r.Boats).AsQueryable();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            query = query.Where(r =>
                (r.Title != null && r.Title.Contains(q))
                || (r.Boats.Name != null && r.Boats.Name.Contains(q)));
        }

        Reservations = await query.OrderByDescending(r => r.StartTime).ToPagedAsync(NormalizePage(p), PageSize);
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.BoatReservations.AsNoTracking()
            .Include(r => r.Boats)
            .FirstOrDefaultAsync(r => r.ReservationId == id);
        if (item is null) return NotFound();
        return Partial("_DetailsDialog", new ReservationDetails(item, ReservationRules.DisplayName(item, this)));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record ReservationDetails(BoatReservations Item, string DisplayName);
