// Part of lyra-focus.js, which re-exports activateDialog, activateWindow, focusBoundary and
// restoreFocus, keepFocus: the focus trap and the focus return of dialogs and windows.
import { returnTargets, rememberTarget, lastFocusedIn } from './shared.js';
import { focusNearRow } from '../shared/grid-rows.js';

// The summary of a closed <details> is its one visible stop; whatever the panel holds (the filter field and
// the options of a multiple selection) is not laid out and cannot take the focus until the panel opens.
function summaryOf(details) {
    return Array.from(details.children).find(child => child.localName === 'summary');
}

function isHiddenByClosedDetails(element) {
    for (let closed = element.closest('details:not([open])'); closed; closed = closed.parentElement?.closest('details:not([open])')) {
        if (!summaryOf(closed)?.contains(element)) {
            return true;
        }
    }

    return false;
}

// Editable content inside editable content is one editing host with it: the browser stops on the outer one only.
function isEditableWithinEditable(element) {
    if (!element.hasAttribute('contenteditable') || element.hasAttribute('tabindex')) {
        return false;
    }

    const around = element.parentElement?.closest('[contenteditable]');
    return !!around && around.getAttribute('contenteditable') !== 'false';
}

export function focusableElements(container) {
    if (!container) {
        return [];
    }

    // Editable content (the surface of the HTML editor), frames and media controls take the focus too:
    // left out, the trap would jump over them and the keyboard could never reach them.
    return Array.from(container.querySelectorAll(
        'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), summary, [contenteditable]:not([contenteditable="false"]), iframe, audio[controls], video[controls], [tabindex]:not([tabindex="-1"])'))
        // An element under a hidden or inert ancestor, or not laid out at all (display: none), cannot
        // take the focus: keeping it would make the trap retry it on every Tab.
        // Out of the tab order too: tabindex -1 on a button (the options of a radio group, which
        // keeps one tab stop) takes it out of the cycle as it does the browser's.
        // A control disabled by its fieldset (no disabled attribute of its own) is out of it as well.
        .filter(element => element.getAttribute('tabindex') !== '-1'
            && !isEditableWithinEditable(element)
            && !element.matches(':disabled')
            && !element.closest('[hidden], [inert]')
            && !isHiddenByClosedDetails(element)
            && (element.localName !== 'summary' || (element.parentElement?.localName === 'details' && summaryOf(element.parentElement) === element))
            && element.getAttribute('aria-hidden') !== 'true'
            && !element.hasAttribute('data-focus-sentinel')
            && element.getClientRects().length > 0);
}

const dialogHandlers = new Map();

// Every open dialog and window, keyed like its return target, with its rank in the order they opened.
const openSurfaces = new Map();
let openings = 0;

const isFrame = element => element.localName === 'iframe';

// What may take the focus as a surface opens. A frame stays a tab stop but is never chosen here: the keys pressed
// inside it go to its own document, so Escape would no longer reach the surface around it.
export function initialFocusCandidates(container) {
    return focusableElements(container).filter(element => !isFrame(element));
}

// Where the focus rests in a dialog that offers nothing better: the panel when it can take the focus, else its
// content area (tabindex -1).
function restingPlace(dialog) {
    return (dialog?.hasAttribute('tabindex') ? dialog : dialog?.querySelector('.lyra-dialog__content')) ?? dialog;
}

// A field the reader may be typing in. The calls that move the focus of a surface arrive a round trip after it showed
// or left the page: on a slow connection the reader has gone on meanwhile, and keeps the field entered.
const isField = element => element.isContentEditable === true
    || element.matches('input:not([type="button"]):not([type="submit"]):not([type="reset"]), textarea, select, [contenteditable="true"], [contenteditable=""]');

// Where a dialog puts the focus as it opens: the panel itself ('panel'), the first element of its
// content that takes the focus ('content'), or by default the first in the dialog (the close button).
// With no such element, its resting place: left outside, the focus would keep Escape and Tab from reaching the dialog.
function focusInitial(dialog, initialFocus) {
    const active = document.activeElement;
    if (active && dialog?.contains(active) && isField(active)) {
        return;
    }

    const content = dialog?.querySelector('.lyra-dialog__content');
    const target = initialFocus === 'panel'
        ? dialog
        : (initialFocus === 'content' ? initialFocusCandidates(content)[0] : null)
            ?? initialFocusCandidates(dialog)[0]
            ?? restingPlace(dialog);
    target?.focus({ preventScroll: true });
}

const guardedBackdrops = new WeakSet();

// A press that starts inside the dialog and is released on the backdrop (a text selection dragged too far, a
// resize) makes the browser send a click to the backdrop, the element holding both ends: it must not close the
// dialog and lose what was typed. The click is stopped there, before the component hears it. The listeners live
// as long as the backdrop itself, which a closed dialog removes from the page. The press is read from pointerdown:
// content that cancels it (a drawing pad, a drag handle) sends no mousedown, yet the browser still sends the click.
function keepDragsFromClosing(backdrop) {
    if (!backdrop || guardedBackdrops.has(backdrop)) {
        return;
    }

    guardedBackdrops.add(backdrop);
    let pressedInside = false;
    backdrop.addEventListener('pointerdown', event => {
        pressedInside = event.target !== backdrop;
    }, true);
    backdrop.addEventListener('click', event => {
        if (pressedInside && event.target === backdrop) {
            event.stopPropagation();
        }

        pressedInside = false;
    }, true);
}

export function activateDialog(dialog, key, holdBackdrop, initialFocus) {
    rememberTarget(key);
    openSurfaces.set(key, { dialog, rank: ++openings });
    keepDragsFromClosing(dialog.parentElement);
    focusInitial(dialog, initialFocus);

    const handler = event => {
        // A Tab the content already used (the next cell of a table of the HTML editor or of a spreadsheet) moves nothing more.
        if (event.key !== 'Tab' || event.defaultPrevented) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        const items = focusableElements(dialog);
        // The keys pressed in a frame never reach the dialog: with frames alone (or nothing), its resting place is
        // a stop too, where Escape is heard.
        const currentItems = items.every(isFrame) ? [restingPlace(dialog), ...items] : items;

        // From the panel itself (or anything out of the cycle), Tab goes to the first element and
        // Shift+Tab to the last, as the browser does from the start of a page.
        const current = currentItems.indexOf(document.activeElement);
        const next = current < 0
            ? (event.shiftKey ? currentItems.length - 1 : 0)
            : event.shiftKey
                ? (current - 1 + currentItems.length) % currentItems.length
                : (current + 1) % currentItems.length;
        currentItems[next].focus();
    };

    dialog.addEventListener('keydown', handler);

    // A press on a backdrop that closes nothing would otherwise move focus to the body, out of the
    // trap, where Escape and Tab no longer reach the dialog. Only asked for by such a dialog.
    const overlay = holdBackdrop === true ? dialog.parentElement : null;
    const onBackdropDown = event => {
        if (event.target === overlay) {
            event.preventDefault();
        }
    };
    overlay?.addEventListener('mousedown', onBackdropDown);
    dialogHandlers.set(key, { dialog, handler, overlay, onBackdropDown, initialFocus });
}

// The application was asked to close the dialog and kept it open. A press on the backdrop took the focus to the
// body, or to the region around the dialog that takes the focus (the main content of a layout), where Escape and
// Tab no longer reach the dialog: it goes back to where it was inside. A focus held by
// anything else (the dialog itself, a confirmation opened over it) is left alone.
export function keepFocus(key) {
    const state = dialogHandlers.get(key);
    const active = document.activeElement;
    if (!state || (active && (active === state.dialog || !active.contains(state.dialog)))) {
        return;
    }

    const last = lastFocusedIn(state.dialog);
    if (last) {
        last.focus({ preventScroll: true });
    } else {
        focusInitial(state.dialog, state.initialFocus);
    }
}

// Explicitly opened modeless windows restore focus, but let Tab leave and the page remain usable.
export function activateWindow(dialog, key, initialFocus) {
    rememberTarget(key);
    openSurfaces.set(key, { dialog, rank: ++openings });
    focusInitial(dialog, initialFocus);
}

// The sentinel at an edge of a modal dialog took the focus (it came in from the browser's own controls): it
// goes to the last or the first element of the dialog, and to its resting place when it holds none, never
// staying on the sentinel, which is no stop of the dialog. With frames alone it goes there as well: the focus
// that leaves a frame would otherwise come straight back into one, and Escape would never reach the dialog again.
export function focusBoundary(dialog, last) {
    const items = focusableElements(dialog);
    (items.every(isFrame) ? restingPlace(dialog) : items.at(last ? -1 : 0))?.focus();
}

// The dialog or window opened after the one of that rank that holds the focus now, as [key, surface].
function laterFocusHolder(rank) {
    return [...openSurfaces].find(([, surface]) => surface.rank > rank && surface.dialog.contains(document.activeElement));
}

export function restoreFocus(key) {
    const dialogState = dialogHandlers.get(key);
    if (dialogState) {
        dialogState.dialog.removeEventListener('keydown', dialogState.handler);
        dialogState.overlay?.removeEventListener('mousedown', dialogState.onBackdropDown);
        dialogHandlers.delete(key);
    }

    const { dialog: surface, rank } = openSurfaces.get(key) ?? {};
    openSurfaces.delete(key);
    const target = returnTargets.get(key);
    returnTargets.delete(key);
    if (!target) {
        return;
    }

    return new Promise(resolve => {
        let attempts = 0;
        const restore = () => {
            // Another dialog opened meanwhile and took the focus: it keeps it. Opened while the focus was on no
            // element of the page, it has nowhere to give it back to: it receives this target for its own closing.
            const holder = laterFocusHolder(rank);
            if (holder) {
                const theirs = returnTargets.get(holder[0]);
                if (!theirs?.isConnected || theirs === document.body) {
                    returnTargets.set(holder[0], target);
                }

                resolve();
                return;
            }

            // The reader went on to a field elsewhere in the page: it keeps the focus.
            const active = document.activeElement;
            if (active && active !== target && active.isConnected && !surface?.contains(active) && isField(active)) {
                resolve();
                return;
            }

            if (target.isConnected && !target.closest('[inert]')) {
                target.focus({ preventScroll: true });
                resolve();
                return;
            }

            attempts++;
            if (attempts < 5) {
                requestAnimationFrame(restore);
            } else {
                focusNearRow(target);
                resolve();
            }
        };

        requestAnimationFrame(restore);
    });
}
