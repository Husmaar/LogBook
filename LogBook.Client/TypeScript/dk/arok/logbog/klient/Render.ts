import EventDispatcher from "../../../marten/events/Event.js";
import Html from "../../../marten/utils/Html.js";
import Dates from "../../../marten/utils/Dates.js";
import Numbers from "../../../marten/utils/Numbers.js";
import Objects from "../../../marten/utils/Objects.js";
import Calendar from "../../../marten/utils/Calendar.js";
import DOM from "../../../marten/utils/DOM.js";
import Logger from "../../../marten/development/Logger.js";
import MasterData from "./MasterData.js";
import TripData from "./TripData.js";
import ViewData from "./ViewData.js";
import { getLogbookClient } from "./LogbookClientContext.js";
import Strings from "./Strings.js";

class RenderModule extends EventDispatcher {
    constructor() {
        super("Render");
        this.sizes = {
            listeKategoriHeight: 32,
            valgLevelHeight: 21,
            valgHeaderHeight: 38,
            bodyPadding: 16,
            listeElementHeight: 25,
            turHeight: 76,
            turHeightMobile: 76
        };
        this.baadTemplate = { gruppe: "", element: "", header: "" };
        this.deltagereTemplate = { gruppe: "", element: "", header: "" };
        this.destinationTemplate = { gruppe: "", element: "", header: "" };
        this.starttidTemplate = { gruppe: "", element: "", header: "" };
        this.turTemplate = { element: "" };
        this.baadGrupper = [];
        this.deltagerGrupper = [];
        this.destinationGrupper = [];
        this.visteTur = [];
        this.deltagerKlumpAntal = 25;
        this.addDeltagerDelay = 0;
        this.gruppeNr = 0;
        this.deltagerNr = 0;
        this.maxListLength = 0;
        this.visStartTid = null;
    }

    init() {
        this.getTemplateHtml("#BaadValg", this.baadTemplate);
        this.getTemplateHtml("#DeltagereValg", this.deltagereTemplate);
        this.getTemplateHtml("#DestinationValg", this.destinationTemplate);
        this.getTemplateHtml("#StartTidValg", this.starttidTemplate);
        this.turTemplate.element = Html.minify(DOM.html("#TurListe tur-template") ?? "");
        DOM.html("#TurListe tur-template", "");
        this.calcMaxListLength();
    }

    calcMaxListLength(gruppeAntal = 0) {
        this.maxListLength = Math.floor((window.innerHeight - (this.sizes.valgHeaderHeight + this.sizes.bodyPadding + gruppeAntal * this.sizes.listeKategoriHeight)) / this.sizes.listeElementHeight);
    }

    getTemplateHtml(domID, template) {
        template.element = DOM.html(`${domID} element-template`) ?? "";
        DOM.html(`${domID} element-template`, "");
        template.gruppe = DOM.html(`${domID} gruppe-template`) ?? "";
        DOM.html(`${domID} gruppe-template`, "");
        template.header = DOM.html(`${domID} header-template`) ?? "";
        template.element = Html.minify(template.element);
        template.gruppe = Html.minify(template.gruppe);
        template.header = Html.minify(template.header);
    }

    updatePositionsAndHeights(domID, data, idName = "ID", openID, init = false) {
        const listeDomID = "GruppeListe_";
        const headerDomID = "ListeHeader_";
        if (openID == null) {
            for (let i = 0; i < data.length; i++) {
                if (DOM.height(`${domID}${listeDomID}${data[i][idName]}`) != 0) {
                    openID = data[i][idName];
                    break;
                }
            }
        }

        const containerHeight = DOM.height(`${domID}Liste`);
        const headerHeight = this.sizes.listeKategoriHeight;
        const availHeight = containerHeight - (data.length * headerHeight);
        let top = 0;
        const aniTid = 500;

        for (let i = 0; i < data.length; i++) {
            const id = data[i][idName];
            DOM.stop(`${domID}${listeDomID}${id}`);
            DOM.stop(`${domID}${headerDomID}${id}`);

            if (init) {
                DOM.css(`${domID}${headerDomID}${id}`, { top: `${top}px` });
            } else {
                DOM.animate(`${domID}${headerDomID}${id}`, { top: `${top}px` }, aniTid);
            }

            if (id == openID) {
                DOM.show(`${domID}${listeDomID}${id}`);
                if (init) {
                    DOM.css(`${domID}${listeDomID}${id}`, { height: `${availHeight}px`, top: `${top + headerHeight}px` });
                } else {
                    DOM.animate(`${domID}${listeDomID}${id}`, { height: `${availHeight}px`, top: `${top + headerHeight}px` }, aniTid);
                }
                top += availHeight;
            } else if (init) {
                DOM.css(`${domID}${listeDomID}${id}`, { height: "0px", top: `${top + headerHeight}px` });
            } else {
                DOM.animate(`${domID}${listeDomID}${id}`, { height: "0px", top: `${top + headerHeight}px` }, aniTid, () => {
                    DOM.hide(`${domID}${listeDomID}${id}`);
                });
            }

            top += headerHeight;
        }
    }

    header(domID, template) {
        let t = template.header;
        if (t.indexOf("{{Baad}}") != -1) {
            t = t.replace(/{{Baad}}/g, TripData.aktuelTur.Boat.Name);
        }
        if (t.indexOf("{{Deltagere}}") != -1) {
            t = t.replace(/{{Deltagere}}/g, this.createParticipantsString(TripData.aktuelTur.Participants));
        }
        if (t.indexOf("{{Destination}}") != -1) {
            t = t.replace(/{{Destination}}/g, TripData.aktuelTur.Destination.Name);
        }
        DOM.html(`#${domID} header-template`, t);
    }

    updateList(ny, old, id, domID, itemClass, elementFactory) {
        for (let i = 0; i < ny.length; i++) {
            const dif = Objects.difference(old[i].Data, ny[i].Data, id);
            for (let j = 0; j < dif.deleted.length; j++) {
                DOM.remove(`${domID}GruppeListe_${ny[i].ID}  .toggleListe .${itemClass}${dif.deleted[j].element[id]}`);
            }
            for (let j = 0; j < dif.added.length; j++) {
                const elem = elementFactory.call(this, dif.added[j].element, ny[i].ID);
                let eid = "input";
                if (dif.added[j].previousElement != null) {
                    eid = `.${itemClass}${dif.added[j].previousElement[id]}`;
                }
                DOM.after(`${domID}GruppeListe_${ny[i].ID} .toggleListe ${eid}`, elem);
            }
        }
    }

    createBoatList() {
        this.baadGrupper = ViewData.createBoatGroups([]);
        let html = "";
        const startOpen = 2;
        for (let i = 0; i < this.baadGrupper.length; i++) {
            let elementHtml = "";
            for (let j = 0; j < this.baadGrupper[i].Data.length; j++) {
                elementHtml += this.createBoatElement(this.baadGrupper[i].Data[j]);
            }
            let gruppeHtml = this.baadTemplate.gruppe;
            gruppeHtml = gruppeHtml.replace(/{{GruppeNavn}}/g, this.baadGrupper[i].Navn);
            gruppeHtml = gruppeHtml.replace(/{{GruppeId}}/g, this.baadGrupper[i].ID);
            gruppeHtml = gruppeHtml.replace("display-style", i == startOpen ? 'style="display:block"' : 'style="display:none"');
            html += gruppeHtml.replace("<element-template>", elementHtml).replace("</element-template>", "");
        }
        DOM.html("#BaadListe", html);
        this.updatePositionsAndHeights("#Baad", this.baadGrupper, "ID", 2, true);
    }

    updateBoatList() {
        const filterTekster = this.getFilterTexts(MasterData.baadTyper.length, "#Baad");
        const nye = ViewData.createBoatGroups(filterTekster);
        this.updateList(nye, this.baadGrupper, "BoatId", "#Baad", "baad_", this.createBoatElement);
        this.baadGrupper = nye;
    }

    createBoatElement(item) {
        return this.baadTemplate.element
            .replace(/{{Navn}}/g, item.Name)
            .replace(/{{Tilstand}}/g, item.State)
            .replace(/{{BaadId}}/g, item.BoatId)
            .replace(/{{DifficultyHtml}}/g, () => this.createDifficultyHtml(item.DifficultyTitle, item.DifficultyDescription));
    }

    createDifficultyHtml(title, description) {
        if (!title) {
            return "";
        }
        // Titles like "9 - Rimeligt stabil turkajak" start with the level, which is shown in the circle.
        const level = /^\s*(\d{1,2})(?!\d)/.exec(title)?.[1] ?? "";
        const text = Html.escape(title);
        const details = Html.escape(description?.trim());
        const label = details ? `${text}. ${details}` : text;
        return `<span class="difficulty js-tooltip-text" role="img" aria-label="${label}" data-tooltip-text="${text}" data-tooltip-description="${details}">${level}</span>`;
    }

    createParticipantList() {
        Logger.log("createParticipantList");
        this.calcMaxListLength(TripData.aktuelTur.Boat.Seats);
        this.header("DeltagereValg", this.deltagereTemplate);
        let html = "";
        this.gruppeNr = 0;
        this.deltagerNr = 0;
        const filterTekster = new Array(TripData.aktuelTur.Boat.Seats);
        ViewData.createParticipantGroupsAsync((nye) => {
            Logger.log(nye);
            this.deltagerGrupper = nye;
            for (let i = 0; i < this.deltagerGrupper.length; i++) {
                let gruppeHtml = this.deltagereTemplate.gruppe;
                gruppeHtml = gruppeHtml.replace(/{{GruppeNavn}}/g, this.deltagerGrupper[i].Navn);
                gruppeHtml = gruppeHtml.replace(/{{GruppeId}}/g, this.deltagerGrupper[i].ID);
                gruppeHtml = gruppeHtml.replace("display-style", i == 0 ? 'style="display:block"' : 'style="display:none"');
                html += gruppeHtml.replace("<element-template>", "").replace("</element-template>", "");
            }
            DOM.html("#DeltagereListe", html);
            this.updatePositionsAndHeights("#Deltagere", this.deltagerGrupper, "ID", 0, true);
            this.addParticipants();
        }, this.maxListLength, filterTekster);
    }

    updateParticipantList() {
        Logger.log("updateParticipantList");
        this.calcMaxListLength(TripData.aktuelTur.Boat.Seats);
        const filterTekster = this.getFilterTexts(TripData.aktuelTur.Boat.Seats, "#Deltagere");
        ViewData.createParticipantGroupsAsync((nye) => {
            this.updateList(nye, this.deltagerGrupper, "MemberNumber", "#Deltagere", "deltager_", this.createParticipantElement);
            this.deltagerGrupper = nye;
        }, this.maxListLength, filterTekster);
    }

    getFilterTexts(count, domID) {
        const result = [];
        for (let i = 0; i < count; i++) {
            result.push((DOM.value(`${domID}Filter_${i}`) ?? "").toLowerCase());
        }
        return result;
    }

    addParticipants() {
        this.gruppeNr = 0;
        this.deltagerNr = 0;
        setTimeout(this.addParticipant.bind(this), this.addDeltagerDelay);
    }

    addParticipant() {
        DOM.append(`#DeltagereGruppeListe_${this.gruppeNr} .toggleListe`, this.createParticipantHtmlChunk());
        if (this.deltagerNr < this.deltagerGrupper[this.gruppeNr].Data.length) {
            setTimeout(this.addParticipant.bind(this), this.addDeltagerDelay);
        } else if (this.gruppeNr + 1 < this.deltagerGrupper.length) {
            this.gruppeNr++;
            this.deltagerNr = 0;
            setTimeout(this.addParticipant.bind(this), this.addDeltagerDelay);
        }
    }

    createParticipantHtmlChunk() {
        let deltagerHtml = "";
        for (let j = 0; this.deltagerNr < this.deltagerGrupper[this.gruppeNr].Data.length && j < this.deltagerKlumpAntal; j++) {
            deltagerHtml += this.createParticipantElement(this.deltagerGrupper[this.gruppeNr].Data[this.deltagerNr], this.gruppeNr);
            this.deltagerNr++;
        }
        return deltagerHtml;
    }

    participantGroupHeader() {
        for (let i = 0; i < TripData.aktuelTur.Participants.length; i++) {
            if (TripData.aktuelTur.Participants[i] != null) {
                DOM.text(`#DeltagereListeHeader_${i}`, TripData.aktuelTur.Participants[i].Name);
            }
        }
    }

    createParticipantElement(item, gruppeID) {
        const css = TripData.aktuelTur.Boat.LastRower == null ? "" : (item.MemberNumber == TripData.aktuelTur.Boat.LastRower.MemberNumber ? "senesteRoer" : "");
        let element = this.deltagereTemplate.element;
        const p = MasterData.getParticipantFromID(item.MemberNumber).PictureURL;
        const picIkon = `<div class="list-pic js-tooltip-image" data-image-url="${p}"><img src="/Frontend/Images/KameraIkon.svg"/></div>`;
        const phtml = p != null && p !== "" ? picIkon : "";
        if (item.MemberNumber > 0) {
            element = element.replace(/{{VistMedlemsNr}}/g, `(${item.MemberNumber})`);
        } else {
            element = element.replace(/{{VistMedlemsNr}}/g, "");
        }
        return element
            .replace(/{{Navn}}/g, item.Name)
            .replace(/{{SenesteCss}}/g, css)
            .replace(/{{GruppeId}}/g, gruppeID)
            .replace(/{{MedlemsNr}}/g, item.MemberNumber)
            .replace(/{{PictureHtml}}/g, phtml);
    }

    createParticipantsString(input) {
        let out = "";
        for (let i = 0; i < input.length; i++) {
            out += input[i].Name;
            if (i <= input.length - 3) {
                out += ", ";
            } else if (i == input.length - 2) {
                out += " & ";
            }
        }
        return out;
    }

    createDestinations() {
        console.log("createDestinations");
        if (DOM.html("#DestinationListe .toggleListe .listeElement")) {
            return;
        }
        ViewData.createDestinationGroupsAsync((nye) => {
            this.destinationGrupper = nye;
            this.header("DestinationValg", this.destinationTemplate);
            let html = "";
            for (let i = 0; i < this.destinationGrupper[0].Data.length; i++) {
                html += this.createDestinationElement(this.destinationGrupper[0].Data[i]);
            }
            DOM.after("#DestinationListe .toggleListe input", html);
        });
    }

    updateDestinations() {
        console.log("updateDestinations");
        const filterTekster = this.getFilterTexts(1, "#Destination");
        ViewData.createDestinationGroupsAsync((nye) => {
            this.updateList(nye, this.destinationGrupper, "DestinationId", "#Destination", "destination_", this.createDestinationElement);
            this.destinationGrupper = nye;
        }, filterTekster[0]);
    }

    createDestinationElement(item) {
        return this.destinationTemplate.element
            .replace(/{{Navn}}/g, item.Name)
            .replace(/{{DestinationID}}/g, item.DestinationId);
    }

    startTime() {
        const now = new Date();
        let time = now.getHours();
        let minut = Math.ceil((now.getMinutes() + 5) / 10) * 10;
        if (minut >= 60) {
            minut -= 60;
            time++;
        }
        TripData.aktuelTur.StartTime = now;
        TripData.aktuelTur.StartTime.setHours(time);
        TripData.aktuelTur.StartTime.setMinutes(minut);
        this.visStartTid = TripData.aktuelTur.StartTime;
        this.header("StartTidValg", this.starttidTemplate);
        DOM.empty("#Hour");
        DOM.empty("#Minute");
        for (let i = 0; i <= 23; i++) {
            DOM.append("#Hour", `<option value="${i}">${i}</option>`);
        }
        DOM.value("#Hour", time.toString());
        for (let i = 0; i <= 55; i += 5) {
            DOM.append("#Minute", `<option value="${i}">${Numbers.appendLeadingZeros(i, 2)}</option>`);
        }
        DOM.value("#Minute", minut.toString());
        this.datePicker(TripData.aktuelTur.StartTime);
    }

    datePicker(dato) {
        DOM.html("#DateTimePicker .datetimeHeader", `${Dates.maanedNavn(dato)} ${dato.getFullYear()}`);
        const mwd = Calendar.getMonthWeeksDays(dato.getFullYear(), dato.getMonth(), TripData.aktuelTur.StartTime);
        let html = "<table>";
        for (let i = 0; i < mwd.weeks.length; i++) {
            html += "<tr>";
            for (let j = 0; j < mwd.weeks[i].days.length; j++) {
                const d = mwd.weeks[i].days[j];
                html += `<td class="js-starttid-date `;
                if (d.isToday) html += "erIdag ";
                if (d.isAfterToday) html += "erIkkeValgbar ";
                if (d.isToday || d.isBeforeToday) html += "erValgbar ";
                if (d.isActive) html += "erValgt ";
                if (!d.isMonth) html += "erIkkeMaaned ";
                html += `" data-day="${d.date.getDate()}" data-month="${d.date.getMonth()}" data-year="${d.date.getFullYear()}">${d.date.getDate()}</td>`;
            }
            html += "</tr>";
        }
        html += "</table>";
        DOM.html("#DateTimePicker .dato", html);
    }

    trips() {
        this.updateTrips();
    }

    updateTrips() {
        const dif = Objects.difference(this.visteTur, TripData.getTrips(), "TripId");
        for (let j = 0; j < dif.deleted.length; j++) {
            DOM.animate(`#TurListe .tur_${dif.deleted[j].element.TripId}`, { height: "0px", marginBottom: "0px" }, 300, () => {
                DOM.remove(`#TurListe .tur_${dif.deleted[j].element.TripId}`);
            });
        }
        for (let j = 0; j < dif.added.length; j++) {
            const t = dif.added[j].element;
            let g = this.turTemplate.element;
            if (getLogbookClient()?.isMobile) {
                g = g.replace("{{HeaderData}}", "{{BaadNavn}}, {{StartTidspunkt}}");
                g = g.replace("{{StartTidspunkt}}", Dates.format(t.StartTime, "d/M"));
            } else {
                let d = "";
                g = g.replace("{{HeaderData}}", `{{BaadNavn}}, den {{StartTidspunkt}}, ${d}`);
                g = g.replace("{{StartTidspunkt}}", Dates.format(t.StartTime, "d/M kl H:mm"));
            }
            const html = g.replace("{{BaadNavn}}", t.Boat.Name)
                .replace("{{Deltagere}}", this.createParticipantsString(t.Participants))
                .replace("{{Destination}}", t.Destination.Name)
                .replace("{{Distance}}", t.Destination.DistanceKm)
                .replace(/{{TurID}}/g, t.TripId);
            if (dif.added[j].previousElement != null) {
                DOM.after(`#TurListe .tur_${dif.added[j].previousElement.TripId}`, html);
            } else {
                DOM.prepend("#TurListe", html);
            }
            const turHeight = getLogbookClient()?.isMobile ? this.sizes.turHeightMobile : this.sizes.turHeight;
            DOM.animate(`#TurListe .tur_${t.TripId}`, { height: `${turHeight}px`, marginBottom: "8px" }, 300, () => {
                DOM.removeClass(`#TurListe .tur_${t.TripId}`, "afsendt");
                // Hand the height back to the stylesheet so the trip follows the layout on resize
                DOM.css(`#TurListe .tur_${t.TripId}`, { height: "", marginBottom: "" });
            });
        }
        this.visteTur = TripData.ture;
    }

    damagedBoatDialogHtml(tur) {
        let html = `<div class="logbog-dialogbox"><h2>${Strings.text("Js_Boat")}</h2>`;
        html += '<div><select id="SkadeBaad">';
        const baade = Objects.clone(MasterData.baade);
        baade.sort(this.sortByName);
        for (let i = 0; i < baade.length; i++) {
            const valgt = baade[i].BoatId == tur.Boat.BoatId ? "selected" : "";
            html += `<option value="${baade[i].BoatId}" ${valgt}>${baade[i].Name}</option>`;
        }
        html += "</select></div>";
        html += `<h2>${Strings.text("Js_State")}</h2>`;
        html += '<div><select id="SkadeTilstand">';
        html += `<option value="2">${Strings.text("Js_DamagedUsable")}</option>`;
        html += `<option value="3">${Strings.text("Js_Unusable")}</option>`;
        html += "</select></div>";
        const b = MasterData.getBoatFromID(tur.Boat.BoatId);
        const besked = b.Message ? b.Message : "";
        html += `<h2>${Strings.text("Js_MessageToOthers")}</h2><div><textarea id="SkadeBesked">${besked}</textarea></div>`;
        html += `<h2>${Strings.text("Js_DamageDescription")}</h2><div><textarea id="SkadeBeskrivelse" class=""></textarea></div><h2>${Strings.text("Js_ReportedBy")}</h2>`;
        html += '<div><select id="SkadeAnmelder">';
        const deltagere = Objects.clone(MasterData.deltagere);
        deltagere.sort(this.sortByName);
        for (let i = 0; i < deltagere.length; i++) {
            const valgt = deltagere[i].MemberNumber == tur.Participants[0].MemberNumber ? "selected" : "";
            html += `<option value="${deltagere[i].MemberNumber}" ${valgt}>${deltagere[i].Name}</option>`;
        }
        html += "</select></div></div>";
        return html;
    }

    sortByName(a, b) {
        if (a.Name < b.Name) return -1;
        if (a.Name > b.Name) return 1;
        return 0;
    }
}

const Render = new RenderModule();

export default Render;

