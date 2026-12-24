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
// button in a wrapper of its own, the selected one marked aria-selected.
function tabStrip({ selected, width = 250, count = 5 }) {
    const items = Array.from({ length: count }, (_, index) =>
        dom.el('button', { role: 'tab', 'aria-selected': String(index === selected) }));
    const viewport = dom.el('div', { class: 'lyra-tabs__viewport' }, ...items.map(item => dom.el('div', { class: 'lyra-tabs__item' }, item)));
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
    const start = dom.el('button', { class: 'lyra-tabs__scroll--start' });
    const end = dom.el('button', { class: 'lyra-tabs__scroll--end' });
    start.getBoundingClientRect = () => box(0, CHEVRON);
    end.getBoundingClientRect = () => box(size - CHEVRON, CHEVRON);
    const root = dom.el('div', {}, start, viewport, end);
    dom.body.append(root);
    const select = index => {
        items.forEach((item, each) => item.setAttribute('aria-selected', String(each === index)));
        mutate([{ type: 'attributes', target: items[index] }]);
    };
    const inView = index => {
        const { left, right } = items[index].getBoundingClientRect();
        return left >= (start.hidden ? 0 : CHEVRON) && right <= size - (end.hidden ? 0 : CHEVRON);
    };
    return { root, viewport, items, moves, select, inView, setWidth: value => { size = value; } };
}

test('the selected tab is in view and clear of the chevrons as soon as the strip is set up, the focus untouched', () => {
    for (const selected of [0, 1, 2, 3, 4]) {
        const tabs = tabStrip({ selected });
        const focused = document.activeElement;
        configureTabsOverflow(tabs.root);
        assert.ok(tabs.inView(selected), `tab ${selected}, scrolled by ${tabs.viewport.scrollLeft}`);
        assert.ok(tabs.moves.every(behavior => behavior === 'instant'));
        assert.equal(document.activeElement, focused);
        assert.ok(tabs.items.every(item => !item.focused));
        disposeTabsOverflow(tabs.root);
    }
});

test('a tab selected later is brought into view, and so is one of a strip laid out only after; a scroll is not undone', () => {
    const tabs = tabStrip({ selected: 0 });
    configureTabsOverflow(tabs.root);
    assert.deepEqual(observed, { childList: true, subtree: true, attributeFilter: ['aria-selected'] });
    tabs.select(4);
    assert.ok(tabs.inView(4));
    // The reader scrolls back by hand: a resize, or a change inside a tab, leaves the strip where it is.
    tabs.viewport.scrollLeft = 0;
    tabs.viewport.fire('scroll', {});
    resize();
    mutate([{ type: 'childList', target: tabs.items[4] }]);
    assert.equal(tabs.viewport.scrollLeft, 0);

    const hidden = tabStrip({ selected: 3, width: 0 });
    configureTabsOverflow(hidden.root);
    assert.equal(hidden.moves.length, 0);
    hidden.setWidth(250);
    resize();
    assert.ok(hidden.inView(3));
});
