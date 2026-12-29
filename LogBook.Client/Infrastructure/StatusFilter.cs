using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Infrastructure;

/// <summary>Model of _StatusFilter.cshtml: checkboxes named "status" that submit with the form <paramref name="FormId"/>.</summary>
public sealed record StatusFilter(string FormId, string Label, IReadOnlyList<SelectListItem> Options)
{
    /// <summary>The defined values among the requested ones, or the defaults when there are none.</summary>
    public static List<TEnum> Selected<TEnum>(IEnumerable<TEnum> requested, params TEnum[] defaults) where TEnum : struct, Enum
    {
        var valid = requested.Where(v => Enum.IsDefined(v)).Distinct().ToList();
        return valid.Count > 0 ? valid : defaults.ToList();
    }

    public static StatusFilter Create<TEnum>(IStringLocalizer localizer, string formId, string label, IEnumerable<TEnum> selected)
        where TEnum : struct, Enum
    {
        var values = selected.Select(v => Convert.ToInt32(v).ToString()).ToHashSet();
        var options = EnumText.Options<TEnum>(localizer);
        foreach (var o in options) o.Selected = values.Contains(o.Value);
        return new StatusFilter(formId, label, options);
    }
}
