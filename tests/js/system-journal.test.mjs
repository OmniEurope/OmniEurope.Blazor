import assert from 'node:assert/strict';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';

// LyraSystemJournalPage: the page is told when its tab is hidden or shown and when its lines leave or reach their
// top, once per change; a page that no longer answers stops the listening. The real scrolling is proved in a browser
// (eng/scripts-probe/system-journal.mjs).
class Target {
    listeners = new Map();
    addEventListener(type, handler) { this.listeners.set(type, handler); }
    removeEventListener(type, handler) { if (this.listeners.get(type) === handler) this.listeners.delete(type); }
    raise(type, event) { this.listeners.get(type)?.(event); }
}

const page = new Target();
page.hidden = false;
globalThis.document = page;
const wwwroot = path.resolve(import.meta.dirname, '../../src/LyraEuropa.Blazor/wwwroot');
const { attach, detach, keepFocus, look } = await import(pathToFileURL(path.join(wwwroot, 'lyra-system-journal.js')).href);

const listener = (answer = async () => {}) => {
    const told = [];
    return { told, invokeMethodAsync: (name, ...state) => { told.push([name, ...state]); return answer(); } };
};
const scrolled = (scrollTop, viewport = true) => ({ target: { scrollTop, matches: selector => viewport && selector === '.lyra-data-grid__viewport' } });

test('the page is told once when its lines leave their top, and once when they are back', () => {
    const root = new Target();
    const dotnet = listener();
    attach(root, dotnet);

    root.raise('scroll', scrolled(0));
    root.raise('scroll', scrolled(300));
    root.raise('scroll', scrolled(600));
    root.raise('scroll', scrolled(5, false));
    root.raise('scroll', scrolled(1));

    assert.deepEqual(dotnet.told, [['OnBrowserChangedAsync', true, false], ['OnBrowserChangedAsync', true, true]]);
    detach(root);
});

test('another box that scrolls inside the page says nothing of the lines', () => {
    const root = new Target();
    const dotnet = listener();
    attach(root, dotnet);
    root.raise('scroll', scrolled(300, false));
    assert.deepEqual(dotnet.told, []);
    detach(root);
});

test('a tab opened in the background, then shown', () => {
    page.hidden = true;
    const root = new Target();
    const dotnet = listener();
    attach(root, dotnet);
    page.hidden = false;
    page.raise('visibilitychange');
    assert.deepEqual(dotnet.told, [['OnBrowserChangedAsync', false, true], ['OnBrowserChangedAsync', true, true]]);
    detach(root);
});

test('lines replaced by others are looked at again, whatever was last told', () => {
    const root = new Target();
    const dotnet = listener();
    let viewport = { scrollTop: 0 };
    root.querySelector = selector => selector === '.lyra-data-grid__viewport' ? viewport : null;
    attach(root, dotnet);
    root.raise('scroll', scrolled(300));

    look(root);
    root.raise('scroll', scrolled(300));
    viewport = null;
    look(root);

    assert.deepEqual(dotnet.told.map(([, visible, atTop]) => [visible, atTop]), [[true, false], [true, true], [true, false], [true, true]]);
    detach(root);
    look(root);
    assert.equal(dotnet.told.length, 4);
});

test('nothing is heard once the page is left, or once it no longer answers', async () => {
    const left = new Target();
    attach(left, listener());
    detach(left);
    detach(left);
    assert.equal(left.listeners.size + page.listeners.size, 0);

    const gone = new Target();
    attach(gone, listener(() => Promise.reject(new Error('circuit gone'))));
    gone.raise('scroll', scrolled(300));
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(gone.listeners.size + page.listeners.size, 0);
});

// What the page sees of a dialog that closes: frames that pass, the focus somewhere, lines that go. The focus itself and
// the geometry are proved in a browser (eng/scripts-probe/system-journal.mjs).
const journal = ({ lines = 2, menu = true } = {}) => {
    const frames = [];
    const observers = new Set();
    globalThis.requestAnimationFrame = callback => frames.push(callback);
    globalThis.MutationObserver = class {
        constructor(callback) { this.callback = callback; }
        observe() { observers.add(this); }
        disconnect() { observers.delete(this); }
    };
    page.body = new Target();
    page.activeElement = page.body;
    const stop = (name, top = 0) => Object.assign(new Target(), {
        name,
        isConnected: true,
        getBoundingClientRect: () => ({ top, bottom: top + 40 }),
        focus() { page.activeElement = this; }
    });
    // The first row is drawn ahead, under the headers: it is not in view.
    const rows = Array.from({ length: lines }, (_, index) => stop(`row ${index}`, index * 40));
    const button = stop('menu of the page');
    const opener = stop('menu of a line');
    const root = Object.assign(new Target(), {
        contains: element => [...rows, button, opener].includes(element),
        querySelector: selector => selector.endsWith('thead') ? (lines > 0 ? stop('headers') : null) : menu ? button : null,
        querySelectorAll: () => rows
    });
    return {
        root, opener, observers,
        frame: (count = 1) => { for (let index = 0; index < count; index++) frames.splice(0).forEach(callback => callback()); },
        waiting: () => frames.length > 0,
        change: () => [...observers].forEach(observer => observer.callback())
    };
};

test('the focus goes to the first line in view when what opened the dialog went with its line', () => {
    const { root, frame, waiting } = journal();
    const dialog = new Target();
    page.activeElement = dialog;
    keepFocus(root);
    frame(20);
    assert.equal(page.activeElement, dialog, 'the dialog still has it');

    page.activeElement = page.body;
    frame(8);
    assert.equal(page.activeElement, page.body, 'the dialog may still give it back');
    frame();

    assert.equal(page.activeElement.name, 'row 1');
    assert.equal(waiting(), false);
});

test('without a line left the focus goes to the menu of the page, and nowhere without one', () => {
    const empty = journal({ lines: 0 });
    keepFocus(empty.root);
    empty.frame(9);
    assert.equal(page.activeElement.name, 'menu of the page');

    const bare = journal({ lines: 0, menu: false });
    keepFocus(bare.root);
    bare.frame(9);
    assert.equal(page.activeElement, page.body);
});

test('the focus given back stays, and goes to the lines when its own is filtered out afterwards', () => {
    const { root, opener, observers, frame, change } = journal();
    keepFocus(root);
    frame(3);
    opener.focus();
    frame();
    change();
    assert.equal(page.activeElement, opener);

    opener.isConnected = false;
    page.activeElement = page.body;
    change();
    assert.equal(page.activeElement.name, 'row 1');
    assert.equal(observers.size, 0);
});

test('a reader who went elsewhere is left there', () => {
    const { root, opener, observers, frame, change } = journal();
    keepFocus(root);
    opener.focus();
    frame();
    opener.raise('blur');
    frame();
    assert.equal(observers.size, 1, 'the window lost the focus, not the button');
    const elsewhere = new Target();
    page.activeElement = elsewhere;
    opener.raise('blur');
    frame();
    assert.equal(observers.size, 0);

    // The line goes in the very change that takes the focus elsewhere.
    page.activeElement = page.body;
    keepFocus(root);
    opener.focus();
    frame();
    page.activeElement = elsewhere;
    opener.raise('blur');
    opener.isConnected = false;
    change();
    frame();
    assert.equal(page.activeElement, elsewhere);
});

test('a dialog that never closes is not waited for without end', () => {
    const { root, frame, waiting } = journal();
    page.activeElement = new Target();
    keepFocus(root);
    frame(400);
    assert.equal(waiting(), false);
});
