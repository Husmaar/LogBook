/**
*@namespace dk.marten.utils
*/

/**
* Klasse til afvikling en række funktioner i en defineret rækkefølge
* 
* @author Marten Ølgaard
* @created 3/4/2013
* @copyright Marten Ølgaard
* @class ExecuteSequence
* @constructor
* @see <a href="/Javascript/Eksempler/dk/marten/utils/ExecuteSequence.html">Se eksempel</a>
* @example
* var testExecuteSequence = new ExecuteSequence([testFunc,slutFunc]);
* testExecuteSequence.ExecuteNext();
* 
* function testFunc() {
* 	alert("det virker");
* 	testExecuteSequence.ExecuteNext();
* }
* 
* function slutFunc() {
* 	alert("\ndet virker stadig");
* 	testExecuteSequence.ExecuteNext();
* }
*/
export default class ExecuteSequence {
    constructor(functionSequence = []) {
        this.sequence = [];
        this.pointer = 0;
        this.isRunning = false;
        this.resetExecuteSequence();
        this.sequence = Array.isArray(functionSequence) ? functionSequence : [functionSequence];
    }

    addSequenceAtEnd(functionSequence) {
        const sequence = typeof functionSequence === "function" ? [functionSequence] : functionSequence;
        this.sequence = this.sequence.concat(sequence);
    }

    addSequenceAtBegining(functionSequence) {
        const sequence = typeof functionSequence === "function" ? [functionSequence] : functionSequence;
        this.sequence = sequence.concat(this.sequence);
    }

    removeFromSequence(removedFunction) {
        const tempSeq = [];
        for (let i = 0; i < this.sequence.length; i++) {
            if (removedFunction !== this.sequence[i]) {
                tempSeq.push(this.sequence[i]);
            } else if (i < this.pointer) {
                this.pointer--;
            }
        }
        this.sequence = tempSeq;
    }

    addSequenceBeforePointer(functionSequence) {
        const sequence = typeof functionSequence === "function" ? [functionSequence] : functionSequence;
        this.addSequenceAfterPointer(functionSequence);
        this.pointer += sequence.length;
    }

    addSequenceAfterPointer(functionSequence, position) {
        const sequence = typeof functionSequence === "function" ? [functionSequence] : functionSequence;
        const pointer = position == null || Number.isNaN(position) ? this.pointer : position;
        const preSeq = this.sequence.slice(0, pointer);
        const postSeq = this.sequence.slice(pointer);
        this.sequence = preSeq.concat(sequence.concat(postSeq));
    }

    executeAll() {
        while (this.pointer < this.sequence.length) {
            this.executeNext();
        }
    }

    executeNext(newCounter) {
        if (newCounter != null) {
            this.pointer = newCounter;
        }

        if (this.pointer >= this.sequence.length) {
            this.isRunning = false;
            return;
        }

        this.isRunning = true;
        this.pointer++;
        this.sequence[this.pointer - 1]();
    }

    setExecuteSequence(functionSequence) {
        this.sequence = functionSequence;
    }

    resetExecuteSequence() {
        this.sequence = [];
        this.pointer = 0;
        this.isRunning = false;
    }
}

