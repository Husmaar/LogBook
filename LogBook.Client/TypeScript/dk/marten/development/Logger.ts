import DOM from "../utils/DOM.js";

/**
*@namespace dk.marten.development
*/

/**
* Hjælpeværktøj til at debugge. Benyttes til at logge beskeder ud. Der benyttes <code>console</code> som udgangspunkt i logningen. 
* Hvis den valgte logmetode ikke findes vælges en anden fallback og hvis browseren slet ikke understøtter console.log sørger modulet også for at javascript afviklingen ikke går i stå (som det ellers sker i gamle msie).
* Man kan også slå screenloggen til så logningen forgår i dom-en.
* Man kan angive hvilket niveau man ønsker at logge, så man f.eks. kun logger fejl eller slår logningen helt fra.
 * Hvis man bruger screenlog skal DOM være tilgængelig.
* @class Logger
* @author Marten Ølgaard
* @see <a href="/Javascript/Eksempler/dk/marten/development/Logger.html">Se eksempel</a> 
 * @uses DOM
* @example
*         Logger.useScreenLog = true;
*         Logger.info("start logning");
* 
*         Logger.group("Tidslogning");
*         Logger.startStopwatch();
*         Logger.logStopwatch("Starttid");
*         Logger.groupEnd();
 */
class LoggerModule {
    constructor() {
        this.stopwatchStartTime = null;
        this.screenLogHtml = "";
        this.gotConsole = true;
        this.useAlertAsAlternertive = false;
        this.useScreenLog = false;
        this.traceAllLogs = false;
        Object.defineProperty(this, "LOG_NONE", { value: 0, writable: false });
        Object.defineProperty(this, "LOG_ERROR", { value: 1, writable: false });
        Object.defineProperty(this, "LOG_ERROR_WARN", { value: 2, writable: false });
        Object.defineProperty(this, "LOG_ERROR_WARN_INFO", { value: 3, writable: false });
        Object.defineProperty(this, "LOG_ALL", { value: 4, writable: false });
        this.logLevel = this.LOG_ALL;
        this.screenLogCss = "#ScreenLogger{\r\n"
            + "position:fixed;\r\n"
            + "top:0px;\r\n"
            + "bottom:0px;\r\n"
            + "right:0px;\r\n"
            + "width:250px;\r\n"
            + "background-color:rgba(0,0,0,.6);\r\n"
            + "padding:10px;\r\n"
            + "overflow-y:auto;\r\n"
            + "overflow-x:hidden;\r\n"
            + "}\r\n"
            + "#ScreenLogger div{\r\n"
            + "color:rgba(255,255,255,0.8);\r\n"
            + "}\r\n"
            + "#ScreenLogger div.warn{\r\n"
            + "color:rgba(255,255,0,0.8);\r\n"
            + "}\r\n"
            + "#ScreenLogger div.error{\r\n"
            + "color:rgba(255,0,0,0.8);\r\n"
            + "}\r\n"
            + "#ScreenLogger .logGroup{\r\n"
            + "padding-left:10px;\r\n"
            + "border-bottom:1px solid rgba(255,255,255,0.8);\r\n"
            + "border-top:1px solid rgba(255,255,255,0.8);\r\n"
            + "}";
    }

    log(message) {
        if (this.logLevel < this.LOG_ALL) {
            return;
        }

        this.doLog(message, "debug");
    }

    trace(message) {
        if (this.logLevel < this.LOG_ALL) {
            return;
        }

        this.doLog(message, "trace");
    }

    debug(message) {
        if (this.logLevel !== this.LOG_ALL) {
            return;
        }

        this.doLog(message, "debug");
    }

    info(message) {
        if (this.logLevel < this.LOG_ERROR_WARN_INFO) {
            return;
        }

        this.doLog(message, "info");
    }

    warn(message) {
        if (this.logLevel < this.LOG_ERROR_WARN) {
            return;
        }

        this.doLog(message, "warn");
    }

    error(message) {
        if (this.logLevel < this.LOG_ERROR) {
            return;
        }

        this.doLog(message, "error");
    }

    doLog(message, type = "log") {
        if (this.gotConsole) {
            if (this.traceAllLogs && typeof console.trace !== "undefined") {
                console.trace(message);
            } else if (typeof console[type] !== "undefined") {
                try {
                    console[type](message);
                } catch {
                }
            } else if (typeof console.log !== "undefined") {
                console.log(message);
            } else if (this.useAlertAsAlternertive) {
                alert(message);
            }
        } else if (this.useAlertAsAlternertive) {
            alert(message);
        }

        this.screenLog(message, type);
    }

    screenLog(message, cssClass) {
        if (!this.useScreenLog) {
            return;
        }

        this.createScreenLogDiv();
        const css = cssClass ? ` class="${cssClass}"` : "";
        this.appendScreenLogHtml(`<div${css}>${message}</div>`);
    }

    createScreenLogDiv() {
        if (document.getElementById("ScreenLogger") != null) {
            return;
        }

        try {
            DOM.append("body", "<div id='ScreenLogger'></div>");
            this.appendScreenLogHtml("<div><b>LOG</b></div>");
            DOM.append("head", `<style>${this.screenLogCss}</style>`);
        } catch {
        }
    }

    group(message) {
        if (this.gotConsole && typeof console.group !== "undefined") {
            console.group(message);
        }

        this.screenGroup(message);
    }

    groupCollapsed(message) {
        if (this.gotConsole && typeof console.groupCollapsed !== "undefined") {
            console.groupCollapsed(message);
        }

        this.screenGroup(message);
    }

    screenGroup(message) {
        if (!this.useScreenLog) {
            return;
        }

        this.screenLog(`<b>${message}</b>`);
        this.appendScreenLogHtml("<div class=\"logGroup\">");
    }

    groupEnd(message) {
        if (this.gotConsole && typeof console.groupEnd !== "undefined") {
            console.groupEnd(message);
        }

        if (this.useScreenLog) {
            this.appendScreenLogHtml("</div>");
        }
    }

    assert(condition, message) {
        if (this.gotConsole && typeof console.assert !== "undefined") {
            console.assert(condition, message);
            this.screenLog(message);
            return;
        }

        if (!condition) {
            this.doLog(message, "error");
        }
    }

    appendScreenLogHtml(html) {
        this.screenLogHtml += html;
        try {
            DOM.html("#ScreenLogger", this.screenLogHtml);
        } catch {
        }
    }

    count(countID) {
        if (this.gotConsole && typeof console.count !== "undefined") {
            console.count(countID);
        }
    }

    startStopwatch() {
        this.stopwatchStartTime = performance.now();
    }

    resetStopwatch() {
        this.startStopwatch();
    }

    stopStopwatch() {
        this.stopwatchStartTime = null;
    }

    logStopwatch(message = "Elapsed time") {
        if (this.stopwatchStartTime == null) {
            this.startStopwatch();
        }

        this.log(`${message} = ${performance.now() - this.stopwatchStartTime} ms`);
    }

    getStopwatch() {
        if (this.stopwatchStartTime == null) {
            this.startStopwatch();
        }

        return performance.now() - this.stopwatchStartTime;
    }

    logLoadPerformance() {
        if (!(window.performance && window.performance.timing)) {
            return;
        }

        this.group("Load performance");
        const start = window.performance.timing.navigationStart;
        const flow = [{ key: "Start", time: 0 }];

        for (const key in window.performance.timing) {
            if (window.performance.timing[key] != null && window.performance.timing[key] > 0) {
                flow.push({ key, time: window.performance.timing[key] - start });
            }
        }

        flow.sort((a, b) => a.time - b.time);
        for (const item of flow) {
            this.log(`${item.key} = ${item.time}`);
        }

        this.groupEnd();
    }
}

const Logger = new LoggerModule();

export default Logger;


