using LogBook.Client.Infrastructure;

namespace LogBook.Client.Pages.Admin.BoatTypes;

using LogBook.Core.Data;

internal static class BoatTypeRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<BoatTypes, object?>>[] Bindable =
    [
        x => x.Title, x => x.Description, x => x.BoatCategoryId, x => x.SortOrder,
    ];

    public static void Validate(BoatTypes t, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        if (string.IsNullOrWhiteSpace(t.Title))
            modelState.AddModelError($"{Prefix}.{nameof(t.Title)}", L["FieldRequired", L["Title"].Value]);
        if (t.Title?.Length > 50)
            modelState.AddModelError($"{Prefix}.{nameof(t.Title)}", L["MaxLength", 50]);
        if (t.Description?.Length > 255)
            modelState.AddModelError($"{Prefix}.{nameof(t.Description)}", L["MaxLength", 255]);
    }

    public static async Task LoadLookupsAsync(AdminPageModel page)
    {
        page.ViewData["BoatCategories"] = await Lookups.BoatCategoriesAsync(page.Db, page.L);
    }

    public static string DisplayName(BoatTypes t, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(t.Title) ? page.L["BoatTypeFallbackName", t.BoatTypeId] : t.Title;
}
