import BrowserPerformance from "../../../marten/utils/BrowserPerformance.js";
import Overlay from "../../../marten/ui/Overlay.js";
import SpinnerLoader from "../../../marten/ui/SpinnerLoader.js";
import Dialog from "../../../marten/ui/Dialog.js";
import ToolTip from "../../../marten/ui/ToolTip.js";
import MasterData from "./MasterData.js";
import TripData from "./TripData.js";
import ViewData from "./ViewData.js";
import Render from "./Render.js";
import Strings from "./Strings.js";
import BoatSelectionCtrl from "./controllers/BoatSelectionCtrl.js";
import ParticipantSelectionCtrl from "./controllers/ParticipantSelectionCtrl.js";
import TripCtrl from "./controllers/TripCtrl.js";
import DestinationSelectionCtrl from "./controllers/DestinationSelectionCtrl.js";
import StartTimeSelectionCtrl from "./controllers/StartTimeSelectionCtrl.js";
import { setLogbookClient } from "./LogbookClientContext.js";
import DOM from "../../../marten/utils/DOM.js";
import Environment from "../../../marten/utils/Environment.js";

class LogbookClientModule {
    constructor() {
        this.currentView = 0;
        this.loader = null;
        this.valgCtrls = [BoatSelectionCtrl, ParticipantSelectionCtrl, DestinationSelectionCtrl, StartTimeSelectionCtrl];
        this.badPerformance = false;
        this.isApp = false;
        this.forceMobile = null;
        this.aktueltMedlemNr = null;
        this.currentTurValgView = "BaadValg";
        this.load = this.load.bind(this);
        this.dataLoaded = this.dataLoaded.bind(this);
        this.start = this.start.bind(this);
        this.tripsUpdated = this.tripsUpdated.bind(this);
        this.resize = this.resize.bind(this);
    }

    /**
     * Follows the viewport width (same breakpoint as Mobile.css) unless forced by config.
     */
    get isMobile() {
        return this.forceMobile ?? Environment.isMobile;
    }

    init(isMobile, aktueltMedlemNr) {
        this.isApp = location.hash == "#app";
        if (isMobile != null) {
            this.forceMobile = isMobile;
        }
        if (aktueltMedlemNr != null) {
            this.aktueltMedlemNr = aktueltMedlemNr;
        }
        this.currentTurValgView = "BaadValg";
        ToolTip.xMargin = 0;
        BrowserPerformance.on(BrowserPerformance.RATING_DONE, this.load);
        BrowserPerformance.rate();
    }

    load(e) {
        BrowserPerformance.off(BrowserPerformance.RATING_DONE, this.load);
        if (e.rating < 10) {
            this.badPerformance = true;
            Dialog.fadeTime = 0;
            DOM.addClass("html", "badperformance");
        }

        Overlay.init("body", { blurElement: "#Logbog" });
        Overlay.show();
        this.loader = new SpinnerLoader();
        this.loader.init("body", 50, { procentIncSpeed: 350 });
        this.loader.start(Strings.text("Js_SystemCheck"), 5);
        MasterData.on(MasterData.DATA_OPDATERET, this.dataLoaded);
        MasterData.loadData();
        window.addEventListener("resize", this.resize);
    }

    resize() {
        Render.calcMaxListLength();
        if (this.currentView == 0) {
            Render.updatePositionsAndHeights("#Baad", Render.baadGrupper);
        } else {
            Render.updatePositionsAndHeights("#Baad", Render.baadGrupper);
            Render.updatePositionsAndHeights("#Deltagere", Render.deltagerGrupper);
        }
    }

    dataLoaded() {
        MasterData.off(MasterData.DATA_OPDATERET, this.dataLoaded);
        Render.init();
        ViewData.init();
        DOM.fadeIn("#Logbog");
        TripData.on(TripData.TURE_OPDATERET, this.start);
        TripData.createSocketConnection();
    }

    start() {
        this.loader.stop();
        Overlay.skjul();
        Render.createBoatList();
        TripData.off(TripData.TURE_OPDATERET, this.start);
        Render.trips();
        TripData.on(TripData.TURE_OPDATERET, this.tripsUpdated);
        TripData.on(TripData.CONNECTION_REOPEN, MasterData.loadData.bind(MasterData));
        this.startAutoUpdate();
    }

    tripsUpdated() {
        Render.trips();
        Render.updateBoatList();
        if (this.currentView == 1) {
            Render.updateParticipantList();
        }
    }

    startAutoUpdate() {
        setInterval(() => MasterData.loadData(), 60 * 60 * 1000);
    }

    nextView() {
        this.setView(this.currentView + 1);
    }

    previousView() {
        this.setView(this.currentView - 1);
    }

    setView(id) {
        if (id == null || id == this.currentView) {
            return;
        }

        for (let i = Math.min(id, this.currentView); i <= Math.max(id, this.currentView); i++) {
            DOM.removeClass(`#${this.valgCtrls[i].viewDomID}`, "next");
            DOM.removeClass(`#${this.valgCtrls[i].viewDomID}`, "previous");
            DOM.removeClass(`#${this.valgCtrls[i].viewDomID}`, "current");
            if (i < id) {
                DOM.addClass(`#${this.valgCtrls[i].viewDomID}`, "previous");
            } else if (i > id) {
                DOM.addClass(`#${this.valgCtrls[i].viewDomID}`, "next");
            } else if (i == id) {
                DOM.addClass(`#${this.valgCtrls[i].viewDomID}`, "current");
            }
        }

        this.valgCtrls[id].init();
        this.currentView = id >= this.valgCtrls.length ? 0 : id;
    }

    toggleNewTrip() {
        if (this.toggleNyTurState == 1) {
            DOM.text("#NyTurKnap", Strings.text("Js_NewTrip"));
            DOM.removeClass("#Logbog", "visNyTur");
            this.toggleNyTurState = 0;
        } else {
            this.setView(0);
            DOM.text("#NyTurKnap", Strings.text("Js_BackToList"));
            DOM.addClass("#Logbog", "visNyTur");
            this.toggleNyTurState = 1;
            Render.updatePositionsAndHeights("#Baad", Render.baadGrupper, "ID", 1);
        }
    }
}

const LogbookClient = new LogbookClientModule();
LogbookClient.toggleNyTurState = 0;
setLogbookClient(LogbookClient);

export default LogbookClient;

