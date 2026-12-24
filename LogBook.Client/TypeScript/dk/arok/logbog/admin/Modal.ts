import DOM from "../../../marten/utils/DOM.js";

/**
 * The modal of the admin list pages: the layout's native <dialog>, filled with HTML fetched from the list
 * page's Details handler (Index?handler=Details&id=…, which renders the folder's _DetailsDialog.cshtml).
 * Every element with data-modal-url opens it; Escape, a click on the backdrop and every element marked
 * data-modal-close inside it close it. If the fetch fails, the layout's error template is shown instead.
 */
class ModalModule {
    private dialog: HTMLDialogElement | null = null;
    private errorTemplate: HTMLTemplateElement | null = null;
    private request: AbortController | null = null;
    private pressedOnBackdrop = false;

    init(dialogId: string, errorTemplateId: string) {
        const dialog = document.getElementById(dialogId);
        if (!(dialog instanceof HTMLDialogElement)) {
            return;
        }

        const errorTemplate = document.getElementById(errorTemplateId);
        this.dialog = dialog;
        this.errorTemplate = errorTemplate instanceof HTMLTemplateElement ? errorTemplate : null;

        DOM.addDelegatedEvent("body", "click", "[data-modal-url]", (event, element) => {
            event.preventDefault();
            this.open(element.dataset.modalUrl);
        });

        // A text selection that starts in the dialog and ends on the backdrop must not close it, so the press
        // has to start on the backdrop as well.
        dialog.addEventListener("pointerdown", (event) => {
            this.pressedOnBackdrop = this.isOnBackdrop(event);
        });
        dialog.addEventListener("click", (event) => {
            const target = event.target;
            const onBackdrop = this.pressedOnBackdrop && this.isOnBackdrop(event);
            this.pressedOnBackdrop = false;
            if (onBackdrop || (target instanceof Element && target.closest("[data-modal-close]"))) {
                this.close();
            }
        });
        // The close event is queued, so the modal may already have been opened again by the time it runs.
        dialog.addEventListener("close", () => {
            if (!dialog.open) {
                dialog.replaceChildren();
            }
        });
    }

    /**
     * Fetches the HTML at the given URL and shows it in the modal.
     * A newer call cancels a request that is still running, so a double click opens the modal once.
     */
    async open(url: string | undefined) {
        const dialog = this.dialog;
        if (!dialog || !url) {
            return;
        }

        this.request?.abort();
        const request = new AbortController();
        this.request = request;

        let html: string | null = null;
        try {
            const response = await fetch(url, {
                headers: { "X-Requested-With": "fetch" },
                credentials: "same-origin",
                signal: request.signal
            });
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
            html = await response.text();
        } catch {
            // Handled below: an aborted request is dropped, any other failure shows the error template.
        }

        if (request.signal.aborted) {
            return;
        }
        this.request = null;

        if (html !== null) {
            dialog.innerHTML = html;
        } else if (this.errorTemplate) {
            dialog.replaceChildren(this.errorTemplate.content.cloneNode(true));
        } else {
            return;
        }

        if (!dialog.open) {
            dialog.showModal();
        }
    }

    close() {
        this.dialog?.close();
    }

    /** The dialog has no padding and is exactly the size of its content, so a point outside its box is the backdrop. */
    private isOnBackdrop(event: MouseEvent) {
        const dialog = this.dialog;
        if (!dialog || event.target !== dialog) {
            return false;
        }

        const box = dialog.getBoundingClientRect();
        return event.clientX < box.left || event.clientX > box.right || event.clientY < box.top || event.clientY > box.bottom;
    }
}

const Modal = new ModalModule();

export default Modal;
