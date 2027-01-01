// Monaco side of LyraCodeEditor.
//
// Monaco is not shipped in the package: its editor alone weighs several times the package budget,
// and it cannot run under the strict policy the rest of the package keeps, since it writes style
// elements at run time and starts web workers. The host serves the "min/vs" folder of the
// monaco-editor package itself and passes its address; this module loads it once, with Monaco's own
// AMD loader, from that address and from nowhere else. When it cannot be loaded, the component keeps
// its plain textarea, which works everywhere.
//
// Events of the editor reach .NET through the package's notify: a call that a lost circuit or a
// released component rejects is dropped, nothing is left unhandled.
import { notify } from './shared/notify.js';
import { announceEdit } from './shared/unsaved-input.js';
import { changeBetween, heldBack, onReaderActs, sendText, stopWaiting, typedSince, waitsForCircuit } from './shared/pending-input.js';

const editors = new WeakMap();
// The hosts of the mounted editors by the key .NET gave at the mount: once Blazor took a host out of the page, the
// reference .NET passes reads null here, and the key still finds what was typed in it.
const hosts = new Map();
const statesByModel = new WeakMap();
const linkTargets = new Map();
const languagesWithLinks = new Set();
const monacoLocales = new Set(['de', 'es', 'fr', 'it', 'ja', 'ko', 'ru', 'zh-cn', 'zh-tw']);
const changeDelay = 150;
let loading = null;
let linkCounter = 0;
let openerRegistered = false;

export function setHeight(root, height) {
    if (!root) {
        return;
    }

    if (height) {
        root.style.setProperty('--lyra-code-editor-height', height);
    }
    else {
        root.style.removeProperty('--lyra-code-editor-height');
    }
}

export function load(basePath, culture, timeout) {
    if (window.monaco?.editor) {
        return Promise.resolve(true);
    }

    if (loading) {
        return loading;
    }

    const resolved = new URL(String(basePath).replace(/\/+$/, ''), document.baseURI);
    const page = new URL(document.baseURI);
    // Behind the check of the component: a location that leaves the origin of the page is never loaded.
    if (resolved.protocol !== page.protocol || resolved.host !== page.host) {
        return Promise.resolve(false);
    }

    const base = resolved.href;
    const locale = monacoLocale(culture);
    loading = new Promise(resolve => {
        const timer = window.setTimeout(() => resolve(false), timeout > 0 ? timeout : 30000);
        const finish = succeeded => {
            window.clearTimeout(timer);
            resolve(succeeded);
        };
        // Workers are started straight from the served file rather than through the blob: wrapper
        // Monaco uses by default, so worker-src 'self' is enough. A host's own setting wins.
        window.MonacoEnvironment ??= { getWorkerUrl: () => `${base}/base/worker/workerMain.js` };
        const start = () => {
            const configuration = { paths: { vs: base } };
            if (locale) {
                configuration['vs/nls'] = { availableLanguages: { '*': locale } };
            }

            window.require.config(configuration);
            window.require(['vs/editor/editor.main'], () => finish(Boolean(window.monaco?.editor)), () => finish(false));
        };

        if (typeof window.require?.config === 'function') {
            start();
            return;
        }

        const script = document.createElement('script');
        script.src = `${base}/loader.js`;
        script.addEventListener('load', start);
        script.addEventListener('error', () => finish(false));
        document.head.appendChild(script);
    });

    // A failed attempt is not remembered: the files may be deployed, or the network back, by the
    // time the next editor asks.
    loading.then(succeeded => {
        if (!succeeded) {
            loading = null;
        }
    });
    return loading;
}

// The editor options the component may change after the mount, from its parameters.
function editableOptions(options) {
    return {
        readOnly: Boolean(options?.readOnly),
        domReadOnly: Boolean(options?.readOnly),
        lineNumbers: options?.lineNumbers === false ? 'off' : 'on',
        wordWrap: options?.wordWrap ? 'on' : 'off',
        tabSize: options?.tabSize > 0 ? options.tabSize : 4,
        ariaLabel: options?.label ?? ''
    };
}

export function mount(host, dotnet, options, key = null) {
    const monaco = window.monaco;
    if (!monaco?.editor || !host || editors.has(host)) {
        return false;
    }

    const state = {
        host,
        dotnet,
        editor: null,
        timer: 0,
        cursorTimer: 0,
        applying: false,
        // The text last written by .NET, as Monaco keeps it, until the reader's own is sent.
        drawn: null,
        links: [],
        tokens: [],
        disposables: [],
        observer: null,
        media: null
    };
    editors.set(host, state);
    remember(host, key);
    applyTheme(state);
    state.editor = monaco.editor.create(host, {
        value: options?.value ?? '',
        language: options?.language || 'plaintext',
        ...editableOptions(options),
        automaticLayout: true,
        fixedOverflowWidgets: true,
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        fontSize: 14,
        theme: themeName(state)
    });
    statesByModel.set(state.editor.getModel(), state);
    state.drawn = state.editor.getValue();
    // A change the reader makes (not one .NET pushed through setValue) is also announced from the host: Monaco's hidden
    // text area has its content reset after each key, so the update banner would otherwise see nothing typed.
    state.disposables.push(state.editor.onDidChangeModelContent(() => {
        if (!state.applying) {
            schedule(state);
            announceEdit(host);
        }
    }));
    state.disposables.push(state.editor.onDidBlurEditorText(() => flush(state)));
    state.disposables.push({ dispose: onReaderActs(() => flush(state)) });
    state.disposables.push(state.editor.onDidChangeCursorPosition(() => scheduleCursor(state)));
    setLinks(state, options?.links);
    watchTheme(state);
    scheduleCursor(state);
    return true;
}

// anotherRecord: the value is the text of another record, in which Ctrl+Z must not bring back the former one.
// answered: the text the value answers (a save, a correction), the value itself for an older one; null for another text.
export function setValue(host, value, anotherRecord = false, answered = null) {
    const state = editors.get(host);
    if (state && makesRoom(state, state.editor, value ?? '', answered, inside(state), flush, schedule)) {
        write(state, state.editor, value ?? '', !anotherRecord);
    }
}

function inside(state) {
    return state.host.contains(document.activeElement);
}

// Whether a value of the page may take the place of what is on screen. What the reader typed since the text it answers
// stays, on its way to .NET already. An older text put back in the record took the last ones away: what is on screen is
// sent again, once the typing pauses.
function makesRoom(state, editor, text, answered, inside, send, wait) {
    const shown = editor.getValue();
    if (answered !== null && typedSince(state, shown, text, answered, inside)) {
        if (answered === text) {
            wait(state);
        }

        return false;
    }

    // What was typed over the former value goes up ahead of this answer: .NET drops it, with a warning in its log. A
    // text typed and taken back, for an answer, waits for its pause: .NET then hears what is on screen.
    if (answered === null && shown !== text) {
        send(state);
    }

    return true;
}

// pushEditOperations rather than setValue, except for another record: the change becomes one step of the undo stack
// instead of wiping it, and it goes through a read-only editor too. Only what differs is written, and the caret stays
// between the same letters: a correction of the server comes while the reader types.
function write(state, editor, value, keepsHistory) {
    const model = editor.getModel();
    const shown = model.getValue();
    const text = value.replace(/\r\n|\r|\n/g, model.getEOL());
    if (shown !== text || !keepsHistory) {
        const change = changeBetween(shown, text);
        const selection = editor.getSelection();
        const anchor = change.move(model.getOffsetAt({ lineNumber: selection.selectionStartLineNumber, column: selection.selectionStartColumn }));
        const caret = change.move(model.getOffsetAt({ lineNumber: selection.positionLineNumber, column: selection.positionColumn }));
        state.applying = true;
        try {
            if (keepsHistory) {
                const [from, to] = [model.getPositionAt(change.start), model.getPositionAt(change.end)];
                const range = { startLineNumber: from.lineNumber, startColumn: from.column, endLineNumber: to.lineNumber, endColumn: to.column };
                editor.pushUndoStop();
                model.pushEditOperations([selection], [{ range, text: change.text }], () => null);
                editor.pushUndoStop();
            }
            else {
                model.setValue(text);
            }

            const [start, end] = [model.getPositionAt(anchor), model.getPositionAt(caret)];
            editor.setSelection({ selectionStartLineNumber: start.lineNumber, selectionStartColumn: start.column, positionLineNumber: end.lineNumber, positionColumn: end.column });
        }
        finally {
            state.applying = false;
        }
    }

    state.drawn = model.getValue();
}

export function configure(host, options) {
    const state = editors.get(host);
    if (!state) {
        return;
    }

    const monaco = window.monaco;
    const model = state.editor.getModel();
    const language = options?.language || 'plaintext';
    if (model.getLanguageId() !== language) {
        monaco.editor.setModelLanguage(model, language);
    }

    // A lock takes in what was typed before it: .NET takes nothing more once this call answers.
    if (options?.readOnly) {
        flush(state);
    }

    state.editor.updateOptions(editableOptions(options));
    setLinks(state, options?.links);
}

export function read(host) {
    const state = editors.get(host);
    if (!state) {
        return null;
    }

    window.clearTimeout(state.timer);
    state.timer = 0;
    return state.editor.getValue();
}

export function focus(host) {
    editors.get(host)?.editor.focus();
}

// Returns what was typed and not sent yet, or null: the component hands it to the bound value as it leaves.
export function dispose(host, key = null) {
    const element = forget(host, key);
    const state = editors.get(element);
    if (!state) {
        return null;
    }

    const pending = takeText(state, state.editor);
    window.clearTimeout(state.cursorTimer);
    state.observer?.disconnect();
    state.media?.removeEventListener('change', state.repaint);
    for (const disposable of state.disposables) {
        disposable.dispose();
    }

    forgetTokens(state);
    const model = state.editor.getModel();
    state.editor.dispose();
    model?.dispose();
    editors.delete(element);
    return pending;
}

// What was typed and not sent yet, or null: .NET takes it in at once, before the host saves or moves on by code.
export function takePending(host) {
    const state = editors.get(host);
    return state ? takeText(state, state.editor) : null;
}

export function takePendingDiff(host) {
    const state = diffs.get(host);
    return state ? takeText(state, state.editor.getModifiedEditor()) : null;
}

function takeText(state, editor) {
    const pending = state.timer ? editor.getValue() : null;
    if (pending !== null) {
        state.drawn = null;
    }

    window.clearTimeout(state.timer);
    state.timer = 0;
    stopWaiting(state);
    return pending;
}

function remember(host, key) {
    if (key) {
        hosts.set(key, host);
    }
}

// The host .NET names, by its reference or else by its key, which is forgotten.
function forget(host, key) {
    const element = host ?? hosts.get(key);
    hosts.delete(key);
    return element;
}

// Diff side, for LyraDiffViewer: Monaco's diff editor over two models, the original never editable,
// the modified one editable unless read-only, its edits reported like the code editor's.
const diffs = new WeakMap();

export function mountDiff(host, dotnet, options, key = null) {
    const monaco = window.monaco;
    if (!monaco?.editor?.createDiffEditor || !host || diffs.has(host)) {
        return false;
    }

    const language = options?.language || 'plaintext';
    const state = { host, dotnet, editor: null, timer: 0, applying: false, drawn: null, disposables: [], observer: null, media: null };
    diffs.set(host, state);
    remember(host, key);
    applyTheme(state);
    state.editor = monaco.editor.createDiffEditor(host, {
        readOnly: Boolean(options?.readOnly),
        originalEditable: false,
        renderSideBySide: !options?.inline,
        useInlineViewWhenSpaceIsLimited: false,
        originalAriaLabel: options?.originalLabel ?? '',
        modifiedAriaLabel: options?.modifiedLabel ?? '',
        automaticLayout: true,
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        fontSize: 14,
        theme: themeName(state)
    });
    state.editor.setModel({
        original: monaco.editor.createModel(options?.original ?? '', language),
        modified: monaco.editor.createModel(options?.modified ?? '', language)
    });
    const modified = state.editor.getModifiedEditor();
    state.drawn = modified.getValue();
    state.disposables.push(modified.onDidChangeModelContent(() => {
        if (!state.applying) {
            scheduleDiff(state);
        }
    }));
    state.disposables.push(modified.onDidBlurEditorText(() => flushDiff(state)));
    state.disposables.push({ dispose: onReaderActs(() => flushDiff(state)) });
    watchTheme(state);
    return true;
}

// answered: as in setValue, for the modified text. Another text takes the undo steps of the former one away.
export function setDiff(host, original, modified, answered = null) {
    const state = diffs.get(host);
    if (!state) {
        return;
    }

    const models = state.editor.getModel();
    const compared = models.original.getValue() !== (original ?? '');
    if (compared) {
        models.original.setValue(original ?? '');
    }

    const editor = state.editor.getModifiedEditor();
    // Compared with another original, the modified text may be the one .NET had before the last letters reached it.
    if (makesRoom(state, editor, modified ?? '', answered, compared || inside(state), flushDiff, scheduleDiff) && editor.getValue() !== (modified ?? '')) {
        write(state, editor, modified ?? '', answered !== null);
    }
}

export function configureDiff(host, options) {
    const state = diffs.get(host);
    if (!state) {
        return;
    }

    const monaco = window.monaco;
    const models = state.editor.getModel();
    const language = options?.language || 'plaintext';
    for (const model of [models.original, models.modified]) {
        if (model.getLanguageId() !== language) {
            monaco.editor.setModelLanguage(model, language);
        }
    }

    // As in configure: a lock takes in what was typed before it.
    if (options?.readOnly) {
        flushDiff(state);
    }

    state.editor.updateOptions({
        readOnly: Boolean(options?.readOnly),
        renderSideBySide: !options?.inline,
        originalAriaLabel: options?.originalLabel ?? '',
        modifiedAriaLabel: options?.modifiedLabel ?? ''
    });
}

// Moves to the next or the previous change and reveals it. Nothing happens for an unknown host (no diff
// editor mounted in it) or any other direction. The editor lays itself out when its box resizes
// (automaticLayout, set in mountDiff), which is what keeps FillAvailableHeight right.
export function goToDiff(host, direction) {
    const state = diffs.get(host);
    if (!state || (direction !== 'next' && direction !== 'previous') || typeof state.editor.goToDiff !== 'function') {
        return;
    }

    state.editor.goToDiff(direction);
}

// Returns what was typed and not sent yet, or null, as dispose does.
export function disposeDiff(host, key = null) {
    const element = forget(host, key);
    const state = diffs.get(element);
    if (!state) {
        return null;
    }

    const pending = takeText(state, state.editor.getModifiedEditor());
    state.observer?.disconnect();
    state.media?.removeEventListener('change', state.repaint);
    for (const disposable of state.disposables) {
        disposable.dispose();
    }

    const models = state.editor.getModel();
    state.editor.dispose();
    models?.original?.dispose();
    models?.modified?.dispose();
    diffs.delete(element);
    return pending;
}

function flushDiff(state) {
    if (state.timer) {
        window.clearTimeout(state.timer);
        sendDiff(state);
    }
}

function scheduleDiff(state) {
    window.clearTimeout(state.timer);
    state.timer = window.setTimeout(() => sendDiff(state), changeDelay);
}

function sendDiff(state) {
    if (waitsForCircuit(state, () => flushDiff(state))) {
        return;
    }

    state.timer = 0;
    state.drawn = null;
    sendText(state, 'OnModifiedChanged', state.editor.getModifiedEditor().getValue(), () => {
        state.timer ||= heldBack;
        sendDiff(state);
    });
}

function schedule(state) {
    window.clearTimeout(state.timer);
    state.timer = window.setTimeout(() => send(state), changeDelay);
}

// The timer stays set, even once it ran, as long as the text is pending: a lost connection keeps it so.
function send(state) {
    if (waitsForCircuit(state, () => flush(state))) {
        return;
    }

    state.timer = 0;
    state.drawn = null;
    sendText(state, 'OnCodeChanged', state.editor.getValue(), () => {
        state.timer ||= heldBack;
        send(state);
    });
}

function flush(state) {
    if (state.timer) {
        window.clearTimeout(state.timer);
        send(state);
    }
}

function scheduleCursor(state) {
    window.clearTimeout(state.cursorTimer);
    state.cursorTimer = window.setTimeout(() => {
        const position = state.editor.getPosition();
        if (position) {
            notify(state.dotnet, 'OnCursorChanged', position.lineNumber, position.column);
        }
    }, changeDelay);
}

function monacoLocale(culture) {
    const name = String(culture ?? '').toLowerCase();
    if (monacoLocales.has(name)) {
        return name;
    }

    const language = name.split('-')[0];
    if (language === 'zh') {
        return name.includes('tw') || name.includes('hant') ? 'zh-tw' : 'zh-cn';
    }

    return monacoLocales.has(language) ? language : null;
}

// The theme follows the closest LyraThemeScope: its data-lyra-theme picks the light or dark base,
// and the surface colour of the editor's own frame becomes Monaco's background, so a preset repaints
// the editor with the rest of the scope. Monaco has one theme per page: with several editors under
// scopes of different appearances, the last one painted wins.
function themeName(state) {
    return isDark(state) ? 'lyra-dark' : 'lyra-light';
}

function isDark(state) {
    const scope = state.host.closest('[data-lyra-theme]');
    const appearance = scope?.getAttribute('data-lyra-theme');
    if (appearance === 'dark') {
        return true;
    }

    return appearance === 'system' && window.matchMedia('(prefers-color-scheme: dark)').matches;
}

function applyTheme(state) {
    const monaco = window.monaco;
    const frame = state.host.closest('.lyra-code-editor, .lyra-diff-viewer') ?? state.host;
    const background = hexColor(getComputedStyle(frame).backgroundColor);
    const colors = background ? { 'editor.background': background, 'editorGutter.background': background } : {};
    monaco.editor.defineTheme('lyra-light', { base: 'vs', inherit: true, rules: [], colors: isDark(state) ? {} : colors });
    monaco.editor.defineTheme('lyra-dark', { base: 'vs-dark', inherit: true, rules: [], colors: isDark(state) ? colors : {} });
    monaco.editor.setTheme(themeName(state));
}

function watchTheme(state) {
    state.repaint = () => applyTheme(state);
    const scope = state.host.closest('[data-lyra-theme]');
    if (scope) {
        state.observer = new MutationObserver(state.repaint);
        state.observer.observe(scope, { attributes: true, attributeFilter: ['data-lyra-theme', 'style', 'class'] });
    }

    state.media = window.matchMedia('(prefers-color-scheme: dark)');
    state.media.addEventListener('change', state.repaint);
}

function hexColor(value) {
    const match = /^rgba?\((\d+)[,\s]+(\d+)[,\s]+(\d+)(?:[,\s/]+([\d.]+%?))?\)$/.exec(String(value).trim());
    if (!match) {
        return null;
    }

    const alpha = match[4] === undefined ? 1 : match[4].endsWith('%') ? parseFloat(match[4]) / 100 : parseFloat(match[4]);
    if (alpha < 1) {
        return null;
    }

    return `#${[match[1], match[2], match[3]].map(part => Number(part).toString(16).padStart(2, '0')).join('')}`;
}

// Links: each pattern is a regular expression applied line by line; its first group, or the whole
// match when it has none, becomes a Ctrl+click link that is reported to .NET rather than opened.
function setLinks(state, links) {
    const monaco = window.monaco;
    state.links = (links ?? []).map(link => {
        try {
            return { name: link.name, pattern: new RegExp(link.pattern, 'g'), tooltip: link.tooltip ?? '' };
        }
        catch {
            return null;
        }
    }).filter(Boolean);

    const language = state.editor.getModel().getLanguageId();
    if (state.links.length > 0 && !languagesWithLinks.has(language)) {
        languagesWithLinks.add(language);
        monaco.languages.registerLinkProvider(language, { provideLinks: model => ({ links: linksOf(model) }) });
    }

    if (state.links.length > 0 && !openerRegistered && monaco.editor.registerLinkOpener) {
        openerRegistered = true;
        monaco.editor.registerLinkOpener({ open: resource => openLink(resource) });
    }
}

function linksOf(model) {
    const monaco = window.monaco;
    const state = statesByModel.get(model);
    if (!state || state.links.length === 0) {
        return [];
    }

    forgetTokens(state);
    const found = [];
    for (let line = 1; line <= model.getLineCount(); line++) {
        const text = model.getLineContent(line);
        for (const link of state.links) {
            link.pattern.lastIndex = 0;
            let match = link.pattern.exec(text);
            while (match) {
                const target = match[1] ?? match[0];
                const start = match.index + (match[1] === undefined ? 0 : match[0].indexOf(match[1]));
                if (target.length > 0) {
                    const token = String(++linkCounter);
                    linkTargets.set(token, { state, name: link.name, target, line });
                    state.tokens.push(token);
                    found.push({
                        range: new monaco.Range(line, start + 1, line, start + 1 + target.length),
                        url: `lyra-code-link:${token}`,
                        tooltip: link.tooltip
                    });
                }

                if (match[0].length === 0) {
                    link.pattern.lastIndex++;
                }

                match = link.pattern.exec(text);
            }
        }
    }

    return found;
}

function openLink(resource) {
    if (resource?.scheme !== 'lyra-code-link') {
        return false;
    }

    const entry = linkTargets.get(resource.path);
    if (!entry || !editors.has(entry.state.host)) {
        return false;
    }

    notify(entry.state.dotnet, 'OnLinkActivated', entry.name, entry.target, entry.line);
    return true;
}

function forgetTokens(state) {
    for (const token of state.tokens) {
        linkTargets.delete(token);
    }

    state.tokens = [];
}
