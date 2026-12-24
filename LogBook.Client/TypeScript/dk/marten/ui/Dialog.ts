import EventDispatcher from "../events/Event.js";
import DOM from "../utils/DOM.js";
import Overlay from "./Overlay.js";

class DialogModule extends EventDispatcher {
    constructor() {
        super("Dialog");
        this.clickHandler = "ontouchstart" in document.documentElement ? "touchstart" : "click";
        this.DIALOG_CLOSED = "onDialogClosed";
        this.DIALOG_CANCEL = "onDialogCancel";
        this.DIALOG_OK = "onDialogOk";
        this.OK = "OK";
        this.CANCEL = "Cancel";
        this.dialogBoxID = "DialogBox";
        this.okKnapID = "DialogOkKnap";
        this.fadeTime = 500;
        this.cancelKnapID = "DialogCancelKnap";
        this.overlayClickHandler = null;
        this.okClickHandler = null;
        this.cancelClickHandler = null;
    }

    alert(header, text, showOKButton) {
        this.createBox();
        this.showOverlay();
        DOM.stop(`#${this.dialogBoxID}`, true);

        let html = `<h4>${header}</h4><div class="dialogTekst">${text}</div>`;
        if (showOKButton) {
            html += `<div class="dialogKnapper">${this.OKKnap()}</div>`;
        }
        DOM.html(`#${this.dialogBoxID} .content`, html);
        DOM.fadeIn(`#${this.dialogBoxID}`, this.fadeTime, () => {
            this.overlayClickHandler = () => {
                this.closeDialog();
            };
            DOM.addEvent(Overlay.overlayID, this.clickHandler, this.overlayClickHandler);
        });
    }

    prompt(header, text, defaultInput = "") {
        const inputFelt = `<input type="text" value="${defaultInput}" id="DialogInput">`;
        this.customPrompt(header, text, inputFelt);
    }

    CANCELKnap() {
        return `<div id="${this.cancelKnapID}">${this.CANCEL}</div>`;
    }

    OKKnap() {
        return `<div id="${this.okKnapID}">${this.OK}</div>`;
    }

    lavKnapper(knapArray) {
        let knapHtml = "";
        for (const knap of knapArray) {
            if (typeof knap === "function") {
                knapHtml += knap();
            } else if (typeof knap === "string") {
                knapHtml += knap;
            }
        }
        return knapHtml;
    }

    customPrompt(header, text, inputHtml, knapArray = [this.OKKnap.bind(this), this.CANCELKnap.bind(this)]) {
        this.createBox();
        this.showOverlay();

        DOM.stop(`#${this.dialogBoxID}`);
        DOM.hide(`#${this.dialogBoxID}`);

        let html = `<h4>${header}</h4><div class="dialogTekst">${text}</div>`;
        if (inputHtml) {
            html += `<div class="dialogInputFelter">${inputHtml}</div>`;
        }
        html += `<div class="dialogKnapper">${this.lavKnapper(knapArray)}</div>`;
        DOM.html(`#${this.dialogBoxID} .content`, html);
        DOM.fadeIn(`#${this.dialogBoxID}`, this.fadeTime, () => {
            this.okClickHandler = () => {
                const data = {};
                document.querySelectorAll(`#${this.dialogBoxID} .content input, #${this.dialogBoxID} .content textarea`).forEach((element) => {
                    if (element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement) {
                        data[element.id] = element.value;
                    }
                });
                this.closeDialog();
                this.fire({ type: this.DIALOG_OK, data });
            };
            DOM.addEvent(`#${this.okKnapID}`, this.clickHandler, this.okClickHandler);

            this.cancelClickHandler = () => {
                this.closeDialog();
                this.fire({ type: this.DIALOG_CANCEL });
            };
            DOM.addEvent(`#${this.cancelKnapID}`, this.clickHandler, this.cancelClickHandler);

            this.overlayClickHandler = () => {
                this.closeDialog();
                this.fire({ type: this.DIALOG_CANCEL });
            };
            DOM.addEvent(Overlay.overlayID, this.clickHandler, this.overlayClickHandler);
        });
    }

    confirm(header, text) {
        this.customPrompt(header, text);
    }

    closeDialog() {
        if (this.okClickHandler) {
            DOM.removeEvent(`#${this.okKnapID}`, this.clickHandler, this.okClickHandler);
            this.okClickHandler = null;
        }
        if (this.cancelClickHandler) {
            DOM.removeEvent(`#${this.cancelKnapID}`, this.clickHandler, this.cancelClickHandler);
            this.cancelClickHandler = null;
        }
        if (this.overlayClickHandler) {
            DOM.removeEvent(Overlay.overlayID, this.clickHandler, this.overlayClickHandler);
            this.overlayClickHandler = null;
        }
        DOM.fadeOut(`#${this.dialogBoxID}`, this.fadeTime / 2, () => {
            this.fire({ type: this.DIALOG_CLOSED });
        });
        this.closeOverlay();
    }

    createBox() {
        if (document.getElementById(this.dialogBoxID) == null) {
            DOM.append("body", `<div id="${this.dialogBoxID}"><div class="content"></div></div>`);
            DOM.hide(`#${this.dialogBoxID}`);
        }
    }

    showOverlay() {
        Overlay.show();
    }

    closeOverlay() {
        Overlay.skjul();
    }
}

const Dialog = new DialogModule();

export default Dialog;

