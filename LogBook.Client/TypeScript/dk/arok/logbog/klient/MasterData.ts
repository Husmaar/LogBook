import EventDispatcher from "../../../marten/events/Event.js";
import Dialog from "../../../marten/ui/Dialog.js";
import Logger from "../../../marten/development/Logger.js";
import ExecuteSequence from "../../../marten/utils/ExecuteSequence.js";
import WPFLogger from "./WPFLogger.js";
import { getLogbookClient } from "./LogbookClientContext.js";
import Strings from "./Strings.js";

class MasterDataModule extends EventDispatcher {
    constructor() {
        super("MasterData");
        this.apiBaseUrl = "https://localhost/api/";
        this.deltagere = null;
        this.baade = null;
        this.baadTyper = null;
        this.destinationer = null;
        this.loadExecuteSequence = null;
        this.DATA_OPDATERET = "onDataOpdateret";
        this.loadCount = 1;
    }

    loadData() {
        WPFLogger.log("loadData started");
        this.loadExecuteSequence = new ExecuteSequence([
            this.loadBoats.bind(this),
            this.loadBoatTypes.bind(this),
            this.loadDestinations.bind(this),
            this.loadParticipants.bind(this),
            this.loadCompleted.bind(this)
        ]);
        this.loadExecuteSequence.executeNext();
    }

    loadBoats() {
        if (this.loadCount === 1) {
            getLogbookClient()?.loader?.updateText(Strings.text("Js_LoadingBoats"), 80);
        }
        this.requestJson(`${this.apiBaseUrl}/Baade?type=klient&count=${this.loadCount}`)
            .then(this.boatsLoaded.bind(this))
            .catch(this.loaderror.bind(this));
    }

    loadBoatTypes() {
        getLogbookClient()?.loader?.updateText(Strings.text("Js_LoadingBoatCategories"), 85);
        this.requestJson(`${this.apiBaseUrl}/BaadTyper`)
            .then(this.boatTypesLoaded.bind(this))
            .catch(this.loaderror.bind(this));
    }

    loadDestinations() {
        if (this.loadCount === 1) {
            getLogbookClient()?.loader?.updateText(Strings.text("Js_LoadingDestinations"), 90);
        }
        this.requestJson(`${this.apiBaseUrl}/Destinationer`)
            .then(this.destinationsLoaded.bind(this))
            .catch(this.loaderror.bind(this));
    }

    loadParticipants() {
        if (this.loadCount === 1) {
            getLogbookClient()?.loader?.updateText(Strings.text("Js_LoadingMembers"), 99);
        }
        this.requestJson(`${this.apiBaseUrl}/Medlemmer`)
            .then(this.participantsLoaded.bind(this))
            .catch(this.loaderror.bind(this));
    }

    loaderror(error) {
        Dialog.alert(Strings.text("Js_LoadFailedTitle"), Strings.text("Js_LoadFailed"));
        Logger.warn(error);
        const errMsg = `loadError : ${error instanceof Error ? error.message : error}`;
        WPFLogger.log(errMsg);
    }

    async requestJson(url) {
        const response = await fetch(url, { method: "GET" });
        if (!response.ok) {
            throw new Error(`Request failed with status ${response.status}`);
        }

        return response.json();
    }

    destinationsLoaded(resultat) {
        if (resultat.errorCode === 0) {
            this.destinationer = resultat.data;
        } else {
            Dialog.alert(Strings.text("Js_DestinationsFailedTitle"), Strings.text("Js_DestinationsFailed"));
            Logger.warn(`Der kunne ikke hentes liste med destinationer. ${resultat.errorDescription}`);
            WPFLogger.log(resultat.errorDescription);
        }
        this.loadExecuteSequence.executeNext();
    }

    participantsLoaded(resultat) {
        if (resultat.errorCode === 0) {
            this.deltagere = resultat.data;
        } else {
            Dialog.alert(Strings.text("Js_MembersFailedTitle"), Strings.text("Js_MembersFailed"));
            Logger.warn(`Der kunne ikke hentes liste med medlemmer. ${resultat.errorDescription}`);
            WPFLogger.log(resultat.errorDescription);
        }
        this.loadExecuteSequence.executeNext();
    }

    boatTypesLoaded(resultat) {
        if (resultat.errorCode === 0) {
            this.baadTyper = resultat.data;
        } else {
            Dialog.alert(Strings.text("Js_BoatCategoriesFailedTitle"), Strings.text("Js_BoatCategoriesFailed"));
            Logger.warn(`Der kunne ikke hentes liste med baadKategorier. ${resultat.errorDescription}`);
            WPFLogger.log(resultat.errorDescription);
        }
        this.loadExecuteSequence.executeNext();
    }

    boatsLoaded(resultat) {
        if (resultat.errorCode === 0) {
            this.baade = resultat.data;
        } else {
            Dialog.alert(Strings.text("Js_BoatsFailedTitle"), Strings.text("Js_BoatsFailed"));
            Logger.warn(`Der kunne ikke hentes liste med baade. ${resultat.errorDescription}`);
            WPFLogger.log(resultat.errorDescription);
        }
        this.loadExecuteSequence.executeNext();
    }

    loadCompleted() {
        this.loadCount++;
        this.fire(this.DATA_OPDATERET);
        WPFLogger.log("loadData ended succesfuly");
    }

    getBoatFromID(id) {
        return this.getElementFromID(this.baade, id, "BoatId");
    }

    getBoatTypeFromID(id) {
        return this.getElementFromID(this.baadTyper, id, "BoatTypeId");
    }

    getDestinationFromID(id) {
        return this.getElementFromID(this.destinationer, id, "DestinationId");
    }

    getParticipantFromID(id) {
        return this.getElementFromID(this.deltagere, id, "MemberNumber");
    }

    getTripFromID(id) {
        return this.getElementFromID(this.ture, id, "TripId");
    }

    getElementFromID(col, id, key) {
        for (let i = 0; i < col.length; i++) {
            if (id == col[i][key]) {
                return col[i];
            }
        }

        return null;
    }
}

const MasterData = new MasterDataModule();

export default MasterData;

