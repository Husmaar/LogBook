import DOM from "../utils/DOM.js";

class ToolTipModule {
    constructor() {
        this.htmlTemplate = '<div id="{{id}}" style="display:none"></div>';
        this.toolTipID = "tooltip";
        this.xMargin = 10;
        this.VERTICAL = "vertical";
        this.HORISONTAL = "horisontal";
        this.placering = this.HORISONTAL;
    }

    show(event) {
        const toolTipSelector = `#${this.toolTipID}`;
        const dw = DOM.documentWidth;
        const dh = DOM.documentHeight;
        const h = DOM.outerHeight(toolTipSelector);
        const w = DOM.outerWidth(toolTipSelector);
        const position = {
            y: event.y - (h / 2) + DOM.documentScrollTop,
            x: event.x + this.xMargin
        };

        if (position.x + w > dw) {
            position.x = position.x - w - this.xMargin;
            DOM.addClass(toolTipSelector, "left-side");
        } else {
            DOM.removeClass(toolTipSelector, "left-side");
        }

        if (position.y + h / 2 > dh) {
            position.y = dh - h / 2;
            DOM.addClass(toolTipSelector, "down");
        } else {
            DOM.removeClass(toolTipSelector, "down");
        }

        DOM.css(toolTipSelector, { top: position.y, left: position.x });
        DOM.stop(toolTipSelector, true);
        DOM.fadeIn(toolTipSelector);
    }

    createToolTipContainer() {
        if (document.getElementById(this.toolTipID) == null) {
            DOM.append("body", this.htmlTemplate.replace("{{id}}", this.toolTipID));
        }
    }

    hide() {
        const toolTipSelector = `#${this.toolTipID}`;
        DOM.stop(toolTipSelector, true);
        DOM.fadeOut(toolTipSelector);
    }

    setText(text, event) {
        this.setRawHtml(text, event);
    }

    setImage(url, event) {
        this.setRawHtml(`<div class="cover" style="background-image:url(${url});"></div>`, event);
    }

    setRawHtml(html, event) {
        this.createToolTipContainer();
        DOM.html(`#${this.toolTipID}`, html);
        if (event != null) {
            this.show(event);
        }
    }
}

const ToolTip = new ToolTipModule();

export default ToolTip;

