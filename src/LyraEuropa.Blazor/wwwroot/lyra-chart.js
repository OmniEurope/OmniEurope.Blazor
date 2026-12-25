// The charts' measure of the page, and the card of their tooltip.
// The text of a drawing is sized in the units of its view box, so it shrinks with the card: the size the
// drawing is shown at is reported to .NET, which draws the text large enough to stay readable and lays the
// chart out again.
// With a tooltip card (LyraChart.ShowTooltipCard) .NET writes one hidden card per category; this script shows
// the one of the band under the pointer, tapped, or chosen with the keyboard, and keeps it inside the window.

import { notify } from './shared/notify.js';
import { placeFloating } from './shared/placement.js';

const watched = new WeakMap();

// The height ceiling of the stylesheet (min(32rem, 70vh), or the chart's MaxHeight) in CSS pixels; 0 for
// none, or for one written as a share of the box, which the width alone then stands for.
function ceilingOf(element) {
    const value = getComputedStyle(element).maxHeight;
    return value.endsWith('px') ? parseFloat(value) : 0;
}

// Reports the width the drawing is laid out at, and its height ceiling, at once and at each change.
export function attach(drawing, dotnet) {
    if (!(drawing instanceof Element)) {
        return;
    }

    detach(drawing);
    let reported = '';
    const observer = new ResizeObserver(entries => {
        // A removed drawing reaches detach as null from .NET: the observer, told of the removal, lets go here.
        if (!drawing.isConnected) {
            detach(drawing);
            return;
        }

        const width = Math.round(entries[entries.length - 1].contentRect.width);
        // A hidden chart (a closed tab, a collapsed panel) has no size: it keeps the last one known.
        if (width <= 0) {
            return;
        }

        const ceiling = Math.round(ceilingOf(drawing));
        const size = `${width}/${ceiling}`;
        if (size !== reported && notify(dotnet, 'OnSizedAsync', width, ceiling)) {
            reported = size;
        }
    });
    observer.observe(drawing);
    const figure = drawing.classList.contains('lyra-chart__svg') ? drawing.closest('figure') : null;
    watched.set(drawing, { observer, release: figure ? listenForCards(figure) : null });
}

export function detach(drawing) {
    if (!(drawing instanceof Element)) {
        return;
    }

    const watch = watched.get(drawing);
    watch?.observer.disconnect();
    watch?.release?.();
    watched.delete(drawing);
}

const BAND = '.lyra-chart__hover-band[data-lyra-card-index]';
const ACTIVE = 'lyra-chart__hover-band--active';
const PINNED = 'lyra-chart__card--pinned';

// Shows and hides the cards of one chart. The listeners sit on the figure and find the bands and the cards at
// each event, so they follow every render; a chart without cards has no band they look for.
function listenForCards(figure) {
    let shown = null;
    // What last pressed on the chart: a click does not say it in every browser (Safari before 18.2).
    let pressedBy = '';
    let steered = null;
    const steering = new MutationObserver(() => settle(steered));
    const listeners = new AbortController();
    const signal = listeners.signal;

    const bandsOf = group => [...group.querySelectorAll(BAND)];

    function hide() {
        if (shown === null) {
            return;
        }

        const { card, band, dismiss } = shown;
        shown = null;
        dismiss.abort();
        band.classList.remove(ACTIVE);
        card.classList.remove(PINNED);
        if (card.isConnected && card.matches(':popover-open')) {
            card.hidePopover();
        }
    }

    // Places the card of the band at the anchor. A pinned card (a tap, the keyboard) stays until something
    // dismisses it; a hovering one follows the pointer.
    function show(band, anchor, options, pinned) {
        const card = figure.querySelector(`.lyra-chart__card[data-lyra-card="${band.dataset.lyraCardIndex}"]`);
        if (!card || typeof card.showPopover !== 'function') {
            return;
        }

        if (shown?.card !== card) {
            hide();
            const dismiss = new AbortController();
            shown = { card, band, dismiss, pinned };
            band.classList.add(ACTIVE);
            card.showPopover();
            const away = event => {
                if (event.type !== 'pointerdown' || !figure.contains(event.target)) {
                    // The card scrolling its own rows is no reason to leave.
                    if (event.target !== card) {
                        hide();
                    }
                }
            };
            document.addEventListener('pointerdown', away, { signal: dismiss.signal, capture: true });
            document.addEventListener('scroll', away, { signal: dismiss.signal, capture: true, passive: true });
            window.addEventListener('resize', hide, { signal: dismiss.signal });
        }

        shown.pinned = pinned;
        card.classList.toggle(PINNED, pinned);
        const size = { width: card.offsetWidth, height: card.offsetHeight };
        const { left, top } = placeFloating({ anchor, size, ...options });
        card.style.setProperty('left', `${Math.round(left)}px`);
        card.style.setProperty('top', `${Math.round(top)}px`);
    }

    // Above the middle of the band, for a finger or the keyboard: neither has a pointer to follow.
    function showOver(band) {
        const box = band.getBoundingClientRect();
        const x = (box.left + box.right) / 2;
        show(band, { left: x, right: x, top: box.top, bottom: box.top }, { side: 'top', align: 'center', gap: 8 }, true);
    }

    function follow(event) {
        if (event.pointerType === 'touch') {
            return;
        }

        const band = event.target.closest?.(BAND);
        if (band) {
            const point = { left: event.clientX, right: event.clientX, top: event.clientY, bottom: event.clientY };
            show(band, point, { flipInline: true, gap: 14 }, false);
        } else if (shown && !shown.pinned) {
            hide();
        }
    }

    function tap(event) {
        const band = event.target.closest?.(BAND);
        if (!band || pressedBy !== 'touch') {
            return;
        }

        if (shown?.band === band) {
            hide();
        } else {
            showOver(band);
        }
    }

    const rankOf = group => Number(group.getAttribute('aria-valuenow'));

    // The slider of the categories: the value is the rank of the band shown, from one, among those drawn. Written
    // only when it changes: the observer of the bands sees what is written here too.
    function settle(group, rank = rankOf(group)) {
        const bands = bandsOf(group);
        const at = Math.max(1, Math.min(rank, bands.length));
        const band = bands[at - 1];
        const value = { 'aria-valuenow': String(at), 'aria-valuetext': band?.dataset.lyraSpoken ?? '' };
        for (const [name, text] of Object.entries(value)) {
            if (group.getAttribute(name) !== text) {
                group.setAttribute(name, text);
            }
        }

        return band;
    }

    // Moves the slider and shows its card. From then on its value follows the bands .NET draws: a range made shorter,
    // a series hidden, new values.
    function choose(group, rank) {
        if (steered !== group) {
            steered = group;
            steering.disconnect();
            steering.observe(group, { subtree: true, childList: true, attributeFilter: ['aria-valuetext', 'data-lyra-spoken'] });
        }

        showOver(settle(group, rank));
    }

    function press(event) {
        const group = event.target.closest?.('.lyra-chart__hover[role="slider"]');
        if (!group) {
            return;
        }

        if (event.key === 'Escape') {
            hide();
            return;
        }

        const vertical = group.getAttribute('aria-orientation') === 'vertical';
        const current = rankOf(group);
        const rank = {
            ArrowRight: current + 1,
            ArrowLeft: current - 1,
            ArrowUp: vertical ? current - 1 : current + 1,
            ArrowDown: vertical ? current + 1 : current - 1,
            Home: 1,
            End: Number.MAX_SAFE_INTEGER
        }[event.key];
        if (rank !== undefined) {
            event.preventDefault();
            choose(group, rank);
        }
    }

    figure.addEventListener('pointermove', follow, { signal });
    figure.addEventListener('pointerleave', event => {
        if (event.pointerType !== 'touch' && shown && !shown.pinned) {
            hide();
        }
    }, { signal });
    figure.addEventListener('pointerdown', event => { pressedBy = event.pointerType; }, { signal });
    figure.addEventListener('click', tap, { signal });
    figure.addEventListener('keydown', press, { signal });
    figure.addEventListener('focusin', event => {
        // A focus of the keyboard shows where it stands; one given by a click leaves the pointer in charge.
        const group = event.target.closest?.('.lyra-chart__hover[role="slider"]');
        if (group && group.matches(':focus-visible')) {
            choose(group, rankOf(group));
        }
    }, { signal });
    figure.addEventListener('focusout', hide, { signal });

    return () => {
        hide();
        steering.disconnect();
        listeners.abort();
    };
}
