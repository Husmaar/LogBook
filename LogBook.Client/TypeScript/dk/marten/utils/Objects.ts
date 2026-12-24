class ObjectsModule {
    clone(obj) {
        if (obj == null || typeof obj !== "object") {
            return obj;
        }

        if (obj instanceof Date) {
            const copy = new Date();
            copy.setTime(obj.getTime());
            return copy;
        }

        if (Array.isArray(obj)) {
            return obj.slice(0);
        }

        if (obj instanceof Object) {
            const copy = {};
            for (const attr in obj) {
                if (Object.prototype.hasOwnProperty.call(obj, attr)) {
                    copy[attr] = this.clone(obj[attr]);
                }
            }
            return copy;
        }

        throw new Error("Unable to clone obj! Its type isn't supported.");
    }

    combine(allObjects, doClone) {
        const mergedObj = {};
        for (const currentObject of allObjects) {
            if (currentObject && typeof currentObject === "object" && !Array.isArray(currentObject)) {
                for (const attr in currentObject) {
                    if (Object.prototype.hasOwnProperty.call(currentObject, attr)) {
                        mergedObj[attr] = doClone === true ? this.clone(currentObject[attr]) : currentObject[attr];
                    }
                }
            } else if (console) {
                const message = `${currentObject} kan ikke combines`;
                if (console.warn) {
                    console.warn(message);
                } else if (console.log) {
                    console.log(message);
                }
            }
        }

        return mergedObj;
    }

    difference(oldObjects, newObjects, keyName) {
        let nyID = 0;
        let oldID = 0;
        const added = [];
        const deleted = [];

        while (oldID < oldObjects.length && nyID < newObjects.length) {
            if (oldObjects[oldID][keyName] == newObjects[nyID][keyName]) {
                nyID++;
                oldID++;
                continue;
            }

            const pos = this.findColPos(newObjects, oldObjects[oldID], keyName, nyID);
            if (pos === -1) {
                deleted.push({ element: oldObjects[oldID] });
                oldID++;
            } else {
                while (nyID < pos) {
                    added.push({
                        element: newObjects[nyID],
                        previousElement: nyID > 0 ? newObjects[nyID - 1] : null,
                        nextElement: nyID + 1 < newObjects.length ? newObjects[nyID + 1] : null
                    });
                    nyID++;
                }
            }
        }

        while (nyID < newObjects.length) {
            added.push({
                element: newObjects[nyID],
                previousElement: nyID > 0 ? newObjects[nyID - 1] : null,
                nextElement: nyID + 1 < newObjects.length ? newObjects[nyID + 1] : null
            });
            nyID++;
        }

        while (oldID < oldObjects.length) {
            deleted.push({ element: oldObjects[oldID] });
            oldID++;
        }

        return { added, deleted };
    }

    findColPos(col, item, idName, startIndex) {
        for (let i = startIndex; i < col.length; i++) {
            if (col[i][idName] == item[idName]) {
                return i;
            }
        }

        return -1;
    }

    addNonSupportedObjectCreate() {
        if (typeof Object.create === "function") {
            return;
        }

        Object.create = (() => {
            const Temp = function () { };
            return function (prototype) {
                if (arguments.length > 1) {
                    throw new Error("Second argument not supported");
                }
                if (prototype !== Object(prototype) && prototype !== null) {
                    throw new TypeError("Argument must be an object or null");
                }
                if (prototype === null) {
                    throw new Error("null [[Prototype]] not supported");
                }
                Temp.prototype = prototype;
                const result = new Temp();
                Temp.prototype = null;
                return result;
            };
        })();
    }
}

const Objects = new ObjectsModule();

export default Objects;
