import EventDispatcher from "../events/Event.js";
import Logger from "../development/Logger.js";

class ActivityTrackerModule extends EventDispatcher {
    constructor() {
        super("ActivityTracker");
        this.ACTIVE = "onActive";
        this.IDLE = "onIdle";
        this.IS_ACTIVE = 0;
        this.IS_ALMOST_IDLE = 1;
        this.IS_IDLE = 2;
        this.idleTime = 60;
        this.state = Number.NaN;
        this.events = ["mousemove", "mousedown", "touchstart", "touchmove", "keydown"];
        this.idleTimeout = null;
        this.aktivitet = this.aktivitet.bind(this);
        this.erIdle = this.erIdle.bind(this);
    }

    start() {
        Logger.log("ActivityTracker.start");
        for (const eventName of this.events) {
            document.addEventListener(eventName, this.aktivitet);
        }
        this.startTimeout();
    }

    stop() {
        if (Number.isNaN(this.state)) {
            return;
        }

        for (const eventName of this.events) {
            document.removeEventListener(eventName, this.aktivitet);
        }
        if (this.idleTimeout) {
            clearTimeout(this.idleTimeout);
        }
        this.state = Number.NaN;
    }

    aktivitet() {
        if (this.state === this.IS_ACTIVE) {
            return;
        }
        if (Number.isNaN(this.state) || this.state === this.IS_IDLE) {
            Logger.log("ActivityTracker.fire");
            this.fire(this.ACTIVE);
        }
        this.state = this.IS_ACTIVE;
        this.startTimeout();
    }

    startTimeout() {
        if (this.idleTimeout) {
            clearTimeout(this.idleTimeout);
        }
        this.idleTimeout = setTimeout(this.erIdle, this.idleTime * 1000);
    }

    erIdle() {
        if (this.state === this.IS_IDLE) {
            return;
        }
        this.fire(this.IDLE);
        this.state = this.IS_IDLE;
    }
}

const ActivityTracker = new ActivityTrackerModule();

export default ActivityTracker;

