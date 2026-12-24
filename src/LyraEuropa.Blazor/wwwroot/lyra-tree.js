// The keyboard and the drag and drop of LyraTree.
//
// Keyboard (the WAI-ARIA tree pattern): the tree is one tab stop, the item the reader last reached, before
// that the selected one, else the first; the buttons of a row are reached by the pointer and by the keys of
// their item, not by Tab. Up and Down go to the previous and next item on screen, Home and End to the first
// and last, Right goes into an open branch and Left out to the parent of a closed one. Opening, closing and
// selecting stay .NET's. In a right-to-left page the two horizontal arrows are mirrored before anyone reads
// them: there ArrowLeft expands a branch and ArrowRight closes it, as the reader sees it.
//
// Drag and drop: .NET keeps the state (the item carried, the target, the drop); this module only fills in the
// drag data some browsers require before they start a drag, and asks for a move rather than a copy. It
// writes no style.

import { mirrorSideKeys } from './shared/reading-direction.js';

const attachments = new Map();

export function attachTreeDrag(root) {
    if (!(root instanceof HTMLElement) || attachments.has(root)) {
        return;
    }

    const onDragStart = event => {
        const row = event.target instanceof Element ? event.target.closest('.lyra-tree__row[draggable="true"]') : null;
        if (!row || !root.contains(row) || !event.dataTransfer) {
            return;
        }

        event.dataTransfer.effectAllowed = 'move';
        try {
            event.dataTransfer.setData('text/plain', row.textContent?.trim() ?? '');
        } catch (error) {
            // A browser that refuses the data still drags without it.
            console.debug('[LyraEuropa] drag data refused, the drag goes on without it:', error);
        }
    };
    root.addEventListener('dragstart', onDragStart);
    attachments.set(root, onDragStart);
}

export function detachTreeDrag(root) {
    const onDragStart = attachments.get(root);
    if (onDragStart) {
        root.removeEventListener('dragstart', onDragStart);
        attachments.delete(root);
    }
}

const keyAttachments = new Map();
const rowButtons = '.lyra-tree__toggle, .lyra-tree__select';
const moves = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']);

export function attachTreeKeys(root) {
    if (!(root instanceof HTMLElement) || keyAttachments.has(root)) {
        return;
    }

    // The tab stop and its ancestors: when the item leaves (its branch closes), the nearest one left takes over.
    const state = { reached: false, path: [] };
    const onKeyDown = event => {
        mirrorSideKeys(event, root);
        moveByKey(event, root, state);
    };
    const onFocusIn = event => {
        const item = itemOf(root, event.target);
        if (item) {
            state.reached = true;
            makeStop(root, itemsOf(root), item, state);
        }
    };
    const observer = new MutationObserver(() => keepOneStop(root, state));
    root.addEventListener('keydown', onKeyDown, true);
    root.addEventListener('focusin', onFocusIn);
    observer.observe(root, { childList: true, subtree: true, attributes: true, attributeFilter: ['aria-selected'] });
    keepOneStop(root, state);
    keyAttachments.set(root, { onKeyDown, onFocusIn, observer });
}

export function detachTreeKeys(root) {
    const attached = keyAttachments.get(root);
    if (attached) {
        root.removeEventListener('keydown', attached.onKeyDown, true);
        root.removeEventListener('focusin', attached.onFocusIn);
        attached.observer.disconnect();
        keyAttachments.delete(root);
    }
}

// The item of this tree an element is in; null outside it, and for the items of a tree nested in this one.
function itemOf(root, element) {
    const item = element?.closest('[role="treeitem"]');
    return item && item.closest('[role="tree"]') === root ? item : null;
}

// The items on screen, in order: a closed branch renders no child.
function itemsOf(root) {
    return Array.from(root.querySelectorAll('[role="treeitem"]')).filter(item => itemOf(root, item) === item);
}

function makeStop(root, items, stop, state) {
    state.path = [];
    for (let item = stop; item; item = itemOf(root, item.parentElement)) {
        state.path.push(item);
    }

    items.forEach(item => item.setAttribute('tabindex', item === stop ? '0' : '-1'));
    root.querySelectorAll(rowButtons).forEach(button => button.setAttribute('tabindex', '-1'));
}

function keepOneStop(root, state) {
    const items = itemsOf(root);
    if (items.length === 0) {
        return;
    }

    const stop = (state.reached ? state.path.find(item => items.includes(item)) : null)
        ?? items.find(item => item.getAttribute('aria-selected') === 'true')
        ?? items[0];
    makeStop(root, items, stop, state);
}

// The keys of an item, pressed on it or on a button of its row (where a click leaves the focus). A key of a
// control the host put in the tree is that control's.
function moveByKey(event, root, state) {
    const current = itemOf(root, event.target);
    if (!current || event.ctrlKey || event.altKey || event.metaKey || event.shiftKey
        || (event.target !== current && !event.target.matches(rowButtons))) {
        return;
    }

    // Space selects (.NET) without scrolling the page; on a button it stays the press of that button.
    if (event.key === ' ' && event.target === current) {
        event.preventDefault();
    }

    if (!moves.has(event.key)) {
        return;
    }

    event.preventDefault();
    const items = itemsOf(root);
    const next = destination(root, items, current, event.key);
    if (next && next !== current) {
        state.reached = true;
        makeStop(root, items, next, state);
        // An item's box holds its whole branch: focus() alone leaves the row off screen when a part of the
        // branch shows. The row, the item's first descendant of that class, is what must be visible.
        next.focus({ preventScroll: true });
        next.querySelector('.lyra-tree__row')?.scrollIntoView({ block: 'nearest' });
    }
}

function destination(root, items, current, key) {
    const index = items.indexOf(current);
    const open = current.getAttribute('aria-expanded') === 'true';
    switch (key) {
        case 'ArrowUp':
            return items[index - 1];
        case 'ArrowDown':
            return items[index + 1];
        case 'Home':
            return items[0];
        case 'End':
            return items[items.length - 1];
        case 'ArrowRight':
            // A closed branch opens (.NET) and keeps the focus.
            return open && items[index + 1] && current.contains(items[index + 1]) ? items[index + 1] : null;
        default:
            // An open branch closes (.NET) and keeps the focus.
            return open ? null : itemOf(root, current.parentElement);
    }
}
