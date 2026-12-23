import assert from 'node:assert/strict';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';
import { installDom } from './dom-stub.mjs';

const wwwroot = path.resolve(import.meta.dirname, '../../src/LyraEuropa.Blazor/wwwroot');

test('a button disabled by its fieldset is out of the focus cycle', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const first = dom.el('button', { id: 'first' });
    const blocked = dom.el('button', { id: 'blocked' });
    const last = dom.el('button', { id: 'last' });
    const dialog = dom.el('div', { role: 'dialog' }, first, dom.el('fieldset', { disabled: '' }, blocked), last);
    dom.body.append(dialog);

    assert.deepEqual(focusableElements(dialog).map(element => element.getAttribute('id')), ['first', 'last']);
});

test('a button of an enabled fieldset stays in the focus cycle', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const inside = dom.el('button', { id: 'inside' });
    const dialog = dom.el('div', { role: 'dialog' }, dom.el('fieldset', {}, inside));
    dom.body.append(dialog);

    assert.deepEqual(focusableElements(dialog).map(element => element.getAttribute('id')), ['inside']);
});

const ids = elements => elements.map(element => element.getAttribute('id'));

test('a closed details takes one tab stop, its summary, and none for the fields of its panel', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const before = dom.el('button', { id: 'before' });
    const summary = dom.el('summary', { id: 'summary' });
    const filter = dom.el('input', { id: 'filter', type: 'search' });
    const option = dom.el('input', { id: 'option', type: 'checkbox' });
    const after = dom.el('button', { id: 'after' });
    const dialog = dom.el('div', { role: 'dialog' }, before, dom.el('details', {}, summary, dom.el('div', {}, filter, option)), after);
    dom.body.append(dialog);

    assert.deepEqual(ids(focusableElements(dialog)), ['before', 'summary', 'after']);
});

test('an open details keeps its summary and the fields of its panel in the focus cycle', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const dialog = dom.el('div', { role: 'dialog' },
        dom.el('details', { open: '' }, dom.el('summary', { id: 'summary' }), dom.el('div', {}, dom.el('input', { id: 'filter' }), dom.el('input', { id: 'option' }))),
        dom.el('button', { id: 'after' }));
    dom.body.append(dialog);

    assert.deepEqual(ids(focusableElements(dialog)), ['summary', 'filter', 'option', 'after']);
});

test('what an open details holds is out of the cycle while a details around it is closed', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const inner = dom.el('details', { open: '' }, dom.el('summary', { id: 'inner-summary' }), dom.el('input', { id: 'inner-field' }));
    const dialog = dom.el('div', { role: 'dialog' },
        dom.el('details', {}, dom.el('summary', { id: 'outer-summary' }), inner),
        dom.el('button', { id: 'after' }));
    dom.body.append(dialog);

    assert.deepEqual(ids(focusableElements(dialog)), ['outer-summary', 'after']);
});

test('a summary that is not the first of its details, or a disabled one, is not a tab stop', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const dialog = dom.el('div', { role: 'dialog' },
        dom.el('details', { open: '' }, dom.el('summary', { id: 'first' }), dom.el('summary', { id: 'second' })),
        dom.el('details', {}, dom.el('summary', { id: 'disabled', tabindex: '-1' })));
    dom.body.append(dialog);

    assert.deepEqual(ids(focusableElements(dialog)), ['first']);
});

test('the sentinel of a dialog without any focusable element hands the focus to the dialog itself, at both edges', async () => {
    const dom = installDom();
    const { focusBoundary } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const sentinel = dom.el('button', { 'data-focus-sentinel': '' });
    const dialog = dom.el('div', { role: 'dialog', tabindex: '-1' }, sentinel, dom.el('p', { text: 'Veuillez patienter.' }));
    dom.body.append(dialog);

    focusBoundary(dialog, true);
    assert.ok(dialog.focused, 'coming in backwards, the focus does not stay on the sentinel');
    dialog.focused = false;
    focusBoundary(dialog, false);
    assert.ok(dialog.focused);
});

test('the sentinels of a dialog hand the focus to its last and to its first element', async () => {
    const dom = installDom();
    const { focusBoundary } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const first = dom.el('button', { id: 'first' });
    const last = dom.el('button', { id: 'last' });
    const dialog = dom.el('div', { role: 'dialog', tabindex: '-1' }, first, last);
    dom.body.append(dialog);

    focusBoundary(dialog, true);
    assert.ok(last.focused && !first.focused && !dialog.focused);
    focusBoundary(dialog, false);
    assert.ok(first.focused && !dialog.focused);
});

test('editable content, frames and media controls are tab stops; what is not editable is none', async () => {
    const dom = installDom();
    const { focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const dialog = dom.el('div', { role: 'dialog' },
        dom.el('div', { id: 'editor', contenteditable: 'true' }, dom.el('span', { id: 'nested', contenteditable: 'true' })),
        dom.el('div', { id: 'locked', contenteditable: 'false' }, dom.el('span', { id: 'island', contenteditable: 'plaintext-only' })),
        dom.el('iframe', { id: 'frame' }),
        dom.el('audio', { id: 'audio', controls: '' }),
        dom.el('video', { id: 'video', controls: '' }),
        dom.el('video', { id: 'silent' }),
        dom.el('div', { id: 'skipped', contenteditable: '', tabindex: '-1' }));
    dom.body.append(dialog);

    assert.deepEqual(ids(focusableElements(dialog)), ['editor', 'island', 'frame', 'audio', 'video']);
});

// The click a browser sends the backdrop after a press inside the dialog released on it.
// The double fire() of the stub copies the event, so what was stopped is recorded on this very object.
const clickOn = target => {
    const event = { target, stopped: false, stopPropagation: () => { event.stopped = true; } };
    return event;
};

test('a press begun inside the dialog and released on the backdrop sends the backdrop no click', async () => {
    const dom = installDom();
    const { activateDialog, restoreFocus } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const field = dom.el('input', {});
    const dialog = dom.el('div', { role: 'dialog' }, field);
    const backdrop = dom.el('div', {}, dialog);
    dom.body.append(backdrop);
    activateDialog(dialog, 'drag', false);
    const click = () => {
        const event = clickOn(backdrop);
        backdrop.fire('click', event);
        return event.stopped;
    };

    assert.equal(click(), false, 'a click without any press closes as before');
    backdrop.fire('pointerdown', { target: field });
    assert.equal(click(), true, 'the selection dragged out of the field keeps the dialog');
    backdrop.fire('pointerdown', { target: backdrop });
    assert.equal(click(), false, 'a press on the backdrop closes');

    // A host that kept the dialog open has had its focus restored: the backdrop stays guarded.
    globalThis.requestAnimationFrame = window.requestAnimationFrame;
    const restored = restoreFocus('drag');
    dom.runFrames();
    await restored;
    backdrop.fire('pointerdown', { target: field });
    assert.equal(click(), true);
});

test('a frame is a tab stop but never takes the focus as the dialog opens, whatever the initial focus asked', async () => {
    for (const initialFocus of [undefined, 'content']) {
        const dom = installDom();
        const { activateDialog, focusableElements } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
        const frame = dom.el('iframe', { id: 'frame' });
        const after = dom.el('button', { id: 'after' });
        const dialog = dom.el('section', { role: 'dialog' }, dom.el('div', { class: 'lyra-dialog__content', tabindex: '-1' }, frame, after));
        dom.body.append(dom.el('div', {}, dialog));

        activateDialog(dialog, `frame-${initialFocus}`, false, initialFocus);

        assert.ok(after.focused && !frame.focused, String(initialFocus));
        assert.deepEqual(ids(focusableElements(dialog)), ['frame', 'after']);
    }
});

test('a dialog holding nothing but a frame puts the focus on its content area, or on itself when it can take it', async () => {
    const { activateDialog } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    for (const [key, attributes, own] of [['frame-only', {}, false], ['frame-only-panel', { tabindex: '-1' }, true]]) {
        const dom = installDom();
        const content = dom.el('div', { class: 'lyra-dialog__content', tabindex: '-1' }, dom.el('iframe', {}));
        const dialog = dom.el('section', { role: 'dialog', ...attributes }, content);
        dom.body.append(dom.el('div', {}, dialog));

        activateDialog(dialog, key, false);

        assert.equal(content.focused, !own);
        assert.equal(dialog.focused, own);
    }
});

test('a popover opens on its first control, never on a frame, and on its panel when it holds nothing else', async () => {
    const { attachPopover, detachPopover } = await import(pathToFileURL(path.join(wwwroot, 'focus/popover.js')).href);
    for (const withButton of [true, false]) {
        const dom = installDom();
        const frame = dom.el('iframe', {});
        const button = dom.el('button', {});
        const panel = dom.el('div', { tabindex: '-1' }, frame, ...(withButton ? [button] : []));
        const root = dom.el('div', {}, panel);
        dom.body.append(root);

        attachPopover(root, panel, {}, `popover-${withButton}`);
        detachPopover(`popover-${withButton}`, false);

        assert.equal(frame.focused, false);
        assert.equal(button.focused, withButton);
        assert.equal(panel.focused, !withButton);
    }
});

test('a Tab the content already handled moves the focus nowhere else, any other goes to the next stop', async () => {
    const dom = installDom();
    const { activateDialog } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
    const editor = dom.el('div', { contenteditable: 'true' });
    const next = dom.el('button', {});
    const dialog = dom.el('div', { role: 'dialog' }, editor, next);
    dom.body.append(dom.el('div', {}, dialog));
    activateDialog(dialog, 'handled-tab', false);
    document.activeElement = editor;
    let taken = 0;
    const tab = defaultPrevented => dialog.fire('keydown', { key: 'Tab', defaultPrevented, preventDefault: () => { taken++; }, stopPropagation() { } });

    tab(true);
    assert.equal(next.focused, false);
    assert.equal(taken, 0);

    tab(false);
    assert.equal(next.focused, true);
    assert.equal(taken, 1);
});

// A dialog whose only stops are frames. A key pressed inside a frame never reaches the dialog: the focus that leaves
// the frames has to land on the dialog itself, or Escape is never heard again.
for (const [direction, shiftKey, reached] of [['Tab', false, 'first-frame'], ['Shift+Tab', true, 'last-frame']]) {
    test(`${direction} out of the frames of a dialog that holds nothing else stops on the dialog, then goes on to them`, async () => {
        const { activateDialog, focusBoundary } = await import(pathToFileURL(path.join(wwwroot, 'focus/dialog.js')).href);
        for (const [key, attributes] of [['content', {}], ['panel', { tabindex: '-1' }]]) {
            const dom = installDom();
            const frames = ['first-frame', 'last-frame'].map(id => dom.el('iframe', { id }));
            const content = dom.el('div', { class: 'lyra-dialog__content', tabindex: '-1' }, ...frames);
            const dialog = dom.el('section', { role: 'dialog', ...attributes }, content);
            dom.body.append(dom.el('div', {}, dialog));
            activateDialog(dialog, `frames-${direction}-${key}`, false);
            const rest = key === 'panel' ? dialog : content;
            const landing = act => {
                [dialog, content, ...frames].forEach(element => { element.focused = false; });
                act();
                return [dialog, content, ...frames].filter(element => element.focused);
            };
            const press = () => dialog.fire('keydown', { key: 'Tab', shiftKey, defaultPrevented: false, preventDefault() { }, stopPropagation() { } });

            assert.deepEqual(landing(() => focusBoundary(dialog, shiftKey)), [rest], 'the browser left the last frame for the sentinel');
            document.activeElement = shiftKey ? frames[0] : frames[1];
            assert.deepEqual(landing(press), [rest], 'from the frame at the edge');
            document.activeElement = rest;
            assert.deepEqual(ids(landing(press)), [reached], 'from the dialog');
        }
    });
}
