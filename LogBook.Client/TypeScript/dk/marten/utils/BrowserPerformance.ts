import EventDispatcher from "../events/Event.js";
import DOM from "./DOM.js";

/**
 *@namespace dk.marten.utils
 */

/**
 * Modul til at måe browserens performance.
 * Resultatet skal tages med et gran salt, da der er mange parametre der spiller ind og da nogle borwseres javascript engine kan være optimeret til lige netop de ting som der bruges til at måle på.
 *
 *Her et par eksempler:
 * - Intel Core i7-2670QM, 2,20GHz => 15-17
 * - Nokia 630 => 2
 * - Dell tablet => 3
 * - ARK laptop =>
 *
 * @author Marten Ølgaard
 * @created 19/7/2016
 * @copyright Marten Ølgaard
 * @class BrowserPerformance
 * @static
 * @using jQuery
 * @extends dk.marten.events.Event
 * @see <a href="/Javascript/Eksempler/dk/marten/utils/BrowserPerformance.html">Se eksempel</a>
 */
class BrowserPerformanceModule extends EventDispatcher {
    constructor() {
        super("BrowserPerformance");
        this.RATING_DONE = "onRated";
        this.UI_RATING_DONE = "onUIRated";
        this.CALC_RATING_DONE = "onCalcRated";
        this.elementCount = 0;
        this.timeStart = 0;
        this.addUIElement = this.addUIElement.bind(this);
        this.removeUIElement = this.removeUIElement.bind(this);
    }

    rate() {
        let time = 0;
        const onCalcDone = (e) => {
            this.off(this.CALC_RATING_DONE, onCalcDone);
            time = e.time;
            const onUiDone = (uiEvent) => {
                this.off(this.UI_RATING_DONE, onUiDone);
                time += uiEvent.time;
                const rating = Math.round(10000 / time);
                this.fire({ type: this.RATING_DONE, time, rating });
            };
            this.on(this.UI_RATING_DONE, onUiDone);
            this.rateUI();
        };

        this.on(this.CALC_RATING_DONE, onCalcDone);
        this.rateCalculations();
    }

    rateUI() {
        this.timeStart = performance.now();
        DOM.append("body", '<div id="BrowserPerformanceTest" style="position:absolute;top:0px:bottom:0px"></div>');
        setTimeout(this.addUIElement, 1);
    }

    addUIElement() {
        if (this.elementCount++ > 25) {
            this.removeUIElement();
            return;
        }

        DOM.append("#BrowserPerformanceTest", `<div id="BrowserPerformanceTestElement_${this.elementCount}">&nbsp;</div>`);
        setTimeout(this.addUIElement, 1);
    }

    removeUIElement() {
        if (--this.elementCount < 0) {
            this.rateUIEnd();
            return;
        }

        DOM.remove(`#BrowserPerformanceTestElement_${this.elementCount}`);
        setTimeout(this.removeUIElement, 1);
    }

    rateUIEnd() {
        DOM.remove("#BrowserPerformanceTest");
        this.fire({ type: this.UI_RATING_DONE, time: performance.now() - this.timeStart });
    }

    rateCalculations() {
        const start = performance.now();
        const objekter = [];
        for (let i = 0; i < 190000; i++) {
            objekter.push(new Date(1969, 9, 500000 % 12));
            objekter.push(new Array(12));
            const obj = { test: "test" };
            obj.number = Math.acos(i);
            obj.number += Math.pow(i, 0.1);
        }

        let tal = -10000;
        for (let i = 0; i < 24000000; i++) {
            tal += ((2 * 4) / 3) + i % 39 - 2;
        }

        this.fire({ type: this.CALC_RATING_DONE, time: performance.now() - start });
    }
}

const BrowserPerformance = new BrowserPerformanceModule();

export default BrowserPerformance;

