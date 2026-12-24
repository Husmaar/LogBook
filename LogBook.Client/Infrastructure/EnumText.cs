using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Infrastructure;

/// <summary>
/// Localized names for the Core enums. The resource key is "{EnumTypeName}_{MemberName}",
/// e.g. "BaadTilstand_Skadet".
/// </summary>
public static class EnumText
{
    public static string Name(IStringLocalizer localizer, Enum value) =>
        localizer[$"{value.GetType().Name}_{value}"];

    /// <summary>Select-list items with the numeric value as option value, like Html.GetEnumSelectList.</summary>
    public static List<SelectListItem> Options<TEnum>(IStringLocalizer localizer) where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>()
            .Select(v => new SelectListItem(Name(localizer, v), Convert.ToInt32(v).ToString()))
            .ToList();
}
