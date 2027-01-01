import { changeBetween, onReaderActs, stopWaiting, typedSince, waitsForCircuit, watchLoss } from './shared/pending-input.js';

// LyraSkipLink: moves the focus to its target, the element of that id or else the first main landmark,
// which takes tabindex -1 when it could not take the focus. Returns false when there is no target.
export function focusSkipTarget(id) {
    const target = (id && document.getElementById(id)) || document.querySelector('main');
    if (!target) {
        return false;
    }

    if (target.tabIndex < 0 && !target.hasAttribute('tabindex')) {
        target.setAttribute('tabindex', '-1');
    }
    target.focus();
    return document.activeElement === target;
}

// LyraWizard: the body of the step just shown takes the focus. The call comes a round trip after the step shows: a
// reader who is already typing in one of its fields (slow connection) keeps the field.
export function focusWizardBody(body) {
    const active = document.activeElement;
    if (!(body instanceof HTMLElement)
        || (body.contains(active) && (active.isContentEditable || active.matches('input, textarea, select')))) {
        return;
    }

    body.focus({ preventScroll: true });
}

export function focusFirstInvalid(root) {
    const invalid = root?.querySelector?.('[aria-invalid="true"], .invalid');
    if (invalid instanceof HTMLElement) {
        invalid.focus({ preventScroll: true });
        const reducedMotion = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true;
        invalid.scrollIntoView({ block: 'center', behavior: reducedMotion ? 'auto' : 'smooth' });
    }
}

export function wrapTextSelection(element, prefix, suffix) {
    if (!(element instanceof HTMLTextAreaElement)) {
        throw new TypeError('A textarea is required.');
    }

    const start = element.selectionStart ?? 0;
    const end = element.selectionEnd ?? start;
    const selected = element.value.slice(start, end);
    return {
        value: `${element.value.slice(0, start)}${prefix}${selected}${suffix}${element.value.slice(end)}`,
        selectionStart: start + prefix.length,
        selectionEnd: start + prefix.length + selected.length
    };
}

// The text area of the source face of LyraHtmlEditor. A paste or an automated write of several lines raises one
// input event per line, each carrying the text so far, and every event crossing to .NET serialises the whole text
// (minutes for a few hundred kilobytes, the page frozen meanwhile). The page script no longer sees the input events
// of the text area one by one: one input event, with the final text, is raised once quietMs went by without another.
// takeHeldInput hands that text over at once when .NET needs it before then (a command, a switch of face, the removal
// of the editor). The key names a text area holding a text once Blazor took it out of the page, where the reference
// .NET passes reads null.
const heldInputs = new WeakMap();
const heldByKey = new Map();
// How long a released text may still be lost in a connection already dead: Blazor Server gives up a silent connection
// after 30 seconds, and nothing tells the page that .NET handled an input event.
const lossDelay = 35_000;

export function holdInputBursts(element, quietMs, key = null) {
    if (!(element instanceof HTMLTextAreaElement) || heldInputs.has(element)) {
        return;
    }

    const state = { held: false, releasing: false, timer: 0, lossTimer: 0, raised: null, typed: null, drawn: null, lost: false, hold: null, letGo: null, release: null, follow: null };
    // The held text reaches the page at once, in the order of the events, before whatever the reader does next is
    // handled: leaving the text area, or an act of onReaderActs (a press anywhere, such as a host Save button, which
    // some browsers do not even focus, a shortcut, Escape). Its input event is dispatched
    // synchronously, so the page handles it before that act. Out of the page nobody would hear that event: the text
    // stays held for takeHeldInput. While the connection is lost Blazor could not send it: it stays held until it is back.
    const release = () => {
        state.follow();
        if (!state.held || element.isConnected === false || waitsForCircuit(state, release)) {
            return;
        }

        state.letGo();
        state.drawn = null;
        state.releasing = true;
        element.dispatchEvent(new Event('input', { bubbles: true }));
        state.releasing = false;
        // Blazor drops without a word an event that reaches .NET once the editor is removed there: the text is kept for
        // takeHeldInput, and .NET knows whether it already has it.
        state.raised = element.value;
        if (key) {
            heldByKey.set(key, element);
        }

        const stop = watchLoss(state, () => {
            if (element.isConnected !== false) {
                state.hold();
                release();
            }
        });
        state.lossTimer = setTimeout(() => {
            stop();
            state.raised = null;
            heldByKey.delete(key);
        }, lossDelay);
    };
    state.hold = () => {
        if (!state.held) {
            state.held = true;
            state.stopActs = onReaderActs(release);
            if (key) {
                heldByKey.set(key, element);
            }
        }
    };
    state.letGo = () => {
        clearTimeout(state.timer);
        clearTimeout(state.lossTimer);
        state.held = false;
        state.raised = null;
        state.stopActs?.();
        stopWaiting(state);
        heldByKey.delete(key);
    };
    state.release = release;
    // Blazor writes another text in the text area without a word: found there before the next key, it tells that what was
    // typed before belongs to the former one.
    state.follow = () => {
        if (state.typed !== null && element.value !== state.typed) {
            state.lost ||= state.held;
            state.letGo();
            state.typed = null;
        }
    };
    heldInputs.set(element, state);
    element.addEventListener('beforeinput', state.follow, true);
    element.addEventListener('input', event => {
        if (state.releasing) {
            return;
        }

        event.stopPropagation();
        state.typed = element.value;
        state.hold();
        clearTimeout(state.timer);
        state.timer = setTimeout(release, quietMs);
    }, true);
    element.addEventListener('blur', release, true);
}

// The text a burst of input left held, or the last one raised, which may not have reached .NET; null when there is none.
// The page never sees the event of a held text.
export function takeHeldInput(element, key = null) {
    const area = element ?? heldByKey.get(key);
    const state = heldInputs.get(area);
    state?.follow();
    if (!state || (!state.held && state.raised === null)) {
        return null;
    }

    const text = state.held ? area.value : state.raised;
    state.letGo();
    return text;
}

// The page showed another text: what was typed over the former one is forgotten, what was typed on the new one stays. Returns
// whether the reader had typed something that never left.
export function dropFormerInput(element) {
    const state = heldInputs.get(element);
    state?.follow();
    const lost = state?.lost === true;
    if (state) {
        state.lost = false;
    }

    return lost;
}

// The page answers a text the reader typed (a save, a correction) with another one: answered is that text, or the new one
// itself for an older text. What the reader typed since stays, on its way to .NET already. An older text put back in the record
// took the last ones away: what is on screen is raised again, once the typing pauses.
export function answerInput(element, text, answered, quietMs) {
    const state = heldInputs.get(element);
    if (!state) {
        return;
    }

    if (typedSince(state, element.value, asShown(text), asShown(answered), element === document.activeElement)) {
        if (answered === text) {
            state.hold();
            clearTimeout(state.timer);
            state.timer = setTimeout(state.release, quietMs);
        }

        return;
    }

    const change = changeBetween(element.value, asShown(text));
    const [anchor, caret] = [change.move(element.selectionStart), change.move(element.selectionEnd)];
    element.setRangeText(change.text, change.start, change.end);
    // The browser would select what was written around the caret: the next letter would take its place.
    element.setSelectionRange(anchor, caret);
    state.typed = element.value;
    // Raised as typed, so that Blazor knows what the text area holds; .NET finds the value it gave.
    state.hold();
    state.release();
    state.drawn = element.value;
}

// A text area writes every end of line as a line feed.
function asShown(text) {
    return text.replace(/\r\n?/g, '\n');
}

// The source face of LyraHtmlEditor announces what the toolbar, undo and redo write in its text area.
export { announceEdit } from './shared/unsaved-input.js';

export function restoreTextSelection(element, start, end) {
    if (!(element instanceof HTMLTextAreaElement)) {
        throw new TypeError('A textarea is required.');
    }

    element.focus({ preventScroll: true });
    element.setSelectionRange(start, end);
}

export function setDocumentMetadata(language, title) {
    document.documentElement.lang = language;
    document.title = title;
}

// The back action of a page header or a not-found state that names no destination: one step back in
// the history, exactly what the browser's own back button does.
export function historyBack() {
    window.history.back();
}

// Puts a text on the clipboard. The asynchronous clipboard API needs a secure context and the
// clipboard-write permission; when it is missing or refuses, a hidden text area and the copy command
// take over, the way a user would select and copy. True only when one of the two succeeded.
export async function copyText(text) {
    const value = typeof text === 'string' ? text : '';
    if (navigator.clipboard?.writeText && window.isSecureContext) {
        try {
            await navigator.clipboard.writeText(value);
            return true;
        } catch (error) {
            // Refused (no focus, no permission): fall back to the selection below.
            console.debug('[LyraEuropa] clipboard write refused, copying through the selection:', error);
        }
    }

    const area = document.createElement('textarea');
    area.value = value;
    area.setAttribute('readonly', '');
    area.className = 'lyra-visually-hidden';
    const previous = document.activeElement;
    document.body.appendChild(area);
    try {
        area.select();
        return document.execCommand('copy');
    } catch {
        return false;
    } finally {
        area.remove();
        if (previous instanceof HTMLElement) {
            previous.focus({ preventScroll: true });
        }
    }
}

// The boot splash of the page (see lyra-boot.js), faded out then removed once the application has
// rendered. It lives outside the element Blazor renders into, so removing it never disturbs Blazor.
// Returns whether there was a splash to remove.
export function hideBootSplash(id) {
    const splash = document.getElementById(id);
    if (!splash || splash.classList.contains('lyra-boot-splash--leaving')) {
        return false;
    }

    // The boot copy lyra-boot.js laid from the package's preference cache leaves with the splash.
    globalThis.LyraBoot?.settleTheme?.();
    const remove = () => splash.remove();
    const reducedMotion = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true;
    if (reducedMotion) {
        remove();
        return true;
    }

    splash.classList.add('lyra-boot-splash--leaving');
    splash.addEventListener('transitionend', remove, { once: true });
    // A transition that never ends (a hidden tab, a stylesheet without it) must not keep the splash.
    window.setTimeout(remove, 600);
    return true;
}

// LyraMain.AutoHideScrollbar: marks the scroll container while it moves, and for a short while after, so the
// stylesheet shows its scrollbar only then.
const scrollWatchers = new WeakMap();

export function watchScrolling(element, className) {
    if (!element || scrollWatchers.has(element)) {
        return;
    }

    let timer = 0;
    const onScroll = () => {
        element.classList.add(className);
        clearTimeout(timer);
        timer = setTimeout(() => element.classList.remove(className), 900);
    };
    element.addEventListener('scroll', onScroll, { passive: true });
    scrollWatchers.set(element, () => {
        clearTimeout(timer);
        element.removeEventListener('scroll', onScroll);
        element.classList.remove(className);
    });
}

export function unwatchScrolling(element) {
    const stop = element && scrollWatchers.get(element);
    if (stop) {
        stop();
        scrollWatchers.delete(element);
    }
}

// LyraWizard.BodyHeight: the height of the body of the steps, written as the custom property the
// stylesheet reads (.lyra-wizard__body), through the CSSOM rather than a style attribute, which a
// strict CSP refuses. No value gives the stylesheet height back.
export function applyWizardBodyHeight(body, height) {
    if (!(body instanceof HTMLElement)) {
        return;
    }

    if (typeof height === 'string' && height.trim().length > 0) {
        body.style.setProperty('--lyra-wizard-body-height', height.trim());
    } else {
        body.style.removeProperty('--lyra-wizard-body-height');
    }
}

// LyraChart.MaxHeight: the ceiling of the drawing, written as the custom property the stylesheet reads
// (.lyra-chart__svg), through the CSSOM rather than a style attribute, which a strict CSP refuses. No
// value gives the stylesheet ceiling back.
export function applyChartMaxHeight(figure, maxHeight) {
    if (!(figure instanceof HTMLElement)) {
        return;
    }

    if (typeof maxHeight === 'string' && maxHeight.trim().length > 0) {
        figure.style.setProperty('--lyra-chart-max-height', maxHeight.trim());
    } else {
        figure.style.removeProperty('--lyra-chart-max-height');
    }
}

// LyraTileGrid (MinColumnWidth and UniformSize): the two things the stylesheet cannot do for a grid of tiles.
// - MinColumnWidth: the narrowest column of this grid, written as the custom property the stylesheet reads
//   (--lyra-tile-min, which a UniformSize grid otherwise takes from the token --lyra-tile-min-width), through
//   the CSSOM rather than a style attribute, which a strict CSP refuses. No value removes it.
// - watchColumns: a double tile may span two columns only while the grid has two, else the span would open an
//   implicit one, so a grid whose columns follow its own width and that holds a double tile is watched and
//   marked lyra-tile-grid--multi-column while it has two tracks or more; the stylesheet lets the double tile
//   span only then. False stops the watch and removes the mark.
// Calling again with the same values measures again, which a new class attribute (it drops the mark) or a new
// number of columns needs: neither resizes the grid.
const tileGridWatchers = new WeakMap();

// The implicit tracks of a tile grid are 0 wide, so the tracks that are not are the explicit ones.
function markColumns(grid) {
    const widths = getComputedStyle(grid).gridTemplateColumns.split(/\s+/).map(parseFloat);
    grid.classList.toggle('lyra-tile-grid--multi-column', widths.filter(width => width > 0).length > 1);
}

export function applyTileGrid(grid, minWidth, watchColumns) {
    if (!(grid instanceof HTMLElement)) {
        return;
    }

    if (typeof minWidth === 'string' && minWidth.trim().length > 0) {
        grid.style.setProperty('--lyra-tile-min', minWidth.trim());
    } else {
        grid.style.removeProperty('--lyra-tile-min');
    }

    if (watchColumns !== true) {
        tileGridWatchers.get(grid)?.disconnect();
        tileGridWatchers.delete(grid);
        grid.classList.remove('lyra-tile-grid--multi-column');
        return;
    }

    if (!tileGridWatchers.has(grid) && typeof ResizeObserver === 'function') {
        const observer = new ResizeObserver(() => markColumns(grid));
        observer.observe(grid);
        tileGridWatchers.set(grid, observer);
    }

    markColumns(grid);
}
