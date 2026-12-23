// Part of lyra-focus.js, which re-exports activateDialog, activateWindow, focusBoundary and
// restoreFocus: the focus trap and the focus return of dialogs and windows.
import { returnTargets, rememberTarget } from './shared.js';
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

// Where a dialog puts the focus as it opens: the panel itself ('panel'), the first element of its
// content that takes the focus ('content'), or by default the first in the dialog (the close button).
function focusInitial(dialog, initialFocus) {
    const items = focusableElements(dialog);
    const target = initialFocus === 'panel'
        ? dialog
        : (initialFocus === 'content' ? focusableElements(dialog?.querySelector('.lyra-dialog__content'))[0] : null)
            ?? items[0] ?? dialog;
    target?.focus({ preventScroll: true });
}

const guardedBackdrops = new WeakSet();

// A press that starts inside the dialog and is released on the backdrop (a text selection dragged too far, a
// resize) makes the browser send a click to the backdrop, the element holding both ends: it must not close the
// dialog and lose what was typed. The click is stopped there, before the component hears it. The listeners live
// as long as the backdrop itself, which a closed dialog removes from the page.
function keepDragsFromClosing(backdrop) {
    if (!backdrop || guardedBackdrops.has(backdrop)) {
        return;
    }

    guardedBackdrops.add(backdrop);
    let pressedInside = false;
    backdrop.addEventListener('mousedown', event => {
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
    keepDragsFromClosing(dialog.parentElement);
    focusInitial(dialog, initialFocus);

    const handler = event => {
        if (event.key !== 'Tab') {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        const currentItems = focusableElements(dialog);
        if (currentItems.length === 0) {
            dialog?.focus();
            return;
        }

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
    dialogHandlers.set(key, { dialog, handler, overlay, onBackdropDown });
}

// Explicitly opened modeless windows restore focus, but let Tab leave and the page remain usable.
export function activateWindow(dialog, key, initialFocus) {
    rememberTarget(key);
    focusInitial(dialog, initialFocus);
}

// The sentinel at an edge of a modal dialog took the focus (it came in from the browser's own controls): it
// goes to the last or the first element of the dialog, and to the dialog itself when it holds none, never
// staying on the sentinel, which is no stop of the dialog.
export function focusBoundary(dialog, last) {
    const items = focusableElements(dialog);
    ((last ? items.at(-1) : items[0]) ?? dialog)?.focus();
}

export function restoreFocus(key) {
    const dialogState = dialogHandlers.get(key);
    if (dialogState) {
        dialogState.dialog.removeEventListener('keydown', dialogState.handler);
        dialogState.overlay?.removeEventListener('mousedown', dialogState.onBackdropDown);
        dialogHandlers.delete(key);
    }

    const target = returnTargets.get(key);
    returnTargets.delete(key);
    if (!target) {
        return;
    }

    return new Promise(resolve => {
        let attempts = 0;
        const restore = () => {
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
