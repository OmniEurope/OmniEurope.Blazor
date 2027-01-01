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

// What holds the focus in the row: `build` returns the content of the country cell and the element focused.
const holding = build => {
    const { viewport, name, country } = grid();
    const { content, focused, active = focused } = build();
    const host = country.parentElement;
    host.children = [];
    host.append(content);
    document.activeElement = active;
    assert.equal(focusEditor(viewport), true);
    return { name, active };
};
const kept = build => {
    const { active } = holding(build);
    assert.equal(document.activeElement, active);
};
const moved = build => {
    const { name } = holding(build);
    assert.equal(document.activeElement, name);
};
const alone = element => ({ content: element, focused: element });

test('a list, a rich text field and an option of an open select keep the focus', () => {
    kept(() => alone(dom.el('select')));
    kept(() => alone(dom.el('div', { contenteditable: 'true' })));
    kept(() => {
        const option = dom.el('option');
        return { content: dom.el('select', {}, option), focused: option };
    });
    kept(() => {
        const surface = dom.el('div', { contenteditable: 'plaintext-only' });
        surface.isContentEditable = true;
        return alone(surface);
    });
});

test('a field drawn on a button, a summary or a div keeps the focus', () => {
    for (const role of ['combobox', 'switch', 'radio', 'slider', 'listbox']) {
        kept(() => alone(dom.el('button', { role })));
    }

    kept(() => {
        const summary = dom.el('summary', { class: 'lyra-input' });
        return { content: dom.el('details', {}, summary), focused: summary };
    });
});

test('a field inside a shadow root keeps the focus, and so does an element of its own that hides its inside', () => {
    kept(() => {
        const host = dom.el('x-field');
        host.shadowRoot = { activeElement: dom.el('textarea') };
        return alone(host);
    });
    kept(() => alone(dom.el('x-closed')));
    moved(() => {
        const host = dom.el('x-field');
        host.shadowRoot = { activeElement: dom.el('button') };
        return alone(host);
    });
});

test('the focus stays in a list or a calendar opened from a cell of the row', () => {
    kept(() => {
        const day = dom.el('button');
        return {
            content: dom.el('div', {}, dom.el('button', { 'aria-expanded': 'true' }), dom.el('div', { role: 'dialog' }, day)),
            focused: day
        };
    });
    kept(() => {
        const clear = dom.el('button');
        return { content: dom.el('details', { open: '' }, dom.el('summary'), clear), focused: clear };
    });
});

test('a button of the row, a control outside its data cells or a field that left it does not keep the focus', () => {
    moved(() => alone(dom.el('button')));
    moved(() => alone(dom.el('button', { class: 'lyra-data-grid__tree-toggle', 'aria-expanded': 'true' })));

    const { viewport, name } = grid();
    const row = name.parentElement.parentElement;
    const tick = field();
    const selection = dom.el('td', {}, tick);
    row.append(selection);
    tick.focus();
    focusEditor(viewport);
    assert.equal(document.activeElement, name);

    // The row was drawn anew while the call was on its way: the field entered belongs to the former one.
    const former = dom.el('tr', { 'data-lyra-edit-focus': 'true' }, cell('country', field()));
    document.activeElement = former.children[0].children[0];
    focusEditor(viewport);
    assert.equal(document.activeElement, name);
});
