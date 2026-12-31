import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installMutationObserver, packageScriptUrl } from './dom-stub.mjs';

// LyraCodeEditor with the Monaco engine and the update banner's automatic reload (lyra-new-version.js). Monaco types
// into a hidden text area whose content it resets itself after each key, so the banner, which compares a field with
// its value before the first key, would see nothing typed. The editor therefore announces, from its host element, every
// change the reader makes (UNSAVED_INPUT_EVENT, bubbling and composed); a change pushed by .NET (setValue) is not the
// reader's and announces nothing. Monaco itself is a double here: the real editor is not loaded by the unit tests.

let contentChanged = null;
const written = [];
const model = {
    getValue: () => 'select 1',
    getLanguageId: () => 'sql',
    getFullModelRange: () => ({}),
    // Monaco keeps its undo steps with the first, and forgets them with the second.
    pushEditOperations: (before, edits) => { written.push(['edit', edits[0].text]); contentChanged?.(); },
    setValue: text => { written.push(['set', text]); contentChanged?.(); }
};
const editor = {
    getModel: () => model,
    getValue: () => model.getValue(),
    getPosition: () => null,
    pushUndoStop: () => { },
    onDidChangeModelContent: handler => { contentChanged = handler; return { dispose: () => { } }; },
    onDidBlurEditorText: () => ({ dispose: () => { } }),
    onDidChangeCursorPosition: () => ({ dispose: () => { } })
};
globalThis.window = globalThis;
installMutationObserver();
// The editor listens to the window for the acts that send at once; none is performed here.
globalThis.addEventListener = () => { };
globalThis.document = {};
globalThis.monaco = {
    editor: { create: () => editor, defineTheme: () => { }, setTheme: () => { } },
    languages: { registerLinkProvider: () => ({ dispose: () => { } }) }
};
globalThis.getComputedStyle = () => ({ backgroundColor: 'rgb(255, 255, 255)' });
globalThis.matchMedia = () => ({ matches: false, addEventListener: () => { }, removeEventListener: () => { } });

const { mount, setValue } = await import(packageScriptUrl('lyra-code-editor.js'));
const { UNSAVED_INPUT_EVENT } = await import(packageScriptUrl('shared/unsaved-input.js'));

test('a change the reader makes in Monaco is announced from the host, a change from .NET is not', () => {
    const announced = [];
    const host = { closest: () => null, dispatchEvent: event => { announced.push(event); return true; } };
    const dotnet = { invokeMethodAsync: () => Promise.resolve() };

    assert.equal(mount(host, dotnet, { value: 'select 1', language: 'sql' }), true);
    contentChanged();
    assert.equal(announced.length, 1);
    assert.equal(announced[0].type, UNSAVED_INPUT_EVENT);
    assert.equal(announced[0].bubbles, true, 'it reaches the banner listening on the document');
    assert.equal(announced[0].composed, true, 'it leaves a shadow root the editor would be in');

    setValue(host, 'select 2');
    assert.equal(announced.length, 1, 'a value set by .NET is not the reader typing');
    assert.equal(UNSAVED_INPUT_EVENT, 'lyra-unsaved-input');
});

test('the text of another record takes the undo steps of the former one away, another text of the same record keeps them', () => {
    const announced = [];
    const host = { closest: () => null, dispatchEvent: event => { announced.push(event); return true; } };
    assert.equal(mount(host, { invokeMethodAsync: () => Promise.resolve() }, { value: 'select 1', language: 'sql' }), true);
    written.length = 0;

    setValue(host, 'select 2');
    setValue(host, 'select 3', false);
    setValue(host, 'select 4', true);
    // The reader had typed that very text: its steps still belong to the former record.
    setValue(host, 'select 1', true);
    setValue(host, 'select 1');

    assert.deepEqual(written, [['edit', 'select 2'], ['edit', 'select 3'], ['set', 'select 4'], ['set', 'select 1']]);
    assert.deepEqual(announced, [], 'none of them is the reader typing');
});
