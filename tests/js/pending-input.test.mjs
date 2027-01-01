import assert from 'node:assert/strict';
import { test } from 'node:test';
import { dotnetRecorder, installDom, installMutationObserver, packageScriptUrl } from './dom-stub.mjs';
import { monacoEditor } from './monaco-stub.mjs';

// What is typed and not sent yet when the editor is removed, or when the reader acts (a press, Escape, a shortcut): the visual face of LyraHtmlEditor, LyraCodeEditor and LyraDiffViewer. The source face is in
// input-bursts.test.mjs. The surface and Monaco are doubles: the real ones are seen in a browser, not here.

const dom = installDom();
// The reconnection display of Blazor Server, which a test shows and hides; the other tests never see it shown.
const indicator = dom.el('div', { id: 'components-reconnect-modal' });
dom.body.append(indicator);
const connection = installMutationObserver();
// The Navigation API of the browser, as far as an editor listens to it.
window.navigation = new EventTarget();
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

let latest = null;
window.monaco = {
    editor: {
        create: (host, options) => latest = monacoEditor(options.value),
        createDiffEditor: () => {
            const original = monacoEditor('a');
            let modified = null;
            return {
                setModel: models => { latest = modified = monacoEditor(models.modified); },
                getModifiedEditor: () => modified,
                getModel: () => ({ original: original.getModel(), modified: modified.getModel() }),
                updateOptions: () => { },
                dispose: () => modified.dispose()
            };
        },
        createModel: text => text,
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
                show: (text, answered) => html.setHtml(surface, text, false, answered),
                shown: () => surface.innerHTML,
                enter: () => { document.activeElement = surface; },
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
            return { type: text => { editor.text = text; editor.changed(); }, show: (text, answered) => code.setValue(host, text, false, answered), shown: () => editor.text, enter: () => { document.activeElement = host; }, take: () => code.takePending(host), configure: options => code.configure(host, options), dispose: (element = host) => code.dispose(element, key) };
        }
    },
    'the diff viewer': {
        method: 'OnModifiedChanged',
        open(dotnet, key) {
            const host = dom.el('div', {});
            code.mountDiff(host, dotnet, { original: 'a', modified: 'a' }, key);
            const editor = latest;
            return { type: text => { editor.text = text; editor.changed(); }, show: (text, answered) => code.setDiff(host, 'a', text, answered), shown: () => editor.text, enter: () => { document.activeElement = host; }, take: () => code.takePendingDiff(host), configure: options => code.configureDiff(host, options), dispose: (element = host) => code.disposeDiff(element, key) };
        }
    }
};

const acts = {
    'a press anywhere': () => dom.dispatch('pointerdown', {}),
    'Escape': () => dom.dispatch('keydown', { key: 'Escape' }),
    'Ctrl+S': () => dom.dispatch('keydown', { key: 's', ctrlKey: true }),
    'Cmd+S': () => dom.dispatch('keydown', { key: 's', metaKey: true }),
    'a navigation': () => window.navigation.dispatchEvent(new Event('navigate'))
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

    test(`${name}: a value .NET shows meanwhile sends what was typed over the former one first, then takes its place`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('last words');

        editor.show('another record');
        assert.deepEqual(sent(dotnet), ['last words'], 'ahead of the answer .NET waits for');
        assert.equal(editor.shown(), 'another record');
        pause();
        assert.deepEqual(sent(dotnet), ['last words']);
        assert.equal(editor.dispose(), null);
    });

    test(`${name}: the answer to what was typed takes its place`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('two words');
        pause();

        editor.show('Two words', 'two words');
        assert.equal(editor.shown(), 'Two words');
        pause();
        assert.deepEqual(sent(dotnet), ['two words'], 'the correction is not the reader typing');

        // The next one answers the same text: the editor holds what .NET wrote, not something typed since.
        editor.show('TWO WORDS', 'two words');
        assert.equal(editor.shown(), 'TWO WORDS');
        editor.dispose();
    });

    test(`${name}: what is typed after the text that is answered stays, and goes up once`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('two');
        pause();
        editor.type('two words');

        editor.show('Two', 'two');
        assert.equal(editor.shown(), 'two words');
        pause();
        pause();
        assert.deepEqual(sent(dotnet), ['two', 'two words']);

        // On its way to .NET when the page answered: it is not sent twice.
        editor.show('Two', 'two');
        pause();
        assert.equal(editor.shown(), 'two words');
        assert.deepEqual(sent(dotnet), ['two', 'two words']);
        editor.dispose();
    });

    test(`${name}: an older text put back by the page leaves what is on screen, which is sent again`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('two');
        pause();
        editor.type('two words');
        pause();

        editor.enter();
        editor.show('two', 'two');
        assert.equal(editor.shown(), 'two words');
        assert.deepEqual(sent(dotnet), ['two', 'two words']);
        acts['Ctrl+S']();
        assert.deepEqual(sent(dotnet), ['two', 'two words', 'two words'], 'the record had lost it');
        pause();
        assert.equal(sent(dotnet).length, 3);
        assert.equal(editor.dispose(), null);
    });

    test(`${name}: once the reader left the editor, a saved text put back by the page is shown (Cancel)`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('two');
        pause();
        editor.type('two words');
        pause();

        document.activeElement = document.body;
        editor.show('two', 'two');
        assert.equal(editor.shown(), 'two');
        pause();
        assert.deepEqual(sent(dotnet), ['two', 'two words']);
        editor.dispose();
    });

    test(`${name}: a text typed and taken back while the page answers is heard after the answer`, () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('two');
        pause();
        editor.type('two words');
        editor.type('two');

        editor.show('Two', 'two');
        assert.equal(editor.shown(), 'Two');
        assert.deepEqual(sent(dotnet), ['two']);
        pause();
        assert.deepEqual(sent(dotnet), ['two', 'Two']);
        editor.dispose();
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
        test(`${name}: .NET takes the pending text before the pause, once`, () => {
            const dotnet = dotnetRecorder();
            const editor = open(dotnet, `key-${++keys}`);
            assert.equal(editor.take(), null);
            editor.type('last words');

            assert.equal(editor.take(), 'last words');
            pause();
            assert.deepEqual(sent(dotnet), [], 'returned, not sent as well');
            assert.equal(editor.dispose(), null);
        });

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

    // A dead connection takes the call without a word, and Blazor never answers it.
    const unanswered = () => {
        const dotnet = dotnetRecorder();
        const record = dotnet.invokeMethodAsync;
        dotnet.invokeMethodAsync = (...call) => { record(...call); return new Promise(() => { }); };
        return dotnet;
    };

    test(`${name}: a text sent before the page noticed the cut goes out again once the connection is back`, () => {
        const dotnet = unanswered();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('last words');
        pause();
        assert.deepEqual(sent(dotnet), ['last words']);

        cut();
        connection.fire();
        assert.deepEqual(sent(dotnet), ['last words'], 'not while it is down');
        back();
        assert.deepEqual(sent(dotnet), ['last words', 'last words']);
        editor.dispose();
        assert.equal(waiting(), 0);
    });

    test(`${name}: disposing hands over a text the cut swallowed`, () => {
        const dotnet = unanswered();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('last words');
        pause();
        cut();
        connection.fire();

        assert.equal(editor.dispose(), 'last words');
        back();
        assert.deepEqual(sent(dotnet), ['last words']);
    });

    test(`${name}: a text .NET answered is not sent again after a cut`, async () => {
        const dotnet = dotnetRecorder();
        const editor = open(dotnet, `key-${++keys}`);
        editor.type('last words');
        pause();
        await new Promise(setImmediate);
        assert.equal(waiting(), 0, 'nothing is watched once it is answered');

        cut();
        connection.fire();
        back();
        assert.deepEqual(sent(dotnet), ['last words']);
        assert.equal(editor.dispose(), null);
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

// Under WebAssembly, Blazor draws a lock inside a call already running: the surface loses the focus at that moment, and
// what the page then sends to .NET is answered only after that call, once the lock takes nothing more.
test('the visual face: a lock that takes the focus away leaves the last words to the lock, which reads them', () => {
    const dotnet = dotnetRecorder();
    const surface = dom.el('div', {});
    Object.assign(surface, { innerHTML: '', childNodes: [], dispatchEvent: () => true });
    html.mount(surface, dotnet, 'a', {}, true, `key-${++keys}`);
    surface.innerHTML = 'last words';
    surface.fire('input', {});

    surface.setAttribute('contenteditable', 'false');
    surface.fire('focusout', {});
    assert.deepEqual(dotnet.calls.filter(call => call[0] === 'OnVisualInput'), [], 'sent too late to be taken');
    assert.equal(html.read(surface), 'last words');
    assert.equal(html.dispose(surface), null);
});

test('the visual face: removed as it is being locked, it hands the last words over', () => {
    const key = `key-${++keys}`;
    const surface = dom.el('div', {});
    Object.assign(surface, { innerHTML: '', childNodes: [], dispatchEvent: () => true });
    html.mount(surface, dotnetRecorder(), 'a', {}, true, key);
    surface.innerHTML = 'last words';
    surface.fire('input', {});

    surface.setAttribute('contenteditable', 'false');
    surface.fire('focusout', {});
    assert.equal(html.dispose(null, key), 'last words');
});

test('the visual face: leaving an open editor still sends the last words at once', () => {
    const dotnet = dotnetRecorder();
    const surface = dom.el('div', {});
    Object.assign(surface, { innerHTML: '', childNodes: [], dispatchEvent: () => true });
    html.mount(surface, dotnet, 'a', {}, true, `key-${++keys}`);
    surface.innerHTML = 'last words';
    surface.fire('input', {});

    surface.fire('focusout', {});
    assert.deepEqual(dotnet.calls.filter(call => call[0] === 'OnVisualInput').map(call => call[1]), ['last words']);
    html.dispose(surface);
});
