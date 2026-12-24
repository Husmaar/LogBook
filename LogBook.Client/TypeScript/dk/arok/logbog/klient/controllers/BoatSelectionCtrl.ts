import Dialog from "../../../../marten/ui/Dialog.js";
import DOM from "../../../../marten/utils/DOM.js";
import MasterData from "../MasterData.js";
import TripData from "../TripData.js";
import Render from "../Render.js";
import { getLogbookClient } from "../LogbookClientContext.js";
import Strings from "../Strings.js";

class BoatSelectionController {
    constructor() {
        this.currentID = 2;
        this.viewDomID = "BaadValg";
    }

    init() {
        for (let i = 0; i < MasterData.baadTyper.length; i++) {
            DOM.value(`#BaadFilter_${i}`, "");
        }
        Render.updateBoatList();
        if (!getLogbookClient()?.isMobile) {
            setTimeout(() => {
                DOM.focus(`#BaadFilter_${this.currentID}`);
            }, 500);
        }
    }

    selected(id) {
        const baad = MasterData.getBoatFromID(id);
        const besked = baad.Message ? baad.Message : "";
        if (baad.State == 3) {
            Dialog.alert(Strings.text("Js_BoatDefect", baad.Name), besked);
            return;
        }

        TripData.aktuelTur.Boat = baad;
        TripData.aktuelTur.Participants = [];
        getLogbookClient()?.nextView();
        if (baad.Reservations && baad.Reservations.length > 0) {
            const reservation = baad.Reservations.find((r) => new Date(r.EndTime) > new Date());
            if (reservation) {
                const start = new Date(reservation.StartTime);
                const slut = new Date(reservation.EndTime);
                const titel = reservation.Title && reservation.Title.length > 0 ? reservation.Title : Strings.text("Js_BoatReserved", baad.Name);
                setTimeout(() => {
                    Dialog.alert(titel, `<p>${reservation.Message}</p><p>${Strings.text("Js_ReservationPeriod", Strings.dateTime(start), Strings.dateTime(slut))}</p>`);
                }, 300);
            }
        } else if (besked !== "") {
            setTimeout(() => {
                Dialog.alert(Strings.text("Js_PleaseNote"), besked);
            }, 300);
        }
    }

    filter() {
        Render.updateBoatList();
    }

    toggle(id) {
        this.currentID = id;
        Render.updatePositionsAndHeights("#Baad", Render.baadGrupper, "ID", id);
        if (!getLogbookClient()?.isMobile) {
            setTimeout(() => {
                DOM.focus(`#BaadFilter_${this.currentID}`);
            }, 500);
        }
    }
}

const BoatSelectionCtrl = new BoatSelectionController();

export default BoatSelectionCtrl;

