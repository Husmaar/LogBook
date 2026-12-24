export default class ListGroup {
    constructor(id, navn) {
        /**
        * Titlen på accordian gruppen
        * @property {String} Navn
        */
        this.Navn = navn ? navn : "Roer";
        /**
       * 
       * @property {Number} ID
       */
        this.ID = id != null ? id : -1;
        /**
       * 
       * @property {Array} Data
       */
        this.Data = [];
        /**
       * top-positionen af headeren
       * @property {Number} HeaderTop
       */
        this.HeaderTop = 0;
        /**
       * Højden af toggleListen
       * @property {Number} ContentHeight
       */
        this.ContentHeight = 0;
        /**
       *  top-positionen af toggleListen
       * @property {Number} ContentTop
       */
        this.ContentTop = 0;

        this.DisplayContent = "block";

        this.FilterTekst = "";
    }
}

