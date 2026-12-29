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

    public IReadOnlyList<BoatDifficulties> BoatDifficulties { get; private set; } = [];

    public async Task OnGetAsync()
    {
        BoatDifficulties = await Db.BoatDifficulties.AsNoTracking().Include(d => d.BoatTypes)
            .OrderBy(d => d.BoatTypes.SortOrder).ThenBy(d => d.BoatTypes.Title).ThenBy(d => d.Title).ThenBy(d => d.DifficultyId)
            .ToListAsync();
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
