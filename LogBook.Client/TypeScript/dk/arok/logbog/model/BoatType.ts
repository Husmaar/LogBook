/**
*@namespace dk.arok.logbog.model
*/
export default class BoatType {
    /**
    * Dataobjekt til LogBook for en
    * 
    * @author Marten Ølgaard
    * @created 26/3/2016
    * @copyright Marten Ølgaard
    * @todo 
    * @class BoatType
    * @constructor
    */

    constructor() {
        /**
        * 
        * @property {String} Title
        */
        this.Title = null;
        /**
        * 
        * @property {int} BoatTypeId
        */
        this.BoatTypeId = NaN;
        /**
        * 
        * @property {Array} Rowers
        */
        this.Rowers = [];
        /**
        * 
        * @property {Array} Destinations
        */
        this.Destinations = [];
    }
}


