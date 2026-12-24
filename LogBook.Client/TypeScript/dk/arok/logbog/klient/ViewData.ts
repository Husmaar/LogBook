import EventDispatcher from "../../../marten/events/Event.js";
import Logger from "../../../marten/development/Logger.js";
import JSONData from "../../JSONData.js";
import Strings from "./Strings.js";
import ListGroup from "../model/ListGroup.js";
import MasterData from "./MasterData.js";
import TripData from "./TripData.js";

class ViewDataModule extends EventDispatcher {
    constructor() {
        super("ViewData");
        this.dataWebWorker = null;
        this.dataWebWorkerCallback = null;
    }

    init() {
        const workerUrl = new URL("./DataWebWorker.js", import.meta.url);
        workerUrl.searchParams.set("test", Math.round(Math.random() * 1000));
        this.dataWebWorker = new Worker(workerUrl, { type: "module" });
        this.dataWebWorker.onerror = (event) => {
            Logger.error(event);
        };
        this.dataWebWorker.onmessage = (event) => {
            this.dataWebWorkerCallback(event.data.data);
        };
    }

    createBoatGroups(filterTekster) {
        const { baadTyper: typer, baade } = MasterData;
        const excludeBaade = TripData.getBoatsOnWater();
        const grupper = [];

        for (let i = 0; i < typer.length; i++) {
            const gruppe = new ListGroup(i, typer[i].Title);
            for (let j = 0; j < baade.length; j++) {
                if (baade[j].BoatTypeId == typer[i].BoatTypeId) {
                    let test = true;
                    for (let k = 0; k < excludeBaade.length; k++) {
                        test = test && excludeBaade[k].BoatId != baade[j].BoatId;
                    }

                    if (test && (filterTekster[i] == null || filterTekster[i] === "" || baade[j].Name.toLowerCase().indexOf(filterTekster[i]) === 0)) {
                        gruppe.Data.push(baade[j]);
                    }
                }
            }
            grupper.push(gruppe);
        }

        return grupper;
    }

    createParticipantGroupsAsync(callback, maxListLength, filterTekster) {
        this.dataWebWorkerCallback = callback;
        const threadData = new JSONData();
        threadData.action = "createParticipantGroups";
        threadData.data = {
            aktuelTur: TripData.aktuelTur,
            paaVandet: TripData.getRowersOnWater(),
            baadTyper: MasterData.baadTyper,
            deltagere: MasterData.deltagere,
            maxListLength,
            filterTekster,
            groupNames: { rower: Strings.text("Js_Rower"), coxswain: Strings.text("Js_Coxswain") }
        };
        this.dataWebWorker.postMessage(threadData);
    }

    createDestinationGroupsAsync(callback, filterTekst) {
        this.dataWebWorkerCallback = callback;
        const threadData = new JSONData();
        threadData.action = "createDestinationGroups";
        threadData.data = {
            aktuelTur: TripData.aktuelTur,
            type: MasterData.getBoatTypeFromID(TripData.aktuelTur.Boat.BoatTypeId),
            destinationer: MasterData.destinationer,
            filterTekst
        };
        this.dataWebWorker.postMessage(threadData);
    }
}

const ViewData = new ViewDataModule();

export default ViewData;

