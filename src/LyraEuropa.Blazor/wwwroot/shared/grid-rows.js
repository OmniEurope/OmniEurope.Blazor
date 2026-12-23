// The focus of a grid row that leaves the page. A row of a grid given KeyOf goes with its item (deleted, filtered
// out, scrolled out of the rendered window), and the browser then drops the focus on the document, where no key
// leads anywhere: it goes to the line in view nearest to the one that left. The grid (lyra-grid.js) watches the row
// that has the focus; a menu, a dialog or a popover opened from a row asks for it when it cannot give the focus back.

const VIEWPORT = '.lyra-data-grid__viewport';
const LINE = 'tr[data-lyra-row-index]';
const PLACEHOLDER = '.lyra-data-grid__row--placeholder';
// The rows an item brings with it: its own, its detail and the header of its group. A cell may hold rows of its own (a calendar).
const ROW = `${LINE}, tr.lyra-data-grid__detail, tr.lyra-data-grid__group`;
// The row and the viewports (its own first, then those around it) of what took the focus in a grid.
const places = new WeakMap();
let watch = null;

function placeOf(element) {
    const row = element.closest(ROW);
    const viewports = [];
    for (let viewport = row?.closest(VIEWPORT); viewport; viewport = viewport.parentElement?.closest(VIEWPORT)) {
        viewports.push(viewport);
    }

    return viewports.length > 0 ? { row, viewports } : null;
}

// The line in full view, under the headers, whose position is the nearest to the one the row had.
function nearestLine(viewport, row) {
    const box = viewport.getBoundingClientRect();
    const top = viewport.querySelector('thead')?.getBoundingClientRect().bottom ?? box.top;
    // A detail or a group header has no position of its own: the first line then.
    const position = Number(row.getAttribute('data-lyra-row-index'));
    const distance = line => Math.abs(Number(line.getAttribute('data-lyra-row-index')) - position);
    return [...viewport.querySelectorAll(`${LINE}:not(${PLACEHOLDER})`)]
        .filter(line => line.closest(VIEWPORT) === viewport)
        .filter(line => {
            const { top: start, bottom: end } = line.getBoundingClientRect();
            return start >= top - 1 && end <= box.bottom + 1;
        })
        .reduce((nearest, line) => nearest && distance(nearest) <= distance(line) ? nearest : line, null);
}

function take(target) {
    if (!target.hasAttribute('tabindex')) {
        // Lent for as long as it has the focus: such a line is no stop of the keyboard.
        target.setAttribute('tabindex', '-1');
        target.addEventListener('blur', () => target.removeAttribute('tabindex'), { once: true });
    }

    target.focus({ preventScroll: true });
}

// A long scroll shows lines still on their way: the box keeps the focus until they are in, unless it moves meanwhile.
function takeOnceLoaded(viewport, row) {
    const observer = new MutationObserver(() => {
        const line = nearestLine(viewport, row);
        if (line) {
            observer.disconnect();
            take(line);
        }
    });
    observer.observe(viewport, { attributes: true, attributeFilter: ['class'], childList: true, subtree: true });
    viewport.addEventListener('blur', () => observer.disconnect(), { once: true });
}

/**
 * Focuses the line nearest to the row the element was in, when that row is gone: the line itself, never a button of it,
 * which would act on another item than the one the reader was on. Without a line, the box of the lines.
 */
export function focusNearRow(element) {
    const place = places.get(element);
    const viewport = place?.viewports.find(candidate => candidate.isConnected);
    if (!viewport || place.row.isConnected || viewport.closest('[inert]')) {
        return;
    }

    const line = nearestLine(viewport, place.row);
    take(line ?? viewport);
    if (!line && viewport.querySelector(PLACEHOLDER)) {
        takeOnceLoaded(viewport, place.row);
    }
}

function onFocusIn(event) {
    watch?.disconnect();
    watch = null;
    const element = event.target;
    const place = element instanceof Element ? placeOf(element) : null;
    if (!place) {
        return;
    }

    places.set(element, place);
    const observer = new MutationObserver(() => {
        if (place.row.isConnected) {
            return;
        }

        observer.disconnect();
        if (document.activeElement === null || document.activeElement === document.body) {
            focusNearRow(element);
        }
    });
    observer.observe(place.viewports.at(-1), { childList: true, subtree: true });
    watch = observer;
}

if (typeof document !== 'undefined') {
    document.addEventListener('focusin', onFocusIn, true);
}
