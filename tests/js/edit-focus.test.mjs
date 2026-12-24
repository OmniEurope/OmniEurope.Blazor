import assert from 'node:assert/strict';
import { beforeEach, test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// focusEditor of grid/edit-focus.js: which field of a row the grid focuses once the row is in edit mode. The call comes after
// a round trip and, the first time, after the script itself: on a slow network the reader may already be typing.
const dom = installDom();
globalThis.HTMLInputElement ??= class {};
globalThis.HTMLTextAreaElement ??= class {};
const { focusEditor } = await import(packageScriptUrl('grid/edit-focus.js'));

// Multi-line fields: the DOM of the tests reads their selector whole.
const field = () => {
    const element = dom.el('textarea');
    element.focus = () => { document.activeElement = element; };
    return element;
};
const cell = (column, ...children) => {
    const element = dom.el('td', { 'data-lyra-col': column }, ...children);
    element.dataset.lyraCol = column;
    return element;
};
const grid = () => {
    const [name, country, elsewhere] = [field(), field(), field()];
    const viewport = dom.el('div', {}, dom.el('table', {}, dom.el('tbody', {},
        dom.el('tr', { 'data-lyra-edit-focus': 'true' }, cell('name', name), cell('country', country)),
        dom.el('tr', {}, cell('name', elsewhere)))));
    dom.body.append(viewport);
    return { viewport, name, country, elsewhere };
};

beforeEach(() => {
    dom.body.children = [];
    document.activeElement = dom.body;
});

test('a row that enters edit mode gives the focus to its first field, or to the one of the column named', () => {
    const { viewport, name, country } = grid();

    assert.equal(focusEditor(viewport), true);
    assert.equal(document.activeElement, name);

    document.activeElement = dom.body;
    assert.equal(focusEditor(viewport, 'country'), true);
    assert.equal(document.activeElement, country);
});

test('a field of the row entered before the call arrives keeps the focus, and the request is over', () => {
    const { viewport, country } = grid();
    country.focus();

    assert.equal(focusEditor(viewport), true);
    assert.equal(document.activeElement, country);

    assert.equal(focusEditor(viewport, 'name'), true);
    assert.equal(document.activeElement, country);
});

test('a field of another row does not keep the focus', () => {
    const { viewport, name, elsewhere } = grid();
    elsewhere.focus();

    focusEditor(viewport);

    assert.equal(document.activeElement, name);
});
