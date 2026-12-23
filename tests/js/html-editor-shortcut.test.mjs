import assert from 'node:assert/strict';
import { test } from 'node:test';
import { packageScriptUrl } from './dom-stub.mjs';

const { combination } = await import(packageScriptUrl('html-editor/shortcut.js'));

test('a key combination is written modifiers first, the letter or digit read from the physical key', () => {
    assert.equal(combination({ key: 'F2', code: 'F2' }), 'f2');
    assert.equal(combination({ key: '€', code: 'KeyE', ctrlKey: true, altKey: true }), 'ctrl+alt+e');
    assert.equal(combination({ key: '&', code: 'Digit1', metaKey: true, shiftKey: true }), 'ctrl+shift+1');
});
