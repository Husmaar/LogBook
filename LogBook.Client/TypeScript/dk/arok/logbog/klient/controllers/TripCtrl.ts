import InterfaceLock from "../../../../marten/ui/InterfaceLock.js";
import Dialog from "../../../../marten/ui/Dialog.js";
import Logger from "../../../../marten/development/Logger.js";
import DOM from "../../../../marten/utils/DOM.js";
import JSONData from "../../../JSONData.js";
import MasterData from "../MasterData.js";
import TripData from "../TripData.js";
import Render from "../Render.js";
import Strings from "../Strings.js";

class TripController {
    constructor() {
        this.animerTid = 300;
    }

    finish(turID) {
        console.log("finish");
        InterfaceLock.shortLock(this.animerTid);
        const tur = TripData.getTripFromID(turID);
        tur.Destination.DistanceKm = Number(DOM.value(`#TurListe .tur_${turID} .turDistance`) ?? 0);
        const navn = DOM.value(`#TurListe .tur_${turID} .turDestination`) ?? "";
        if (navn != tur.Destination.Name) {
            tur.Destination.DestinationId = -2;
            tur.Destination.Name = navn;
        }

        if (tur.Destination.DistanceKm == 0) {
            Dialog.alert(Strings.text("Js_ZeroKmTitle"), Strings.text("Js_ZeroKm"));
        } else if (tur.Destination.DistanceKm > 99) {
            const onDialogOk = () => {
                Dialog.off(Dialog.DIALOG_OK, onDialogOk);
                DOM.animate(`#TurListe .tur_${turID}`, { height: "0px", marginBottom: "0px" }, this.animerTid, () => {
                    TripData.sendTripData(tur, 2);
                });
            };
            Dialog.on(Dialog.DIALOG_OK, onDialogOk);
            Dialog.OK = Strings.text("Js_YesSure");
            Dialog.CANCEL = Strings.text("Js_OopsNo");
            Dialog.confirm(Strings.text("Js_LongTripTitle", tur.Destination.DistanceKm), Strings.text("Js_LongTrip"));
        } else {
            DOM.animate(`#TurListe .tur_${turID}`, { height: "0px", marginBottom: "0px" }, this.animerTid, () => {
                TripData.sendTripData(tur, 2);
            });
        }
    }

    delete(turID) {
        InterfaceLock.shortLock(this.animerTid);
        DOM.animate(`#TurListe .tur_${turID}`, { height: "0px", marginBottom: "0px" }, this.animerTid, () => {
            TripData.updateTripData(turID, 3);
        });
    }

    damagedBoat(turID) {
        const tur = TripData.getTripFromID(turID);
        Dialog.OK = Strings.text("Js_Save");
        Dialog.CANCEL = Strings.text("Js_Cancel");
        Dialog.on(Dialog.DIALOG_OK, this.saveDamagedBoat.bind(this));
        Dialog.customPrompt(Strings.text("Js_DamagedBoat"), Strings.text("Js_DamageDetails"), Render.damagedBoatDialogHtml(tur));
    }

    saveDamagedBoat() {
        Dialog.off(Dialog.DIALOG_OK);
        const baadId = Number(DOM.value("#SkadeBaad") ?? 0);
        const tilstand = Number(DOM.value("#SkadeTilstand") ?? 0);
        const besked = DOM.value("#SkadeBesked") ?? "";
        const beskrivelse = DOM.value("#SkadeBeskrivelse") ?? "";
        const medlemsNr = Number(DOM.value("#SkadeAnmelder") ?? 0);
        const baad = MasterData.getBoatFromID(baadId);
        baad.Message = besked;
        baad.State = tilstand;

        const jsdata = new JSONData();
        jsdata.data.BoatId = baadId;
        jsdata.data.State = tilstand;
        jsdata.data.Message = besked;
        jsdata.data.Description = beskrivelse;
        jsdata.data.MemberNumber = medlemsNr;

        fetch("/api/Baade/SkadetBaad", {
            method: "POST",
            headers: {
                "Content-Type": "application/json; charset=utf-8"
            },
            body: JSON.stringify(jsdata)
        })
            .then((response) => {
                if (!response.ok) {
                    throw new Error(`Request failed with status ${response.status}`);
                }

                return response.json();
            })
            .then(() => {
                MasterData.loadData();
            })
            .catch((e) => {
                Logger.warn(e);
            });
    }

    checkForEnter(e, turid) {
        if (e.keyCode == 13) {
            this.finish(turid);
        }
    }
}

const TripCtrl = new TripController();

export default TripCtrl;

