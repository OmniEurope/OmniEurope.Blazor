// One delegated set of listeners for every tooltip on the page. A tooltip is a leaf that a grid can
// repeat hundreds of times, so attaching per instance would cost hundreds of interop calls and
// hundreds of listeners for a behaviour that only ever concerns the one under the pointer.
// The parts of a chart come through data-lyra-tip: no delay, and a short hold across the gaps between them.

import { placeFloating, fitAxis, viewportSize } from './shared/placement.js';

const GAP = 12;
const EDGE = 8;

// Where a tooltip of this size goes for a pointer at (x, y): centred on it and above it, below it when
// there is no room overhead (down to the given ceiling), and always inside the window.
const aroundPoint = (size, x, y, ceiling) => placeFloating({
    anchor: { left: x, right: x, top: y, bottom: y },
    size,
    side: 'top',
    align: 'center',
    gap: GAP,
    margin: EDGE,
    ceiling
});

let installed = false;
let tracked = null;
// The elements of the tracked tooltip whose native title is set aside while it is shown.
let held = [];

// A title inside the anchor (or on it) would make the browser draw its own box over the package
// tooltip. It is set aside while the tooltip is tracked and comes back with it, the way
// LyraTitleTooltips does it: a control the title alone named keeps that name as aria-label meanwhile,
// so assistive technology loses nothing. Run at every move, a title that arrived by a render is
// caught too.
const holdTitles = tooltip => {
    for (const element of [tooltip, ...tooltip.querySelectorAll('[title]')]) {
        if (element.hasAttribute('title')) {
            adoptTitle(element);
            if (!held.includes(element)) {
                held.push(element);
            }
        }
    }
};

const releaseTitles = () => {
    held.forEach(restoreTitle);
    held = [];
};

// The top a tooltip may reach: the window's, or the bottom of a sticky application header, which is
// drawn above the page and would cover the part of a tooltip placed under it. A tooltip inside that
// header is not covered by it and keeps the window's edge.
const ceilingFor = tooltip => {
    let ceiling = EDGE;
    for (const header of document.querySelectorAll('.lyra-header--sticky')) {
        if (!header.contains(tooltip)) {
            const bottom = header.getBoundingClientRect().bottom;
            if (bottom > 0) {
                ceiling = Math.max(ceiling, bottom + EDGE);
            }
        }
    }

    return ceiling;
};

// An unfolded long tooltip grows after it was placed: it is pushed back inside the window instead
// of spilling over its top or bottom edge.
const keepInside = content => {
    const tooltip = content.closest('.lyra-tooltip');
    if (!tooltip || tooltip !== tracked) {
        return;
    }

    const box = content.getBoundingClientRect();
    const y = Number.parseFloat(tooltip.style.getPropertyValue('--lyra-tooltip-y'));
    if (!Number.isFinite(y)) {
        return;
    }

    const ceiling = ceilingFor(tooltip);
    const shift = fitAxis(box.top, box.height, viewportSize().height, EDGE, ceiling) - box.top;
    if (shift !== 0) {
        tooltip.style.setProperty('--lyra-tooltip-y', `${y + shift}px`);
    }
};
const resizeObserver = typeof ResizeObserver === 'function'
    ? new ResizeObserver(entries => entries.forEach(entry => keepInside(entry.target)))
    : null;

// A placed tooltip is fixed to the window, so it does not follow its element: when the element moves
// under a still pointer (a dialog that grows and centres itself again as an error line appears, content
// loading above it), the browser sends no pointer event and the tooltip stayed behind, far from its
// element (client application acceptance review R-16). Each frame while it shows, the element's box is
// compared with the one it was placed against; moved by more than two pixels or gone, the tooltip closes.
const watchAnchor = (element, onMoved) => {
    const start = element.getBoundingClientRect();
    let frame = 0;
    const check = () => {
        if (!element.isConnected) {
            onMoved();
            return;
        }

        const now = element.getBoundingClientRect();
        if (Math.abs(now.left - start.left) > 2 || Math.abs(now.top - start.top) > 2) {
            onMoved();
            return;
        }

        frame = window.requestAnimationFrame(check);
    };
    frame = window.requestAnimationFrame(check);
    return () => window.cancelAnimationFrame(frame);
};

let unwatchTracked = null;

// A placed tooltip goes to the top layer (a manual popover), as a submenu does. Placed in a box that is the
// containing block of position: fixed (a popover panel with a backdrop filter or a shift, a frosted card),
// it was drawn off by that box's corner and clipped by its scrolling: the version tooltip of the
// application menu opened far to the side of the menu and gave the panel a horizontal scroll bar. The top
// layer is fixed to the window whatever the ancestors. A browser without popovers keeps it in place.
const lift = content => {
    // showPopover throws on an element that left the page or is already shown: neither is lifted.
    if (typeof content.showPopover !== 'function' || !content.isConnected || content.matches(':popover-open')) {
        return;
    }

    content.setAttribute('popover', 'manual');
    content.showPopover();
};

const drop = content => {
    if (!content.hasAttribute('popover')) {
        return;
    }

    if (content.isConnected && content.matches(':popover-open')) {
        content.hidePopover();
    }
    content.removeAttribute('popover');
};

const clear = () => {
    unwatchTracked?.();
    unwatchTracked = null;
    if (!tracked) {
        return;
    }

    releaseTitles();
    tracked.removeAttribute('data-lyra-tooltip-placed');
    tracked.removeAttribute('data-lyra-tooltip-below');
    tracked.style.removeProperty('--lyra-tooltip-x');
    tracked.style.removeProperty('--lyra-tooltip-y');
    tracked.style.removeProperty('--lyra-tooltip-arrow');
    const content = tracked.querySelector('.lyra-tooltip__content');
    if (content) {
        resizeObserver?.unobserve(content);
        drop(content);
    }
    tracked = null;
};

// The tooltip is measured before it is placed, so a long one can be kept inside the viewport rather
// than sliding off the right edge or under the top of the window. Reading the content while it is
// still hidden is fine: visibility, unlike display, leaves the box laid out.
const place = (tooltip, x, y) => {
    const content = tooltip.querySelector('.lyra-tooltip__content');
    if (!content) {
        return;
    }

    // Frozen, a tooltip already shown no longer moves: placing it again on each movement is exactly
    // what this mode refuses. During its appearance delay, it still follows the pointer, so that it
    // appears where the pointer settled and not where it entered.
    if (tracked === tooltip && tooltip.dataset.lyraTooltipTrack === 'pinned'
        && getComputedStyle(content).visibility === 'visible') {
        return;
    }

    if (tracked && tracked !== tooltip) {
        clear();
    }

    // The placement is kept in attributes the component never renders, not in its class: a render of the
    // component (a long tooltip unfolding) writes its class again and would drop it.
    tooltip.setAttribute('data-lyra-tooltip-placed', '');
    tracked = tooltip;
    lift(content);
    holdTitles(tooltip);
    resizeObserver?.observe(content);

    const box = content.getBoundingClientRect();
    const half = box.width / 2;
    // Above the pointer by default; flipped below it when there is no room left overhead.
    // Under a sticky header, overhead ends at its bottom edge.
    const placed = aroundPoint(box, x, y, ceilingFor(tooltip));
    const below = placed.side === 'bottom';
    const left = placed.left + half;

    tooltip.style.setProperty('--lyra-tooltip-x', `${left}px`);
    // The variable is the bottom edge of the box, whichever side of the pointer it is on.
    tooltip.style.setProperty('--lyra-tooltip-y', `${placed.top + box.height}px`);
    // The arrow keeps pointing at the pointer when the box is held inside the viewport, and turns
    // upward when the box is flipped below it.
    tooltip.style.setProperty('--lyra-tooltip-arrow', `${x - left + half}px`);
    tooltip.toggleAttribute('data-lyra-tooltip-below', below);
    // Placed again on every move: the box to compare with is the trigger's now.
    unwatchTracked?.();
    unwatchTracked = watchAnchor(tooltip.querySelector('.lyra-tooltip__trigger') ?? tooltip, letGo);
};

// Placed on its trigger, as the keyboard places it: centred over it, kept inside the window.
const anchorOn = tooltip => {
    const trigger = tooltip.querySelector('.lyra-tooltip__trigger') ?? tooltip;
    const box = trigger.getBoundingClientRect();
    place(tooltip, box.left + (box.width / 2), box.top);
};

// The script lets go of a tooltip whose coordinates no longer describe anything (its trigger moved, the
// page scrolled). One that the pointer or the focus still holds open stays open anyway, by the
// stylesheet alone, which centres it over its trigger with no bound: near an edge of the window, the start
// or the end of every line was cut off (client application request). Such a tooltip is placed again on
// its trigger, inside the window; the others close.
const letGo = () => {
    const tooltip = tracked;
    clear();
    if (tooltip?.isConnected && tooltip.matches(':hover, :focus-within')) {
        anchorOn(tooltip);
    }
};

// The tooltip an event over the page should place, or null. Outside every tooltip, the tracked one is
// cleared. Inside the box already placed of a long tooltip (only such a box takes the pointer, and holds
// its "Show more" action), the box holds still, so that action can be reached by the pointer or focused.
const tooltipToPlace = event => {
    const tooltip = event.target instanceof Element ? event.target.closest('.lyra-tooltip') : null;
    if (!tooltip) {
        clear();
        return null;
    }

    return tooltip === tracked && event.target.closest('.lyra-tooltip__content') ? null : tooltip;
};

const onPointerMove = event => {
    const tooltip = tooltipToPlace(event);
    if (tooltip) {
        place(tooltip, event.clientX, event.clientY);
    }
};

// Keyboard users get the same fixed placement, anchored on the trigger they just reached rather than
// on a pointer they are not using. Without this the tooltip would keep the stylesheet's anchored
// position while its neighbours moved to the pointer, which is the inconsistency this replaces.
const onFocusIn = event => {
    const tooltip = tooltipToPlace(event);
    if (tooltip) {
        anchorOn(tooltip);
    }
};

export function install() {
    if (installed) {
        return;
    }

    installed = true;
    // Capture: a trigger that stops the event on its own element must not strand a tooltip in the
    // tracked state, since nothing else would ever clear it.
    document.addEventListener('pointermove', onPointerMove, { capture: true, passive: true });
    document.addEventListener('focusin', onFocusIn, { capture: true, passive: true });
    document.addEventListener('focusout', event => {
        const next = event.relatedTarget instanceof Element ? event.relatedTarget.closest('.lyra-tooltip') : null;
        if (!next || next !== tracked) {
            clear();
        }
    }, { capture: true, passive: true });
    // A page that scrolls under a held pointer would leave the tooltip at coordinates that no longer
    // describe anything; it is let go (letGo), and placed again on its trigger if it stays open.
    // A pointer press on "Show more" must not move the focus into the tooltip: the focus would keep
    // it open (focus-within) after the pointer has left. The click still fires; the keyboard still
    // reaches the action with Tab.
    document.addEventListener('mousedown', event => {
        if (event.target instanceof Element && event.target.closest('.lyra-tooltip__more')) {
            event.preventDefault();
        }
    }, { capture: true });
    // Scrolling the unfolded text of a long tooltip is not a page scroll: that one stays open.
    document.addEventListener('scroll', event => {
        if (!(event.target instanceof Element && event.target.closest('.lyra-tooltip__content'))) {
            letGo();
        }
    }, { capture: true, passive: true });
}

// ---- title tooltips -----------------------------------------------------------------------------
// A host that opts in (LyraTitleTooltips) gets the package tooltip for every element carrying a title
// attribute, instead of the browser's own box, which cannot be styled. One floating element serves the
// whole page: it shows after a short delay at the pointer, never wider than 12rem, with a pointer
// (chevron) toward the cursor. The title moves to data-lyra-title only while the element is hovered or
// focused, so the native tooltip never shows, and comes back as soon as it is left: every title
// selector stays intact, and an element the title alone named keeps that name as aria-label meanwhile.
//
// The same box serves the package's own tips, whether or not the host replaced its title tooltips: the
// whole text of a text cut by its ellipsis (a data grid cell, a cell of a grid with a fixed row height, a
// column title, the summary of a grid's multiple-choice filter, the label or value of a fact tile row, the
// text line of a page header, the summary of a compact multi-select), only while it is cut (the element is
// narrower than its text), and the text of an element carrying data-lyra-tip (the toolbar of the HTML
// editor, with a command's description on its second line). A grid, an editor, a fact tile, a page header
// or a multi-select turns them on (installPackageTooltips). A cut text inside a control (a column title in
// its sort button, a multi-select summary) is read when the pointer is over it, and when the keyboard
// focuses the control. The text keeps its full content in the page for screen readers, and an element
// with a tip keeps its accessible name.

const TITLE_DELAY = 450;
// How many LyraTitleTooltips are placed: with the grids below, they share one set of listeners.
let titleInstalls = 0;
let titleBox = null;
let titleTarget = null;
let titleTimer = 0;
let titlePointer = { x: 0, y: 0 };
// How many grids and editors are on the page: cut cells and data-lyra-tip get the tooltip while one is.
let packageInstalls = 0;
const CUT_CELL = [
    '.lyra-data-grid__cell--text',
    '.lyra-data-grid tbody tr:not(.lyra-data-grid__spacer) > td',
    '.lyra-data-grid__title',
    '.lyra-data-grid__multi-text',
    '.lyra-fact-tile__label',
    '.lyra-fact-tile__value',
    '.lyra-page-header__trail-text',
    '.lyra-multi-select-compact__text'
].join(', ');

// A cell that holds controls (the actions of a row) is not a cut text: its controls say what they do. Nor is a cell
// whose content sits in an LyraTooltip: that tooltip speaks for it, and textContent would read both.
const CONTROL = 'button, input, select, textarea, [role="button"]';
const isCut = element => element.scrollWidth > element.clientWidth + 1 && element.querySelector(`${CONTROL}, .lyra-tooltip`) === null;

// The parts of a chart show their tip at once. A tip outlives the pointer leaving its part by CHART_HOLD, and
// so does the highlight of a bar or a slice (lyra-chart__part--held): going from one part to the next across
// the gap between them neither drops the highlight nor flickers. Leaving the chart altogether lets both go at once.
const CHART_TIP = '.lyra-chart [data-lyra-tip]';
const CHART_HOLD = 200;
// The dot of a point of a line: a tip opened on the line stays at the pointer until the pointer reaches it.
const CHART_MARK = '.lyra-chart__point-mark';
const CHART_PART = ':is(.lyra-chart__columns, .lyra-chart__bars) rect, :is(.lyra-chart__pie, .lyra-chart__donut) path';
const HELD_CLASS = 'lyra-chart__part--held';
let titleHold = 0;
let heldPart = null;
let heldTimer = 0;
// A finger has no hover: a touch (or a pen's tap) opens the tip of the element it presses once it lifts
// and keeps it until another tap, on that element again or elsewhere. tapOpened says the tip shown now came
// from a tap, so no pointer leaving ends it; tap is the press under way (the element it began on, and
// whether that element's tip was already open).
let tapOpened = false;
let tap = null;

const releasePart = () => {
    window.clearTimeout(heldTimer);
    heldTimer = 0;
    heldPart?.classList.remove(HELD_CLASS);
    heldPart = null;
};

const holdPart = target => {
    const part = target instanceof Element && !target.closest('.lyra-chart--no-highlight') ? target.closest(CHART_PART) : null;
    if (!part) {
        return;
    }

    if (part !== heldPart) {
        releasePart();
    }

    window.clearTimeout(heldTimer);
    heldTimer = 0;
    heldPart = part;
    part.classList.add(HELD_CLASS);
};

const leavesChart = event => {
    const chart = event.target instanceof Element ? event.target.closest('.lyra-chart') : null;
    return chart !== null && !(event.relatedTarget instanceof Node && chart.contains(event.relatedTarget));
};

const onPartOut = event => {
    // A finger lifting leaves everything at once, and so does a pen leaving the range of the screen after its
    // tap: the tip a tap opened stays (see onTapEnd).
    if (event.pointerType === 'touch' || (event.pointerType === 'pen' && tapOpened)) {
        return;
    }

    if (leavesChart(event)) {
        releasePart();
        if (titleTarget?.matches(CHART_TIP) && titleTarget !== document.activeElement) {
            hideTitle();
        }
    } else if (event.target === heldPart) {
        heldTimer = window.setTimeout(releasePart, CHART_HOLD);
    }
};

// Any other text cut by its ellipsis, in the package or in the host (a badge, a tile title, a tab label,
// most of them only at a phone width such as 375 px): the closest element, a few levels up at most, that
// ends its own text with an ellipsis and is cut. Read on pointerover only.
const ELLIPSIS_DEPTH = 4;
const endsWithEllipsis = element => getComputedStyle(element).textOverflow === 'ellipsis';
const ellipsisCut = target => {
    for (let element = target, depth = 0; element && depth < ELLIPSIS_DEPTH; element = element.parentElement, depth++) {
        if (isCut(element) && endsWithEllipsis(element)) {
            return element;
        }
    }

    return null;
};

// A chart point names itself with an SVG <title> child, which the browser shows as its own box. It is
// replaced like a title attribute: the node is set aside while the point is hovered or focused, and the
// same node goes back afterwards, so the renderer that owns it still finds it. The titles of the SVG
// ancestors (the chart's own name) are set aside with it, or the browser would show the nearest of them.
const svgTitleOf = element => element instanceof SVGElement
    ? [...element.children].find(child => child.localName === 'title') ?? null
    : null;

const svgTitled = target => {
    for (let element = target; element instanceof SVGElement; element = element.parentElement) {
        if (svgTitleOf(element) || element.lyraTitleNode) {
            return element;
        }
    }
    return null;
};

// What a pointer or the focus reaches: an element with a title once a host replaced title tooltips,
// else an element with a package tip, else a grid cell or a fact tile cell whose text is cut.
const tipTarget = target => {
    if (!(target instanceof Element)) {
        return null;
    }

    const part = packageInstalls > 0 ? target.closest(CHART_TIP) : null;
    if (part) {
        return part;
    }

    const titled = titleInstalls > 0 ? svgTitled(target) ?? target.closest('[title], [data-lyra-title]') : null;
    if (titled) {
        return titled;
    }

    if (packageInstalls > 0) {
        const tipped = target.closest('[data-lyra-tip]');
        if (tipped) {
            return tipped;
        }

        const cell = target.closest(CUT_CELL);
        if (cell && isCut(cell)) {
            return cell;
        }
    }

    return ellipsisCut(target);
};

const titleOf = element => element.getAttribute('title') || element.getAttribute('data-lyra-title')
    || element.getAttribute('data-lyra-tip')
    || (element.matches(CUT_CELL) || endsWithEllipsis(element) ? element.textContent.trim() : '');

// Whether the title is the only name of the element: no aria-label, no aria-labelledby, no label of a
// form field and no text of its own (an icon-only button named by its title alone).
const namedByTitleOnly = element => !element.hasAttribute('aria-label') && !element.hasAttribute('aria-labelledby')
    && !(element.labels?.length > 0) && element.textContent.trim() === '';

// While the title is away, a title that was the element's only name lends it to aria-label
// (data-lyra-title-named says so), so a focused icon-only button keeps its accessible name.
const adoptTitle = element => {
    const node = svgTitleOf(element);
    if (node) {
        const text = node.textContent.trim();
        if (!element.hasAttribute('aria-label') && !element.hasAttribute('aria-labelledby')) {
            element.setAttribute('aria-label', text);
            element.setAttribute('data-lyra-title-named', '');
        }
        element.setAttribute('data-lyra-title', text);
        const aside = [];
        for (let owner = element; owner instanceof SVGElement; owner = owner.parentElement) {
            const title = svgTitleOf(owner);
            if (title) {
                aside.push({ owner, title });
                title.remove();
            }
        }
        element.lyraTitleNode = aside;
        return;
    }
    const title = element.getAttribute('title');
    if (title) {
        if (namedByTitleOnly(element)) {
            element.setAttribute('aria-label', title);
            element.setAttribute('data-lyra-title-named', '');
        }
        element.setAttribute('data-lyra-title', title);
        element.removeAttribute('title');
    }
};

const restoreTitle = element => {
    const title = element?.getAttribute('data-lyra-title');
    if (element?.lyraTitleNode) {
        for (const { owner, title } of element.lyraTitleNode) {
            owner.prepend(title);
        }
        delete element.lyraTitleNode;
    } else if (title && !element.hasAttribute('title')) {
        element.setAttribute('title', title);
    }
    if (element?.hasAttribute('data-lyra-title-named')) {
        element.removeAttribute('aria-label');
        element.removeAttribute('data-lyra-title-named');
    }
    element?.removeAttribute('data-lyra-title');
};

let unwatchTitle = null;

const hideTitle = () => {
    if (tapOpened) {
        // The highlight a tap gave to a part goes with the tip it opened.
        releasePart();
        tapOpened = false;
    }

    unwatchTitle?.();
    unwatchTitle = null;
    window.clearTimeout(titleTimer);
    titleTimer = 0;
    window.clearTimeout(titleHold);
    titleHold = 0;
    restoreTitle(titleTarget);
    titleTarget = null;
    titleBox?.classList.remove('lyra-title-tooltip--visible');
};

// The box lives at the end of the body, outside any theme scope: it takes the font of the element it
// describes, so a themed page does not get the browser's default serif in its tooltips.
const showTitle = (text, x, y, source) => {
    if (!titleBox) {
        titleBox = document.createElement('div');
        titleBox.className = 'lyra-title-tooltip';
        titleBox.setAttribute('role', 'tooltip');
        document.body.appendChild(titleBox);
    }

    titleBox.textContent = text;
    titleBox.style.fontFamily = source ? getComputedStyle(source).fontFamily : '';
    titleBox.classList.remove('lyra-title-tooltip--below');
    const box = titleBox.getBoundingClientRect();
    const half = box.width / 2;
    const placed = aroundPoint(box, x, y, EDGE);
    const below = placed.side === 'bottom';
    const left = placed.left + half;
    const top = placed.top;
    titleBox.classList.toggle('lyra-title-tooltip--below', below);
    titleBox.style.setProperty('--lyra-title-tooltip-x', `${left}px`);
    titleBox.style.setProperty('--lyra-title-tooltip-y', `${top}px`);
    // The chevron points at the pointer even when the box was pushed back inside the window.
    titleBox.style.setProperty('--lyra-title-tooltip-arrow', `${x - left + half}px`);
    titleBox.classList.add('lyra-title-tooltip--visible');
    unwatchTitle?.();
    unwatchTitle = source ? watchAnchor(source, hideTitle) : null;
};

// The tip of a point, on the dot of that point rather than at the pointer.
const showAtMark = (element, mark) => {
    const box = mark.getBoundingClientRect();
    showTitle(titleOf(element), box.left + box.width / 2, box.top, element);
};

const onTitleOver = event => {
    titlePointer = { x: event.clientX, y: event.clientY };
    // A touch has nothing to hover: the tap opens the tip (onTapEnd), the over that comes with it does not.
    if (event.pointerType === 'touch') {
        return;
    }

    holdPart(event.target);
    const element = tipTarget(event.target);
    if (element) {
        window.clearTimeout(titleHold);
        titleHold = 0;
    }

    if (element === titleTarget) {
        if (element && event.target.matches(CHART_MARK)) {
            showAtMark(element, event.target);
        }

        return;
    }

    if (!element && titleTarget?.matches(CHART_TIP) && titleTarget !== document.activeElement) {
        titleHold ||= window.setTimeout(hideTitle, CHART_HOLD);
        return;
    }

    // A tooltip the focus opened stays while its element keeps the focus: the pointer reaching a place
    // without a title (often the page moving under a still pointer) gave the focused element its title
    // back and closed the tooltip of a keyboard user who never touched the mouse.
    if (!element && titleTarget && titleTarget === document.activeElement) {
        return;
    }

    hideTitle();
    if (!element || element.closest('.lyra-tooltip')) {
        return;
    }

    adoptTitle(element);
    const text = titleOf(element);
    if (!text) {
        return;
    }

    titleTarget = element;
    const show = () => {
        if (titleTarget === element && element.isConnected) {
            // The pointer last seen, unless it is not over the element (no move since the listeners
            // came, or the element moved under it): then the element itself is the anchor.
            const box = element.getBoundingClientRect();
            const over = titlePointer.x >= box.left && titlePointer.x <= box.right
                && titlePointer.y >= box.top && titlePointer.y <= box.bottom;
            showTitle(text, over ? titlePointer.x : box.left + box.width / 2, over ? titlePointer.y : box.top, element);
        }
    };

    if (element.matches(CHART_TIP) && event.target.matches(CHART_MARK)) {
        showAtMark(element, event.target);
    } else if (element.matches(CHART_TIP)) {
        show();
    } else {
        titleTimer = window.setTimeout(show, TITLE_DELAY);
    }
};

const onTitleMove = event => {
    titlePointer = { x: event.clientX, y: event.clientY };
};

// The cut text a focused control holds (a column title in its sort button, a multi-select summary): the
// focus lands on the control, never on the text inside it.
const cutWithin = target => {
    if (packageInstalls === 0 || !(target instanceof Element)) {
        return null;
    }

    return [...target.querySelectorAll(CUT_CELL)].find(isCut) ?? null;
};

const onTitleFocus = event => {
    const element = tipTarget(event.target) ?? cutWithin(event.target);
    // The focus a tap gives (to the element it opened the tip of, or to the scrollable box around it) is no
    // change of mind: only the keyboard's focus replaces the tip of a tap.
    if (tapOpened && !(event.target instanceof Element && event.target.matches(':focus-visible'))) {
        return;
    }

    hideTitle();
    if (!element || !event.target.matches(':focus-visible')) {
        return;
    }

    adoptTitle(element);
    const text = titleOf(element);
    if (!text) {
        return;
    }

    titleTarget = element;
    const box = element.getBoundingClientRect();
    showTitle(text, box.left + box.width / 2, box.top, element);
};

// A scroll closes a tooltip the pointer opened, which no longer sits under the pointer. One the focus
// opened follows its element instead: Tab scrolls the page to show the element it reaches, and that
// scroll closed the tooltip it had just opened and gave the element its title back.
const onTitleScroll = () => {
    if (titleTarget && titleTarget === document.activeElement && titleTarget.isConnected) {
        const box = titleTarget.getBoundingClientRect();
        showTitle(titleOf(titleTarget), box.left + box.width / 2, box.top, titleTarget);
        return;
    }

    hideTitle();
};

// What a tap activates: a control, a link or a tab, or the text cut inside one of them (a label in a button).
const TAP_TARGET = `${CONTROL}, a[href], area[href], [role="link"], [role="tab"]`;

// What a tap opens: a tip target of the page, other than what the tap activates (a control, a link, a tab,
// or what they hold) and other than a tip that an LyraTooltip around it already gives.
const tappedTip = target => {
    const element = tipTarget(target);
    return element !== null && element.closest(TAP_TARGET) === null && !element.closest('.lyra-tooltip') ? element : null;
};

const isTap = event => event.pointerType === 'touch' || event.pointerType === 'pen';

// A mouse press closes the tip, as before. A tap that lands on the element whose tip is open keeps it (it
// closes or stays when the finger lifts); a tap anywhere else closes it at once.
const onTitleDown = event => {
    if (!isTap(event)) {
        hideTitle();
        return;
    }

    const element = tappedTip(event.target);
    tap = { element, wasOpen: element !== null && element === titleTarget };
    if (!tap.wasOpen) {
        hideTitle();
    }
};

// The tap completes when the finger lifts (a scroll or a pinch ends in pointercancel, which opens nothing).
const onTapEnd = event => {
    const pressed = tap;
    tap = null;
    if (!pressed?.element || !isTap(event)) {
        return;
    }

    const { element, wasOpen } = pressed;
    if (wasOpen) {
        // A second tap closes the tip a tap opened; one the pen's hover opened is kept until the next tap.
        if (tapOpened) {
            hideTitle();
        } else {
            tapOpened = true;
        }

        return;
    }

    adoptTitle(element);
    const text = titleOf(element);
    if (!text) {
        return;
    }

    titleTarget = element;
    tapOpened = true;
    holdPart(event.target);
    if (element.matches(CHART_TIP) && event.target.matches(CHART_MARK)) {
        showAtMark(element, event.target);
    } else {
        showTitle(text, event.clientX, event.clientY, element);
    }
};

const onTapCancel = () => {
    tap = null;
};

// The focus leaving: a tap on a place that takes no focus blurs what had it, which is no more a change of mind
// than the focus a tap gives; the keyboard moving the focus to another element is.
const onTitleBlur = event => {
    if (tapOpened && event.relatedTarget === null) {
        return;
    }

    hideTitle();
};

const onTitleKey = event => {
    if (event.key === 'Escape') {
        hideTitle();
    }
};

const listen = add => {
    const method = add ? 'addEventListener' : 'removeEventListener';
    document[method]('pointerover', onTitleOver, { capture: true, passive: true });
    document[method]('pointerout', onPartOut, { capture: true, passive: true });
    document[method]('pointermove', onTitleMove, { capture: true, passive: true });
    document[method]('pointerdown', onTitleDown, { capture: true, passive: true });
    document[method]('pointerup', onTapEnd, { capture: true, passive: true });
    document[method]('pointercancel', onTapCancel, { capture: true, passive: true });
    document[method]('focusin', onTitleFocus, { capture: true, passive: true });
    document[method]('focusout', onTitleBlur, { capture: true, passive: true });
    document[method]('scroll', onTitleScroll, { capture: true, passive: true });
    document[method]('keydown', onTitleKey, { capture: true });
};

// The first user (a title host or a grid) installs the listeners.
const acquire = () => {
    if (titleInstalls + packageInstalls === 1) {
        listen(true);
    }
};

// The last one removes them, gives the hovered element its title back and removes the floating box, so
// the browser's tooltips return; while another remains, only the tooltip shown now is closed.
const release = () => {
    hideTitle();
    if (titleInstalls + packageInstalls === 0) {
        releasePart();
        listen(false);
        titleBox?.remove();
        titleBox = null;
    }
};

export function installTitleTooltips() {
    titleInstalls++;
    acquire();
}

// Called by each LyraTitleTooltips that goes away.
export function uninstallTitleTooltips() {
    if (titleInstalls === 0) {
        return;
    }

    titleInstalls--;
    release();
}

// Called by each data grid and HTML editor placed on the page, then when it goes away.
export function installPackageTooltips() {
    packageInstalls++;
    acquire();
}

export function uninstallPackageTooltips() {
    if (packageInstalls === 0) {
        return;
    }

    packageInstalls--;
    release();
}
