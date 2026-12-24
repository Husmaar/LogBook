import Dates from "../../../../marten/utils/Dates.js";
import InterfaceLock from "../../../../marten/ui/InterfaceLock.js";
import DOM from "../../../../marten/utils/DOM.js";
import TripData from "../TripData.js";
import Render from "../Render.js";
import { getLogbookClient } from "../LogbookClientContext.js";

class StartTimeSelectionController {
    constructor() {
        this.viewDomID = "StartTidValg";
        this.visDato = new Date();
    }

    init() {
        this.visDato = Dates.today();
        Render.startTime();
    }

    changeShownMonth(retning) {
        Dates.addMonths(this.visDato, retning);
        Render.datePicker(this.visDato);
    }

    dateSelected(dato, maaned, aar) {
        TripData.aktuelTur.StartTime.setDate(dato);
        TripData.aktuelTur.StartTime.setMonth(maaned);
        TripData.aktuelTur.StartTime.setYear(aar);
        Render.datePicker(this.visDato);
    }

    startTrip() {
        InterfaceLock.shortLock();
        TripData.aktuelTur.StartTime.setHours(Number(DOM.value("#Hour") ?? 0));
        TripData.aktuelTur.StartTime.setMinutes(Number(DOM.value("#Minute") ?? 0));
        TripData.aktuelTur.CreatedByMemberNumber = getLogbookClient()?.aktueltMedlemNr;
        if (TripData.sendTripData(TripData.aktuelTur, 1)) {
            getLogbookClient()?.setView(0);
            if (getLogbookClient()?.isMobile) {
                getLogbookClient()?.toggleNewTrip();
            }
        }
    }
}

const StartTimeSelectionCtrl = new StartTimeSelectionController();

export default StartTimeSelectionCtrl;

