import DOM from "../utils/DOM.js";
import Html from "../utils/Html.js";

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
            // leftSideX: where the tooltip ends when there is no room to the right.
            position.x = (event.leftSideX ?? event.x) - w;
            DOM.addClass(toolTipSelector, "left-side");
        } else {
            DOM.removeClass(toolTipSelector, "left-side");
        }

        const pointAt = position.y + h / 2;
        if (position.y + h > dh) {
            position.y = dh - h;
            DOM.addClass(toolTipSelector, "down");
        } else {
            DOM.removeClass(toolTipSelector, "down");
        }

        // The arrow keeps pointing at the element when the tooltip is moved up to stay on the page.
        DOM.css(toolTipSelector, "--arrow-top", `${pointAt - position.y}px`);
        DOM.css(toolTipSelector, { top: `${position.y}px`, left: `${position.x}px` });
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

    setText(text, event, description = "") {
        const details = description ? `<div class="description">${Html.escape(description)}</div>` : "";
        this.setRawHtml(`<div class="text">${Html.escape(text)}${details}</div>`, event);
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

