import InterfaceLock from "../../../../marten/ui/InterfaceLock.js";
import DOM from "../../../../marten/utils/DOM.js";
import Destination from "../../model/Destination.js";
import MasterData from "../MasterData.js";
import TripData from "../TripData.js";
import Render from "../Render.js";
import { getLogbookClient } from "../LogbookClientContext.js";

class DestinationSelectionController {
    constructor() {
        this.viewDomID = "DestinationValg";
    }

    init() {
        Render.createDestinations();
        DOM.value("#DestinationListe input", "");
        if (!getLogbookClient()?.isMobile) {
            setTimeout(() => {
                DOM.focus("#DestinationFilter_0");
            }, 700);
        }
    }

    selected(id) {
        InterfaceLock.shortLock();
        TripData.aktuelTur.Destination = MasterData.getDestinationFromID(id);
        getLogbookClient()?.nextView();
    }

    customSelected() {
        const navn = DOM.value("#DestinationListe input") ?? "";
        if (navn === "") {
            return;
        }
        InterfaceLock.shortLock();
        TripData.aktuelTur.Destination = new Destination();
        TripData.aktuelTur.Destination.Name = navn;
        TripData.aktuelTur.Destination.DestinationId = -2;
        Render.startTime();
        getLogbookClient()?.nextView();
    }

    testForEnter(e) {
        if (e.charCode == 13) {
            this.customSelected();
        }
    }

    filter() {
        Render.updateDestinations();
    }
}

const DestinationSelectionCtrl = new DestinationSelectionController();

export default DestinationSelectionCtrl;

