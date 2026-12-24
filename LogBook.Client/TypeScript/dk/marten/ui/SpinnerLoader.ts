/***@namespace dk.marten.ui
*/


/**
* Laver en loader a la Apples spinner
* 
* @author Marten Ølgaard
* @created 16/6/2016
* @copyright Marten Ølgaard
* @class SpinnerLoader
* @static
* @using dk.marten.util.Objects
* @using jQuery
* @see <a href="/Javascript/Eksempler/dk/marten/ui/SpinnerLoader.html" target="_blank">Eksempel</a>
* @example     var spinner = Object.create(SpinnerLoader);
*     spinner.init("#Loader");
*     spinner.start("Data hentes fra serveren");
*/
import UUID from "./UUID.js";
import Objects from "../utils/Objects.js";
import DOM from "../utils/DOM.js";

export default class SpinnerLoader {
    constructor() {
        this.options = {
            minAlpha: 0.3,
            rgbColorStr: "255,255,255",
            radius: 20,
            center: 10,
            centerRadius: 6,
            streger: 10,
            strokeWidth: 1,
            omdrejningsTid: 1,
            showProcent: false,
            procentIncSpeed: 100
        };
        this.spinnerID = null;
        this.size = null;
        this.state = 0;
        this.intervalID = null;
        this.tekst = "";
        this.currentTekst = "";
        this.procent = 0;
        this.nextProcent = 100;
        this.alphaOffset = 0;
    }

    init(appendDomId, size, options) {
        if (!appendDomId) {
            throw new Error("appendDomId er ikke defineret");
        }
        if (!DOM.element(appendDomId)) {
            throw new Error("appendDomId findes ikke i html-en");
        }
        if (this.spinnerID != null) {
            if (console?.error) {
                console.error(`init er allerede kaldt en gang ${this.spinnerID}`);
            }
            return this.spinnerID;
        }

        if (size) {
            this.size = size;
        } else {
            const width = DOM.width(appendDomId);
            const height = DOM.height(appendDomId);
            this.size = width < height ? width : height;
        }

        this.autoGenererOptions();
        this.options = Objects.combine([this.options, options ?? {}]);
        this.spinnerID = `SpinnerLoader_${UUID.get()}`;

        const pixelPrecise = 0.5;
        let html = `<div id="${this.spinnerID}" class="spinner-loader"><svg class="spinner-svg" width="${this.size}" height="${this.size}" data-dom-display="flex">`;
        for (let i = 0; i < this.options.streger; i++) {
            const vinkel = this.degToRad((i / this.options.streger) * 360);
            const x1 = Math.round(this.options.center + this.options.centerRadius * Math.sin(vinkel)) + pixelPrecise;
            const y1 = Math.round(this.options.center + this.options.centerRadius * Math.cos(vinkel)) + pixelPrecise;
            const x2 = Math.round(this.options.center + this.options.radius * Math.sin(vinkel)) + pixelPrecise;
            const y2 = Math.round(this.options.center + this.options.radius * Math.cos(vinkel)) + pixelPrecise;
            html += `<line class="spinner-streg_${i}" x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" style="stroke-width:${this.options.strokeWidth}"/>`;
        }
        html += `</svg><div class="spinner-text" style="color:rgba(${this.options.rgbColorStr},0.9)"></div><div class="spinner-percent" style="color:rgba(${this.options.rgbColorStr},0.9)"></div></div>`;
        DOM.append(appendDomId, html);
        return this.spinnerID;
    }

    degToRad(degrees) {
        return (degrees * Math.PI) / 180;
    }

    autoGenererOptions() {
        this.options.radius = Math.round(this.size / 2.1);
        this.options.center = Math.round(this.size / 2);
        this.options.centerRadius = Math.round(this.size * 0.19);
        this.options.streger = Math.ceil(Math.pow(this.size, 0.7));
        if (this.options.streger < 8) {
            this.options.streger = 10;
        }
        const diameter = this.options.centerRadius * Math.PI;
        this.options.strokeWidth = diameter / (this.options.streger * 0.8);
        if (this.options.strokeWidth < 1) {
            this.options.strokeWidth = 1;
        }
    }

    start(tekst, procent) {
        if (this.state === 1 || this.state === 2) {
            return;
        }
        if (this.spinnerID == null) {
            throw new Error("init er ikke kaldt");
        }

        this.procent = 0;
        this.nextProcent = 100;

        DOM.hide(`#${this.spinnerID} .spinner-percent`);

        if (procent != null) {
            this.nextProcent = procent;
            this.options.showProcent = true;
            DOM.fadeIn(`#${this.spinnerID} .spinner-percent`);
        } else {
            this.options.showProcent = false;
        }

        DOM.hide(`#${this.spinnerID} .spinner-text`);
        this.state = 1;
        this.updateText(tekst);
        if( this.intervalID) {
            clearInterval(this.intervalID);
        }
        DOM.show(`#${this.spinnerID}`);
        DOM.fadeIn(`#${this.spinnerID} .spinner-text`, 1200);
        this.alphaOffset = 0;
        this.intervalID = setInterval(this.animateSpinner.bind(this), Math.ceil(1000 * this.options.omdrejningsTid / this.options.streger));
    }

    animateSpinner() {
        if (this.alphaOffset >= this.options.streger) {
            this.alphaOffset = 0;
            if (this.state === 4) {
                this.end();
                return;
            }
            if (this.state === 3) {
                this.state = 4;
            }
            if (this.state === 1) {
                this.state = 2;
            }
        }

        for (let i = 0; i < this.options.streger; i++) {
            let ai = i + this.alphaOffset;
            if (ai >= this.options.streger) {
                ai -= this.options.streger;
            }
            let alpha = (1 - (ai / this.options.streger)) * (1 - this.options.minAlpha) + this.options.minAlpha;
            if ((ai >= this.alphaOffset && this.state === 1) || (ai - 1 < this.alphaOffset && this.state === 4)) {
                alpha = 0;
            }
            DOM.css(`#${this.spinnerID} .spinner-svg .spinner-streg_${i}`, "stroke", `rgba(${this.options.rgbColorStr},${alpha})`);
        }

        if (this.options.showProcent) {
            this.procent += (this.nextProcent - this.procent) / this.options.procentIncSpeed;
            DOM.text(`#${this.spinnerID} .spinner-percent`, `${Math.round(this.procent)} %`);
        }

        this.alphaOffset++;
    }

    /**
   * Opdaterer teksten under snurrebasen
   * @method updateText
   * @param {String} tekst Opdaterer tekst under snurrebasen
   * @param {Number} procent Det antal procent der er loadet indtil næste kald af updateText.
   */
    updateText(tekst, procent) {
        if (tekst == null) {
            tekst = "";
        }
        if (procent != null) {
            this.nextProcent = procent;
            this.options.showProcent = true;
        }
        if (this.tekst !== "") {
            this.tekst = tekst;
            DOM.fadeOut(`#${this.spinnerID} .spinner-text`, this.skiftTekst.bind(this));
        } else {
            this.tekst = tekst;
            this.skiftTekst();
        }
    }

    skiftTekst() {
        DOM.hide(`#${this.spinnerID} .spinner-text`);
        DOM.text(`#${this.spinnerID} .spinner-text`, this.tekst);
        DOM.fadeIn(`#${this.spinnerID} .spinner-text`);
    }

    updateProcent(procent) {
        if (procent != null) {
            this.nextProcent = procent;
            this.options.showProcent = true;
        }
    }

    stop() {
        this.state = 3;
        DOM.fadeOut(`#${this.spinnerID} .spinner-text`, 1000, () => {
            DOM.text(`#${this.spinnerID} .spinner-text`, "");
        });
        DOM.fadeOut(`#${this.spinnerID} .spinner-percent`, 1000, () => {
            DOM.text(`#${this.spinnerID} .spinner-percent`, "");
        });
    }

    end() {
        clearInterval(this.intervalID);
        this.state = 0;
        DOM.hide(`#${this.spinnerID}`);
    }
}


