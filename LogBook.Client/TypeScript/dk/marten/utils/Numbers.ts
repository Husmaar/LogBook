class NumbersModule {
    constructor() {
        this.siStyle = false;
        this.EPISILON = Math.pow(2, -52);
    }

    randomNumberInRange(smallInt, largeInt, amount, decimals) {
        let val;
        const tmpArray = [];

        if (decimals) {
            val = (smallInt + (largeInt - smallInt) * Math.random()).toFixed(decimals);
        } else {
            val = Math.floor(smallInt + (1 + largeInt - smallInt) * Math.random());
        }

        if (amount) {
            while (amount > tmpArray.length) {
                const tmpNumber = this.randomNumberInRange(smallInt, largeInt, false, decimals);
                if (tmpArray.indexOf(tmpNumber) === -1) {
                    tmpArray.push(tmpNumber);
                }
            }

            val = tmpArray;
        }

        return val;
    }

    round(number, minRange, doFormat = false) {
        let rounded = number;
        if (minRange >= 1) {
            rounded = Math.round(rounded / minRange) * minRange;
        } else if (minRange < 1) {
            rounded = Math.round(rounded / minRange) / (1 / minRange);
        }

        return doFormat ? this.format(rounded) : rounded;
    }

    format(number, siStyle = this.siStyle) {
        let divider = ",";
        let numberStr = number.toString();
        if (siStyle) {
            divider = ".";
            numberStr = numberStr.replace(".", ",");
        }

        return numberStr.replace(/\B(?=(\d{3})+(?!\d))/g, divider);
    }

    appendLeadingZeros(number, length) {
        let str = `${number}`;
        while (str.length < length) {
            str = `0${str}`;
        }

        return str;
    }

    removeLeadingZeros(number) {
        return number.replace(/^0+/, "");
    }

    seperatorStringToNumber(number, siStyle = this.siStyle) {
        const sepChar = siStyle ? "." : ",";
        const commaChar = siStyle ? "," : ".";
        const sepRE = new RegExp(`\\${sepChar}`, "g");

        let result = number.replace(sepRE, "");
        result = result.replace(/ /g, "");
        result = result.replace(commaChar, ".");

        return parseFloat(result);
    }

    isCloseToEqual(n1, n2) {
        return Math.abs(n1 - n2) < this.EPISILON;
    }

    isNegZero(n) {
        const value = Number(n);
        return value === 0 && 1 / value === -Infinity;
    }
}

const Numbers = new NumbersModule();

export default Numbers;



