import LogbookClient from "./LogbookClient.js";
import MasterData from "./MasterData.js";
import TripData from "./TripData.js";
import BoatSelectionCtrl from "./controllers/BoatSelectionCtrl.js";
import ParticipantSelectionCtrl from "./controllers/ParticipantSelectionCtrl.js";
import DestinationSelectionCtrl from "./controllers/DestinationSelectionCtrl.js";
import StartTimeSelectionCtrl from "./controllers/StartTimeSelectionCtrl.js";
import TripCtrl from "./controllers/TripCtrl.js";
import ToolTip from "../../../marten/ui/ToolTip.js";
import DOM from "../../../marten/utils/DOM.js";

const configuration = globalThis.logbogConfig ?? {};

function bindDomEvents() {
    DOM.addDelegatedEvent("body", "click", ".js-ny-tur-toggle", () => {
        LogbookClient.toggleNewTrip();
    });
    DOM.addDelegatedEvent("body", "click", ".js-set-view", (_, element) => {
        LogbookClient.setView(Number(element.dataset.viewId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-baad-toggle", (_, element) => {
        BoatSelectionCtrl.toggle(Number(element.dataset.gruppeId));
    });
    DOM.addDelegatedEvent("body", "keyup", ".js-baad-filter", () => {
        BoatSelectionCtrl.filter();
    });
    DOM.addDelegatedEvent("body", "click", ".js-baad-select", (_, element) => {
        ToolTip.hide();
        BoatSelectionCtrl.selected(Number(element.dataset.baadId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-deltagere-toggle", (_, element) => {
        ParticipantSelectionCtrl.toggle(Number(element.dataset.gruppeId));
    });
    DOM.addDelegatedEvent("body", "keyup", ".js-deltagere-filter", () => {
        ParticipantSelectionCtrl.filter();
    });
    DOM.addDelegatedEvent("body", "click", ".js-deltager-select", (_, element) => {
        ParticipantSelectionCtrl.selected(Number(element.dataset.medlemsNr), Number(element.dataset.gruppeId));
    });
    DOM.addDelegatedEvent("body", "keyup", ".js-destination-filter", () => {
        DestinationSelectionCtrl.filter();
    });
    DOM.addDelegatedEvent("body", "keypress", ".js-destination-enter", (event) => {
        DestinationSelectionCtrl.testForEnter(event as KeyboardEvent);
    });
    DOM.addDelegatedEvent("body", "click", ".js-destination-custom", () => {
        DestinationSelectionCtrl.customSelected();
    });
    DOM.addDelegatedEvent("body", "click", ".js-destination-select", (_, element) => {
        DestinationSelectionCtrl.selected(Number(element.dataset.destinationId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-starttid-month-shift", (_, element) => {
        StartTimeSelectionCtrl.changeShownMonth(Number(element.dataset.direction));
    });
    DOM.addDelegatedEvent("body", "click", ".js-starttid-date", (_, element) => {
        StartTimeSelectionCtrl.dateSelected(Number(element.dataset.day), Number(element.dataset.month), Number(element.dataset.year));
    });
    DOM.addDelegatedEvent("body", "click", ".js-start-tur", () => {
        StartTimeSelectionCtrl.startTrip();
    });
    DOM.addDelegatedEvent("body", "keydown", ".js-tur-distance", (event, element) => {
        TripCtrl.checkForEnter(event as KeyboardEvent, Number(element.dataset.turId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-tur-afslut", (_, element) => {
        TripCtrl.finish(Number(element.dataset.turId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-tur-slet", (_, element) => {
        TripCtrl.delete(Number(element.dataset.turId));
    });
    DOM.addDelegatedEvent("body", "click", ".js-tur-skade", (_, element) => {
        TripCtrl.damagedBoat(Number(element.dataset.turId));
    });
    DOM.addDelegatedEvent("body", "mouseover", ".js-tooltip-image", (event, element) => {
        const mouseEvent = event as MouseEvent;
        if (mouseEvent.relatedTarget instanceof Node && element.contains(mouseEvent.relatedTarget)) {
            return;
        }

        const imageUrl = element.dataset.imageUrl;
        if (imageUrl) {
            ToolTip.setImage(imageUrl, { x: 300, y: mouseEvent.pageY ?? mouseEvent.clientY ?? 0 });
        }
    });
    DOM.addDelegatedEvent("body", "mouseout", ".js-tooltip-image", (event, element) => {
        const mouseEvent = event as MouseEvent;
        if (mouseEvent.relatedTarget instanceof Node && element.contains(mouseEvent.relatedTarget)) {
            return;
        }

        ToolTip.hide();
    });
    DOM.addDelegatedEvent("body", "mouseover", ".js-tooltip-text", (_, element) => {
        const rect = element.getBoundingClientRect();
        ToolTip.setText(element.dataset.tooltipText, { x: rect.right + 22, leftSideX: rect.left - 12, y: rect.top + rect.height / 2 }, element.dataset.tooltipDescription);
    });
    DOM.addDelegatedEvent("body", "mouseout", ".js-tooltip-text", () => {
        ToolTip.hide();
    });
}

DOM.ready(() => {
    bindDomEvents();
    TripData.socketUrl = configuration.socketUrl ?? "";
    MasterData.apiBaseUrl = configuration.apiBaseUrl ?? MasterData.apiBaseUrl;
    LogbookClient.init(configuration.isMobile, configuration.aktueltMedlemNr);
});
