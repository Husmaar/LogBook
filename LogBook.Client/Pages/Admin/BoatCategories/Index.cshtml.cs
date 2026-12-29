using LogBook.Client.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.BoatCategories;

using LogBook.Core.Data;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public IReadOnlyList<BoatCategoryRow> Categories { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Categories = await Db.BoatCategories.AsNoTracking().OrderBy(k => k.Title)
            .Select(k => new BoatCategoryRow(k.BoatCategoryId, k.Title, k.BoatTypes.Count))
            .ToListAsync();
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.BoatCategories.AsNoTracking().FirstOrDefaultAsync(k => k.BoatCategoryId == id);
        if (item is null) return NotFound();
        var boatTypes = await Db.BoatTypes.AsNoTracking()
            .Where(t => t.BoatCategoryId == id)
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Title)
            .Select(t => t.Title ?? string.Empty)
            .ToListAsync();
        return Partial("_DetailsDialog", new BoatCategoryDetails(item, BoatCategoryRules.DisplayName(item, this), boatTypes));
    }
}

/// <summary>One row of the category list.</summary>
public sealed record BoatCategoryRow(long Id, string? Title, int BoatTypeCount);

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record BoatCategoryDetails(BoatCategories Item, string DisplayName, IReadOnlyList<string> BoatTypes);
