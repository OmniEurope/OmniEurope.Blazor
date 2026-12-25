// Part of lyra-focus.js, which re-exports these: the roving focus of a tab strip, the sideways
// overflow chevrons of the tab strips, scrolling LyraStack rows and LyraSelectBar, the upright ones
// of LyraSidebar, and the wheel scope of LyraTabs.

import { notify } from '../shared/notify.js';
import { canScrollVertically, isPlainVerticalWheel } from '../shared/scroll.js';

const tabHandlers = new WeakMap();
const tabOverflow = new WeakMap();

export function configureTabs(tablist, dotnet) {
    if (!tablist || tabHandlers.has(tablist)) {
        return;
    }

    const handler = event => {
        if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) {
            return;
        }
        const current = event.target.closest('[role="tab"]');
        if (!current || !tablist.contains(current)) {
            return;
        }
        const tabs = Array.from(tablist.querySelectorAll('[role="tab"]:not([disabled]):not([aria-disabled="true"])'));
        if (tabs.length === 0) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        const index = Math.max(0, tabs.indexOf(current));
        let next = index;
        if (event.key === 'Home') next = 0;
        if (event.key === 'End') next = tabs.length - 1;
        // The arrows follow what the reader sees: in a right-to-left strip the first tab is on the right,
        // so the right arrow goes to the previous one.
        const mirrored = getComputedStyle(tablist).direction === 'rtl' ? -1 : 1;
        if (event.key === 'ArrowLeft') next = (index - mirrored + tabs.length) % tabs.length;
        if (event.key === 'ArrowRight') next = (index + mirrored + tabs.length) % tabs.length;
        tabs[next].focus({ preventScroll: true });
        notify(dotnet, 'LyraTabs.SelectFromKeyboard', tabs[next].dataset.key);
    };
    tablist.addEventListener('keydown', handler);
    tabHandlers.set(tablist, handler);
}

export function disposeTabs(tablist) {
    const handler = tabHandlers.get(tablist);
    if (handler) {
        tablist.removeEventListener('keydown', handler);
        tabHandlers.delete(tablist);
    }
}

// A tab strip never wraps, so it has to say when it hides tabs off either edge. The strip carries
// data-lyra-overflow-start / -end, which the stylesheet turns into the fade, and the two chevron
// buttons are unhidden with it. Both go out at the stops, so reaching an end is visible. The selected
// tab is brought into view, so a page opened on a far tab shows which one it is on. Tabs come and go
// while the reader looks elsewhere in the strip, so the selected one is told by its key: only another
// key, or a selected tab pushed out of view by the change, moves the strip.
export function configureTabsOverflow(strip) {
    configureOverflow(strip, '.lyra-tabs__viewport', '.lyra-tabs__scroll--start', '.lyra-tabs__scroll--end', false,
        { selector: '[role="tab"][aria-selected="true"]', state: 'aria-selected', key: 'data-key' });
}

// A scrolling LyraStack row works the same way: no scrollbar, a chevron on each side that still
// holds items, gone at the stop.
export function configureScrollOverflow(strip) {
    configureOverflow(strip, ':scope > .lyra-stack-scroll__viewport', ':scope > .lyra-stack-scroll__button--start', ':scope > .lyra-stack-scroll__button--end');
}

// The menu of a LyraSidebar taller than the window works the same way upright: no scrollbar, a
// chevron above and below while items are hidden that way, gone at the stop.
export function configureSidebarOverflow(panel) {
    configureOverflow(panel, ':scope > .lyra-sidebar__viewport', ':scope > .lyra-sidebar__scroll--start', ':scope > .lyra-sidebar__scroll--end', true);
}

export function disposeSidebarOverflow(panel) {
    disposeTabsOverflow(panel);
}

// The chevrons lie over the edges of the scrolling box and take no room (the stylesheet), so a chevron
// that comes or goes never resizes the box nor moves what it shows. What is left to settle is when each
// one shows. An edge is told with a margin of a few pixels, lit later than it goes out: a chevron lights
// when more than OVERFLOW_LIGHT px remain hidden on its side, and goes out once no more than
// OVERFLOW_STOP px do. A position at the stop, or a size rounded by a zoom or a screen scale, cannot
// make it flicker between the two.
const OVERFLOW_STOP = 2;
const OVERFLOW_LIGHT = 4;

// `chosen`, when the strip has a chosen item: its selector, the attribute that says it is chosen and,
// where items come and go around it, the one that names it. Without a name, items added or replaced
// bring the chosen one back into view.
function configureOverflow(strip, viewportSelector, startSelector, endSelector, upright = false, chosen = null) {
    if (!strip || tabOverflow.has(strip)) {
        return;
    }

    const viewport = strip.querySelector(viewportSelector);
    if (!viewport) {
        return;
    }

    const start = strip.querySelector(startSelector);
    const end = strip.querySelector(endSelector);

    // A chevron covers the edge of the box, so an item brought into view has to clear it, not just
    // the padding. The size of a chevron is read even when it is out (it is unhidden for the
    // measure, which paints nothing and moves nothing since it takes no room).
    const sizeOf = chevron => {
        if (!chevron) {
            return null;
        }

        const wasHidden = chevron.hidden;
        chevron.hidden = false;
        const box = chevron.getBoundingClientRect();
        chevron.hidden = wasHidden;
        return box;
    };

    // How far the box has to scroll for an item to be wholly inside the content box and clear of the
    // chevrons given (their boxes): 0 when it is.
    const distanceToView = (element, chevrons) => {
        const box = viewport.getBoundingClientRect();
        const padding = getComputedStyle(viewport);
        const item = element.getBoundingClientRect();
        let [low, high, itemLow, itemHigh] = upright
            ? [box.top + parseFloat(padding.paddingTop), box.bottom - parseFloat(padding.paddingBottom), item.top, item.bottom]
            : [box.left + parseFloat(padding.paddingLeft), box.right - parseFloat(padding.paddingRight), item.left, item.right];
        for (const chevron of chevrons) {
            if (!chevron) {
                continue;
            }

            const [chevronLow, chevronHigh] = upright ? [chevron.top, chevron.bottom] : [chevron.left, chevron.right];
            if ((chevronLow + chevronHigh) / 2 < (low + high) / 2) {
                low = Math.max(low, chevronHigh);
            } else {
                high = Math.min(high, chevronLow);
            }
        }

        return itemLow < low ? itemLow - low : itemHigh > high ? itemHigh - high : 0;
    };

    // Brings an item into view past both chevrons, lit or not, at once rather than smoothly, so the
    // measure after it is the final one. Only the box scrolls, never the page. At either end of the box
    // the browser stops the move, where the chevron of that side is out anyway.
    const bringIntoView = element => {
        const delta = distanceToView(element, [sizeOf(start), sizeOf(end)]);
        if (Math.abs(delta) > 0.5) {
            viewport.scrollBy({ [upright ? 'top' : 'left']: delta, behavior: 'instant' });
        }
    };

    // The browser leaves a focused item partly clipped when it is already partly in view, or under a
    // chevron. Only keyboard focus: a button clicked earlier must not pull the strip back while the reader
    // scrolls by hand, so a plain scroll never calls this.
    const reveal = () => {
        const focused = document.activeElement;
        if (focused && focused !== viewport && viewport.contains(focused) && focused.matches(':focus-visible')) {
            bringIntoView(focused);
        }
    };

    let startLit = false;
    let endLit = false;
    const light = () => {
        // Right-to-left scrolling reports scrollLeft as negative or decreasing, so the distance to
        // each edge is measured in absolute terms rather than from the raw value.
        const offset = Math.abs(upright ? viewport.scrollTop : viewport.scrollLeft);
        const ahead = (upright ? viewport.scrollHeight - viewport.clientHeight : viewport.scrollWidth - viewport.clientWidth) - offset;
        startLit = offset > (startLit ? OVERFLOW_STOP : OVERFLOW_LIGHT);
        endLit = ahead > (endLit ? OVERFLOW_STOP : OVERFLOW_LIGHT);
        strip.toggleAttribute('data-lyra-overflow-start', startLit);
        strip.toggleAttribute('data-lyra-overflow-end', endLit);
        if (start) start.hidden = !startLit;
        if (end) end.hidden = !endLit;
    };

    // The chosen item is shown once, when the strip is first laid out (a strip drawn hidden has no width
    // yet), then again each time another item is chosen; never on a plain scroll or resize, which would
    // take the strip back from the reader. Items that come or go around a named chosen item leave the
    // strip alone too, unless the item was in view before them and no longer is.
    let chosenUnseen = chosen !== null;
    let chosenKept = false;
    let chosenInView = false;
    let chosenKey = null;
    const chosenItem = () => chosen === null ? null : viewport.querySelector(chosen.selector);
    // Clear of the chevrons that are lit only; one pixel absorbs the rounding of a scroll position.
    const isInView = item => Math.abs(distanceToView(item, [start, end].map(chevron => chevron && !chevron.hidden ? chevron.getBoundingClientRect() : null))) <= 1;
    const revealChosen = () => {
        const item = (chosenUnseen || chosenKept) && viewport.clientWidth > 0 ? chosenItem() : null;
        if (!item) {
            return;
        }

        light();
        if (chosenUnseen || !isInView(item)) {
            bringIntoView(item);
        }

        chosenUnseen = false;
        chosenKept = false;
        chosenKey = chosen.key ? item.getAttribute(chosen.key) : null;
    };

    // Another item is chosen, or items came, went or moved around the chosen one. While none is chosen
    // (its tab was removed, the next one not chosen yet) there is nothing to tell.
    const chosenChanged = () => {
        const item = chosenItem();
        if (!chosen.key || (item && item.getAttribute(chosen.key) !== chosenKey)) {
            chosenUnseen = true;
        } else if (item && chosenInView) {
            chosenKept = true;
        }
    };

    const update = () => {
        light();
        const item = chosen?.key && viewport.clientWidth > 0 ? chosenItem() : null;
        if (item) {
            chosenInView = isInView(item);
        }
    };

    const scrollBy = direction => {
        // A step short of a full page keeps one tab in common between the two views, so the reader
        // never loses their place.
        const page = upright ? viewport.clientHeight : viewport.clientWidth;
        viewport.scrollBy({ [upright ? 'top' : 'left']: direction * page * 0.8, behavior: 'smooth' });
    };

    const onStart = () => scrollBy(-1);
    const onEnd = () => scrollBy(1);
    start?.addEventListener('click', onStart);
    end?.addEventListener('click', onEnd);
    viewport.addEventListener('scroll', update, { passive: true });
    viewport.addEventListener('focusin', reveal);

    // The strip also overflows when the window narrows or when a tab is added, neither of which
    // fires a scroll event.
    const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(() => {
        revealChosen();
        update();
        reveal();
    });
    observer?.observe(viewport);
    const mutations = typeof MutationObserver === 'undefined' ? null : new MutationObserver(records => {
        // An item chosen, or items added or removed; not a change inside an item, such as its icon.
        if (chosen !== null && records.some(record => record.type === 'attributes' || record.target === viewport)) {
            chosenChanged();
            revealChosen();
        }

        update();
    });
    mutations?.observe(viewport, { childList: true, subtree: true, ...(chosen === null ? {} : { attributeFilter: chosen.key ? [chosen.state, chosen.key] : [chosen.state] }) });

    tabOverflow.set(strip, { viewport, start, end, onStart, onEnd, update, reveal, observer, mutations });
    revealChosen();
    update();
}

export function disposeScrollOverflow(strip) {
    disposeTabsOverflow(strip);
}

// LyraSelectBar: same chevrons, no scrollbar, and the chosen option in view.
export function configureSelectBarOverflow(strip) {
    configureOverflow(strip, ':scope > .lyra-select-bar__viewport', ':scope > .lyra-select-bar__scroll--start', ':scope > .lyra-select-bar__scroll--end', false,
        { selector: '[role="radio"][aria-checked="true"]', state: 'aria-checked' });
}

export function disposeTabsOverflow(strip) {
    const state = tabOverflow.get(strip);
    if (!state) {
        return;
    }

    state.start?.removeEventListener('click', state.onStart);
    state.end?.removeEventListener('click', state.onEnd);
    state.viewport.removeEventListener('scroll', state.update);
    state.viewport.removeEventListener('focusin', state.reveal);
    state.observer?.disconnect();
    state.mutations?.disconnect();
    tabOverflow.delete(strip);
}

const tabsWheelScopes = new Map();

/**
 * LyraTabs WheelScrollScope: a vertical wheel turn over the named ancestor, outside the selected
 * panel, scrolls that panel. Anything under the pointer that can still scroll that way keeps the
 * wheel, Shift and Ctrl are never taken, and a panel that cannot scroll further lets the event go.
 */
export function attachTabsWheelScope(tabs, selector) {
    if (!(tabs instanceof HTMLElement)) {
        return;
    }

    detachTabsWheelScope(tabs);
    const scope = typeof selector === 'string' && selector ? tabs.closest(selector) : null;
    if (!scope) {
        return;
    }

    const onWheel = event => {
        if (!isPlainVerticalWheel(event)) {
            return;
        }

        const panel = [...tabs.children].find(child => child.classList.contains('lyra-tabs__panel') && !child.hidden);
        if (!panel || !tabs.isConnected || panel.getClientRects().length === 0) {
            return;
        }

        const target = event.target instanceof Element ? event.target : null;
        if (target && panel.contains(target)) {
            return;
        }

        for (let node = target; node && node !== scope; node = node.parentElement) {
            if (canScrollVertically(node, event.deltaY)) {
                return;
            }
        }

        if (!canScrollVertically(panel, event.deltaY)) {
            return;
        }

        const unit = event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? panel.clientHeight : 1;
        event.preventDefault();
        panel.scrollTop += event.deltaY * unit;
    };

    scope.addEventListener('wheel', onWheel, { passive: false });
    tabsWheelScopes.set(tabs, () => scope.removeEventListener('wheel', onWheel));
}

export function detachTabsWheelScope(tabs) {
    const dispose = tabsWheelScopes.get(tabs);
    if (dispose) {
        dispose();
        tabsWheelScopes.delete(tabs);
    }
}
