import EventDispatcher from "../../../marten/events/Event.js";
import Dialog from "../../../marten/ui/Dialog.js";
import Logger from "../../../marten/development/Logger.js";
import Overlay from "../../../marten/ui/Overlay.js";
import ActivityTracker from "../../../marten/ui/ActivityTracker.js";
import JSONData from "../../JSONData.js";
import Trip from "../model/Trip.js";
import MasterData from "./MasterData.js";
import WPFLogger from "./WPFLogger.js";
import { getLogbookClient } from "./LogbookClientContext.js";
import Strings from "./Strings.js";

class TripDataModule extends EventDispatcher {
    constructor() {
        super("TripData");
        this.TURE_OPDATERET = "onTureOpdateret";
        this.CONNECTION_REOPEN = "onConnectionReopen";
        this.socketConnection = null;
        this.socketUrl = "";
        this.ture = [];
        this.aktuelTur = new Trip();
    }

    createSocketConnection() {
        console.log(`socketUrl: ${this.socketUrl}`);
        try {
            this.socketConnection = new WebSocket(this.socketUrl);
            this.socketConnection.onerror = this.receiveSocketError.bind(this);
            this.socketConnection.onopen = this.receiveSocketOpen.bind(this);
            this.socketConnection.onmessage = this.receiveSocketMessage.bind(this);
            this.socketConnection.onclose = this.receiveSocketClose.bind(this);
            return true;
        } catch (error) {
            Dialog.alert(Strings.text("Js_SomethingWentWrong"), Strings.text("Js_SocketFailed"));
            WPFLogger.log(JSON.stringify(error));
            return false;
        }
    }

    updateTripData(turID, action) {
        const turData = this.getTripFromID(turID);
        return this.sendTripData(turData, action);
    }

    sendTripData(turData, action) {
        if (action == 1 && turData.Participants.length == 0) {
            Dialog.alert(Strings.text("Js_NoParticipantsTitle"), Strings.text("Js_NoParticipants"));
            return false;
        }

        const tur = new JSONData();
        tur.action = action;
        tur.data = turData;
        try {
            this.socketConnection.send(JSON.stringify(tur));
            return true;
        } catch (error) {
            Dialog.alert(Strings.text("Js_SomethingWentWrong"), Strings.text("Js_SendFailed"));
            WPFLogger.log(JSON.stringify(error));
            return false;
        }
    }

    receiveSocketMessage(e) {
        const t = JSON.parse(e.data);
        if (t.errorCode != 0) {
            Dialog.alert("Socket fejl", t.errorDescription);
            Logger.log(e);
            return;
        }

        for (let i = 0; i < t.data.length; i++) {
            t.data[i].StartTime = new Date(t.data[i].StartTime);
        }
        this.ture = t.data;
        this.fire(this.TURE_OPDATERET);
    }

    receiveSocketError(e) {
        Logger.log(`the function 'receiveSocketError' has been called  with the following parameters: e:${e}`);
        Logger.error(e);
    }

    receiveSocketOpen() {
        getLogbookClient()?.loader?.stop();
        Overlay.skjul();
    }

    receiveSocketClose() {
        Logger.log("Websocket er lukket");
        ActivityTracker.off(ActivityTracker.ACTIVE);
        ActivityTracker.on(ActivityTracker.ACTIVE, this.reconnect.bind(this));
        Overlay.show();
        ActivityTracker.start();
    }

    reconnect() {
        ActivityTracker.stop();
        getLogbookClient()?.loader?.start("Opretter forbindelse til serveren");
        if (this.createSocketConnection()) {
            this.fire(this.CONNECTION_REOPEN);
        } else {
            this.receiveSocketClose();
        }
    }

    getTrips() {
        const ture = [];
        const aktueltMedlemNr = getLogbookClient()?.aktueltMedlemNr;
        for (let i = 0; i < this.ture.length; i++) {
            let test = aktueltMedlemNr == null;
            if (aktueltMedlemNr != null) {
                for (let j = 0; j < this.ture[i].Participants.length; j++) {
                    test = test || aktueltMedlemNr == this.ture[i].Participants[j].MemberNumber;
                }
                test = test || aktueltMedlemNr == this.ture[i].CreatedByMemberNumber;
            }
            if (test) {
                ture.push(this.ture[i]);
            }
        }
        return ture;
    }

    getRowersOnWater() {
        const medlemmer = [];
        for (let i = 0; i < this.ture.length; i++) {
            for (let j = 0; j < this.ture[i].Participants.length; j++) {
                if (this.ture[i].Participants[j].MemberNumber > 0) {
                    medlemmer.push(this.ture[i].Participants[j]);
                }
            }
        }
        return medlemmer;
    }

    getBoatsOnWater() {
        const baade = [];
        for (let i = 0; i < this.ture.length; i++) {
            if (this.ture[i].Boat.BoatId > 0) {
                baade.push(this.ture[i].Boat);
            }
        }
        return baade;
    }

    getTripFromID(id) {
        return MasterData.getElementFromID(this.ture, id, "TripId");
    }
}

const TripData = new TripDataModule();

export default TripData;

