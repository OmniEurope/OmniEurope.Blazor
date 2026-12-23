import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// LyraHtmlEditor and the update banner's automatic reload (lyra-new-version.js): a command of the editor writes the
// document by script, which raises no input event, so the surface announces the change (UNSAVED_INPUT_EVENT). The
// surface and the browser's editing commands are doubles here: only the announcement is proved.

const dom = installDom();
const selection = { rangeCount: 0, removeAllRanges: () => { }, addRange: () => { } };
Object.assign(document, {
    getSelection: () => selection,
    createRange: () => ({ selectNodeContents: () => { }, collapse: () => { } })
});
let command = () => { };
document.execCommand = name => {
    command(name);
    return true;
};

const { mount, exec, setHtml, read, dispose } = await import(packageScriptUrl('lyra-html-editor.js'));
const { UNSAVED_INPUT_EVENT } = await import(packageScriptUrl('shared/unsaved-input.js'));

const mounted = () => {
    const surface = dom.el('div', { class: 'lyra-html-editor__surface' });
    const announced = [];
    Object.assign(surface, { innerHTML: '', childNodes: [], announced, dispatchEvent: event => announced.push(event) });
    mount(surface, { invokeMethodAsync: () => Promise.resolve() }, '<p>a</p>', {});
    return surface;
};

test('a command that writes the document announces it from the surface, one that changes nothing does not', async () => {
    const surface = mounted();
    assert.equal(surface.announced.length, 0, 'the value the editor mounts with is not the reader typing');

    await exec(surface, 'bold');
    assert.equal(surface.announced.length, 0);

    command = () => { surface.innerHTML = '<p><b>a</b></p>'; };
    await exec(surface, 'bold');
    assert.equal(surface.announced.length, 1);
    assert.equal(surface.announced[0].type, UNSAVED_INPUT_EVENT);
    assert.equal(surface.announced[0].bubbles, true, 'it reaches the banner listening on the document');
    assert.equal(surface.announced[0].composed, true);
    command = () => { };
    dispose(surface);
});

test('a change the host made in the surface is announced when it is read, a value pushed by .NET only when the reader made it', () => {
    const surface = mounted();

    setHtml(surface, '<p>b</p>');
    assert.equal(surface.announced.length, 0, 'a value chosen by the host');
    assert.equal(read(surface), null);
    assert.equal(surface.announced.length, 0);

    setHtml(surface, '<p>a</p>', true);
    assert.equal(surface.announced.length, 1, 'undo, redo or a command of the host');

    surface.innerHTML = '<p>a</p><aside>note</aside>';
    assert.equal(read(surface), '<p>a</p><aside>note</aside>');
    assert.equal(surface.announced.length, 2);
    dispose(surface);
});

test('the source face announces from its text area what the toolbar, undo and redo wrote there', async () => {
    const { announceEdit } = await import(packageScriptUrl('lyraInterop.js'));
    const announced = [];
    announceEdit({ dispatchEvent: event => announced.push(event) });
    announceEdit(null);

    assert.equal(announced.length, 1, 'a text area already gone announces nothing');
    assert.equal(announced[0].type, UNSAVED_INPUT_EVENT);
    assert.equal(announced[0].bubbles && announced[0].composed, true);
});
