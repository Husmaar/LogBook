/**
*@namespace dk.marten.utils
*/

/**
* Metoder til at trimme, tjekke længder, fjerne whitespace etc. fra strenge
* @class Strings
* @author Marten Ølgaard
* @static
* @see <a href="/Javascript/Eksempler/dk/marten/utils/Strings.html">Se eksempel</a> 
*/
class StringsModule {
    hasText(str) {
        const tmp = this.removeExtraWhitespace(str, true);
        return !!tmp.length;
    }

    removeExtraWhitespace(str, removeAllWhitespace = false) {
        if (str == null) {
            return "";
        }

        const tmp = this.trim(str);
        return tmp.replace(/\s+/g, removeAllWhitespace ? "" : " ");
    }

    trim(str, pattern = "\\s") {
        if (str == null) {
            return "";
        }

        return this.trimStart(this.trimEnd(str, pattern), pattern);
    }

    trimStart(str, pattern = "\\s") {
        if (str == null) {
            return "";
        }

        const reg = new RegExp(`^${pattern}+`, "g");
        return str.replace(reg, "");
    }

    trimEnd(str, pattern = "\\s") {
        if (str == null) {
            return "";
        }

        const reg = new RegExp(`${pattern}+$`, "g");
        return str.replace(reg, "");
    }

    contains(str, strContain) {
        if (str == null) {
            return false;
        }

        return str.indexOf(strContain) !== -1;
    }

    capitaliseFirstSentenceLetter(str) {
        return str.charAt(0).toUpperCase() + str.slice(1);
    }

    capitaliseFirstWordLetter(str) {
        const words = str.split(" ");
        return words.map((word) => this.capitaliseFirstSentenceLetter(word)).join(" ");
    }

    extendString() {
        const strings = this;
        const extendedMethods = [];

        String.prototype.trim = function (pattern) {
            return strings.trim(this, pattern);
        };
        extendedMethods.push("trim");

        if (typeof String.trimEnd === "undefined") {
            String.prototype.trimEnd = function (pattern) {
                return strings.trimEnd(this, pattern);
            };
            extendedMethods.push("trimEnd");
        }

        if (typeof String.trimStart === "undefined") {
            String.prototype.trimStart = function (pattern) {
                return strings.trimStart(this, pattern);
            };
            extendedMethods.push("trimStart");
        }

        if (console) {
            if (console.info) {
                console.info("String er udvidet med " + extendedMethods);
            } else if (console.log) {
                console.log("String er udvidet med " + extendedMethods);
            }
        }
    }
}

const Strings = new StringsModule();

export default Strings;
