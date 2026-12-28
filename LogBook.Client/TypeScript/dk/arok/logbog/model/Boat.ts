import Rower from "./Rower.js";

/**
*@namespace dk.arok.logbog.model
*/
export default class Boat {
    /**
    * Dataobjekt til LogBook for en båd
    * 
    * @author Marten Ølgaard
    * @created 26/3/2016
    * @copyright Marten Ølgaard
    * @todo 
    * @class Boat
    * @constructor
    */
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
    		  this.Name = null;
    	/**
    	* 
    	* @property {Number} BoatId
    	*/
    		  this.BoatId = NaN;
    	/**
    	* 
    	* @property {Number} Seats
    	*/
    		  this.Seats = 1;
        /**
    	* 
    	* @property {Number} AcquisitionYear
    	*/
    		  this.AcquisitionYear = (new Date()).getFullYear();
        /**
    	* 
    	* @property {Number} BoatTypeId
    	*/
    		  this.BoatTypeId = 3;
        /**
    	* 
    	* @property {Boolean} Deletable
    	*/
    		  this.Deletable = true;
        /**
    	* 
    	* @property {Number} LifetimeYears
    	*/
    		  this.LifetimeYears = 17;
        /**
    	* 
    	* @property {Number} Price
    	*/
    		  this.Price = 0;
        /**
    	* 
    	* @property {Number} Coxswain
    	*/
    		  this.Coxswain = 1;
        /**
    	* 
    	* @property {String} Supplier
    	*/
    		  this.Supplier = "";
        /**
    	* 
    	* @property {String} Manufacturer
    	*/
    		  this.Manufacturer = "";
        /**
    	* 
    	* @property {String} Product
    	*/
    		  this.Product = "";
        /**
    	* 
    	* @property {String} History
    	*/
    		  this.History = "";
        /**
    	* 
    	* @property {String} Description
    	*/
    		  this.Description = "";
        /**
    	* 
    	* @property {String} Comment
    	*/
    		  this.Comment = "";
        /**
    	* 
    	* @property {String} Location
    	*/
    		  this.Location = "";

        /**
    		* Ejeren af båden. Default er 985814 som er ARK
    		* @property {Number} OwnerMemberNumber
    		*/
    		  this.OwnerMemberNumber = 985814;

        /**
    		* 
    		* @property {Number} DifficultyId
    		*/
    		  this.DifficultyId = null;

        /**
    		* Title of the difficulty, null when no difficulty is set
    		* @property {String} DifficultyTitle
    		*/
    		  this.DifficultyTitle = null;

        /**
    		* Description of the difficulty, null when there is none
    		* @property {String} DifficultyDescription
    		*/
    		  this.DifficultyDescription = null;

        /**
    		* 
    		* @property {Number} MaxWeightKg
    		*/
    		  this.MaxWeightKg = 0;

        /**
    		* 
    		* @property {Number} MinWeightKg
    		*/
    		  this.MinWeightKg = 0;

        /**
    		* 
    		* @property {Number} State
    		*/
    		  this.State = 1;
        /**
    		* 
    		* @property {Number} Permission
    		*/
    		  this.Permission = 1;

    		/**
    		* 
    		* @property {Array} Rowers
    		*/
    		  this.Rowers = new Array();
    		/**
    		* 
    		* @property {Rower} LastRower
    		*/
    		  this.LastRower = new Rower();
    }
}


