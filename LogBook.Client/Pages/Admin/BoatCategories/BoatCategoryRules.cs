
namespace LogBook.Client.Pages.Admin.BoatCategories;

using LogBook.Core.Data;

internal static class BoatCategoryRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<BoatCategories, object?>>[] Bindable =
    [
        x => x.Title,
    ];

    public static void Validate(BoatCategories k, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        if (string.IsNullOrWhiteSpace(k.Title))
            modelState.AddModelError($"{Prefix}.{nameof(k.Title)}", L["FieldRequired", L["Title"].Value]);
        if (k.Title?.Length > 50)
            modelState.AddModelError($"{Prefix}.{nameof(k.Title)}", L["MaxLength", 50]);
    }

    public static string DisplayName(BoatCategories k, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(k.Title) ? page.L["CategoryFallbackName", k.BoatCategoryId] : k.Title;
}
