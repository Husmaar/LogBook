import InterfaceLock from "../../../../marten/ui/InterfaceLock.js";
import DOM from "../../../../marten/utils/DOM.js";
import MasterData from "../MasterData.js";
import TripData from "../TripData.js";
import Render from "../Render.js";
import { getLogbookClient } from "../LogbookClientContext.js";

class ParticipantSelectionController {
    constructor() {
        this.viewDomID = "DeltagereValg";
        this.currentID = 2;
    }

    init() {
        TripData.aktuelTur.Participants = [];
        Render.createParticipantList();
        this.currentID = 0;
        if (!getLogbookClient()?.isMobile) {
            setTimeout(() => {
                DOM.focus(`#DeltagereFilter_${this.currentID}`);
            }, 500);
        }
    }

    selected(id, gruppe) {
        InterfaceLock.shortLock();
        TripData.aktuelTur.Participants[gruppe] = MasterData.getParticipantFromID(id);
        let testForNextView = true;
        for (let i = 0; i < TripData.aktuelTur.Boat.Seats; i++) {
            testForNextView = testForNextView && TripData.aktuelTur.Participants[i] != null;
        }
        if (testForNextView) {
            getLogbookClient()?.nextView();
        } else {
            Render.participantGroupHeader();
            const ng = gruppe + 1;
            if (ng < TripData.aktuelTur.Boat.Seats) {
                this.toggle(ng);
            }
            Render.updateParticipantList();
        }
    }

    filter() {
        Render.updateParticipantList();
    }

    toggle(id) {
        Render.updatePositionsAndHeights("#Deltagere", Render.deltagerGrupper, "ID", id);
        this.currentID = id;
        if (!getLogbookClient()?.isMobile) {
            setTimeout(() => {
                DOM.focus(`#DeltagereFilter_${this.currentID}`);
            }, 500);
        }
    }
}

const ParticipantSelectionCtrl = new ParticipantSelectionController();

export default ParticipantSelectionCtrl;

