/**
*@namespace dk.arok.logbog.model
*/
export default class Rower {
    constructor(mnr) {
        /**
         * 
         * @property {Number} MemberNumber
         */
        this.MemberNumber = mnr ? mnr : NaN;
        /**
         * 
         * @property {String} Name
         */
        this.Name = null;
        /**
         * 
         * @property {Number} Rank
         */
        this.Rank = 0;
        /**
         * 
         * @property {String} Destinations
         */
        this.Destinations = [];
        /**
         * 
         * @property {Number} Coxswain
         */
        this.Coxswain = 0;
        /**
         * 
         * @property {String} PictureURL
         */
        this.PictureURL = undefined;
    }
}


