import Environment from "./Environment.js";

/**
 * Represents the details of an event listener attached to a DOM element.
 * Used internally to track event listeners for later removal.
 */
interface IEventDetails {
    /** The ID of the DOM element the event listener is attached to. */
    domId: string;
    /** The type of event (e.g., "click", "mousedown", "touchstart"). */
    event: string;
    /** The callback function associated with the event. */
    func: any;
}

interface IAnimationState {
    timerId: number;
    callback?: () => void;
}

type StyleMap = Record<string, string | number>;

/**
 * Helper class to simplify DOM element operations.
 */
class DOM {

    /**
     * Tracks in-flight animations per element.
     */
    private animations = new WeakMap<HTMLElement, IAnimationState>();

    //#region css

    /**
     * Checks whether the target element has the provided CSS class.
     * @param domId The element ID or selector.
     * @param cssClass The CSS class name to check.
     * @returns `true` if the class exists on the element; otherwise `false` or `undefined` when element is not found.
     */
    hasClass(domId: string, cssClass: string) {
        return this.element(domId)?.classList.contains(cssClass);
    }

    /**
     * Adds a CSS class to an element.
     * @param domId The ID of the DOM element to add the class to.
     * @param cssClass The name of the CSS class to add.
     */
    addClass(domId: string, cssClass: string) {
        this.element(domId)?.classList.add(cssClass);
    }

    /**
     * Removes a CSS class from an element.
     * @param domId The element ID or selector.
     * @param cssClass The CSS class name to remove.
     */
    removeClass(domId: string, cssClass: string) {
        this.element(domId)?.classList.remove(cssClass);
    }

    /**
     * Toggles a CSS class on an element.
     * @param domId The element ID or selector.
     * @param cssClass The CSS class name to toggle.
     */
    toggleClass(domId: string, cssClass: string) {
        this.element(domId)?.classList.toggle(cssClass);
    }

    /**
     * Add a CSS class to all elements matching a selector.
     * @param selector CSS selector or element ID
     * @param cssClass The name of the CSS class to add
     */
    addClassToAll(selector: string, cssClass: string) {
        this.elements(selector).forEach((elem) => {
            (elem as HTMLElement).classList.add(cssClass);
        });
    }

    /**
     * Remove a CSS class from all elements matching a selector.
     * @param selector CSS selector or element ID
     * @param cssClass The name of the CSS class to remove
     */
    removeClassFromAll(selector: string, cssClass: string) {
        this.elements(selector).forEach((elem) => {
            (elem as HTMLElement).classList.remove(cssClass);
        });
    }

    /**
     * Sets one or more inline styles on an element.
     * @param domId The element ID or selector.
     * @param property CSS property name or map of CSS properties.
     * @param value Optional style value when setting a single property.
     */
    css(domId: string, property: string | StyleMap, value?: string | number) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        if (typeof property === "string") {
            if (value == undefined) {
                return getComputedStyle(elem).getPropertyValue(property);
            }

            elem.style.setProperty(property, value.toString());
            return;
        }

        Object.entries(property).forEach(([key, styleValue]) => {
            elem.style.setProperty(this.toKebabCase(key), styleValue.toString());
        });
    }

    /**
     * Hides an element by adding the `hidden` CSS class.
     * @param domId The element ID or selector.
     */
    hide(domId: string) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        this.stop(domId);
        const currentDisplay = getComputedStyle(elem).display;
        if (currentDisplay !== "none") {
            elem.dataset.domDisplay = currentDisplay;
        }
        elem.style.display = "none";
    }

    /**
     * Shows an element by removing the `hidden` CSS class.
     * @param domId The element ID or selector.
     */
    show(domId: string) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }
        const currentDisplay = getComputedStyle(elem).display;
        if (currentDisplay !== "none") {
            return;
        }

        this.stop(domId);
        elem.style.display = elem.dataset.domDisplay || "block";
    }

    /**
     * Stops any pending DOM utility animation for an element.
     * @param domId The element ID or selector.
     * @param jumpToEnd When `true`, pending callback is invoked immediately.
     */
    stop(domId: string, jumpToEnd = false) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        const animation = this.animations.get(elem);
        if (!animation) {
            return;
        }

        window.clearTimeout(animation.timerId);
        this.animations.delete(elem);
        if (jumpToEnd) {
            animation.callback?.();
        }
    }

    /**
     * Fades an element in using CSS opacity.
     * @param domId The element ID or selector.
     * @param duration Fade duration in milliseconds.
     * @param callback Optional callback fired after completion.
     */
    fadeIn(domId: string, duration = 400, callback?: () => void) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        this.stop(domId);
        elem.style.display = elem.dataset.domDisplay || "block";

        elem.style.opacity = "0";
        elem.style.transition = duration > 0 ? `opacity ${duration}ms` : "";
        void elem.offsetWidth;
        elem.style.opacity = "1";

        if (duration <= 0) {
            elem.style.removeProperty("transition");
            callback?.();
            return;
        }

        const timerId = window.setTimeout(() => {
            elem.style.removeProperty("transition");
            this.animations.delete(elem);
            callback?.();
        }, duration);

        this.animations.set(elem, { timerId, callback });
    }

    /**
     * Fades an element out using CSS opacity.
     * @param domId The element ID or selector.
     * @param duration Fade duration in milliseconds or callback when omitted.
     * @param callback Optional callback fired after completion.
     */
    fadeOut(domId: string, duration?: number | (() => void), callback?: () => void) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        let actualDuration = 400;
        let actualCallback = callback;
        if (typeof duration === "function") {
            actualCallback = duration;
        } else if (duration != undefined) {
            actualDuration = duration;
        }

        this.stop(domId);
        const currentDisplay = getComputedStyle(elem).display;
        if (currentDisplay !== "none") {
            elem.dataset.domDisplay = currentDisplay;
        }
        elem.style.opacity = "1";
        elem.style.transition = actualDuration > 0 ? `opacity ${actualDuration}ms` : "";
        void elem.offsetWidth;
        elem.style.opacity = "0";

        if (actualDuration <= 0) {
            elem.style.display = "none";
            elem.style.removeProperty("transition");
            actualCallback?.();
            return;
        }

        const timerId = window.setTimeout(() => {
            elem.style.display = "none";
            elem.style.removeProperty("transition");
            this.animations.delete(elem);
            actualCallback?.();
        }, actualDuration);

        this.animations.set(elem, { timerId, callback: actualCallback });
    }

    /**
     * Animates a set of inline styles for an element.
     * @param domId The element ID or selector.
     * @param styles CSS properties to animate.
     * @param duration Animation duration in milliseconds.
     * @param callback Optional callback fired after completion.
     */
    animate(domId: string, styles: StyleMap, duration = 400, callback?: () => void) {
        const elem = this.element(domId);
        if (!elem) {
            return;
        }

        this.stop(domId);
        const propertyNames = Object.keys(styles).map((key) => this.toKebabCase(key));
        elem.style.transition = duration > 0
            ? propertyNames.map((property) => `${property} ${duration}ms`).join(", ")
            : "";

        requestAnimationFrame(() => {
            this.css(domId, styles);
        });

        if (duration <= 0) {
            elem.style.removeProperty("transition");
            callback?.();
            return;
        }

        const timerId = window.setTimeout(() => {
            elem.style.removeProperty("transition");
            this.animations.delete(elem);
            callback?.();
        }, duration);

        this.animations.set(elem, { timerId, callback });
    }

    /**
     * Focuses an element if it can receive focus.
     * @param domId The element ID or selector.
     */
    focus(domId: string) {
        this.element(domId)?.focus();
    }
    //#endregion


    //#region events

    /**
     * Internal list of tracked event listeners to support explicit and bulk removal.
     */
    private allEvents: Array<IEventDetails> = [];

    /**
     * Get the "click" or "touchend" depending on the browser
     */
    get clickOrTouchEvent() {
        if (Environment.isTouchDevice) {
            return "touchstart";
        } else {
            return "click";
        }
    }

    /**
     * Gets the rendered outer height of an element.
     * Hidden elements are measured without permanently showing them.
     * @param domId The element ID or selector.
     */
    outerHeight(domId: string) {
        return this.measure(domId).height;
    }

    /**
     * Gets the rendered outer width of an element.
     * Hidden elements are measured without permanently showing them.
     * @param domId The element ID or selector.
     */
    outerWidth(domId: string) {
        return this.measure(domId).width;
    }


    /**
     * Get the "mousedown" or "touchstart" depending on the browser
     */
    get mousedownOrTouchEvent() {
        if (Environment.isTouchDevice) {
            return "touchstart";
        } else {
            return "mousedown";
        }
    }
    /**
     * Get the "mouseup" or "touchend" depending on the browser
     */
    get mouseUpOrTouchEvent() {
        if (Environment.isTouchDevice) {
            return "touchend";
        } else {
            return "mouseup";
        }
    }
    /**
     * Get the "mousemove" or "touchmove" depending on the browser.
     */
    get mouseMoveOrTouchEvent() {
        if (Environment.isTouchDevice) {
            return "touchmove";
        } else {
            return "mousemove";
        }
    }

    /**
     * Sets an on click or on touch eventlistener
     * @param domId 
     * @param func 
     */
    onClick(domId: string, func: any) {
        this.addEvent(domId, this.clickOrTouchEvent, func);
    }

    /**
     * Removes a click/touch listener from an element.
     * If `func` is omitted, all tracked click/touch listeners for `domId` are removed.
     * @param domId The element ID or selector.
     * @param func Optional callback reference to remove.
     */
    offClick(domId: string, func?: any) {
        this.removeEvent(domId, this.clickOrTouchEvent, func);
    }

    /**
     * Adds a mousedown/touchstart listener to an element.
     * @param domId The element ID or selector.
     * @param func The event callback.
     */
    onMouseDown(domId: string, func: any) {
        this.addEvent(domId, this.mousedownOrTouchEvent, func);
    }

    /**
     * Removes a mousedown/touchstart listener from an element.
     * If `func` is omitted, all tracked listeners for the event are removed.
     * @param domId The element ID or selector.
     * @param func Optional callback reference to remove.
     */
    offMouseDown(domId: string, func?: any) {
        this.removeEvent(domId, this.mousedownOrTouchEvent, func);
    }

    /**
     * Adds a mouseup/touchend listener to an element.
     * @param domId The element ID or selector.
     * @param func The event callback.
     */
    onMouseUp(domId: string, func: any) {
        this.addEvent(domId, this.mouseUpOrTouchEvent, func);
    }

    /**
     * Removes a mouseup/touchend listener from an element.
     * If `func` is omitted, all tracked listeners for the event are removed.
     * @param domId The element ID or selector.
     * @param func Optional callback reference to remove.
     */
    offMouseUp(domId: string, func?: any) {
        this.removeEvent(domId, this.mouseUpOrTouchEvent, func);
    }


    /**
     * Adds a mousemove/touchmove listener to an element.
     * @param domId The element ID or selector.
     * @param func The event callback.
     */
    onMouseMove(domId: string, func: any) {
        this.addEvent(domId, this.mouseMoveOrTouchEvent, func);
    }

    /**
     * Removes a mousemove/touchmove listener from an element.
     * If `func` is omitted, all tracked listeners for the event are removed.
     * @param domId The element ID or selector.
     * @param func Optional callback reference to remove.
     */
    offMouseMove(domId: string, func?: any) {
        this.removeEvent(domId, this.mouseMoveOrTouchEvent, func);
    }


    /**
     * Add an event listener to all elements matching a selector.
     * @param selector CSS selector
     * @param event The event type (e.g., "click", "mousedown")
     * @param func The callback function
     */
    addEventToAll(selector: string, event: string, func: any) {
        this.elements(selector).forEach((elem) => {
            (elem as HTMLElement).addEventListener(event, func);
            this.allEvents.push({
                domId: selector,
                event,
                func
            });
        });
    }

    /**
     * Adds an event listener to a single element and stores its details for later removal.
     * @param domId The element ID or selector.
     * @param event The event type.
     * @param func The event callback.
     */
    addEvent(domId: string, event: string, func: any) {
        this.element(domId)?.addEventListener(event, func);
        this.allEvents.push({ domId, event, func });
    }

    /**
     * Adds a delegated event listener using a container and selector.
     * @param domId Container ID or selector.
     * @param event Event type.
     * @param selector Descendant selector.
     * @param func Callback invoked with the event and matched element.
     */
    addDelegatedEvent(domId: string, event: string, selector: string, func: (event: Event, element: HTMLElement) => void) {
        const handler = (eventObj: Event) => {
            const target = eventObj.target;
            if (!(target instanceof Element)) {
                return;
            }

            const matched = target.closest(selector);
            const container = this.element(domId);
            if (!(matched instanceof HTMLElement) || !container?.contains(matched)) {
                return;
            }

            func(eventObj, matched);
        };

        this.addEvent(domId, event, handler);
    }

    /**
     * Removes an event listener from an element.
     * If `func` is omitted, all tracked listeners matching `domId` and `event` are removed.
     * @param domId The element ID or selector.
     * @param event The event type.
     * @param func Optional callback reference to remove.
     */
    removeEvent(domId: string, event: string, func?: any) {
        if (func) {
            this.element(domId)?.removeEventListener(event, func);
        } else {
            this.allEvents.forEach(e => {
                if (e.domId == domId && e.event == event) {
                    this.removeEvent(domId, event, e.func);
                }
            });
        }
    }
    //#endregion


    //#region content
    /**
     * Gets or sets the HTML content of an element.
     * @param domId The element ID or selector.
     * @param html Optional HTML string. When omitted, current text content is returned.
     * @returns The current text content when `html` is omitted.
     */
    html(domId: string, html?: string) {
        const elem = this.element(domId);

        if (elem) {
            if (html == undefined) {
                return elem.innerHTML;
            } else {
                elem.innerHTML = html;
            }
        }
    }

    /**
     * Gets or sets textual content for an element.
     * @param domId The element ID or selector.
     * @param text Optional text value. When omitted, current text content is returned.
     * @returns The current text content when `text` is omitted.
     */
    text(domId: string, text?: string) {
        const elem = this.element(domId);

        if (elem) {
            if (text == undefined) {
                return elem.textContent;
            } else {
                elem.textContent = text;
            }
        }
    }

    /**
     * Gets or sets a `data-*` attribute on an element.
     * @param domId The element ID or selector.
     * @param label The data attribute suffix (e.g. `id` => `data-id`).
     * @param text Optional value to set.
     * @returns The current attribute value when `text` is omitted.
     */
    data(domId: string, label: string, text?: string) {
        const elem = this.element(domId);

        if (elem) {
            if (text == undefined) {
                return elem.getAttribute("data-" + label);
            } else {
                elem.setAttribute("data-" + label, text);
            }
        }
    }

    /**
     * Gets or sets a regular attribute on an element.
     * @param domId The element ID or selector.
     * @param attribute The attribute name.
     * @param text Optional value to set.
     * @returns The current attribute value when `text` is omitted.
     */
    attribute(domId: string, attribute: string, text?: string) {
        const elem = this.element(domId);

        if (elem) {
            if (text == undefined) {
                return elem.getAttribute(attribute);
            } else {
                elem.setAttribute(attribute, text);
            }
        }
    }


    /**
     * Append html to an element
     * @param domId
     * @param html
     */
    append(domId: string, html: string) {
        let elem = this.element(domId);
        if (elem) {
            elem.insertAdjacentHTML('beforeend', html);
        }
    }
    /**
     * *Prepend html to an element
     * @param domId
     * @param html
     */
    prepend(domId: string, html: string) {
        let elem = this.element(domId);
        if (elem) {
            elem.insertAdjacentHTML('afterbegin', html);
        }
    }

    /**
     * Inserts HTML after the target element.
     * @param domId The element ID or selector.
     * @param html HTML to insert.
     */
    after(domId: string, html: string) {
        const elem = this.element(domId);
        if (elem) {
            elem.insertAdjacentHTML("afterend", html);
        }
    }

    /**
     * Gets or sets the value of an input element.
     * @param domId The input element ID or selector.
     * @param value Optional value to set.
     * @returns The current input value when `value` is omitted.
     */
    value(domId: string, value?: string) {
        const elem = this.input(domId);

        if (elem) {
            if (value == undefined) {
                return elem.value;
            } else {
                elem.value = value;
            }
        }
    }
    //#endregion


    //#region size & position
    /**
     * Gets or sets the element height.
     * Numeric values are converted to pixel units.
     * @param domId The element ID or selector.
     * @param value Optional height value as string or number.
     * @returns The current element `offsetHeight` when `value` is omitted.
     */
    height(domId: string, value?: string | number) {
        const elem = this.element(domId);

        if (elem) {
            if (value == undefined) {
                return elem.offsetHeight;
            } else {
                elem.style.height = this.pixify(value);
            }
        }
    }

    /**
     * Gets or sets the element width.
     * Numeric values are converted to pixel units.
     * @param domId The element ID or selector.
     * @param value Optional width value as string or number.
     * @returns The current element `offsetWidth` when `value` is omitted.
     */
    width(domId: string, value?: string | number) {
        const elem = this.element(domId);

        if (elem) {
            if (value == undefined) {
                return elem.offsetWidth;
            } else {
                elem.style.width = this.pixify(value);
            }
        }
    }


    /**
     * Gets or sets the CSS `left` style value for an element.
     * Numeric values are converted to pixel units.
     * @param domId The element ID or selector.
     * @param value Optional left value as string or number.
     * @returns The current `style.left` value when `value` is omitted.
     */
    left(domId: string, value?: string | number) {
        const elem = this.element(domId);

        if (elem) {
            if (value == undefined) {
                return elem.style.left;
            } else {
                elem.style.left = this.pixify(value);
            }
        }
    }


    /**
     * Gets or sets the CSS `top` style value for an element.
     * Numeric values are converted to pixel units.
     * @param domId The element ID or selector.
     * @param value Optional top value as string or number.
     * @returns The current `style.top` value when `value` is omitted.
     */
    top(domId: string, value?: string | number) {
        const elem = this.element(domId);

        if (elem) {
            if (value == undefined) {
                return elem.style.top;
            } else {
                elem.style.top = this.pixify(value);
            }
        }
    }


    /**
     * Alias for `left`.
     */
    x = (domId: string, value?: string | number) => this.left(domId, value);

    /**
     * Alias-like helper for vertical position, equivalent to `top`.
     * @param domId The element ID or selector.
     * @param value Optional top value as string or number.
     * @returns The current `style.top` value when `value` is omitted.
     */
    y(domId: string, value?: string | number) {
        const elem = this.element(domId);

        if (elem) {
            if (value == undefined) {
                return elem.style.top;
            } else {
                elem.style.top = this.pixify(value);
            }
        }
    }

    /**
     * Scrolls an element to the provided coordinates.
     * @param domId The element ID or selector.
     * @param y Vertical scroll position.
     * @param x Optional horizontal scroll position.
     * @param instant When `true`, disables smooth scrolling.
     */
    scrollTo(domId: string, y: number, x?: number, instant = false) {
        let options = { left: x, top: y, behavior: (instant ? "instant" : "smooth") as ScrollBehavior };
        this.element(domId)?.scroll(options);
    }
    //#endregion


    //#region creation & destruction
    /**
     * Creates an `<option>` element with the provided values.
     * @param value Option value attribute.
     * @param text Option display text (HTML-enabled).
     * @param selected Whether the option should be selected.
     * @param disabled Whether the option should be disabled.
     * @returns A configured `HTMLOptionElement`.
     */
    createOption(value: string, text: string, selected: boolean = false, disabled: boolean = false): HTMLOptionElement {
        const opt = document.createElement('option');
        opt.value = value;
        opt.innerHTML = text;
        opt.selected = selected;
        opt.disabled = disabled;
        return opt;
    }

    /**
     * Removes an element from the DOM.
     * @param domId The element ID or selector.
     */
    remove(domId: string) {
        const elem = this.element(domId);
        elem?.remove();
    }

    /**
     * Removes all children from an element.
     * @param domId The element ID or selector.
     */
    empty(domId: string) {
        const elem = this.element(domId);
        if (elem) {
            elem.innerHTML = "";
        }
    }
    //#endregion


    /**
     * Resolves an element and casts it to `HTMLInputElement`.
     * @param domId The element ID or selector.
     * @returns The input element or `null`.
     */
    input(domId: string): HTMLInputElement | null {
        return this.element(domId) as HTMLInputElement;
    }


    /**
     * Resolves an element and casts it to `HTMLSelectElement`.
     * @param domId The element ID or selector.
     * @returns The select element or `null`.
     */
    select(domId: string): HTMLSelectElement | null {
        return this.element(domId) as HTMLSelectElement | null;
    }

    /**
     * Resolves a single element by ID or selector.
     * If a selector is used and multiple elements match, the first is returned.
     * In development mode, a warning is logged when multiple matches are found.
     * @param domId The element ID or selector.
     * @returns The resolved element or `null` if not found.
     */
    element(domId: string): HTMLElement | null {
        let elem: HTMLElement;
        if (domId.indexOf(".") != -1 || domId.indexOf("#") != -1 || domId.indexOf(" ") != -1 || domId.indexOf("[") != -1 || domId.indexOf(">") != -1) {
            elem = document.querySelector(domId) as HTMLElement;
            if (Environment.isDevelopment && document.querySelectorAll(domId).length > 1) {
                console.warn(domId + " has more than 1 element, but only first element is used", elem);
            }
        } else {
            elem = document.getElementById(domId) as HTMLElement;
            if (!elem) {
                elem = document.querySelector(domId) as HTMLElement;
            }
        }

        if (elem) {
            return elem;
        }

        //console.warn("DOM Id: " + domId + " does not exists.");
        return null;
    }

    /**
     * Resolves all elements matching a selector.
     * @param domId CSS selector.
     * @returns A `NodeList` with matching elements.
     */
    elements(domId: string): NodeList {
        return document.querySelectorAll(domId);
    }

    /**
     * Runs a callback when the DOM is ready.
     * @param callback Callback to invoke when the document is ready.
     */
    ready(callback: () => void) {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", callback, { once: true });
            return;
        }

        callback();
    }

    /**
     * Convert a string|number value to a pixel value if number is used
     * */
    private pixify(value: string | number): string {
        let heightStr = value.toString();
        if (typeof value == "number") {
            heightStr += "px";
        }
        return heightStr;
    }

    /**
     * Converts camelCase CSS property names to kebab-case.
     * @param value CSS property name.
     */
    private toKebabCase(value: string) {
        return value.replace(/[A-Z]/g, (match) => `-${match.toLowerCase()}`);
    }

    /**
     * Gets the full document height based on `body` and `documentElement` metrics.
     */
    get documentHeight(): number {
        let body = document.body;
        let html = document.documentElement;

        return Math.max(body.scrollHeight, body.offsetHeight,
            html.clientHeight, html.scrollHeight, html.offsetHeight);
    }

    /**
     * Gets the full document width based on `body` and `documentElement` metrics.
     */
    get documentWidth(): number {
        let body = document.body;
        let html = document.documentElement;

        return Math.max(body.scrollWidth, body.offsetWidth,
            html.clientWidth, html.scrollWidth, html.offsetWidth);
    }

    /**
     * Gets the current vertical document scroll offset.
     */
    get documentScrollTop(): number {
        return window.scrollY || document.documentElement.scrollTop || document.body.scrollTop || 0;
    }

    /**
     * Gets the current horizontal document scroll offset.
     */
    get documentScrollLeft(): number {
        return window.scrollX || document.documentElement.scrollLeft || document.body.scrollLeft || 0;
    }

    /**
     * Measures an element even when hidden.
     * @param domId The element ID or selector.
     */
    private measure(domId: string) {
        const elem = this.element(domId);
        if (!elem) {
            return { width: 0, height: 0 };
        }

        const computedStyle = getComputedStyle(elem);
        if (computedStyle.display !== "none") {
            return {
                width: elem.offsetWidth,
                height: elem.offsetHeight
            };
        }

        const previousVisibility = elem.style.visibility;
        const previousDisplay = elem.style.display;
        const previousPosition = elem.style.position;
        elem.style.visibility = "hidden";
        elem.style.display = elem.dataset.domDisplay || "block";
        elem.style.position = "absolute";
        const size = {
            width: elem.offsetWidth,
            height: elem.offsetHeight
        };
        elem.style.visibility = previousVisibility;
        elem.style.display = previousDisplay;
        elem.style.position = previousPosition;
        return size;
    }
}

export default new DOM();