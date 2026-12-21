// Part of lyra-grid.js, which re-exports applyColumns, attachContentFit, detachContentFit, applyFrozen,
// attachFrozenScroll and detachFrozenScroll: column widths, columns sized to their content, headers
// never narrower than their title, frozen columns and their detach control.
import { notifyDotNet } from './notify.js';
import { release } from './release.js';
import { forgetContentSizing, isContentSizing, laidOutColumns, sizeContent } from './content-sizing.js';
import { columnMinimum, lengthInPixels } from './resize.js';

/**
 * Applies the CSS length of every column and the sticky offset of the frozen ones. Widths land on
 * the matching <col> element and offsets on each cell, again through custom properties only.
 */
export function applyColumns(viewport, columns, tableMinimum) {
    if (!(viewport instanceof HTMLElement) || !Array.isArray(columns)) {
        return;
    }

    for (const column of columns) {
        const col = viewport.querySelector(`col[data-lyra-col="${CSS.escape(column.key)}"]`);
        if (col) {
            if (column.width) {
                col.style.setProperty('--lyra-col-width', column.width);
            } else {
                col.style.removeProperty('--lyra-col-width');
            }

            if (column.minWidth) {
                col.style.setProperty('--lyra-col-min', column.minWidth);
            } else {
                col.style.removeProperty('--lyra-col-min');
            }
        }
    }

    // The narrowest the table may get: below it the viewport scrolls sideways rather than squeezing
    // the columns without a width down to nothing.
    if (typeof tableMinimum === 'string' && tableMinimum.length > 0) {
        viewport.style.setProperty('--lyra-grid-table-min', tableMinimum);
    } else {
        viewport.style.removeProperty('--lyra-grid-table-min');
    }

    if (isContentSizing(viewport)) {
        clearFill(viewport);
        sizeContent(viewport, () => anchorFrozen(viewport));
    } else {
        forgetContentSizing(viewport);
        fitColumns(viewport, true);
    }

    watchHeaders(viewport);
    applyFrozen(viewport);
}

// What a grid has fitted so far, by viewport: the width each content-sized column reached, in pixels.
// Widths only grow while the grid lives, so rows scrolling in and out never make a column jump back
// and forth; a width declared by the host or chosen by the reader replaces it.
const fitStates = new WeakMap();

function fitStateOf(viewport) {
    let state = fitStates.get(viewport);
    if (!state) {
        state = { widths: new Map() };
        fitStates.set(viewport, state);
    }
    return state;
}

// The MinWidth of each column in pixels, by <col>, with what it was resolved from.
const resolvedMinimums = new WeakMap();

/**
 * A column's MinWidth in pixels, resolved once per length and font: resolving it lays out a probe inside the
 * viewport, a mutation the content fit observes, so resolving it on every pass would run the fit again on
 * every frame. A text size or density that changes the grid's font resolves it again.
 */
function resolvedMinimum(viewport, col) {
    const declared = col.style.getPropertyValue('--lyra-col-min').trim();
    if (!declared) {
        return 0;
    }

    const font = `${getComputedStyle(document.documentElement).fontSize}|${getComputedStyle(viewport).fontSize}`;
    const cached = resolvedMinimums.get(col);
    if (cached?.declared === declared && cached.font === font) {
        return cached.pixels;
    }

    const pixels = columnMinimum(viewport, col);
    resolvedMinimums.set(col, { declared, font, pixels });
    return pixels;
}

/**
 * A column sizes itself to its content when the host gave it no width, the reader did not resize it
 * and it did not ask for Truncate: the markup says so with the two attributes of its <col>.
 */
function fitsContent(col) {
    return col.hasAttribute('data-lyra-col')
        && !col.hasAttribute('data-lyra-width')
        && !col.hasAttribute('data-lyra-truncate');
}

/**
 * Sizes the columns so nothing is cut: a header is never narrower than its title and its icons, and a
 * column that fits its content is never narrower than its longest rendered cell. A cell that ends in
 * an ellipsis reports how much it needs through its own overflow; the column grows by that, and a
 * wider column is left alone. A declared or chosen width still wins over the content (those cells
 * truncate, and show their whole value in the tooltip); a title is only fitted when the headers are
 * not meant to truncate. Returns whether a width changed. Everything is read before anything is
 * written, so a pass over a screenful of rows costs one layout.
 */
function fitColumns(viewport, refresh = false) {
    // A grid that is not laid out (a hidden tab, display: none) measures every cell as empty and zero
    // wide: fitting then would shrink the columns to their padding. The title observer runs the fit
    // again when the grid is shown.
    const laidOut = laidOutColumns(viewport);
    if (!laidOut) {
        return false;
    }

    const { header, cols } = laidOut;

    const state = fitStateOf(viewport);
    const eligible = cols.map(fitsContent);
    const indexes = new Map();
    cols.forEach((col, index) => {
        const key = col.getAttribute('data-lyra-col');
        if (key !== null) {
            indexes.set(key, index);
        }
    });

    // Fitted widths survive a new column layout; one that is no longer content-sized is forgotten, one
    // on a column element created since (a column shown again) is applied to it.
    for (const key of [...state.widths.keys()]) {
        if (!eligible[indexes.get(key) ?? -1]) {
            state.widths.delete(key);
        }
    }
    cols.forEach((col, index) => {
        const width = eligible[index] ? state.widths.get(col.getAttribute('data-lyra-col')) : undefined;
        if (width !== undefined && !col.style.getPropertyValue('--lyra-col-width')) {
            col.style.setProperty('--lyra-col-width', `${width}px`);
        }
    });

    // Titles are meant to end in an ellipsis under HeaderWrap.Truncate: they do not widen the column.
    const fitTitles = !viewport.closest('.lyra-data-grid--header-truncate');
    const fitCells = eligible.some(Boolean);
    // MinWidth of a column without a Width: under table-layout: fixed a <col> has no minimum of its own,
    // so the share the layout leaves it is read and raised to that floor when it falls below (HeaderWrap
    // .Truncate included). A wider share is left alone; a declared Width wins.
    const minimums = cols.map(col => col.hasAttribute('data-lyra-width') ? 0 : resolvedMinimum(viewport, col));
    let changed = false;
    // The title shrinks inside the header's flex row and the row's other items take part of any width
    // added, and a widened column narrows the others: a few passes until nothing is cut. Under
    // HeaderWrap.Wrap the title wraps at its spaces, but its longest word does not: the sort button
    // around it shrinks below that word, which then runs under the icons, so the button is read too.
    // That floor holds over a width the host declared as well.
    for (let pass = 0; pass < 8; pass++) {
        const wanted = new Array(cols.length).fill(0);
        // Kept apart from what the content wants: a floor is not a fitted width, so it is never remembered
        // as one and goes with the MinWidth that set it.
        const floors = minimums.map((minimum, index) =>
            minimum > 0 && header.children[index].getBoundingClientRect().width < minimum - 0.5 ? Math.ceil(minimum) : 0);
        if (fitTitles) {
            [...header.children].forEach((cell, index) => {
                const overflow = Math.max(0, ...[...cell.querySelectorAll('.lyra-data-grid__header, .lyra-data-grid__sort, .lyra-data-grid__title')]
                    .map(element => element.scrollWidth - element.clientWidth));
                if (overflow > 0) {
                    wanted[index] = Math.ceil(cell.getBoundingClientRect().width + overflow);
                }
            });
        }

        if (fitCells) {
            const measure = cellMeasure();
            for (const cell of viewport.querySelectorAll('tbody td.lyra-data-grid__cell--text[data-lyra-col]')) {
                const index = indexes.get(cell.getAttribute('data-lyra-col'));
                if (index !== undefined && eligible[index]) {
                    const width = measure(cell);
                    if (width > 0) {
                        // One pixel more than the content, so a cell never loses its last fraction.
                        wanted[index] = Math.max(wanted[index], width + 1);
                    }
                }
            }
        }

        let grown = false;
        wanted.forEach((width, index) => {
            if (width > 0 || floors[index] > 0) {
                cols[index].style.setProperty('--lyra-col-width', `${Math.max(width, floors[index])}px`);
                if (width > 0 && eligible[index]) {
                    state.widths.set(cols[index].getAttribute('data-lyra-col'), width);
                }
                grown = true;
            }
        });
        if (!grown) {
            break;
        }

        changed = true;
    }

    markFill(cols, eligible);

    // Read once the widths are settled; a new column layout (the declared widths) asks for it again.
    if (changed || refresh) {
        reserveFittedWidths(viewport, header, cols, state);
    }
    return changed;
}

/**
 * The width a cell needs to show its whole content, or 0 when it already does. scrollWidth is a
 * rounded integer, so a cell cut by a fraction of a pixel (an ellipsis all the same) reads as whole:
 * the content is also measured as a range, which keeps its fractions, against the room the cell
 * leaves it. That room is the cell's width less its padding and borders, read once per column.
 */
function cellMeasure() {
    const range = document.createRange();
    const chromes = new Map();
    return cell => {
        const width = cell.getBoundingClientRect().width;
        if (width === 0 || !cell.hasChildNodes()) {
            return 0;
        }

        let chrome = chromes.get(cell.getAttribute('data-lyra-col'));
        if (chrome === undefined) {
            const computed = getComputedStyle(cell);
            chrome = ['paddingInlineStart', 'paddingInlineEnd', 'borderInlineStartWidth', 'borderInlineEndWidth']
                .reduce((sum, property) => sum + (parseFloat(computed[property]) || 0), 0);
            chromes.set(cell.getAttribute('data-lyra-col'), chrome);
        }

        range.selectNodeContents(cell);
        const content = range.getBoundingClientRect().width + chrome;
        const overflow = Math.max(cell.scrollWidth - cell.clientWidth, content - width);
        return overflow > 0.01 ? Math.ceil(width + overflow) : 0;
    };
}

const absoluteLength =/^[+-]?(\d+\.?\d*|\.\d+)(px|rem|em|ch|pt|vw)$/i;

/**
 * Under table-layout: fixed, a table wider than the sum of its column widths shares the rest out over
 * every column that has a width, the selection, detail and edit columns included, which then grow far
 * past their own width. A column without a width takes all of that rest instead. While a data column
 * still has none (a Truncate column, one whose cells are not measured), it does already; otherwise
 * the last column that fits its content is marked as the one that does (data-lyra-fill: the stylesheet
 * sets its width back to auto). Marked only when alone at auto, it never ends narrower than what it
 * fitted, which the table minimum holds (reserveFittedWidths). A grid whose columns all declare a
 * width keeps the plain sharing.
 */
function markFill(cols, eligible) {
    const unsized = cols.some(col => col.hasAttribute('data-lyra-col')
        && !col.hasAttribute('data-lyra-width')
        && !col.style.getPropertyValue('--lyra-col-width'));
    const fill = unsized ? -1 : eligible.lastIndexOf(true);
    cols.forEach((col, index) => col.toggleAttribute('data-lyra-fill', index === fill));
}

/** Content sizing shares the room out itself (content-sizing.js): no column fills it there. */
function clearFill(viewport) {
    for (const col of viewport.querySelectorAll('colgroup > col[data-lyra-fill]')) {
        col.removeAttribute('data-lyra-fill');
    }
}

/**
 * Keeps the table from getting narrower than its fitted columns need. .NET supplies the narrowest
 * width of a table whose columns carry a declared width, and none to a grid that declared nothing;
 * once a column fitted its content that is not enough either: the columns that kept no width (a
 * Truncate column, a templated one, one whose content is short) would be squeezed to nothing as the
 * fitted ones outgrew the viewport, instead of the viewport scrolling sideways. The sum is the
 * fitted widths, the control columns, and for every other column what it declared or the floor of an
 * auto column; the stylesheet takes the larger of it and .NET's. Nothing is set while no column is
 * fitted, so a grid that fits nothing keeps exactly its former minimum.
 */
function reserveFittedWidths(viewport, header, cols, state) {
    if (state.widths.size === 0) {
        viewport.style.removeProperty('--lyra-grid-fit-min');
        return;
    }

    const floor = lengthInPixels(viewport, 'var(--lyra-data-grid-column-min-width)');
    let total = 0;
    cols.forEach((col, index) => {
        const key = col.getAttribute('data-lyra-col');
        if (key === null) {
            total += header.children[index].getBoundingClientRect().width;
            return;
        }

        const declared = (col.getAttribute('data-lyra-width') ?? col.style.getPropertyValue('--lyra-col-min')).trim();
        total += state.widths.get(key) ?? (absoluteLength.test(declared) ? lengthInPixels(viewport, declared) : floor);
    });
    viewport.style.setProperty('--lyra-grid-fit-min', `${Math.ceil(total)}px`);
}

// A width that changed moves the columns after it, and with them the frozen offsets.
function fitAndAnchor(viewport) {
    // A grid that sizes to its content has its own sizing (content-sizing.js); this one is the default.
    if (isContentSizing(viewport)) {
        clearFill(viewport);
        sizeContent(viewport, () => anchorFrozen(viewport));
        return;
    }

    forgetContentSizing(viewport);
    if (fitColumns(viewport)) {
        anchorFrozen(viewport);
    }
}

function anchorFrozen(viewport) {
    if (viewport.querySelector('thead > tr.lyra-data-grid__header-row > .lyra-data-grid__column--frozen')) {
        applyFrozen(viewport);
    }
}

const contentFits = new Map();

/**
 * Keeps the columns sized to their content while the grid lives: a render that brings other rows (a
 * page, a sort, a filter, the window of a virtualized grid) or text, or that changes what sizes a
 * column, is followed by one pass in the next frame, however many mutations it made. The first pass
 * runs now. Nothing is attached to the rows themselves, so rows added by later renders need no
 * re-attachment.
 */
export function attachContentFit(viewport) {
    if (!(viewport instanceof HTMLElement)) {
        return;
    }

    detachContentFit(viewport);
    let frame = 0;
    const observer = new MutationObserver(() => {
        if (frame === 0) {
            frame = window.requestAnimationFrame(() => {
                frame = 0;
                if (viewport.isConnected) {
                    fitAndAnchor(viewport);
                }
            });
        }
    });
    observer.observe(viewport, {
        childList: true,
        characterData: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['data-lyra-width', 'data-lyra-truncate', 'data-lyra-grow', 'data-lyra-wrap', 'data-lyra-sizing']
    });
    contentFits.set(viewport, {
        dispose: () => {
            observer.disconnect();
            if (frame !== 0) {
                window.cancelAnimationFrame(frame);
            }
        }
    });

    watchHeaders(viewport);
    fitAndAnchor(viewport);
}

export function detachContentFit(viewport) {
    release(contentFits, viewport);
    forgetContentSizing(viewport);
}

const headerWatchers = new WeakMap();

/**
 * A title fitted once can be cut later: a larger text size or another density widens it, a narrower
 * screen narrows its column, without a new column layout. Watching the size of the titles and of the
 * sort buttons around them refits the columns whenever that happens.
 */
function watchHeaders(viewport) {
    if (typeof ResizeObserver !== 'function') {
        return;
    }
    let observer = headerWatchers.get(viewport);
    if (!observer) {
        let frame = 0;
        observer = new ResizeObserver(() => {
            if (!viewport.isConnected) {
                observer.disconnect();
                headerWatchers.delete(viewport);
                return;
            }
            if (frame === 0) {
                frame = window.requestAnimationFrame(() => {
                    frame = 0;
                    fitAndAnchor(viewport);
                });
            }
        });
        headerWatchers.set(viewport, observer);
    }
    // A new column layout can bring new title elements: watch the ones on the page now.
    observer.disconnect();
    viewport.querySelectorAll('thead :is(.lyra-data-grid__sort, .lyra-data-grid__title)').forEach(title => observer.observe(title));
}

/**
 * Sticky offset of every frozen cell: the width of the frozen header cells before it, the grid's
 * own control columns included. Measured from the header row and applied to every row, so it is
 * re-run after each render: a new page, a sort or a filter brings new cells the previous offsets
 * never reached.
 */
export function applyFrozen(viewport) {
    if (!(viewport instanceof HTMLElement)) {
        return;
    }

    const header = viewport.querySelector('thead > tr.lyra-data-grid__header-row');
    if (!header) {
        return;
    }

    followHorizontalScroll(viewport);
    for (const previous of viewport.querySelectorAll('.lyra-data-grid__column--frozen-last')) {
        previous.classList.remove('lyra-data-grid__column--frozen-last');
    }

    let offset = 0;
    let lastSelector = null;
    for (const cell of header.children) {
        if (!cell.classList.contains('lyra-data-grid__column--frozen')) {
            continue;
        }

        const key = cell.getAttribute('data-lyra-col');
        const control = cell.getAttribute('data-lyra-control');
        const selector = key !== null
            ? `[data-lyra-col="${CSS.escape(key)}"].lyra-data-grid__column--frozen`
            : `[data-lyra-control="${CSS.escape(control ?? '')}"].lyra-data-grid__column--frozen`;
        for (const target of viewport.querySelectorAll(selector)) {
            target.style.setProperty('--lyra-col-offset', `${offset}px`);
        }

        lastSelector = selector;
        offset += cell.getBoundingClientRect().width;
    }

    // The last frozen column draws the edge shadow while rows scroll under it.
    if (lastSelector !== null) {
        for (const target of viewport.querySelectorAll(lastSelector)) {
            target.classList.add('lyra-data-grid__column--frozen-last');
        }
    }

    placeFrozenToggle(viewport);
}

/**
 * Whether the viewport has left its horizontal start. Right-to-left content scrolls to negative
 * values, and a sub-pixel remainder after a zoom does not count as scrolled.
 */
function isScrolledSideways(scrollLeft) {
    return Math.abs(Number(scrollLeft) || 0) >= 1;
}

/**
 * Where the detach control of the frozen columns sits, relative to the grid root: on the trailing
 * edge of the frozen block, halfway down the header row. Pure arithmetic on measured boxes, so the
 * right-to-left mirror is one branch.
 */
function frozenTogglePosition(rootRect, viewportRect, borderStart, borderTop, frozenWidth, headerHeight, rtl) {
    const start = (rtl ? rootRect.right - viewportRect.right : viewportRect.left - rootRect.left) + borderStart + frozenWidth;
    const top = viewportRect.top - rootRect.top + borderTop + headerHeight / 2;
    return { start: Math.round(start), top: Math.round(top) };
}

/**
 * Places the detach control of the frozen columns, again through custom properties only. The
 * control lives outside the scrolled viewport, so it stays at the same spot whether the columns are
 * frozen or detached, and a second click lands on it.
 */
function placeFrozenToggle(viewport) {
    const root = viewport.closest('.lyra-data-grid');
    const toggle = root?.querySelector(':scope > .lyra-data-grid__frozen-toggle');
    const header = viewport.querySelector('thead > tr.lyra-data-grid__header-row');
    if (!toggle || !header) {
        return;
    }

    let frozenWidth = 0;
    for (const cell of header.children) {
        if (cell.classList.contains('lyra-data-grid__column--frozen')) {
            frozenWidth += cell.getBoundingClientRect().width;
        }
    }

    const viewportStyle = getComputedStyle(viewport);
    const rtl = viewportStyle.direction === 'rtl';
    const borderStart = Number.parseFloat(rtl ? viewportStyle.borderRightWidth : viewportStyle.borderLeftWidth) || 0;
    const position = frozenTogglePosition(
        root.getBoundingClientRect(),
        viewport.getBoundingClientRect(),
        borderStart,
        viewport.clientTop,
        frozenWidth,
        header.getBoundingClientRect().height,
        rtl);
    toggle.style.setProperty('--lyra-frozen-toggle-start', `${position.start}px`);
    toggle.style.setProperty('--lyra-frozen-toggle-top', `${position.top}px`);
}

const frozenScrollAttachments = new Map();

/**
 * Follows the horizontal scroll of a grid with frozen columns for the detach cycle documented in
 * docs/data-components.md. .NET owns the state; the script only reports the viewport leaving or
 * reaching its start, once per crossing, and keeps the control on the frozen edge meanwhile.
 * Returns whether the viewport is already scrolled sideways.
 */
export function attachFrozenScroll(viewport, reference) {
    if (!(viewport instanceof HTMLElement) || !reference) {
        return false;
    }

    detachFrozenScroll(viewport);

    let live = true;
    let frame = 0;
    let scrolled = isScrolledSideways(viewport.scrollLeft);
    const onScroll = () => {
        if (!viewport.isConnected) {
            detachFrozenScroll(viewport);
            return;
        }

        const now = isScrolledSideways(viewport.scrollLeft);
        if (now !== scrolled) {
            scrolled = now;
            notifyDotNet(() => live, reference, 'OnHorizontalScrollChangedAsync', now);
        }

        if (now && frame === 0) {
            frame = window.requestAnimationFrame(() => {
                frame = 0;
                placeFrozenToggle(viewport);
            });
        }
    };

    viewport.addEventListener('scroll', onScroll, { passive: true });
    placeFrozenToggle(viewport);
    frozenScrollAttachments.set(viewport, {
        dispose: () => {
            live = false;
            if (frame !== 0) {
                window.cancelAnimationFrame(frame);
            }

            viewport.removeEventListener('scroll', onScroll);
        }
    });

    return scrolled;
}

export function detachFrozenScroll(viewport) {
    release(frozenScrollAttachments, viewport);
}

const scrollFollowers = new WeakSet();

/**
 * Marks the viewport while its content is scrolled sideways, so frozen columns can show that the rest
 * of the row passes under them. One passive listener per viewport; it dies with the element.
 */
function followHorizontalScroll(viewport) {
    const update = () => viewport.classList.toggle('lyra-data-grid__viewport--scrolled-x', viewport.scrollLeft > 0);
    update();
    if (scrollFollowers.has(viewport)) {
        return;
    }

    scrollFollowers.add(viewport);
    viewport.addEventListener('scroll', update, { passive: true });
}
