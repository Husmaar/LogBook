using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Logbook;

public class ClientModel : PageModel
{
    private static readonly string[] ScriptStringKeys =
    [
        "Js_LoadingBoats", "Js_LoadingBoatCategories", "Js_LoadingDestinations", "Js_LoadingMembers",
        "Js_LoadFailedTitle", "Js_LoadFailed", "Js_DestinationsFailedTitle", "Js_DestinationsFailed",
        "Js_MembersFailedTitle", "Js_MembersFailed", "Js_BoatCategoriesFailedTitle", "Js_BoatCategoriesFailed",
        "Js_BoatsFailedTitle", "Js_BoatsFailed",
        "Js_SomethingWentWrong", "Js_SocketFailed", "Js_SendFailed", "Js_NoParticipantsTitle", "Js_NoParticipants",
        "Js_ZeroKmTitle", "Js_ZeroKm", "Js_LongTripTitle", "Js_LongTrip", "Js_YesSure", "Js_OopsNo",
        "Js_Save", "Js_Cancel", "Js_Ok", "Js_DamagedBoat", "Js_DamageDetails", "Js_BoatDefect", "Js_BoatReserved",
        "Js_ReservationPeriod", "Js_PleaseNote", "Js_Boat", "Js_State", "Js_DamagedUsable", "Js_Unusable",
        "Js_MessageToOthers", "Js_DamageDescription", "Js_ReportedBy", "Js_At",
        "Js_SystemCheck", "Js_NewTrip", "Js_BackToList", "Js_Rower", "Js_Coxswain",
    ];

    private readonly IStringLocalizer<SharedResource> _localizer;

    public ClientModel(IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
    }

    /// <summary>Localized texts handed to the TypeScript client via window.logbogConfig.strings.</summary>
    public Dictionary<string, string> ScriptStrings { get; private set; } = new();

    public void OnGet(string? id)
    {
        ScriptStrings = ScriptStringKeys.ToDictionary(key => key, key => _localizer[key].Value);
    }
}
