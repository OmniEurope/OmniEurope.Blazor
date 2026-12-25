import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// keepFocus: the application was asked to close a modal dialog (a press on the veil) and kept it open. The page is the
// one the focus module started with, since it follows the focus from its import on.
const dom = installDom();
const { activateDialog, keepFocus } = await import(packageScriptUrl('focus/dialog.js'));

const close = dom.el('button', { id: 'close' });
const field = dom.el('input', { id: 'field' });
const dialog = dom.el('section', { role: 'dialog' }, close, dom.el('div', { class: 'lyra-dialog__content', tabindex: '-1' }, field));
const main = dom.el('main', { tabindex: '-1' }, dom.el('div', {}, dialog));
dom.body.append(main);
activateDialog(dialog, 'kept', false);

const ask = () => {
    close.focused = false;
    field.focused = false;
    keepFocus('kept');
    return { close: close.focused, field: field.focused };
};

test('a focus lost to the page goes back into the dialog that stays open', () => {
    document.activeElement = document.body;
    assert.deepEqual(ask(), { close: true, field: false }, 'nothing known inside: as it opened');

    dom.dispatch('focusin', { target: field });
    assert.deepEqual(ask(), { close: false, field: true }, 'the field that held it');

    field.isConnected = false;
    assert.deepEqual(ask(), { close: true, field: false }, 'that field is gone');
    field.isConnected = true;

    document.activeElement = null;
    assert.deepEqual(ask(), { close: false, field: true });
});

test('a focus taken by the region of the page around the dialog goes back into it as well', () => {
    dom.dispatch('focusin', { target: field });
    dom.dispatch('focusin', { target: main });
    document.activeElement = main;
    assert.deepEqual(ask(), { close: false, field: true });
});

test('a focus held elsewhere is left alone, and a dialog that is not trapped is none of its business', () => {
    document.activeElement = dom.el('button', {});
    assert.deepEqual(ask(), { close: false, field: false }, 'a confirmation opened over the dialog');

    document.activeElement = dialog;
    assert.deepEqual(ask(), { close: false, field: false }, 'the dialog itself');

    document.activeElement = document.body;
    keepFocus('unknown');
    assert.equal(close.focused || field.focused, false);
});
