import Objects from "../utils/Objects.js";
import DOM from "../utils/DOM.js";

class OverlayModule {
    constructor() {
        this.options = {
            farve: [0, 0, 0, 0.6],
            fadeTid: 0.5,
            blurLevel: 5,
            blurElement: null
        };
        this.overlayID = null;
        this.tempBlurElement = null;
    }

    init(appendID, options) {
        if (!Objects) {
            throw new Error("Overlay relies on Objects which cant be found. Please add it to the html (before Overlay).");
        }
        if (this.overlayID != null) {
            return this.overlayID;
        }

        if (options) {
            this.options = Objects.combine([this.options, options]);
        }
        if (this.options.farve.length === 3) {
            this.options.farve[3] = 1;
        }
        this.overlayID = `${appendID.indexOf("#") === 0 ? "" : "#"}${appendID}_Overlay`;

        if (document.getElementById(this.overlayID.replace("#", "")) == null) {
            const boxTemplate = `<div id="${this.overlayID.replace("#", "")}"></div>`;
            DOM.append(appendID, boxTemplate);
            DOM.hide(this.overlayID);

            let style = `${this.overlayID}{\r\n`
                + "position: fixed;\r\n"
                + "z-index: 10000;\r\n"
                + `background-color: rgba(${this.options.farve[0]},${this.options.farve[1]},${this.options.farve[2]},${this.options.farve[3]});\r\n`
                + "top: 0px;\r\n"
                + "left: 0px;\r\n"
                + "bottom:0px;\r\n"
                + "right:0px;\r\n}\r\n\r\n";

            if (this.options.blurElement) {
                DOM.css(this.options.blurElement, "transition", `filter ${this.options.fadeTid}s`);
                DOM.css(this.options.blurElement, "-webkit-transition", `-webkit-filter ${this.options.fadeTid}s`);
                style += `.${this.options.blurElement.replace("#", "")}_blur{\r\n`
                    + `-webkit-filter: blur(${this.options.blurLevel}px);\r\n`
                    + `filter:blur(${this.options.blurLevel}px);\r\n`
                    + "}\r\n\r\n";
            }

            DOM.append("head", `<style>${style}</style>`);
        }

        return this.overlayID;
    }

    show(farve, blurElement) {
        if (this.overlayID == null) {
            this.init("body");
        }
        const actualBlurElement = blurElement || this.options.blurElement;
        this.tempBlurElement = actualBlurElement;
        if (farve) {
            if (farve.length === 3) {
                farve[3] = 1;
            }
            DOM.css(this.overlayID, "background-color", `rgba(${farve[0]},${farve[1]},${farve[2]},${farve[3]})`);
        }

        DOM.stop(this.overlayID);
        DOM.hide(this.overlayID);
        DOM.fadeIn(this.overlayID, this.options.fadeTid * 1000);
        if (actualBlurElement) {
            DOM.addClass(actualBlurElement, `${this.options.blurElement.replace("#", "")}_blur`);
        }
    }

    skjul() {
        if (this.overlayID == null) {
            return;
        }

        DOM.stop(this.overlayID);
        DOM.fadeOut(this.overlayID, this.options.fadeTid * 1000);
        if (this.tempBlurElement) {
            DOM.removeClass(this.tempBlurElement, `${this.options.blurElement.replace("#", "")}_blur`);
        }
    }
}

const Overlay = new OverlayModule();

export default Overlay;

