import assert from 'node:assert/strict';
import { test } from 'node:test';
import { dotnetRecorder, installDom, installMutationObserver, packageScriptUrl } from './dom-stub.mjs';

// What is typed and not sent yet when the editor is removed, or when the reader acts (a press, Escape, a shortcut): the visual face of LyraHtmlEditor, LyraCodeEditor and LyraDiffViewer. The source face is in
// input-bursts.test.mjs. The surface and Monaco are doubles: the real ones are seen in a browser, not here.

const dom = installDom();
// The reconnection display of Blazor Server, which a test shows and hides; the other tests never see it shown.
const indicator = dom.el('div', { id: 'components-reconnect-modal' });
dom.body.append(indicator);
const connection = installMutationObserver();
const cut = () => indicator.classList.add('components-reconnect-show');
const back = () => { indicator.classList.remove('components-reconnect-show'); connection.fire(); };
const waiting = () => connection.observers.filter(observer => observer.target === indicator).length;
Object.assign(document, {
    getSelection: () => ({ rangeCount: 0 }),
    execCommand: () => true
});
window.matchMedia = () => ({ matches: false, addEventListener: () => { }, removeEventListener: () => { } });
globalThis.getComputedStyle = () => ({ backgroundColor: 'rgb(255, 255, 255)' });
// Only the pause of the typing matters here, and it ends when a test says so.
let timer = 0;
const timers = new Map();
window.setTimeout = callback => { timers.set(++timer, callback); return timer; };
window.clearTimeout = id => timers.delete(id);
const pause = () => {
    const due = [...timers.values()];
    timers.clear();
    due.forEach(callback => callback());
};

const model = { getLanguageId: () => 'plaintext', dispose: () => { } };
const monacoEditor = () => {
    const editor = {
        text: '',
        changed: null,
        getModel: () => model,
        setModel: () => { },
        updateOptions: () => { },
        getValue: () => editor.text,
        getPosition: () => null,
        onDidChangeModelContent: handler => { editor.changed = handler; return { dispose: () => { } }; },
        onDidBlurEditorText: () => ({ dispose: () => { } }),
        onDidChangeCursorPosition: () => ({ dispose: () => { } }),
        dispose: () => { editor.text = null; }
    };
    return editor;
};
let latest = null;
window.monaco = {
    editor: {
        create: () => latest = monacoEditor(),
        createDiffEditor: () => {
            latest = monacoEditor();
            const modified = latest;
            return { getModifiedEditor: () => modified, setModel: () => { }, updateOptions: () => { }, getModel: () => ({ original: model, modified: model }), dispose: () => { modified.text = null; } };
        },
        createModel: () => ({}),
        defineTheme: () => { },
        setTheme: () => { }
    },
    languages: { registerLinkProvider: () => ({ dispose: () => { } }) }
};

const html = await import(packageScriptUrl('lyra-html-editor.js'));
const code = await import(packageScriptUrl('lyra-code-editor.js'));

const editors = {
    'the visual face': {
        method: 'OnVisualInput',
        open(dotnet, key) {
            const surface = dom.el('div', {});
            Object.assign(surface, { innerHTML: '', childNodes: [], dispatchEvent: () => true });
            html.mount(surface, dotnet, 'a', {}, true, key);
            return {
                type: text => { surface.innerHTML = text; surface.fire('input', {}); },
                dispose: (element = surface) => html.dispose(element, key)
            };
        }
    },
    'the code editor': {
        method: 'OnCodeChanged',
        open(dotnet, key) {
            const host = dom.el('div', {});
            host.dispatchEvent = () => true;
            code.mount(host, dotnet, { value: 'a' }, key);
            const editor = latest;
            return { type: text => { editor.text = text; editor.changed(); }, configure: options => code.configure(host, options), dispose: (element = host) => code.dispose(element, key) };
        }
    },
    'the diff viewer': {
        method: 'OnModifiedChanged',
        open(dotnet, key) {
            const host = dom.el('div', {});
            code.mountDiff(host, dotnet, { original: 'a', modified: 'a' }, key);
            const editor = latest;
            return { type: text => { editor.text = text; editor.changed(); }, configure: options => code.configureDiff(host, options), dispose: (element = host) => code.disposeDiff(element, key) };
        }
    }
};

const acts = {
    'a press anywhere': () => dom.dispatch('pointerdown', {}),
    'Escape': () => dom.dispatch('keydown', { key: 'Escape' }),
    'Ctrl+S': () => dom.dispatch('keydown', { key: 's', ctrlKey: true }),
    'Cmd+S': () => dom.dispatch('keydown', { key: 's', metaKey: true })
};

let keys = 0;
for (const [name, { method, open }] of Object.entries(editors)) {
    const sent = dotnet => dotnet.calls.filter(call => call[0] === method).map(call => call[1]);

    test(`${name}: disposing returns what was typed since the last pause, once`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('last words');

        assert.equal(editor.dispose(), 'last words');
        assert.equal(editor.dispose(), null);
        assert.deepEqual(sent(dotnet), [], 'returned, not sent as well');
    });

    test(`${name}: an element already out of the page is found by its key`, () => {
        const editor = open(dotnetRecorder(), `key-${++keys}`);
        editor.type('last words');

        assert.equal(editor.dispose(null), 'last words');
    });

    test(`${name}: disposing with nothing pending returns null`, () => {
        assert.equal(open(dotnetRecorder(), `key-${++keys}`).dispose(), null);
    });

    for (const [act, perform] of Object.entries(acts)) {
        test(`${name}: ${act} sends the last words at once, and only once`, () => {
            const dotnet = dotnetRecorder();
            const editor = open(dotnet, `key-${++keys}`);
            perform();
            assert.deepEqual(sent(dotnet), [], 'nothing typed, nothing sent');

            editor.type('last words');
            dom.dispatch('keydown', { key: 'x' });
            assert.deepEqual(sent(dotnet), [], 'a plain key waits for the pause');

            perform();
            perform();
            assert.deepEqual(sent(dotnet), ['last words']);
            assert.equal(editor.dispose(), null);
        });
    }

    if (method !== 'OnVisualInput') {
        test(`${name}: a lock sends what was typed before it, another option does not`, () => {
            const dotnet = dotnetRecorder();
            const editor = open(dotnet, `key-${++keys}`);
            editor.type('last words');

            editor.configure({ readOnly: false });
            assert.deepEqual(sent(dotnet), []);
            editor.configure({ readOnly: true });
            assert.deepEqual(sent(dotnet), ['last words']);
            editor.dispose();
        });
    }

    for (const act of ['Escape', 'Ctrl+S']) {
        test(`${name}: ${act} sends the last words before a listener the host set on the document first`, () => {
            const dotnet = dotnetRecorder();
            let seen = null;
            const host = () => { seen = [...sent(dotnet)]; };
            document.addEventListener('keydown', host, true);
            const editor = open(dotnet, `key-${++keys}`);
            editor.type('last words');

            acts[act]();
            document.removeEventListener('keydown', host, true);
            editor.dispose();
            assert.deepEqual(seen, ['last words']);
        });
    }

    test(`${name}: what is typed while the connection is lost goes out once it is back, without another key`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        cut();
        editor.type('last');
        pause();
        editor.type('last words');
        pause();
        acts['Ctrl+S']();
        assert.deepEqual(sent(dotnet), [], 'it could not arrive');
        assert.equal(waiting(), 1);

        back();
        assert.deepEqual(sent(dotnet), ['last words']);
        connection.fire();
        pause();
        assert.deepEqual(sent(dotnet), ['last words'], 'once');
        assert.equal(editor.dispose(), null);
    });

    test(`${name}: a connection lost again before the text went out keeps it for the next time`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        cut();
        editor.type('last words');
        pause();
        indicator.classList.remove('components-reconnect-show');
        cut();
        connection.fire();
        assert.deepEqual(sent(dotnet), []);

        back();
        assert.deepEqual(sent(dotnet), ['last words']);
        editor.dispose();
    });

    test(`${name}: disposing hands over what a lost connection kept, and waits no more`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        cut();
        editor.type('last words');
        pause();

        assert.equal(editor.dispose(), 'last words');
        assert.equal(waiting(), 0);
        back();
        assert.deepEqual(sent(dotnet), []);
    });

    test(`${name}: a disposed editor no longer listens to the page`, () => {
        const before = ['pointerdown', 'keydown'].map(dom.listenerCount);
        open(dotnetRecorder(), `key-${++keys}`).dispose();

        assert.deepEqual(['pointerdown', 'keydown'].map(dom.listenerCount), before);
    });
}
