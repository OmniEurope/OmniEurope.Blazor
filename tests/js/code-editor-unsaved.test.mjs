import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installMutationObserver, packageScriptUrl } from './dom-stub.mjs';
import { monacoEditor } from './monaco-stub.mjs';

// LyraCodeEditor with the Monaco engine and the update banner's automatic reload (lyra-new-version.js). Monaco types
// into a hidden text area whose content it resets itself after each key, so the banner, which compares a field with
// its value before the first key, would see nothing typed. The editor therefore announces, from its host element, every
// change the reader makes (UNSAVED_INPUT_EVENT, bubbling and composed); a change pushed by .NET (setValue) is not the
// reader's and announces nothing. Monaco itself is a double here: the real editor is not loaded by the unit tests.

let editor = null;
globalThis.window = globalThis;
installMutationObserver();
// The editor listens to the window for the acts that send at once; none is performed here.
globalThis.addEventListener = () => { };
globalThis.document = {};
globalThis.monaco = {
    editor: { create: (host, options) => editor = monacoEditor(options.value), defineTheme: () => { }, setTheme: () => { } },
    languages: { registerLinkProvider: () => ({ dispose: () => { } }) }
};
globalThis.getComputedStyle = () => ({ backgroundColor: 'rgb(255, 255, 255)' });
globalThis.matchMedia = () => ({ matches: false, addEventListener: () => { }, removeEventListener: () => { } });

const { mount, setValue } = await import(packageScriptUrl('lyra-code-editor.js'));
const { UNSAVED_INPUT_EVENT } = await import(packageScriptUrl('shared/unsaved-input.js'));

test('a change the reader makes in Monaco is announced from the host, a change from .NET is not', () => {
    const announced = [];
    const host = { closest: () => null, contains: () => true, dispatchEvent: event => { announced.push(event); return true; } };
    const dotnet = { invokeMethodAsync: () => Promise.resolve() };

    assert.equal(mount(host, dotnet, { value: 'select 1', language: 'sql' }), true);
    editor.changed();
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
    const host = { closest: () => null, contains: () => true, dispatchEvent: event => { announced.push(event); return true; } };
    assert.equal(mount(host, { invokeMethodAsync: () => Promise.resolve() }, { value: 'select 1', language: 'sql' }), true);

    setValue(host, 'select 2');
    setValue(host, 'select 3', false);
    setValue(host, 'select 4', true);
    // The reader had typed that very text: its steps still belong to the former record.
    setValue(host, 'select 4', true);
    setValue(host, 'select 4');

    assert.deepEqual(editor.written, [['edit', '2'], ['edit', '3'], ['set', 'select 4'], ['set', 'select 4']]);
    assert.deepEqual(announced, [], 'none of them is the reader typing');
});

test('the caret stays between the same letters, whatever .NET writes: the next letters do not go to the start', () => {
    const host = { closest: () => null, contains: () => true, dispatchEvent: () => true };
    const write = (from, caret, to, ...rest) => {
        const own = { ...host };
        assert.equal(mount(own, { invokeMethodAsync: () => Promise.resolve() }, { value: from }), true);
        editor.select(caret);
        setValue(own, to, ...rest);
        editor.type('|');
        return editor.text;
    };

    for (const rest of [[false, null], [true, null]]) {
        assert.equal(write('twoab', 5, 'twoab\n', ...rest), 'twoab|\n', 'a final end of line');
        assert.equal(write('twoab', 5, 'twoAb', ...rest), 'twoAb|', 'a letter before it');
        assert.equal(write('twoab', 5, 'Twoab\n', ...rest), 'Twoab|\n', 'a letter and a final end of line');
        assert.equal(write('two \nab ', 8, 'two\nAB\n', ...rest), 'two\nAB|\n', 'trimmed lines');
        assert.equal(write('two ', 4, 'Two ', ...rest), 'Two |', 'after a space that stays');
        assert.equal(write('two words', 3, 'two  words', ...rest), 'two|  words', 'at the caret');
        assert.equal(write('  a\n  b', 7, 'a\nb', ...rest), 'a\nb|', 'on another line');
        assert.equal(write('two', 3, 'another', ...rest), 'another|', 'a text that has nothing in common');
        assert.equal(write('', 0, 'another', ...rest), '|another', 'an empty one');
        assert.equal(write('a\u{1F600}', 3, 'a\u{1F601}', ...rest), 'a\u{1F601}|', 'two emoji that share half of their code');
    }

    editor = null;
    const own = { ...host };
    mount(own, { invokeMethodAsync: () => Promise.resolve() }, { value: 'one two' });
    editor.select(7, 4);
    setValue(own, 'ONE two');
    assert.deepEqual([editor.anchor(), editor.caret()], [4, 7], 'a selection too');
});

test('a Monaco that writes its own ends of line shows an answer to an answer', () => {
    const host = { closest: () => null, contains: () => true, dispatchEvent: () => true };
    const create = globalThis.monaco.editor.create;
    globalThis.monaco.editor.create = (element, options) => editor = monacoEditor(options.value, '\r\n');
    mount(host, { invokeMethodAsync: () => Promise.resolve() }, { value: 'two' });
    globalThis.monaco.editor.create = create;

    setValue(host, 'two\n', false, 'two');
    assert.equal(editor.text, 'two\r\n');
    setValue(host, 'two\n', false, 'two');
    assert.equal(editor.written.length, 1, 'already shown');
    setValue(host, 'two\n\n', false, 'two');
    assert.equal(editor.text, 'two\r\n\r\n');
});
