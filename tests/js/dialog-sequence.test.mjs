import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

// The focus return of a closed dialog waits for an animation frame: what opened in the meantime keeps the focus.
const { activateDialog, activateWindow, restoreFocus } = await import(packageScriptUrl('focus/dialog.js'));

function page() {
    const dom = installDom();
    globalThis.requestAnimationFrame = window.requestAnimationFrame;
    const opener = dom.el('button', { id: 'opener' });
    dom.body.append(opener);
    const elements = [opener];
    document.activeElement = opener;
    const open = (key, activate = activateDialog) => {
        const close = dom.el('button', { id: `close-${key}` });
        const dialog = dom.el('section', { role: 'dialog' }, close);
        dom.body.append(dom.el('div', {}, dialog));
        elements.push(close);
        activate(dialog, key);
        document.activeElement = close;
        return close;
    };
    // The page no longer holds the dialog: the browser moves the focus it held to the body.
    const remove = close => {
        close.isConnected = false;
        if (document.activeElement === close) {
            document.activeElement = document.body;
        }
    };
    const settle = async restored => {
        elements.forEach(element => { element.focused = false; });
        dom.runFrames();
        await restored;
        return elements.filter(element => element.focused).map(element => element.getAttribute('id'));
    };
    return { open, remove, settle };
}

test('a dialog opened just after another one closes keeps the focus, and gives it back to the first opener', async () => {
    for (const activate of [activateDialog, activateWindow]) {
        const { open, remove, settle } = page();
        const first = open('one');
        remove(first);
        const returned = restoreFocus('one');
        const second = open('two', activate);

        assert.deepEqual(await settle(returned), [], 'the second one keeps the focus');

        remove(second);
        assert.deepEqual(await settle(restoreFocus('two')), ['opener']);
    }
});

test('a dialog that opens before the closed one asks for its focus back keeps it too', async () => {
    const { open, remove, settle } = page();
    remove(open('early-one'));
    const second = open('early-two');

    assert.deepEqual(await settle(restoreFocus('early-one')), []);

    remove(second);
    assert.deepEqual(await settle(restoreFocus('early-two')), ['opener']);
});

test('a dialog opened over another one gives the focus back to it, not further', async () => {
    const { open, remove, settle } = page();
    const under = open('under');
    remove(open('over'));

    assert.deepEqual(await settle(restoreFocus('over')), ['close-under']);

    document.activeElement = under;
    remove(under);
    assert.deepEqual(await settle(restoreFocus('under')), ['opener']);
});

test('a later dialog that does not hold the focus stops no return, and one with an opener of its own keeps it', async () => {
    const { open, remove, settle } = page();
    const first = open('base');
    open('free', activateWindow);
    remove(first);
    document.activeElement = document.body;
    assert.deepEqual(await settle(restoreFocus('base')), ['opener']);

    const other = page();
    const lower = other.open('lower');
    const upper = other.open('upper', activateWindow);
    assert.deepEqual(await other.settle(restoreFocus('lower')), [], 'the focus is in the window above');
    other.remove(upper);
    assert.deepEqual(await other.settle(restoreFocus('upper')), [lower.getAttribute('id')]);
});
