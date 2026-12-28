using LogBook.Client.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace LogBook.Client.Pages.Admin.BoatDifficulties;

using LogBook.Core.Data;

internal static class DifficultyRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<BoatDifficulties, object?>>[] Bindable =
    [
        x => x.Title, x => x.BoatTypeId, x => x.Example, x => x.Description,
    ];

    public static async Task ValidateAsync(BoatDifficulties d, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        if (string.IsNullOrWhiteSpace(d.Title))
            modelState.AddModelError($"{Prefix}.{nameof(d.Title)}", L["FieldRequired", L["Title"].Value]);
        if (d.Title?.Length > 45)
            modelState.AddModelError($"{Prefix}.{nameof(d.Title)}", L["MaxLength", 45]);
        // Checked for existence rather than "> 0": id 0 is a real row in BoatTypes.
        if (!await page.Db.BoatTypes.AnyAsync(t => t.BoatTypeId == d.BoatTypeId))
            modelState.SetError($"{Prefix}.{nameof(d.BoatTypeId)}", L["ChooseBoatType"]);
        if (d.Example?.Length > 45)
            modelState.AddModelError($"{Prefix}.{nameof(d.Example)}", L["MaxLength", 45]);
        if (d.Description?.Length > 255)
            modelState.AddModelError($"{Prefix}.{nameof(d.Description)}", L["MaxLength", 255]);
    }

    public static async Task LoadLookupsAsync(AdminPageModel page)
    {
        page.ViewData["BoatTypes"] = await Lookups.BoatTypesAsync(page.Db, page.L);
    }

    public static string DisplayName(BoatDifficulties d, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(d.Title) ? page.L["DifficultyFallbackName", d.DifficultyId] : d.Title;
}
