import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// Escape in the filter of a grid column: the button of the outermost open filter takes the focus back before its panel
// closes, or the field that disappears drops it on the page. The real focus is proved in a browser
// (eng/scripts-probe/system-journal.mjs).
const dom = installDom();
globalThis.HTMLDetailsElement = class { };
const { attachFilterMenus, detachFilterMenus } = await import(packageScriptUrl('grid/filter-menus.js'));

// The browser's own part: focus() moves document.activeElement.
const focusable = element => {
    element.focus = options => {
        document.activeElement = element;
        element.focusOptions = options;
    };
    return element;
};

// The [open] attribute and the open property of a <details> are one thing.
const details = (...children) => {
    const element = dom.el('details', { 'data-lyra-popover': '' }, ...children);
    Object.defineProperty(element, 'open', {
        get: () => element.hasAttribute('open'),
        set: open => element.toggleAttribute('open', open)
    });
    // ":scope > summary" is beyond the selectors of the stub.
    const query = element.querySelector.bind(element);
    element.querySelector = selector => selector.startsWith(':scope > ')
        ? element.children.find(child => child.matches(selector.slice(':scope > '.length))) ?? null
        : query(selector);
    return element;
};

// A column filter that holds a checkable list, itself a popover.
const grid = () => {
    const option = focusable(dom.el('input'));
    const innerButton = focusable(dom.el('summary'));
    const inner = details(innerButton, option);
    const button = focusable(dom.el('summary'));
    const outer = details(button, inner);
    const elsewhere = focusable(dom.el('button'));
    const viewport = dom.el('div', {}, outer, elsewhere);
    dom.body.append(viewport);
    attachFilterMenus(viewport, false);
    return { viewport, outer, inner, button, option, elsewhere };
};

const press = key => dom.dispatch('keydown', { key, target: document.activeElement });

test('Escape in a column filter closes it and gives the focus back to its button, without scrolling', () => {
    const { viewport, outer, inner, button, option } = grid();
    outer.open = true;
    inner.open = true;
    option.focus();

    press('Escape');

    assert.equal(document.activeElement, button);
    assert.deepEqual(button.focusOptions, { preventScroll: true });
    assert.equal(outer.open || inner.open, false);
    detachFilterMenus(viewport);
});

test('Escape pressed elsewhere in the grid closes the filter and leaves the focus where it is', () => {
    const { viewport, outer, elsewhere } = grid();
    outer.open = true;
    elsewhere.focus();

    press('Escape');

    assert.equal(document.activeElement, elsewhere);
    assert.equal(outer.open, false);
    detachFilterMenus(viewport);
});

test('another key leaves the filter open', () => {
    const { viewport, outer, option } = grid();
    outer.open = true;
    option.focus();

    press('a');

    assert.equal(document.activeElement, option);
    assert.equal(outer.open, true);
    detachFilterMenus(viewport);
});
