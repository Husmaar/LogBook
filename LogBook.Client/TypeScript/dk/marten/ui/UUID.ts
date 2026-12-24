class UUIDModule {
    constructor() {
        this.used = {};
        this.divider = "-";
    }

    get(divider) {
        if (divider != null) {
            this.divider = divider;
        }

        let id;
        do {
            id = `${this.randomHex(8)}${this.divider}${this.randomHex(4)}${this.divider}${this.randomHex(4)}${this.divider}${this.randomHex(12)}`;
        } while (this.used[id]);

        this.used[id] = 1;
        return id;
    }

    randomHex(len) {
        return (new Array(len).join(0) + parseInt(Math.pow(2, len * 4) * Math.random()).toString(16)).slice(-len);
    }
}

const UUID = new UUIDModule();

export default UUID;
