using LogBook.Client.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace LogBook.Client.Pages.Admin.Boats;

using LogBook.Core.Data;

internal static class BoatRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<Boats, object?>>[] Bindable =
    [
        x => x.Name, x => x.BoatTypeId, x => x.DifficultyId, x => x.OwnerMemberNumber, x => x.State,
        x => x.Seats, x => x.Coxswain, x => x.Permission, x => x.SortOrder,
        x => x.Location, x => x.LengthM, x => x.MinWeightKg, x => x.MaxWeightKg, x => x.AcquisitionYear,
        x => x.LifetimeYears, x => x.Price, x => x.Supplier, x => x.Manufacturer, x => x.Product,
        x => x.Message, x => x.Description, x => x.Comment, x => x.History,
    ];

    public static async Task ValidateAsync(Boats b, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var db = page.Db;
        var L = page.L;

        if (string.IsNullOrWhiteSpace(b.Name))
            modelState.AddModelError($"{Prefix}.{nameof(b.Name)}", L["FieldRequired", L["Name"].Value]);
        if (b.Name?.Length > 50)
            modelState.AddModelError($"{Prefix}.{nameof(b.Name)}", L["MaxLength", 50]);
        // Ids are checked for existence rather than "> 0": id 0 is a real row in BoatTypes/BoatDifficulties.
        if (!await db.BoatTypes.AnyAsync(t => t.BoatTypeId == b.BoatTypeId))
            modelState.SetError($"{Prefix}.{nameof(b.BoatTypeId)}", L["ChooseBoatType"]);
        if (b.DifficultyId is not null && !await db.BoatDifficulties.AnyAsync(s => s.DifficultyId == b.DifficultyId))
            modelState.SetError($"{Prefix}.{nameof(b.DifficultyId)}", L["ChooseDifficulty"]);
        if (!await db.Rowers.AnyAsync(m => m.MemberNumber == b.OwnerMemberNumber))
            modelState.SetError($"{Prefix}.{nameof(b.OwnerMemberNumber)}", L["ChooseOwner"]);
        if (b.Message?.Length > 255)
            modelState.AddModelError($"{Prefix}.{nameof(b.Message)}", L["MaxLength", 255]);
        if (b.Location?.Length > 45)
            modelState.AddModelError($"{Prefix}.{nameof(b.Location)}", L["MaxLength", 45]);
        if (b.MinWeightKg is not null && b.MaxWeightKg is not null && b.MinWeightKg > b.MaxWeightKg)
            modelState.AddModelError($"{Prefix}.{nameof(b.MaxWeightKg)}", L["MaxWeightGreaterThanMin"]);
    }

    public static async Task LoadLookupsAsync(AdminPageModel page)
    {
        page.ViewData["BoatTypes"] = await Lookups.BoatTypesAsync(page.Db, page.L);
        page.ViewData["BoatDifficulties"] = await Lookups.BoatDifficultiesAsync(page.Db, page.L);
        page.ViewData["Members"] = await Lookups.MembersAsync(page.Db);
    }

    public static string DisplayName(Boats b, AdminPageModel page) =>
        string.IsNullOrWhiteSpace(b.Name) ? page.L["BoatFallbackName", b.BoatId] : b.Name;
}
