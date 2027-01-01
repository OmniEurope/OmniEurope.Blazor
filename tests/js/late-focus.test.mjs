import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// The other calls that move the focus one round trip after the page changed: what the reader entered meanwhile keeps it.
const dom = installDom();
globalThis.HTMLDetailsElement = class { };
globalThis.requestAnimationFrame = window.requestAnimationFrame;
const { activateDialog, restoreFocus } = await import(packageScriptUrl('focus/dialog.js'));

const focusable = (name, attributes, ...children) => {
    const element = dom.el(name, attributes, ...children);
    element.focus = () => { document.activeElement = element; };
    return element;
};

const surface = () => {
    const close = focusable('button');
    const field = focusable('input');
    const content = dom.el('div', { class: 'lyra-dialog__content' }, field);
    const dialog = focusable('div', { role: 'dialog' }, close, content);
    const veil = dom.el('div', {}, dialog);
    dom.body.append(veil);
    return { dialog, close, field, veil };
};

let key = 0;

test('a dialog leaves a field of its own that the reader entered before its script arrived', () => {
    for (const initialFocus of [undefined, 'content', 'panel']) {
        const { dialog, field } = surface();
        field.focus();

        activateDialog(dialog, `entered-${++key}`, false, initialFocus);

        assert.equal(document.activeElement, field, String(initialFocus));
    }
});

test('a dialog still takes the focus from its own button and from the page', () => {
    const { dialog, close, field } = surface();
    close.focus();
    activateDialog(dialog, `button-${++key}`, false, 'content');
    assert.equal(document.activeElement, field);

    const other = surface();
    const outside = focusable('input');
    dom.body.append(outside);
    outside.focus();
    activateDialog(other.dialog, `outside-${++key}`, false);
    assert.equal(document.activeElement, other.close);
});

// The dialog is closed: its markup left the page, then the script is asked to give the focus back.
const closed = () => {
    const opener = focusable('button');
    const field = focusable('input');
    dom.body.append(opener, field);
    opener.focus();
    const { dialog, veil } = surface();
    const name = `closed-${++key}`;
    activateDialog(dialog, name, false);
    dom.body.children = dom.body.children.filter(child => child !== veil);
    document.activeElement = dom.body;
    return { name, opener, field };
};

test('a closed dialog leaves the field of the page the reader went on to', async () => {
    const { name, field } = closed();
    field.focus();

    const done = restoreFocus(name);
    dom.runFrames();
    await done;

    assert.equal(document.activeElement, field);
});

test('a closed dialog gives the focus back when the reader is in no field', async () => {
    const { name, opener } = closed();

    const done = restoreFocus(name);
    dom.runFrames();
    await done;

    assert.equal(document.activeElement, opener);
});

test('the cell editor of a spreadsheet keeps the caret of a reader already in it', async () => {
    const calls = [];
    globalThis.HTMLInputElement = class {
        value = 'abc';
        focus() { document.activeElement = this; }
        setSelectionRange(start, end) { calls.push([start, end]); }
    };
    const { focusEditor } = await import(packageScriptUrl('lyra-spreadsheet.js'));
    const editor = new globalThis.HTMLInputElement();

    focusEditor(editor);
    assert.deepEqual(calls, [[3, 3]]);

    focusEditor(editor);
    assert.deepEqual(calls, [[3, 3]]);
});

test('the body of a wizard step takes the focus, unless the reader is already in one of its fields', async () => {
    const { focusWizardBody } = await import(packageScriptUrl('lyraInterop.js'));
    const field = focusable('textarea');
    const next = focusable('button');
    const body = focusable('div', {}, field);
    dom.body.append(body, next);

    next.focus();
    focusWizardBody(body);
    assert.equal(document.activeElement, body);

    field.focus();
    focusWizardBody(body);
    assert.equal(document.activeElement, field);
});
