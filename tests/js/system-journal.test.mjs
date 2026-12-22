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
const { attach, detach, look } = await import(pathToFileURL(path.join(wwwroot, 'lyra-system-journal.js')).href);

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
