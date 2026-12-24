import DOM from "../utils/DOM.js";

class InterfaceLockModule {
    constructor() {
        this.lockTime = 500;
        this.domID = "InterfaceLockDiv";
        this.timeoutID = null;
    }

    init(domID) {
        if (domID != null) {
            this.domID = domID;
        }
        if (document.getElementById(this.domID) != null) {
            return;
        }

        let zIndex = 1;
        Array.from(document.body.children).forEach((element) => {
            const zIndexValue = getComputedStyle(element).zIndex;
            const parsedZIndex = Number.parseInt(zIndexValue, 10);
            if (!Number.isNaN(parsedZIndex)) {
                zIndex = Math.max(zIndex, parsedZIndex);
            }
        });

        const style = "position:absolute;"
            + "bottom:0px;"
            + "top:0px;"
            + "left:0px;"
            + "right:0px;"
            + `z-index:${zIndex + 1};`;
        DOM.append("body", `<div id="${this.domID}" style="${style}"></div>`);
        DOM.hide(`#${this.domID}`);
    }

    shortLock() {
        this.lock();
        this.timeoutID = setTimeout(this.unlock.bind(this), this.lockTime);
    }

    lock() {
        this.init();
        DOM.show(`#${this.domID}`);
    }

    unlock() {
        if (this.timeoutID != null) {
            clearTimeout(this.timeoutID);
        }
        DOM.hide(`#${this.domID}`);
    }
}

const InterfaceLock = new InterfaceLockModule();

export default InterfaceLock;
