export default class EventDispatcher {
    constructor(name = "Event") {
        this._listeners = {};
        this._name = name;
    }

    on(type, listener) {
        if (type == null || listener == null) {
            throw new Error("type eller listener er null i " + this._name);
        }

        if (!Array.isArray(this._listeners[type])) {
            this._listeners[type] = [];
        }

        if (!this._listeners[type].includes(listener)) {
            this._listeners[type].push(listener);
        }
    }

    fire(event) {
        const actualEvent = typeof event === "string"
            ? { type: event, target: this }
            : { ...event, target: event?.target ?? this };

        if (!actualEvent.type) {
            throw new Error("Event object missing 'type' property.");
        }

        const listeners = this._listeners[actualEvent.type];
        if (!Array.isArray(listeners)) {
            return;
        }

        for (const listener of [...listeners]) {
            listener.call(this, actualEvent);
        }
    }

    off(type, listener) {
        const listeners = this._listeners[type];
        if (!Array.isArray(listeners)) {
            return;
        }

        if (listener == null) {
            delete this._listeners[type];
            return;
        }

        const index = listeners.indexOf(listener);
        if (index >= 0) {
            listeners.splice(index, 1);
        }
    }
}

