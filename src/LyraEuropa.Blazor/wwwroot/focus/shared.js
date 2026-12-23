// State and helpers shared by the focus modules (lyra-focus.js and its menus): the element each
// open surface gives the focus back to, keyed like the surface. The placement, the press outside and the
// call to .NET that tolerates a lost circuit are in ../shared/.

import { focusNearRow } from '../shared/grid-rows.js';

export const returnTargets = new Map();

// The last element that really held the focus. A surface that opens over another one (a dialog opened
// from a dialog) can find the focus already pulled to the body, because the lower surface was made
// inert a moment earlier: the opener is then the element that held it just before.
let lastFocused = null;
if (typeof document !== 'undefined') {
    document.addEventListener('focusin', event => {
        if (event.target instanceof HTMLElement && event.target !== document.body) {
            lastFocused = event.target;
        }
    }, true);
}

// The last element that held the focus, when it is still inside container; null otherwise.
export function lastFocusedIn(container) {
    return lastFocused?.isConnected && container.contains(lastFocused) ? lastFocused : null;
}

export function rememberTarget(key) {
    if (returnTargets.has(key)) {
        return;
    }

    const active = document.activeElement;
    if (active instanceof HTMLElement && active !== document.body) {
        returnTargets.set(key, active);
    } else if (lastFocused?.isConnected) {
        returnTargets.set(key, lastFocused);
    } else if (active instanceof HTMLElement) {
        returnTargets.set(key, active);
    }
}

// Gives the focus back at once to the element the surface keyed by key remembered, when restore is
// asked and that element is still on the page and not inert, and forgets it either way.
export function giveFocusBack(key, restore) {
    const target = returnTargets.get(key);
    returnTargets.delete(key);
    if (restore && target?.isConnected && !target.closest('[inert]')) {
        target.focus({ preventScroll: true });
    } else if (restore && target) {
        focusNearRow(target);
    }
}
