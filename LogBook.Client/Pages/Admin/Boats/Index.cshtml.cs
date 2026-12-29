using LogBook.Client.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Boats;

using LogBook.Core.Data;
using LogBook.Core.Enums;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>States to show; all but retired boats when none is chosen.</summary>
    [BindProperty(SupportsGet = true)]
    public List<BaadTilstand> Status { get; set; } = [];

    public Paged<Boats> Boats { get; private set; } = Paged<Boats>.Empty;

    public async Task OnGetAsync(int? p)
    {
        Status = StatusFilter.Selected(Status, Enum.GetValues<BaadTilstand>().Where(s => s != BaadTilstand.Afskaffet).ToArray());
        var query = Db.Boats.AsNoTracking().Include(b => b.BoatTypes).Where(b => Status.Contains(b.State));

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            var isNumber = long.TryParse(q, out var id);
            query = query.Where(b =>
                (b.Name != null && b.Name.Contains(q))
                || (b.BoatTypes.Title != null && b.BoatTypes.Title.Contains(q))
                || (b.Location != null && b.Location.Contains(q))
                || (isNumber && b.BoatId == id));
        }

        Boats = await query.OrderBy(b => b.SortOrder).ThenBy(b => b.Name).ToPagedAsync(NormalizePage(p), PageSize);
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.Boats.AsNoTracking()
            .Include(b => b.BoatTypes)
            .Include(b => b.BoatDifficulties)
            .Include(b => b.Rowers)
            .FirstOrDefaultAsync(b => b.BoatId == id);
        if (item is null) return NotFound();
        var tripCount = await Db.Trips.CountAsync(t => t.BoatId == id);
        var reservationCount = await Db.BoatReservations.CountAsync(r => r.BoatId == id);
        return Partial("_DetailsDialog", new BoatDetails(item, BoatRules.DisplayName(item, this), tripCount, reservationCount));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record BoatDetails(Boats Item, string DisplayName, int TripCount, int ReservationCount);
