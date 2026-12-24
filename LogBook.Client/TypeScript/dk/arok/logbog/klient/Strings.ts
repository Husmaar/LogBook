/**
 * User-facing texts for the log book client.
 *
 * The texts are owned by the server's .NET localization (Resources/SharedResource.*.resx) and handed to the
 * page as window.logbogConfig.strings by Pages/Logbook/Client.cshtml. The Danish fallbacks below are only
 * used when the page is opened without that configuration (e.g. a static test page).
 */
const fallback: Record<string, string> = {
    Js_LoadingBoats: "Henter båddata",
    Js_LoadingBoatCategories: "Henter bådkategoridata",
    Js_LoadingDestinations: "Henter destinationsdata",
    Js_LoadingMembers: "Henter medlemsdata",
    Js_SystemCheck: "Systemet testes",
    Js_NewTrip: "Opret ny tur",
    Js_BackToList: "Tilbage til listen",
    Js_Rower: "Roer",
    Js_Coxswain: "Styrmand",
    Js_LoadFailedTitle: "NEJ, NEJ, NEJ!",
    Js_LoadFailed: "Der gik noget galt i forsøget på at hente data. Tag ud og ro en tur og prøv igen bagefter.",
    Js_DestinationsFailedTitle: "PIS!",
    Js_DestinationsFailed: "Listen med destinationer kunne ikke hentes fra serveren. Tag ud og ro en tur og prøv igen bagefter.",
    Js_MembersFailedTitle: "ARGHH!",
    Js_MembersFailed: "Listen med medlemmer kunne ikke hentes fra serveren. Tag ud og ro en tur og prøv igen bagefter.",
    Js_BoatCategoriesFailedTitle: "F#¤*!",
    Js_BoatCategoriesFailed: "Listen med bådkategorier kunne ikke hentes fra serveren. Tag ud og ro en tur og prøv igen bagefter.",
    Js_BoatsFailedTitle: "PIS!",
    Js_BoatsFailed: "Listen med både kunne ikke hentes fra serveren. Tag ud og ro en tur og prøv igen bagefter.",
    Js_SomethingWentWrong: "Noget gik galt",
    Js_SocketFailed: "Socket-forbindelsen kan ikke oprettes. Måske er det internetforbindelsen, der er røget igen.",
    Js_SendFailed: "Data kan ikke sendes. Måske er det internetforbindelsen, der er røget igen.",
    Js_NoParticipantsTitle: "Ingen deltager",
    Js_NoParticipants: "Turen kan ikke oprettes, da der ikke er valgt nogen deltagere. Gå tilbage og tilføj deltagere (øverst). Det skyldes sandsynligvis, at du har dobbeltklikket på båden.",
    Js_ZeroKmTitle: "0 km?",
    Js_ZeroKm: "Hvis du ikke har roet nogen kilometer, skal du klikke på krydset i stedet for at slette turen.",
    Js_LongTripTitle: "{0} km!",
    Js_LongTrip: "Er det rigtigt? Har du virkelig roet så langt?",
    Js_YesSure: "JA, KLART",
    Js_OopsNo: "UPS, NEJ",
    Js_Save: "GEM",
    Js_Cancel: "ANNULLER",
    Js_Ok: "OK",
    Js_DamagedBoat: "Skadet båd",
    Js_DamageDetails: "Angiv detaljer om skaden",
    Js_BoatDefect: "{0} er defekt",
    Js_BoatReserved: "{0} er reserveret",
    Js_ReservationPeriod: "Reservationen starter {0} og slutter {1}",
    Js_PleaseNote: "Vær lige opmærksom på at",
    Js_Boat: "Båd",
    Js_State: "Tilstand",
    Js_DamagedUsable: "Skadet, men brugbar",
    Js_Unusable: "Ubrugbar",
    Js_MessageToOthers: "Besked til andre brugere",
    Js_DamageDescription: "Beskrivelse af skaden",
    Js_ReportedBy: "Anmeldt af",
    Js_At: "kl.",
};

class StringsModule {
    /** BCP 47 language tag of the current UI culture, e.g. "da-DK". */
    language(): string {
        return globalThis.logbogConfig?.language
            || (typeof document !== "undefined" ? document.documentElement.lang : "")
            || "da-DK";
    }

    /** Looks up a text by resource key and substitutes {0}, {1}, ... with the given arguments. */
    text(key: string, ...args: unknown[]): string {
        const template = globalThis.logbogConfig?.strings?.[key] ?? fallback[key] ?? key;
        return template.replace(/\{(\d+)\}/g, (_, index) => {
            const value = args[Number(index)];
            return value === undefined || value === null ? "" : String(value);
        });
    }

    /** Formats a date as "d/M kl. HH:mm" in the current language. */
    dateTime(date: Date): string {
        const day = new Intl.DateTimeFormat(this.language(), { day: "numeric", month: "numeric" }).format(date);
        const time = new Intl.DateTimeFormat(this.language(), { hour: "2-digit", minute: "2-digit" }).format(date);
        return `${day} ${this.text("Js_At")} ${time}`;
    }
}

const Strings = new StringsModule();

export default Strings;
