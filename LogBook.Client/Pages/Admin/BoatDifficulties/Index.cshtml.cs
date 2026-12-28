using LogBook.Client.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatDifficulties;

using LogBook.Core.Data;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public Paged<BoatDifficulties> BoatDifficulties { get; private set; } = Paged<BoatDifficulties>.Empty;

    public async Task OnGetAsync(int? p)
    {
        var query = Db.BoatDifficulties.AsNoTracking().Include(d => d.BoatTypes).AsQueryable();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            query = query.Where(d =>
                (d.Title != null && d.Title.Contains(q))
                || (d.Example != null && d.Example.Contains(q))
                || (d.Description != null && d.Description.Contains(q))
                || (d.BoatTypes.Title != null && d.BoatTypes.Title.Contains(q)));
        }

        BoatDifficulties = await query
            .OrderBy(d => d.BoatTypes.SortOrder).ThenBy(d => d.BoatTypes.Title).ThenBy(d => d.Title).ThenBy(d => d.DifficultyId)
            .ToPagedAsync(NormalizePage(p), PageSize);
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.BoatDifficulties.AsNoTracking()
            .Include(d => d.BoatTypes)
            .FirstOrDefaultAsync(d => d.DifficultyId == id);
        if (item is null) return NotFound();
        var boatCount = await Db.Boats.CountAsync(b => b.DifficultyId == id);
        return Partial("_DetailsDialog", new DifficultyDetails(item, DifficultyRules.DisplayName(item, this), boatCount));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record DifficultyDetails(BoatDifficulties Item, string DisplayName, int BoatCount);
