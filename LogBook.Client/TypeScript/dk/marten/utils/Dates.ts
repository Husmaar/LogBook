import Numbers from "./Numbers.js";

class DatesModule {
    constructor() {
    }

    now() {
        return new Date();
    }

    today() {
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        return today;
    }

    format(dato, format) {
        this.tjekDato(dato);
        const result = format.split("'");

        for (let i = 0; i < result.length; i += 2) {
            result[i] = result[i].replace("yyyy", dato.getFullYear());
            result[i] = result[i].replace("yy", dato.getYear());

            let hours = dato.getHours();
            result[i] = result[i].replace("HH", Numbers.appendLeadingZeros(hours, 2));
            result[i] = result[i].replace("H", hours);

            hours = hours % 12;
            if (hours === 0) {
                hours = 12;
            }
            result[i] = result[i].replace("hh", Numbers.appendLeadingZeros(hours, 2));
            result[i] = result[i].replace("h", hours);

            result[i] = result[i].replace("mm", Numbers.appendLeadingZeros(dato.getMinutes(), 2));
            result[i] = result[i].replace("m", dato.getMinutes());
            result[i] = result[i].replace("ss", Numbers.appendLeadingZeros(dato.getSeconds(), 2));
            result[i] = result[i].replace("s", dato.getSeconds());

            result[i] = result[i].replace("MMMM", this.maanedNavn(dato));
            result[i] = result[i].replace("MMM", this.maanedNavn(dato, true));
            result[i] = result[i].replace("MM", Numbers.appendLeadingZeros(dato.getMonth() + 1, 2));
            result[i] = result[i].replace("M", dato.getMonth() + 1);
            result[i] = result[i].replace("dddd", "@@@@");
            result[i] = result[i].replace("ddd", "@@@");
            result[i] = result[i].replace("dd", Numbers.appendLeadingZeros(dato.getDate(), 2));
            result[i] = result[i].replace("d", dato.getDate());
            result[i] = result[i].replace("@@@@", this.dagNavn(dato));
            result[i] = result[i].replace("@@@", this.dagNavn(dato, true));
        }

        return result.join("");
    }

    addDays(dato, d) {
        this.tjekDato(dato);
        dato.setDate(dato.getDate() + d);
    }

    addMonths(dato, m) {
        this.tjekDato(dato);
        dato.setMonth(dato.getMonth() + m);
    }

    addYears(dato, y) {
        this.tjekDato(dato);
        dato.setYear(dato.getFullYear() + y);
    }

    /** Language used for month and day names: the page language, falling back to Danish. */
    language() {
        return (typeof document !== "undefined" && document.documentElement.lang) || "da-DK";
    }

    maanedNavn(dato, kort) {
        this.tjekDato(dato);
        const name = new Intl.DateTimeFormat(this.language(), { month: kort ? "short" : "long" }).format(dato);
        return name.charAt(0).toUpperCase() + name.slice(1);
    }

    dagNavn(dato, kort) {
        this.tjekDato(dato);
        const name = new Intl.DateTimeFormat(this.language(), { weekday: kort ? "short" : "long" }).format(dato);
        return name.charAt(0).toUpperCase() + name.slice(1);
    }

    tjekDato(dato) {
        if (dato instanceof Date || Object.prototype.toString.call(dato) === "[object Date]") {
            return true;
        }

        throw new Error("dato er ikke et Date object");
    }
}

const Dates = new DatesModule();

export default Dates;

