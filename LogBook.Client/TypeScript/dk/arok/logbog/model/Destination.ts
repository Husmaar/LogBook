/**
*@namespace dk.arok.logbog.model
*/
export default class Destination {
    constructor() {
        /**
    	* 
    	* @property {String} Status
    	*/
        this.Status = "111";
    	/**
    	* 
    	* @property {String} Name
    	*/
        this.Name = "";
    	/**
    	* 
    	* @property {Number} DestinationId
    	*/
        this.DestinationId = NaN;
    	/**
    	* 
    	* @property {Number} DistanceKm
    	*/
        this.DistanceKm = 0;
        /**
    	* 
    	* @property {Boolean} Deletable
    	*/
        this.Deletable = true;
    }
}


