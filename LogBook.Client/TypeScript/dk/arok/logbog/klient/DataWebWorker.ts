import ListGroup from "../model/ListGroup.js";

class DataWebWorkerModule {
    createDestinationGroups(data) {
        const grupper = [];
        for (let i = 0; i < 1; i++) {
            const gruppe = new ListGroup(i, `Destinationgruppe #${i}`);

            for (let h = 0; h < data.aktuelTur.Participants.length; h++) {
                for (let j = 0; j < data.aktuelTur.Participants[h].BoatTypes.length; j++) {
                    if (data.aktuelTur.Participants[h].BoatTypes[j].BoatTypeId == data.aktuelTur.Boat.BoatTypeId) {
                        for (let k = 0; k < data.aktuelTur.Participants[h].BoatTypes[j].Destinations.length; k++) {
                            try {
                                const destination = data.aktuelTur.Participants[h].BoatTypes[j].Destinations[k];
                                if (data.filterTekst == null || data.filterTekst === "" || destination.Name.toLowerCase().indexOf(data.filterTekst) === 0) {
                                    this.addElementIfNotDuplicateOrExclude(gruppe.Data, destination, "DestinationId");
                                }
                            } catch {
                            }
                        }
                    }
                }
            }

            for (let j = 0; j < data.type.Destinations.length; j++) {
                try {
                    if (data.filterTekst == null || data.filterTekst === "" || data.type.Destinations[j].Name.toLowerCase().indexOf(data.filterTekst) === 0) {
                        this.addElementIfNotDuplicateOrExclude(gruppe.Data, data.type.Destinations[j], "DestinationId");
                    }
                } catch {
                }
            }

            for (let j = 0; j < data.destinationer.length; j++) {
                if (data.filterTekst == null || data.filterTekst === "" || data.destinationer[j].Name.toLowerCase().indexOf(data.filterTekst) === 0) {
                    this.addElementIfNotDuplicateOrExclude(gruppe.Data, data.destinationer[j], "DestinationId");
                }
            }

            grupper.push(gruppe);
        }

        return grupper;
    }

    createParticipantGroups(data) {
        const grupper = [];
        const rower = data.groupNames?.rower ?? "Roer";
        const coxswain = data.groupNames?.coxswain ?? "Styrmand";
        const roerNavne = [rower, rower, rower, rower, rower];
        roerNavne[0] = data.aktuelTur.Boat.Coxswain == 2 ? coxswain : rower;
        const paaVandet = data.paaVandet.concat(data.aktuelTur.Participants.filter((deltager) => deltager.MemberNumber > 0));

        for (let i = 0; i < data.aktuelTur.Boat.Seats; i++) {
            grupper.push({
                Navn: roerNavne[i],
                ID: i,
                Data: this.createParticipantGroupData(
                    paaVandet,
                    data.aktuelTur,
                    data.baadTyper,
                    data.deltagere,
                    data.maxListLength,
                    data.filterTekster[i],
                    data.aktuelTur.Boat.Coxswain == 2 && i == 0,
                    false)
            });
        }

        return grupper;
    }

    createParticipantGroupData(exclude, aktuelTur, baadTyper, deltagere, maxListLength, filterTekst, styrmandsGruppe, addKunStyrmand) {
        let gruppe = [];
        if (styrmandsGruppe) {
            gruppe = this.createParticipantGroupData(exclude, aktuelTur, baadTyper, deltagere, maxListLength, filterTekst, false, true);
        }

        for (let j = 0; j < aktuelTur.Boat.Rowers.length && gruppe.length < maxListLength; j++) {
            if (!addKunStyrmand || aktuelTur.Boat.Rowers[j].Coxswain > 0) {
                try {
                    if (filterTekst == null || filterTekst === "" || aktuelTur.Boat.Rowers[j].Name.toLowerCase().indexOf(filterTekst) === 0) {
                        this.addElementIfNotDuplicateOrExclude(gruppe, aktuelTur.Boat.Rowers[j], "MemberNumber", exclude);
                    }
                } catch {
                }
            }
        }

        for (let i = 0; i < baadTyper.length; i++) {
            if (baadTyper[i].BoatTypeId == aktuelTur.Boat.BoatTypeId) {
                for (let j = 0; j < baadTyper[i].Rowers.length && gruppe.length < maxListLength; j++) {
                    if (!addKunStyrmand || baadTyper[i].Rowers[j].Coxswain > 0) {
                        try {
                            if (filterTekst == null || filterTekst === "" || baadTyper[i].Rowers[j].Name.toLowerCase().indexOf(filterTekst) === 0) {
                                this.addElementIfNotDuplicateOrExclude(gruppe, baadTyper[i].Rowers[j], "MemberNumber", exclude);
                            }
                        } catch {
                        }
                    }
                }
            }
        }

        for (let j = 0; j < deltagere.length && gruppe.length < maxListLength; j++) {
            if (!addKunStyrmand || deltagere[j].Coxswain > 0) {
                try {
                    if (filterTekst == null || filterTekst === "" || deltagere[j].Name.toLowerCase().indexOf(filterTekst) === 0) {
                        this.addElementIfNotDuplicateOrExclude(gruppe, deltagere[j], "MemberNumber", exclude);
                    }
                } catch {
                }
            }
        }

        return gruppe;
    }

    addElementIfNotDuplicateOrExclude(dataListe, addData, idName, exclude = []) {
        for (let i = 0; i < exclude.length; i++) {
            if (exclude[i] && exclude[i][idName] == addData[idName]) {
                return;
            }
        }
        for (let i = 0; i < dataListe.length; i++) {
            if (dataListe[i][idName] == addData[idName]) {
                return;
            }
        }
        dataListe.push(addData);
    }
}

const DataWebWorker = new DataWebWorkerModule();

self.onmessage = function (threadData) {
    const returnData = {};
    returnData.action = threadData.data.action;
    returnData.data = DataWebWorker[threadData.data.action](threadData.data.data);
    self.postMessage(returnData);
};

export default DataWebWorker;