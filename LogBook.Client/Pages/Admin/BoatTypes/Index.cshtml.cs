using LogBook.Client.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatTypes;

using LogBook.Core.Data;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public IReadOnlyList<BoatTypes> BoatTypes { get; private set; } = [];

    public async Task OnGetAsync()
    {
        BoatTypes = await Db.BoatTypes.AsNoTracking().Include(t => t.BoatCategories).OrderBy(t => t.SortOrder).ThenBy(t => t.Title).ToListAsync();
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.BoatTypes.AsNoTracking()
            .Include(t => t.BoatCategories)
            .FirstOrDefaultAsync(t => t.BoatTypeId == id);
        if (item is null) return NotFound();
        var boatCount = await Db.Boats.CountAsync(b => b.BoatTypeId == id);
        var difficultyCount = await Db.BoatDifficulties.CountAsync(s => s.BoatTypeId == id);
        return Partial("_DetailsDialog", new BoatTypeDetails(item, BoatTypeRules.DisplayName(item, this), boatCount, difficultyCount));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record BoatTypeDetails(BoatTypes Item, string DisplayName, int BoatCount, int DifficultyCount);
