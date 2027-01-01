// Visual (WYSIWYG) surface of LyraHtmlEditor.
//
// Blazor renders the surface empty and never diffs into it: this module owns its children. The
// browser's editing commands are used where they produce plain elements (b, i, u, lists, headings,
// links); alignment and text size are applied here as classes, because the commands that do them
// natively write a style attribute. HTML is inserted as nodes (insertHtmlAt), and a list asked again
// inside itself is undone by hand (unlist): insertHTML and that list command stage styled elements a
// strict style-src refuses. normalise() removes any style attribute the editing engine still leaves
// behind (a merge of two paragraphs can create one), so the strict CSP holds.
//
// Pasted and dropped content never reaches the document raw: it goes through .NET, where the same
// HtmlSanitizer allow-list as the value applies, and only the sanitised result is inserted. The
// history also lives in .NET, so Ctrl+Z undoes a command and a burst of typing alike.
//
// This entry module, the one the component imports (LyraModules.HtmlEditor), keeps the lifecycle,
// the events, the selection reports and every export .NET calls. The document model and its
// normalisation live in ./html-editor/model.js, the formatting commands in commands.js, the table
// editing in tables.js, the key combinations in shortcut.js, the text an extension proposes after the caret in suggestions.js and the
// passages a proofreader flags in proofreading.js; selection.js describes the selection to .NET.
import {
    editors, allowedClasses, normalise, caretOffset, placeCaret, joinInstead, insertHtmlAt, editorState, openSurface, cancelCharacterSearchEscape
} from './html-editor/model.js';
import { describe, apply, readClipboard } from './html-editor/commands.js';
import { startElement, describeSelection, describeNode } from './html-editor/selection.js';
import { startDrag, endDrag, placeDrop } from './html-editor/dragging.js';
import { moveBetweenCells } from './html-editor/tables.js';
import { combination } from './html-editor/shortcut.js';
import { requestSuggestion, clearSuggestion, acceptSuggestion } from './html-editor/suggestions.js';
import { circuitDown, notify } from './shared/notify.js';
import { announceEdit } from './shared/unsaved-input.js';
import { changeBetween, heldBack, onReaderActs, sendText, stopWaiting, typedSince, waitsForCircuit } from './shared/pending-input.js';
import { requestProofreading, proofreadAgain, clearProofreading, issueAt, replaceIssue, ignoreIssue } from './html-editor/proofreading.js';
// The toolbar held to a number of rows, and the package tooltips of its controls.
export { fitToolbar, unfit as unfitToolbar } from './html-editor/toolbar.js';
export { installPackageTooltips, uninstallPackageTooltips } from './lyra-tooltip.js';

const inputDelay = 250;
const selectionDelay = 120;
// The mounted surfaces by the key .NET gave at the mount: once Blazor took a surface out of the page, the reference
// .NET passes reads null here, and the key still finds what was typed in it.
const surfaces = new Map();

// The surface arrives from Blazor not editable and aria-busy (Blazor renders it before this module
// loads): it opens it only here, once its content and listeners are in place, so nothing typed before
// the mount can be overwritten by it. data-lyra-ready="true" is the public signal that it is ready;
// the next render of the component writes the same attributes.
export function mount(surface, dotnet, html, options, editable = true, key = null) {
    if (!surface || editors.has(surface)) {
        return;
    }

    const state = editorState(surface, dotnet);
    editors.set(surface, state);
    if (key) {
        surfaces.set(key, surface);
    }

    configure(surface, options);
    // nosemgrep - html is the value .NET sanitised with LyraHtmlSanitizer (Clean) before sending it; the surface is a contenteditable the sanitiser output is meant for.
    surface.innerHTML = html ?? '';
    normalise(surface);
    state.sent = surface.innerHTML;
    state.drawn = state.sent;
    listen(state, surface, 'focusin', () => prepareDocument());
    listen(state, surface, 'input', () => {
        schedule(state);
        requestSuggestion(state);
        requestProofreading(state);
    });
    listen(state, surface, 'mousedown', () => clearSuggestion(state));
    listen(state, surface, 'paste', event => paste(state, event));
    listen(state, surface, 'dragstart', () => startDrag(state));
    listen(state, surface, 'dragend', () => endDrag(state));
    listen(state, surface, 'drop', event => drop(state, event));
    listen(state, surface, 'keydown', event => keydown(state, event));
    listen(state, surface, 'beforeinput', event => beforeInput(state, event));
    listen(state, surface, 'focusout', () => leave(state));
    // Escape on a proposed text only dismisses it (keydown below), and sending would dismiss it first.
    state.stopActs = onReaderActs(event => {
        if (state.timer && !(event.key === 'Escape' && state.suggestion)) {
            send(state);
        }
    });
    // The search of the special characters sits beside the surface, in the same frame: Escape there gives the focus back.
    listen(state, surface.closest('.lyra-html-editor') ?? surface, 'keydown', event => cancelCharacterSearchEscape(event, () => restore(state)));

    listen(state, document, 'selectionchange', () => selectionChanged(state));
    listen(state, surface, 'click', event => activate(state, event));
    listen(state, surface, 'contextmenu', event => contextMenu(state, event));
    openSurface(surface, editable);
    requestProofreading(state, true);
}

export function configure(surface, options) {
    const rows = Number(options?.rows);
    if (surface && Number.isFinite(rows) && rows > 0) {
        surface.style.setProperty('--lyra-html-editor-rows', String(Math.min(Math.round(rows), 80)));
    }

    // The sanitiser policy of the host, mirrored so that tidying keeps what .NET would keep: the
    // classes it allows (null for any class), and spans that carry an allowed attribute.
    const state = editors.get(surface);
    if (state) {
        state.selection = options?.selection === true;
        state.policy = options?.policy === true;
        state.classes = !state.policy
            ? allowedClasses
            : Array.isArray(options?.classes) ? new Set(options.classes) : null;
        // What the extensions of the host added: their shortcuts (combination to position), the
        // selectors of their inline elements, and whether they have a context menu.
        state.shortcuts = new Map((Array.isArray(options?.shortcuts) ? options.shortcuts : []).map((keys, index) => [keys, index]));
        state.inline = Array.isArray(options?.inline) ? options.inline : [];
        state.menu = options?.menu === true;
        state.suggest = options?.suggest === true;
        // Whether an extension brings a proofreader: its passages are underlined, or the underlining goes.
        const proofread = options?.proofread === true;
        if (state.proofread !== proofread) {
            state.proofread = proofread;
            if (proofread) {
                requestProofreading(state, true);
            }
            else {
                clearProofreading(state);
            }
        }
    }
}

export function read(surface) {
    const state = editors.get(surface);
    if (!state) {
        return null;
    }

    const html = takeUnsent(state);
    if (html !== null) {
        announceEdit(surface);
    }

    return html;
}

// edited: the new value is the reader's doing (undo, redo, a command of the host), not a value the host chose.
// answered: the document the new value answers (a save, a correction), the value itself for an older one; null for another
// text. What the reader typed since stays, on its way to .NET already. An older text put back in the record took the last
// ones away: the surface is sent again, once the typing pauses.
export function setHtml(surface, html, edited = false, answered = null) {
    const state = editors.get(surface);
    if (!state) {
        return;
    }

    if (answered !== null) {
        tidy(surface);
        if (typedSince(state, surface.innerHTML, html, answered, surface.contains(document.activeElement))) {
            if (answered === html) {
                state.sent = null;
                schedule(state);
            }

            return;
        }
    }

    // What was typed over the former value goes up ahead of this answer: .NET drops it, with a warning in its log. A
    // text typed and taken back, for an answer, waits for its pause: .NET then hears what is on screen.
    const pending = answered !== null && Boolean(state.timer);
    if (!pending) {
        flushTyping(state);
    }

    window.clearTimeout(state.timer);
    state.timer = 0;
    const focused = surface.contains(document.activeElement);
    const offset = focused ? caretOffset(surface) : -1;
    const shown = surface.textContent;
    // nosemgrep - html is the value .NET sanitised with LyraHtmlSanitizer (Clean) before sending it.
    surface.innerHTML = html ?? '';
    normalise(surface);
    state.sent = surface.innerHTML;
    state.drawn = state.sent;
    if (pending) {
        state.sent = null;
        schedule(state);
    }

    state.range = null;
    if (offset >= 0) {
        placeCaret(surface, answered === null ? offset : changeBetween(shown, surface.textContent).move(offset));
    }

    if (edited) {
        announceEdit(surface);
    }

    report(state, true);
    requestProofreading(state, true);
}

export async function exec(surface, action, argument) {
    const state = editors.get(surface);
    if (!state) {
        return null;
    }

    // Paste reads the clipboard (the browser may ask the user first), then goes through the same
    // sanitiser in .NET as a paste typed with Ctrl+V. A refusal or an empty clipboard changes nothing.
    let clean = null;
    if (action === 'paste') {
        remember(state);
        const clipboard = await readClipboard();
        // While Blazor Server shows its connection as lost the sanitiser cannot be reached (the call would
        // never be answered, its failed send an uncaught rejection): nothing is pasted, as for a refusal.
        if (!clipboard || !editors.has(surface) || circuitDown()) {
            return null;
        }

        try {
            clean = await state.dotnet.invokeMethodAsync('SanitizePaste', clipboard.html, clipboard.text);
        } catch {
            // The circuit is gone or the editor already released: nobody is left to paste into.
            return null;
        }

        if (!clean || !editors.has(surface)) {
            return null;
        }
    }

    prepareDocument();
    const range = restore(state);
    if (clean !== null) {
        insertHtmlAt(surface, range, clean);
    }
    else {
        // Only cut and copy wait: for the clipboard, where the browser refuses its own command.
        await apply(surface, range, action, argument ?? '');
        if (!editors.has(surface)) {
            return null;
        }
    }

    return settle(state);
}

// Replaces the innermost element around the selection (or the one kept while a dialog was open)
// that matches the selector, with HTML .NET has already sanitised. Null when there is none.
export function replaceClosest(surface, selector, html) {
    const state = editors.get(surface);
    if (!state) {
        return null;
    }

    prepareDocument();
    const range = restore(state);
    let target = null;
    try {
        target = startElement(range)?.closest(selector);
    }
    catch {
        return null;
    }

    if (!target || target === surface || !surface.contains(target)) {
        return null;
    }

    replaceNode(target, html);
    return settle(state);
}

// Replaces, or removes with an empty HTML, the inline element the last click activated.
export function replaceActivated(surface, html) {
    const state = editors.get(surface);
    const target = state?.activated;
    if (!state || !target || !surface.contains(target)) {
        return null;
    }

    state.activated = null;
    surface.focus({ preventScroll: true });
    replaceNode(target, html);
    return settle(state);
}

// A correction of a proofreader replaces the passage the menu was opened on, reported as typing is.
export function proofreadReplace(surface, text) {
    const state = editors.get(surface);
    if (state && replaceIssue(state, text ?? '')) {
        surface.focus({ preventScroll: true });
        announceEdit(surface);
        schedule(state);
        requestProofreading(state, true);
    }
}

// "Ignore": the passage the menu was opened on is no longer underlined while its block keeps its text.
export function proofreadIgnore(surface) {
    const state = editors.get(surface);
    if (state) {
        ignoreIssue(state);
    }
}

// The proofreaders' word lists changed ("Ignore all", "Add to dictionary"): every block is checked again.
export function proofreadRecheck(surface) {
    const state = editors.get(surface);
    if (state) {
        state.menuIssue = null;
        proofreadAgain(state);
    }
}

// Puts back the selection the context menu opened on: closing the menu returns the focus to the
// surface, which may move the caret, and its command must act where the menu was asked for.
export function restoreMenuSelection(surface) {
    const state = editors.get(surface);
    const range = state?.menuRange;
    if (!state || !range || !surface.contains(range.commonAncestorContainer)) {
        return;
    }

    state.menuRange = null;
    surface.focus({ preventScroll: true });
    const selection = document.getSelection();
    selection.removeAllRanges();
    selection.addRange(range);
    state.range = range.cloneRange();
}

// Replaces the text of the inline element the last click activated, keeping the element itself.
export function setActivatedText(surface, text) {
    const state = editors.get(surface);
    const target = state?.activated;
    if (!state || !target || !surface.contains(target)) {
        return null;
    }

    target.textContent = text ?? '';
    return settle(state);
}

// The content before and after the caret (the start of the kept selection), each as balanced HTML:
// the ranges are cloned from the document, so an element the caret sits in is closed on one side and
// reopened on the other. Nothing changes in the surface.
export function aroundCaret(surface) {
    const state = editors.get(surface);
    if (!state) {
        return null;
    }

    remember(state);
    const caret = state.range && surface.contains(state.range.commonAncestorContainer) ? state.range : null;
    const serialize = fragment => {
        const holder = document.createElement('div');
        holder.appendChild(fragment);
        return holder.innerHTML;
    };
    const before = document.createRange();
    before.selectNodeContents(surface);
    const after = before.cloneRange();
    if (caret) {
        before.setEnd(caret.startContainer, caret.startOffset);
        after.setStart(caret.startContainer, caret.startOffset);
    } else {
        before.collapse(false);
        after.collapse(false);
    }

    return JSON.stringify({ before: serialize(before.cloneContents()), after: serialize(after.cloneContents()) });
}

// The text of the selection, or of the one kept while the focus was elsewhere (a dialog).
export function selectedText(surface) {
    const state = editors.get(surface);
    if (!state) {
        return '';
    }

    remember(state);
    return state.range && surface.contains(state.range.commonAncestorContainer) ? state.range.toString() : '';
}

// The new nodes take the place of the old one and the caret goes after them, so typing continues
// where the replaced element was.
function replaceNode(target, html) {
    const template = document.createElement('template');
    // nosemgrep - html comes from replaceClosest, which .NET sanitises (Clean) before calling; the template content is inert until inserted.
    template.innerHTML = html ?? '';
    const last = template.content.lastChild;
    target.replaceWith(template.content);
    const selection = document.getSelection();
    if (last && last.isConnected) {
        const after = document.createRange();
        after.setStartAfter(last);
        after.collapse(true);
        selection.removeAllRanges();
        selection.addRange(after);
    }
}

// The tail of every change made here rather than typed: tidied, reported as sent, selection kept.
// A command changed the document, often without an input event (the classes, the tables, the inserted
// nodes): the underlined passages are read again, or they would keep ranges the command detached.
function settle(state) {
    tidy(state.surface);
    window.clearTimeout(state.timer);
    state.timer = 0;
    // A command that changed nothing (copy) is no unsaved input.
    if (state.surface.innerHTML !== state.sent) {
        announceEdit(state.surface);
    }

    state.sent = state.surface.innerHTML;
    state.drawn = null;
    remember(state);
    report(state, true);
    requestProofreading(state, true);
    return state.sent;
}

// A click on an inline element of an extension: the innermost element matching one of their
// selectors is kept as the activated one and described to .NET, with its text.
function activate(state, event) {
    if (state.inline.length === 0 || !(event.target instanceof Element)) {
        return;
    }

    for (let node = event.target; node && node !== state.surface && state.surface.contains(node); node = node.parentElement) {
        const index = state.inline.findIndex(selector => matchesSafely(node, selector));
        if (index >= 0) {
            event.preventDefault();
            flush(state);
            state.activated = node;
            notify(state.dotnet, 'OnElementActivated', index, JSON.stringify(describeNode(node)), node.textContent ?? '');
            return;
        }
    }
}

// The extensions' menu replaces the browser's. From the keyboard (the context-menu key, Shift+F10)
// the event has no pointer position, so the menu opens at the caret.
function contextMenu(state, event) {
    // A flagged passage under the pointer opens the menu of its corrections, even without extension commands.
    const issue = issueAt(state, event);
    if (!state.menu && !issue) {
        return;
    }

    event.preventDefault();
    flush(state);
    // A right-click on an inline element selects it, so the menu's commands act on it: the caret
    // never enters an element that is not editable.
    const element = event.target instanceof Element ? inlineElementAt(state, event.target) : null;
    if (element) {
        const range = document.createRange();
        range.selectNode(element);
        const selection = document.getSelection();
        selection.removeAllRanges();
        selection.addRange(range);
    }

    remember(state);
    state.menuRange = state.range?.cloneRange() ?? null;
    let x = event.clientX;
    let y = event.clientY;
    if (!x && !y && state.range) {
        const box = state.range.getBoundingClientRect();
        x = box.left;
        y = box.bottom;
    }

    // The selection goes with the request, so the entries are enabled for where the menu opens
    // rather than for where the caret was a moment ago.
    notify(state.dotnet, 'OnContextMenu', x, y, describeSelection(state.surface), issue ? JSON.stringify(issue) : null);
}

// The innermost element from the target up that matches the selector of an inline element.
function inlineElementAt(state, target) {
    for (let node = target; node && node !== state.surface && state.surface.contains(node); node = node.parentElement) {
        if (state.inline.some(selector => matchesSafely(node, selector))) {
            return node;
        }
    }

    return null;
}

function matchesSafely(node, selector) {
    try {
        return node.matches(selector);
    }
    catch {
        return false;
    }
}

// Returns what was typed and not sent yet, or null: the component hands it to the bound value as it leaves.
export function dispose(surface, key = null) {
    const element = surface ?? surfaces.get(key);
    surfaces.delete(key);
    const state = editors.get(element);
    if (!state) {
        return null;
    }

    const pending = state.timer ? takeUnsent(state) : null;
    state.stopActs();
    stopWaiting(state);
    window.clearTimeout(state.selectionTimer);
    window.clearTimeout(state.suggestTimer);
    clearSuggestion(state);
    clearProofreading(state);
    for (const [target, type, handler] of state.listeners) {
        target.removeEventListener(type, handler);
    }

    editors.delete(element);
    return pending;
}

function listen(state, target, type, handler) {
    target.addEventListener(type, handler);
    state.listeners.push([target, type, handler]);
}

// Both settings are document-wide. They are set again on every focus because another editor on
// the page may have changed them: paragraphs rather than div elements on Enter, and elements
// rather than style attributes for the formatting commands.
function prepareDocument() {
    document.execCommand('defaultParagraphSeparator', false, 'p');
    document.execCommand('styleWithCSS', false, false);
}

function schedule(state) {
    window.clearTimeout(state.timer);
    state.timer = window.setTimeout(() => send(state), inputDelay);
}

// The document when it differs from the one last drawn or reported, marked as reported; otherwise null: the
// browser's own serialisation of the value must not come back as an edit the user never made.
function takeUnsent(state) {
    window.clearTimeout(state.timer);
    state.timer = 0;
    tidy(state.surface);
    const html = state.surface.innerHTML;
    if (html === state.sent) {
        return null;
    }

    state.sent = html;
    state.drawn = null;
    return html;
}

// The timer stays set, even once it ran, as long as the text is pending: a lost connection keeps it so.
function send(state) {
    if (waitsForCircuit(state, () => flush(state))) {
        return;
    }

    const html = takeUnsent(state);
    if (html !== null) {
        sendText(state, 'OnVisualInput', html, () => {
            state.sent = null;
            state.timer ||= heldBack;
            send(state);
        });
    }
}

function flush(state) {
    clearSuggestion(state);
    flushTyping(state);
}

function flushTyping(state) {
    if (state.timer) {
        send(state);
    }
}

// A lock takes the focus away as Blazor draws it, before its render has ended. Under WebAssembly a call made at that
// moment reaches .NET only once the lock is complete, too late to be taken: the text stays pending, and the lock reads it.
function leave(state) {
    if (state.surface.getAttribute('contenteditable') === 'false') {
        clearSuggestion(state);
        return;
    }

    flush(state);
}

async function paste(state, event) {
    const data = event.clipboardData;
    if (!data) {
        return;
    }

    event.preventDefault();
    await insertTransfer(state, data.getData('text/html'), data.getData('text/plain'));
}

async function drop(state, event) {
    const data = event.dataTransfer;
    if (!data) {
        return;
    }

    event.preventDefault();
    const html = data.getData('text/html');
    const text = data.getData('text/plain');
    if (!html && !text) {
        return;
    }

    // A drop inside the dragged selection changes nothing; a move removes its source once the sanitised
    // content is ready (a refused content leaves the source where it was).
    const source = placeDrop(state, event);
    if (source === false) {
        return;
    }

    await insertTransfer(state, html, text, source);
}

async function insertTransfer(state, html, text, source = null) {
    remember(state);
    // Unsanitised content is never inserted: with the sanitiser out of reach (connection lost), nothing is.
    if (circuitDown()) {
        return;
    }

    let clean = null;
    try {
        clean = await state.dotnet.invokeMethodAsync('SanitizePaste', html ?? '', text ?? '');
    } catch {
        // The circuit is gone or the editor already released: nobody is left to paste into.
        return;
    }

    if (!clean || !editors.has(state.surface)) {
        return;
    }

    prepareDocument();
    source?.deleteContents();
    const range = restore(state);
    insertHtmlAt(state.surface, range, clean);

    tidy(state.surface);
    announceEdit(state.surface);
    schedule(state);
    requestProofreading(state);
}

function keydown(state, event) {
    if (state.suggestion) {
        if (event.key === 'Tab' && !event.ctrlKey && !event.metaKey && !event.altKey && !event.shiftKey) {
            event.preventDefault();
            acceptSuggestion(state);
            announceEdit(state.surface);
            schedule(state);
            return;
        }

        const dismissed = clearSuggestion(state);
        if (dismissed && event.key === 'Escape') {
            event.preventDefault();
            return;
        }
    }

    const command = event.ctrlKey || event.metaKey;
    const key = event.key.toLowerCase();
    if (command && !event.altKey && (key === 'z' || key === 'y')) {
        event.preventDefault();
        flush(state);
        notify(state.dotnet, 'OnHistoryShortcut', key === 'y' || event.shiftKey);
        return;
    }

    if (command && !event.altKey && !event.shiftKey && key === 'k') {
        event.preventDefault();
        remember(state);
        notify(state.dotnet, 'OnLinkShortcut');
        return;
    }

    const shortcut = state.shortcuts.get(combination(event));
    if (shortcut !== undefined) {
        event.preventDefault();
        flush(state);
        remember(state);
        notify(state.dotnet, 'OnShortcut', shortcut);
        return;
    }

    if (event.key === 'Tab' && !command && !event.altKey && moveBetweenCells(state.surface, event.shiftKey)) {
        event.preventDefault();
    }
}

// The browser's own history knows nothing of the changes made by the history in .NET, so its entry
// points (the context menu, a touch gesture) are routed there too.
function beforeInput(state, event) {
    if (event.inputType === 'historyUndo' || event.inputType === 'historyRedo') {
        event.preventDefault();
        flush(state);
        notify(state.dotnet, 'OnHistoryShortcut', event.inputType === 'historyRedo');
        return;
    }

    if (joinInstead(state.surface, event)) {
        event.preventDefault();
        tidy(state.surface);
        announceEdit(state.surface);
        schedule(state);
    }
}

function selectionChanged(state) {
    if (remember(state)) {
        report(state, false);
    }
}

function remember(state) {
    const selection = document.getSelection();
    if (!selection || selection.rangeCount === 0) {
        return false;
    }

    const range = selection.getRangeAt(0);
    if (!state.surface.contains(range.commonAncestorContainer)) {
        return false;
    }

    state.range = range.cloneRange();
    return true;
}

// The live selection wins when it is inside the surface; the remembered one covers the moments the
// focus is elsewhere (the link field, a list of the toolbar), since selectionchange arrives late.
function restore(state) {
    const { surface } = state;
    remember(state);
    surface.focus({ preventScroll: true });
    const selection = document.getSelection();
    let range = state.range;
    if (!range || !surface.contains(range.commonAncestorContainer)) {
        range = document.createRange();
        range.selectNodeContents(surface);
        range.collapse(false);
    }

    selection.removeAllRanges();
    selection.addRange(range);
    return range;
}

function report(state, force) {
    scheduleSelection(state);
    const key = describe(state.surface);
    if (!force && key === state.key) {
        return;
    }

    state.key = key;
    notify(state.dotnet, 'OnVisualState', key);
}

// Where the selection is, for the host: sent only when the host listens, once the caret has been
// still for a moment, and only when the answer differs from the last one sent.
function scheduleSelection(state) {
    if (!state.selection) {
        return;
    }

    window.clearTimeout(state.selectionTimer);
    state.selectionTimer = window.setTimeout(() => sendSelection(state), selectionDelay);
}

function sendSelection(state) {
    state.selectionTimer = 0;
    if (!editors.has(state.surface)) {
        return;
    }

    const payload = describeSelection(state.surface);
    if (payload === null || payload === state.selectionKey) {
        return;
    }

    state.selectionKey = payload;
    notify(state.dotnet, 'OnSelectionChanged', payload);
}

// normalise() keeping the caret where it was, counted in characters, when it had to move a block.
function tidy(surface) {
    const owner = editors.get(surface);
    if (owner) {
        clearSuggestion(owner);
    }

    const offset = surface.contains(document.activeElement) ? caretOffset(surface) : -1;
    if (normalise(surface) && offset >= 0) {
        placeCaret(surface, offset);
    }
}
