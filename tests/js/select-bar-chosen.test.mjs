import assert from 'node:assert/strict';
import { beforeEach, test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// The chosen option of a LyraSelectBar too wide for its place, and the selected tab of a LyraTabs strip,
// are brought into view (focus/tabs.js, configureSelectBarOverflow and configureTabsOverflow). Only the
// sums are proved here, over boxes laid out by hand; the real layout is the business of the browser probe
// (eng/scripts-probe/chevrons.mjs).

const { configureSelectBarOverflow, configureTabsOverflow, disposeTabsOverflow } = await import(packageScriptUrl('focus/tabs.js'));

const ITEM = 100;
const CHEVRON = 20;
let dom;
let resize;
let mutate;
let observed;

beforeEach(() => {
    dom = installDom();
    globalThis.getComputedStyle = () => ({ paddingLeft: '0', paddingRight: '0', direction: 'ltr' });
    globalThis.ResizeObserver = class {
        constructor(callback) { resize = callback; }
        observe() { }
        disconnect() { }
    };
    globalThis.MutationObserver = class {
        constructor(callback) { mutate = callback; }
        observe(target, options) { observed = options; }
        disconnect() { }
    };
});

const box = (left, width) => ({ left, right: left + width, top: 0, bottom: 30, width, height: 30 });

// A strip of `count` items of 100 px in a box of `width` px, with the item of index `chosen` checked.
function strip({ chosen, width = 250, count = 5, prefix = 'lyra-select-bar' }) {
    const items = Array.from({ length: count }, (_, index) =>
        dom.el('button', { role: 'radio', 'aria-checked': String(index === chosen) }));
    const viewport = dom.el('div', { class: `${prefix}__viewport` }, ...items);
    let place = 0;
    let size = width;
    const moves = [];
    Object.defineProperties(viewport, {
        clientWidth: { get: () => size },
        scrollWidth: { get: () => count * ITEM },
        scrollLeft: { get: () => place, set: value => { place = Math.max(0, Math.min(count * ITEM - size, value)); } }
    });
    viewport.scrollBy = ({ left, behavior }) => { moves.push(behavior); viewport.scrollLeft = place + left; };
    viewport.getBoundingClientRect = () => box(0, size);
    items.forEach((item, index) => { item.getBoundingClientRect = () => box(index * ITEM - place, ITEM); });
    const start = dom.el('button', { class: `${prefix}__scroll--start` });
    const end = dom.el('button', { class: `${prefix}__scroll--end` });
    start.getBoundingClientRect = () => box(0, CHEVRON);
    end.getBoundingClientRect = () => box(size - CHEVRON, CHEVRON);
    const root = dom.el('div', {}, start, viewport, end);
    dom.body.append(root);
    const choose = index => {
        items.forEach((item, each) => item.setAttribute('aria-checked', String(each === index)));
        mutate([{ type: 'attributes', target: items[index] }]);
    };
    const inView = index => {
        const { left, right } = items[index].getBoundingClientRect();
        return left >= (start.hidden ? 0 : CHEVRON) && right <= size - (end.hidden ? 0 : CHEVRON);
    };
    return { root, viewport, items, moves, choose, inView, start, end, setWidth: value => { size = value; } };
}

test('the chosen option is in view and clear of the chevrons as soon as the bar is set up', () => {
    for (const chosen of [0, 1, 2, 3, 4]) {
        const bar = strip({ chosen });
        const focused = document.activeElement;
        configureSelectBarOverflow(bar.root);
        assert.ok(bar.inView(chosen), `option ${chosen}, scrolled by ${bar.viewport.scrollLeft}`);
        assert.ok(bar.moves.every(behavior => behavior === 'instant'));
        assert.equal(document.activeElement, focused);
        assert.ok(bar.items.every(item => !item.focused));
    }
});

test('a bar that holds its options, or has none chosen, does not move', () => {
    const wide = strip({ chosen: 4, width: 500 });
    configureSelectBarOverflow(wide.root);
    assert.equal(wide.viewport.scrollLeft, 0);
    const none = strip({ chosen: -1 });
    configureSelectBarOverflow(none.root);
    assert.deepEqual([none.viewport.scrollLeft, none.moves.length], [0, 0]);
});

test('a bar drawn hidden shows its chosen option when it is first laid out, and is left alone after', () => {
    const bar = strip({ chosen: 4, width: 0 });
    configureSelectBarOverflow(bar.root);
    assert.equal(bar.moves.length, 0);
    bar.setWidth(250);
    resize();
    assert.ok(bar.inView(4));
    // The reader scrolls back by hand, then the window is resized.
    bar.viewport.scrollLeft = 0;
    bar.viewport.fire('scroll', {});
    resize();
    assert.equal(bar.viewport.scrollLeft, 0);
});

test('an option chosen later, or options that arrive later, are brought into view; a change inside an option is not', () => {
    const bar = strip({ chosen: 0 });
    configureSelectBarOverflow(bar.root);
    assert.deepEqual(observed, { childList: true, subtree: true, attributeFilter: ['aria-checked'] });
    bar.choose(4);
    assert.ok(bar.inView(4));
    bar.viewport.scrollLeft = 0;
    mutate([{ type: 'childList', target: bar.items[4] }]);
    assert.equal(bar.viewport.scrollLeft, 0);
    mutate([{ type: 'childList', target: bar.viewport }]);
    assert.ok(bar.inView(4));
    disposeTabsOverflow(bar.root);
});

// A tab strip of `count` tabs of 100 px in a box of `width` px, built as LyraTabs renders it: each tab
// button in a wrapper of its own, named by its key, the selected one marked aria-selected. `add` and
// `remove` change the tabs as a render does, the selected key staying the same unless it is told otherwise.
function tabStrip({ selected, width = 250, count = 5 }) {
    const viewport = dom.el('div', { class: 'lyra-tabs__viewport' });
    let place = 0;
    let size = width;
    let keys = Array.from({ length: count }, (_, index) => `t${index}`);
    let selectedKey = `t${selected}`;
    const moves = [];
    const tabOf = key => viewport.querySelector(`[data-key="${key}"]`);
    const most = () => Math.max(0, keys.length * ITEM - size);
    const draw = () => {
        const before = viewport.children;
        viewport.children = [];
        for (const key of keys) {
            const wrapper = before.find(candidate => candidate.children[0].getAttribute('data-key') === key)
                ?? dom.el('div', { class: 'lyra-tabs__item' }, dom.el('button', { role: 'tab', 'data-key': key }));
            wrapper.children[0].setAttribute('aria-selected', String(key === selectedKey));
            wrapper.children[0].getBoundingClientRect = () => box(keys.indexOf(key) * ITEM - place, ITEM);
            viewport.append(wrapper);
        }
        // The browser itself keeps the position inside the strip when it gets shorter.
        place = Math.min(place, most());
    };
    Object.defineProperties(viewport, {
        clientWidth: { get: () => size },
        scrollWidth: { get: () => keys.length * ITEM },
        scrollLeft: { get: () => place, set: value => { place = Math.max(0, Math.min(most(), value)); } }
    });
    viewport.scrollBy = ({ left, behavior }) => { moves.push(behavior); viewport.scrollLeft = place + left; };
    viewport.getBoundingClientRect = () => box(0, size);
    draw();
    const start = dom.el('button', { class: 'lyra-tabs__scroll--start' });
    const end = dom.el('button', { class: 'lyra-tabs__scroll--end' });
    start.getBoundingClientRect = () => box(0, CHEVRON);
    end.getBoundingClientRect = () => box(size - CHEVRON, CHEVRON);
    const root = dom.el('div', {}, start, viewport, end);
    dom.body.append(root);
    const change = (next, key = selectedKey) => {
        const items = next.join() !== keys.join();
        const other = key !== selectedKey;
        keys = next;
        selectedKey = key;
        draw();
        mutate([
            ...(items ? [{ type: 'childList', target: viewport }] : []),
            ...(other && tabOf(key) ? [{ type: 'attributes', target: tabOf(key) }] : [])
        ]);
    };
    return {
        root, viewport, moves, tabOf,
        items: () => keys.map(tabOf),
        select: index => change(keys, `t${index}`),
        add: (at, key) => change([...keys.slice(0, at), key, ...keys.slice(at)]),
        remove: (key, next) => change(keys.filter(each => each !== key), next),
        scrollTo: value => { viewport.scrollLeft = value; viewport.fire('scroll', {}); },
        setWidth: value => { size = value; },
        inView: index => {
            const { left, right } = tabOf(`t${index}`).getBoundingClientRect();
            return left >= (start.hidden ? 0 : CHEVRON) && right <= size - (end.hidden ? 0 : CHEVRON);
        }
    };
}

test('the selected tab is in view and clear of the chevrons as soon as the strip is set up, the focus untouched', () => {
    for (const selected of [0, 1, 2, 3, 4]) {
        const tabs = tabStrip({ selected });
        const focused = document.activeElement;
        configureTabsOverflow(tabs.root);
        assert.ok(tabs.inView(selected), `tab ${selected}, scrolled by ${tabs.viewport.scrollLeft}`);
        assert.ok(tabs.moves.every(behavior => behavior === 'instant'));
        assert.equal(document.activeElement, focused);
        assert.ok(tabs.items().every(item => !item.focused));
        disposeTabsOverflow(tabs.root);
    }
});

test('a tab selected later is brought into view, and so is one of a strip laid out only after; a scroll is not undone', () => {
    const tabs = tabStrip({ selected: 0 });
    configureTabsOverflow(tabs.root);
    assert.deepEqual(observed, { childList: true, subtree: true, attributeFilter: ['aria-selected', 'data-key'] });
    tabs.select(4);
    assert.ok(tabs.inView(4));
    // The reader scrolls back by hand: a resize, or a change inside a tab, leaves the strip where it is.
    tabs.scrollTo(0);
    resize();
    mutate([{ type: 'childList', target: tabs.tabOf('t4') }]);
    assert.equal(tabs.viewport.scrollLeft, 0);

    const hidden = tabStrip({ selected: 3, width: 0 });
    configureTabsOverflow(hidden.root);
    assert.equal(hidden.moves.length, 0);
    hidden.setWidth(250);
    resize();
    assert.ok(hidden.inView(3));
});

test('a tab added or removed leaves the strip where the reader scrolled it', () => {
    const tabs = tabStrip({ selected: 9, count: 10 });
    configureTabsOverflow(tabs.root);
    tabs.scrollTo(0);
    const moves = tabs.moves.length;
    tabs.add(10, 'appended');
    tabs.add(0, 'first');
    tabs.remove('t3');
    tabs.remove('appended');
    // The same tabs drawn over the elements of others: the attributes move, the selected key does not.
    mutate([{ type: 'attributes', target: tabs.tabOf('t9') }]);
    assert.deepEqual([tabs.viewport.scrollLeft, tabs.moves.length], [0, moves]);
    // Half hidden by the reader's own scroll is not in view either.
    tabs.scrollTo(700);
    tabs.add(0, 'other');
    assert.deepEqual([tabs.viewport.scrollLeft, tabs.moves.length], [700, moves]);
});

test('a tab added or removed that hides the selected one that was in view brings it back, and only then', () => {
    const tabs = tabStrip({ selected: 1 });
    configureTabsOverflow(tabs.root);
    assert.equal(tabs.moves.length, 0);
    // Appended far away: the selected tab is still in view, nothing moves.
    tabs.add(5, 'far');
    assert.equal(tabs.moves.length, 0);
    // Two tabs before it push it off the end.
    tabs.add(0, 'a');
    tabs.add(0, 'b');
    assert.ok(tabs.inView(1), `scrolled by ${tabs.viewport.scrollLeft}`);
    assert.ok(tabs.moves.length > 0 && tabs.moves.every(behavior => behavior === 'instant'));

    // The last tab, in view at the stop, then under the chevron that a new last tab lights.
    const last = tabStrip({ selected: 4 });
    configureTabsOverflow(last.root);
    last.add(5, 'after');
    assert.ok(last.inView(4), `scrolled by ${last.viewport.scrollLeft}`);

    // The tab goes out of view while the strip is not drawn: it is back once the strip is.
    const hidden = tabStrip({ selected: 1 });
    configureTabsOverflow(hidden.root);
    hidden.setWidth(0);
    resize();
    hidden.add(0, 'a');
    hidden.add(0, 'b');
    assert.equal(hidden.moves.length, 0);
    hidden.setWidth(250);
    resize();
    assert.ok(hidden.inView(1), `scrolled by ${hidden.viewport.scrollLeft}`);
});

test('the selected tab removed, the one selected in its place is brought into view', () => {
    const tabs = tabStrip({ selected: 9, count: 10 });
    configureTabsOverflow(tabs.root);
    tabs.remove('t9', 't0');
    assert.ok(tabs.inView(0), `scrolled by ${tabs.viewport.scrollLeft}`);
    // Removed first, the next one selected by a later render.
    const moves = tabs.moves.length;
    tabs.remove('t0');
    assert.equal(tabs.moves.length, moves);
    tabs.select(8);
    assert.ok(tabs.inView(8), `scrolled by ${tabs.viewport.scrollLeft}`);
});
