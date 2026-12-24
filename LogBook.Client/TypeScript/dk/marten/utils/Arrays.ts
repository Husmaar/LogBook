/**
*@namespace dk.marten.utils
*/

/**
* Forskellige funktioner til at bearbejde arrays
* 
* @author Marten Ølgaard
* @created 24/4/2013
* @copyright Adnuvo
* @class Arrays
* @static
* @see <a href="/Javascript/Eksempler/dk/marten/utils/Arrays.html">Se eksempel</a> 
*/
class ArraysModule {
    contains(arr, obj) {
        for (let i = 0; i < arr.length; i++) {
            if (obj === arr[i]) {
                return i;
            }
        }

        return -1;
    }

    remove(arr, obj, checkForDuplicates = true) {
        const workingArray = checkForDuplicates ? this.removeDuplicates(arr) : arr;
        const index = this.contains(workingArray, obj);
        if (index !== -1) {
            workingArray.splice(index, 1);
            return true;
        }

        return false;
    }

    removeDuplicates(arr) {
        const unique = [];
        for (const element of arr) {
            if (!unique.includes(element)) {
                unique.push(element);
            }
        }

        return unique;
    }

    randomize(arr) {
        let index = arr.length;
        if (index === 0) {
            return arr;
        }

        while (--index) {
            const randomIndex = Math.floor(Math.random() * (index + 1));
            const current = arr[index];
            arr[index] = arr[randomIndex];
            arr[randomIndex] = current;
        }

        return arr;
    }

    fromObject(obj) {
        const resultArr = [];
        for (const key in obj) {
            resultArr.push(obj[key]);
        }

        return resultArr;
    }

    extendArray() {
        const arrays = this;
        Array.prototype.randomize = function () {
            return arrays.randomize(this);
        };
        Array.prototype.removeDuplicates = function () {
            return arrays.removeDuplicates(this);
        };
        Array.prototype.contains = function (obj) {
            return arrays.contains(this, obj);
        };
        Array.prototype.remove = function (obj, checkForDuplicates) {
            return arrays.remove(this, obj, checkForDuplicates);
        };

        if (!Array.prototype.indexOf) {
            Array.prototype.indexOf = function (elt) {
                const len = this.length >>> 0;
                let from = Number(arguments[1]) || 0;
                from = from < 0 ? Math.ceil(from) : Math.floor(from);
                if (from < 0) {
                    from += len;
                }

                for (; from < len; from++) {
                    if (from in this && this[from] === elt) {
                        return from;
                    }
                }

                return -1;
            };
        }
    }
}

const Arrays = new ArraysModule();

export default Arrays;

