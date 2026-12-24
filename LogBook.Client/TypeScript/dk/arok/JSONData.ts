/**
*@namespace dk.arok
*/
export default class JSONData {
    constructor() {
        /**
        * Beskrivelse af evt. fejl+
        * @property {String} errorDescription
        */
        this.errorDescription = "";
        /**
        * Kode for evt. fejl
        * @property {Number} errorCode
        */
        this.errorCode = 0;
        /**
        * Angivelse af om der opstod en fejl eller ej.
        * @property {Boolean} succes
        */
        this.succes = true;
        /**
        * Kode for hvad der skal gøres med data
        * @property {Number} action
        */
        this.action = 0;
        /**
        * Data der skal overføres
        * @property {Object} data
        */
        this.data = {};
    }
}


