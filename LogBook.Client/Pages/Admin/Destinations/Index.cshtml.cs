using LogBook.Client.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Destinations;

using LogBook.Core.Data;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public Paged<Destinations> Destinations { get; private set; } = Paged<Destinations>.Empty;

    public async Task OnGetAsync(int? p)
    {
        var query = Db.Destinations.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            query = query.Where(d => d.Name.Contains(q));
        }

        Destinations = await query.OrderBy(d => d.Name).ToPagedAsync(NormalizePage(p), PageSize);
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.Destinations.AsNoTracking().FirstOrDefaultAsync(d => d.DestinationId == id);
        if (item is null) return NotFound();
        var tripCount = await Db.Trips.CountAsync(t => t.DestinationId == id);
        return Partial("_DetailsDialog", new DestinationDetails(item, DestinationRules.DisplayName(item, this), tripCount));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record DestinationDetails(Destinations Item, string DisplayName, int TripCount);
