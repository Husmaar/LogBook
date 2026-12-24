
namespace LogBook.Client.Pages.Admin.Destinations;

using LogBook.Core.Data;

internal static class DestinationRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<Destinations, object?>>[] Bindable =
    [
        x => x.Name, x => x.DistanceKm,
    ];

    public static void Validate(Destinations d, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        if (string.IsNullOrWhiteSpace(d.Name))
            modelState.AddModelError($"{Prefix}.{nameof(d.Name)}", L["FieldRequired", L["Name"].Value]);
        if (d.Name?.Length > 255)
            modelState.AddModelError($"{Prefix}.{nameof(d.Name)}", L["MaxLength", 255]);
        if (d.DistanceKm < 0)
            modelState.AddModelError($"{Prefix}.{nameof(d.DistanceKm)}", L["DistanceNotNegative"]);
    }

    public static string DisplayName(Destinations d, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(d.Name) ? page.L["DestinationFallbackName", d.DestinationId] : d.Name;
}
