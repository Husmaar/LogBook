using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Infrastructure;

/// <summary>Select-list sources for foreign keys. Pages put these in ViewData for the _Fields partials.</summary>
public static class Lookups
{
    public static async Task<List<SelectListItem>> BoatTypesAsync(LogBookContext db, IStringLocalizer localizer)
    {
        var rows = await db.BoatTypes.AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Title)
            .Select(t => new { t.BoatTypeId, t.Title })
            .ToListAsync();
        return rows.Select(t => new SelectListItem(
                t.Title ?? localizer["BoatTypeFallbackName", t.BoatTypeId],
                t.BoatTypeId.ToString()))
            .ToList();
    }

    public static async Task<List<SelectListItem>> BoatCategoriesAsync(LogBookContext db, IStringLocalizer localizer)
    {
        var rows = await db.BoatCategories.AsNoTracking()
            .OrderBy(k => k.Title)
            .Select(k => new { k.BoatCategoryId, k.Title })
            .ToListAsync();
        return rows.Select(k => new SelectListItem(
                k.Title ?? localizer["CategoryFallbackName", k.BoatCategoryId],
                k.BoatCategoryId.ToString()))
            .ToList();
    }

    public static async Task<List<SelectListItem>> BoatDifficultiesAsync(LogBookContext db, IStringLocalizer localizer)
    {
        var rows = await db.BoatDifficulties.AsNoTracking()
            .OrderBy(s => s.BoatTypes.Title).ThenBy(s => s.Title)
            .Select(s => new { s.DifficultyId, s.Title, BoatType = s.BoatTypes.Title })
            .ToListAsync();
        return rows.Select(s => new SelectListItem(
                (s.Title ?? localizer["DifficultyFallbackName", s.DifficultyId]) + " (" + (s.BoatType ?? "?") + ")",
                s.DifficultyId.ToString()))
            .ToList();
    }

    public static async Task<List<SelectListItem>> MembersAsync(LogBookContext db) =>
        await db.Rowers.AsNoTracking()
            .OrderBy(m => m.FirstName).ThenBy(m => m.LastName)
            .Select(m => new SelectListItem(m.MemberNumber + " – " + m.FirstName + " " + m.LastName, m.MemberNumber.ToString()))
            .ToListAsync();

    public static async Task<List<SelectListItem>> BoatsAsync(LogBookContext db, IStringLocalizer localizer)
    {
        var rows = await db.Boats.AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new { b.BoatId, b.Name })
            .ToListAsync();
        return rows.Select(b => new SelectListItem(
                b.Name ?? localizer["BoatFallbackName", b.BoatId],
                b.BoatId.ToString()))
            .ToList();
    }
}
