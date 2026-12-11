// Pointer, finger, pen and keyboard support of OmniSortableList.
//
// The list belongs to .NET, which renders the items in the order they would land and decides every move. This module
// only does what Razor cannot: it tells a press from a drag (a finger holds the item for a moment first, so a swipe still
// scrolls), keeps the pointer on the list while an item is carried, moves the carried item under the pointer through two
// custom properties set with the CSSOM (no style attribute is written), finds where the carried items would land and the
// drop zone under the pointer, keeps the keys pressed on a control inside an item away from the item, and moves the focus
// between items while none is carried.
import { circuitDown, invokeDotNet } from './shared/notify.js';

const lists = new WeakMap();

const LONG_PRESS = 450;
const TOUCH_SLOP = 10;
const DRAG_SLOP = 4;
const ITEM = '[data-omni-sortable-item]';
const CONTROLS = 'a[href], button, input, select, textarea, [contenteditable=""], [contenteditable="true"]';

const itemsOf = root => Array.from(root.querySelectorAll(ITEM));

const itemAt = (root, index) => itemsOf(root).find(element => element.getAttribute('data-omni-sortable-item') === String(index)) ?? null;

const isGrid = root => root.getAttribute('data-omni-sortable-layout') === 'grid';

const isRtl = root => typeof getComputedStyle === 'function' && getComputedStyle(root).direction === 'rtl';

// The drop zones of the list's group, in the order of the page.
export function zonesOf(root) {
    const group = root.getAttribute('data-omni-sortable-group');
    if (!group) {
        return [];
    }

    return Array.from(document.querySelectorAll('[data-omni-drop-zone]'))
        .filter(zone => zone.getAttribute('data-omni-drop-group') === group);
}

// How many tiles a row of the grid holds: the items whose top is the first one's. One in a list.
export function columnsOf(root) {
    const items = itemsOf(root);
    if (!isGrid(root) || items.length === 0) {
        return 1;
    }

    const top = items[0].getBoundingClientRect().top;
    return Math.max(1, items.filter(item => Math.abs(item.getBoundingClientRect().top - top) < 2).length);
}

// Where the carried items would land for a pointer at (x, y): the number of the other items that come before it in
// reading order. An item is before the pointer when its row is above it, or, on the pointer's row, when its middle is
// passed (to the right in a grid, or to the left when the page reads right to left; below the middle in a list).
export function placeAt(root, x, y, carried) {
    const grid = isGrid(root);
    const rtl = grid && isRtl(root);
    let place = 0;
    for (const item of itemsOf(root)) {
        if (carried(item)) {
            continue;
        }

        const box = item.getBoundingClientRect();
        if (y > box.bottom) {
            place++;
        } else if (y >= box.top) {
            const before = grid ? (rtl ? x < box.left + box.width / 2 : x > box.left + box.width / 2) : y > box.top + box.height / 2;
            place += before ? 1 : 0;
        }
    }

    return place;
}

// The drop zone of the list's group under the point, or null.
function zoneAt(root, x, y) {
    const group = root.getAttribute('data-omni-sortable-group');
    if (!group || typeof document.elementsFromPoint !== 'function') {
        return null;
    }

    for (const element of document.elementsFromPoint(x, y)) {
        const zone = element.closest?.('[data-omni-drop-zone]');
        if (zone && zone.getAttribute('data-omni-drop-group') === group) {
            return zone;
        }
    }

    return null;
}

// Marks the zone of the list's group that the carried items are over, and no other.
export function markZone(root, key) {
    if (!root) {
        return;
    }

    for (const zone of zonesOf(root)) {
        if (zone.getAttribute('data-omni-drop-zone') === key) {
            zone.setAttribute('data-omni-drop-over', 'true');
        } else {
            zone.removeAttribute('data-omni-drop-over');
        }
    }
}

const send = (state, method, ...args) => {
    // No call while Blazor Server shows its connection as lost: it could not arrive.
    if (!circuitDown()) {
        invokeDotNet(state.dotnet, method, ...args);
    }
};

function moveFocus(root, item, key) {
    const items = itemsOf(root);
    const columns = columnsOf(root);
    const vertical = key === 'ArrowUp' || key === 'ArrowDown';
    const back = key === 'ArrowUp' || key === 'ArrowLeft';
    const step = isGrid(root) && vertical ? columns : 1;
    const next = items[items.indexOf(item) + (back ? -step : step)];
    next?.focus();
    return Boolean(next);
}

export function attach(root, dotnet) {
    if (!root || lists.has(root)) {
        return;
    }

    const state = { dotnet, press: null, swallowClick: false };
    const movable = () => root.hasAttribute('data-omni-sortable-movable');
    const selectable = () => root.hasAttribute('data-omni-sortable-selectable');

    const carriedTest = press => item => item.getAttribute('data-omni-sortable-item') === String(press.index)
        || item.hasAttribute('data-omni-sortable-carried');

    const placeItem = (press, x, y) => {
        const element = itemAt(root, press.index);
        if (!element) {
            return;
        }

        // The layout box is the drawn box less the shift already applied: the item may have moved since in the list.
        const box = element.getBoundingClientRect();
        press.dx = x - press.offsetX - (box.left - press.dx);
        press.dy = y - press.offsetY - (box.top - press.dy);
        element.style.setProperty('--omni-sortable-dx', `${press.dx}px`);
        element.style.setProperty('--omni-sortable-dy', `${press.dy}px`);
    };

    const begin = press => {
        clearTimeout(press.timer);
        press.started = true;
        const element = itemAt(root, press.index);
        const box = element?.getBoundingClientRect();
        press.offsetX = box ? press.x - box.left : 0;
        press.offsetY = box ? press.y - box.top : 0;
        press.dx = 0;
        press.dy = 0;
        press.place = -1;
        press.zone = null;
        try {
            root.setPointerCapture(press.id);
        } catch (error) {
            // The pointer may already be gone (a finger lifted as the hold ended): the release below ends the drag.
            console.debug('[OmniEurope] pointer capture refused:', error);
        }

        send(state, 'OnDragStart', press.index);
    };

    const track = (press, x, y) => {
        placeItem(press, x, y);
        const zone = zoneAt(root, x, y);
        const key = zone?.getAttribute('data-omni-drop-zone') ?? null;
        if (key !== null) {
            if (key !== press.zone) {
                press.zone = key;
                markZone(root, key);
                send(state, 'OnDragZone', key, zone.getAttribute('data-omni-drop-label') ?? key);
            }

            return;
        }

        const place = placeAt(root, x, y, carriedTest(press));
        if (place !== press.place || press.zone !== null) {
            press.place = place;
            press.zone = null;
            markZone(root, null);
            send(state, 'OnDragPlace', place);
        }
    };

    const end = (press, drop) => {
        const element = itemAt(root, press.index);
        element?.style.removeProperty('--omni-sortable-dx');
        element?.style.removeProperty('--omni-sortable-dy');
        markZone(root, null);
        state.press = null;
        state.swallowClick = true;
        send(state, 'OnDragEnd', drop);
    };

    const onPointerDown = event => {
        const item = event.target instanceof Element ? event.target.closest(ITEM) : null;
        if (!item || !root.contains(item) || state.press || (event.pointerType === 'mouse' && event.button !== 0)) {
            return;
        }

        const control = event.target.closest(CONTROLS);
        if ((control && item.contains(control)) || (!movable() && !selectable())) {
            return;
        }

        state.swallowClick = false;
        const press = {
            id: event.pointerId,
            type: event.pointerType,
            index: Number(item.getAttribute('data-omni-sortable-item')),
            x: event.clientX,
            y: event.clientY,
            started: false,
            timer: 0
        };
        state.press = press;
        if (press.type === 'touch' && movable()) {
            press.timer = setTimeout(() => {
                if (state.press === press && !press.started) {
                    begin(press);
                }
            }, LONG_PRESS);
        }
    };

    const onPointerMove = event => {
        const press = state.press;
        if (!press || event.pointerId !== press.id) {
            return;
        }

        if (!press.started) {
            const distance = Math.hypot(event.clientX - press.x, event.clientY - press.y);
            if (press.type === 'touch') {
                if (distance > TOUCH_SLOP) {
                    // A swipe before the hold ended: the page scrolls, nothing is carried.
                    clearTimeout(press.timer);
                    state.press = null;
                }

                return;
            }

            if (distance <= DRAG_SLOP || !movable()) {
                return;
            }

            begin(press);
        }

        event.preventDefault();
        track(press, event.clientX, event.clientY);
    };

    const onPointerUp = event => {
        const press = state.press;
        if (!press || event.pointerId !== press.id) {
            return;
        }

        clearTimeout(press.timer);
        if (press.started) {
            end(press, true);
            return;
        }

        state.press = null;
        if (selectable()) {
            const toggle = Boolean(event.ctrlKey || event.metaKey) || press.type !== 'mouse';
            send(state, 'OnItemPress', press.index, toggle, Boolean(event.shiftKey));
        }
    };

    const onPointerCancel = event => {
        const press = state.press;
        if (!press || event.pointerId !== press.id) {
            return;
        }

        clearTimeout(press.timer);
        if (press.started) {
            end(press, false);
        } else {
            state.press = null;
        }
    };

    // A finger holding an item must not scroll the page once the item is carried; only a listener that is not passive
    // can say so.
    const onTouchMove = event => {
        if (state.press?.started) {
            event.preventDefault();
        }
    };

    // The press of a finger opens no context menu, and no picture inside an item starts the browser's own drag.
    const onContextMenu = event => {
        if (state.press) {
            event.preventDefault();
        }
    };

    const onDragStart = event => {
        if (event.target instanceof Element && event.target.closest(ITEM)) {
            event.preventDefault();
        }
    };

    // The click that follows a drop is not a click on the item.
    const onClick = event => {
        if (state.swallowClick) {
            state.swallowClick = false;
            event.preventDefault();
            event.stopPropagation();
        }
    };

    const onKeyDown = event => {
        if (state.press?.started && event.key === 'Escape') {
            event.preventDefault();
            end(state.press, false);
            return;
        }

        const item = event.target instanceof Element && event.target.matches(ITEM) ? event.target : null;
        if (!item || !root.contains(item) || event.altKey || event.metaKey) {
            return;
        }

        const index = Number(item.getAttribute('data-omni-sortable-item'));
        if (event.ctrlKey) {
            if (event.key === ' ' && selectable()) {
                event.preventDefault();
                send(state, 'OnItemKey', index, 'Toggle', 1, [], []);
            }

            return;
        }

        // In a grid that reads right to left the next tile is on the left: the horizontal arrows are swapped first.
        const horizontal = event.key === 'ArrowLeft' || event.key === 'ArrowRight';
        const mirrored = horizontal && isGrid(root) && isRtl(root);
        const key = mirrored ? (event.key === 'ArrowLeft' ? 'ArrowRight' : 'ArrowLeft') : event.key;
        const arrow = key === 'ArrowUp' || key === 'ArrowDown' || key === 'ArrowLeft' || key === 'ArrowRight';
        const carrying = root.hasAttribute('data-omni-sortable-carrying');
        if (arrow && !carrying) {
            if (moveFocus(root, item, key)) {
                event.preventDefault();
            }

            return;
        }

        if (!movable() || (key !== ' ' && key !== 'Enter' && !(carrying && (arrow || key === 'Escape')))) {
            return;
        }

        event.preventDefault();
        const zones = zonesOf(root);
        send(state, 'OnItemKey', index, key, columnsOf(root),
            zones.map(zone => zone.getAttribute('data-omni-drop-zone') ?? ''),
            zones.map(zone => zone.getAttribute('data-omni-drop-label') ?? ''));
    };

    const handlers = {
        pointerdown: onPointerDown,
        pointermove: onPointerMove,
        pointerup: onPointerUp,
        pointercancel: onPointerCancel,
        touchmove: onTouchMove,
        contextmenu: onContextMenu,
        dragstart: onDragStart,
        click: onClick,
        keydown: onKeyDown
    };
    for (const [type, handler] of Object.entries(handlers)) {
        root.addEventListener(type, handler, listenerOptions(type));
    }

    lists.set(root, { state, handlers });
}

// The touch move listener cancels the scroll, so it cannot be passive; the click listener runs first, in the capture
// phase, to swallow the click that ends a drag before the item hears it.
export function listenerOptions(type) {
    if (type === 'touchmove') {
        return { passive: false };
    }

    return type === 'click' ? { capture: true } : undefined;
}

export function focusItem(root, index) {
    const element = root ? itemAt(root, index) : null;
    if (element) {
        element.focus();
        element.scrollIntoView?.({ block: 'nearest', inline: 'nearest' });
    }
}

export function detach(root) {
    const entry = root ? lists.get(root) : undefined;
    if (!entry) {
        return;
    }

    clearTimeout(entry.state.press?.timer);
    for (const [type, handler] of Object.entries(entry.handlers)) {
        root.removeEventListener(type, handler, listenerOptions(type));
    }

    markZone(root, null);
    lists.delete(root);
}
