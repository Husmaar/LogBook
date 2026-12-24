import Destination from "./Destination.js";
import Boat from "./Boat.js";

export default class Trip {
    constructor() {
        this.TripId = NaN;
        this.Destination = new Destination();
        this.Participants = [];
        this.Boat = new Boat();
        this.StartTime = new Date(0, 0, 0, 0, 0, 0, 0);
        this.DistanceKm = 0;
        this.CreatedByMemberNumber = NaN;
    }

    reset() {
        this.TripId = NaN;
        this.Destination = new Destination();
        this.Participants = [];
        this.Boat = new Boat();
        this.StartTime = new Date();
    }
}


