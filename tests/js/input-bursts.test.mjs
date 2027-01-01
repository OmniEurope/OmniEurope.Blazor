import assert from 'node:assert/strict';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';
import { installDom, installMutationObserver } from './dom-stub.mjs';

// The source face of LyraHtmlEditor (holdInputBursts and takeHeldInput of lyraInterop.js): the page does not see the
// input events of the text area one by one, one input with the final text is raised once the typing paused for
// quietMs, and takeHeldInput hands the held text over at once. The clock and the timers are the tests' own.
const wwwroot = path.resolve(import.meta.dirname, '../../src/LyraEuropa.Blazor/wwwroot');
installDom();
class FakeTextArea {
    constructor() {
        this.value = '';
        this.selectionStart = this.selectionEnd = 0;
        this.captureListeners = [];
        this.otherListeners = {};
        this.pageSaw = [];
    }

    addEventListener(type, listener, capture) {
        if (type === 'input' && capture === true) {
            this.captureListeners.push(listener);
        } else {
            (this.otherListeners[type] ??= []).push(listener);
        }
    }

    // Leaving the text area, or a key pressed in it: its own listeners only, the page is not part of it here.
    fire(type, init = {}) {
        for (const listener of this.otherListeners[type] ?? []) {
            listener({ type, ...init });
        }
    }

    // What the browser does for an input event: the capture listeners first, the page (Blazor's own) unless one stops it.
    type(value) {
        this.fire('beforeinput');
        this.value = value;
        this.dispatchEvent(new FakeEvent());
    }

    setRangeText(text, start, end) {
        this.value = this.value.slice(0, start) + text + this.value.slice(end);
        this.setSelectionRange(start, start + text.length);
    }

    setSelectionRange(start, end) {
        [this.selectionStart, this.selectionEnd] = [start, end];
    }

    dispatchEvent(event) {
        for (const listener of this.captureListeners) {
            listener(event);
        }

        if (!event.stopped) {
            this.pageSaw.push(this.value);
        }

        return true;
    }
}

class FakeEvent {
    constructor() {
        this.stopped = false;
    }

    stopPropagation() { this.stopped = true; }
}

// The window, where a press anywhere on the page is heard in its capture phase.
let pageListeners = [];
Object.assign(window, {
    addEventListener: (type, listener) => pageListeners.push({ type, listener }),
    removeEventListener: (type, listener) => { pageListeners = pageListeners.filter(heard => heard.type !== type || heard.listener !== listener); }
});
// The Navigation API of the browser: the same listeners do.
const navigation = {
    addEventListener: window.addEventListener,
    removeEventListener: window.removeEventListener,
    dispatchEvent: ({ type }) => onPage(type)
};
window.navigation = navigation;
// The reconnection display of Blazor Server, which a test shows and hides; the other tests never see it shown.
const indicator = new HTMLElement('div', { id: 'components-reconnect-modal' });
document.body.append(indicator);
const connection = installMutationObserver();
const cut = () => indicator.classList.add('components-reconnect-show');
const back = () => { indicator.classList.remove('components-reconnect-show'); connection.fire(); };
const onPage = (type, init = {}) => {
    for (const heard of [...pageListeners]) {
        if (heard.type === type) heard.listener({ type, ...init });
    }
};
const press = () => onPage('pointerdown');

globalThis.HTMLTextAreaElement = FakeTextArea;
globalThis.Event = class extends FakeEvent {};
let now = 0;
const timers = [];
globalThis.performance = { now: () => now };
globalThis.setTimeout = (callback, milliseconds) => { timers.push({ callback, at: now + milliseconds }); return timers.length; };
globalThis.clearTimeout = id => { if (id > 0 && timers[id - 1]) { timers[id - 1].callback = null; } };
const advance = milliseconds => {
    now += milliseconds;
    for (const timer of timers) {
        if (timer.callback && timer.at <= now) {
            const { callback } = timer;
            timer.callback = null;
            callback();
        }
    }
};

const { answerInput, dropFormerInput, holdInputBursts, takeHeldInput } = await import(pathToFileURL(path.join(wwwroot, 'lyraInterop.js')).href);

const watched = () => {
    const area = new FakeTextArea();
    holdInputBursts(area, 150);
    return area;
};

test('a single input reaches the page once the typing paused, with its text', () => {
    const area = watched();
    advance(1000);

    area.type('a');
    assert.deepEqual(area.pageSaw, []);
    advance(150);

    assert.deepEqual(area.pageSaw, ['a']);
});

test('the inputs of a burst are kept from the page and one input with the final text is raised after it', () => {
    const area = watched();
    advance(1000);

    area.type('a');
    for (let line = 2; line <= 200; line++) {
        advance(1);
        area.type('a'.repeat(line));
    }

    assert.deepEqual(area.pageSaw, []);
    advance(149);
    assert.deepEqual(area.pageSaw, []);
    advance(2);
    assert.deepEqual(area.pageSaw, ['a'.repeat(200)]);
});

test('the input raised after a burst is not held again', () => {
    const area = watched();
    advance(1000);
    area.type('ab');

    advance(200);

    assert.deepEqual(area.pageSaw, ['ab']);
    advance(1000);
    area.type('abc');
    advance(200);
    assert.deepEqual(area.pageSaw, ['ab', 'abc']);
});

test('takeHeldInput hands the held text over, once, and the page never sees it', () => {
    const area = watched();
    advance(1000);
    area.type('a');
    advance(1);
    area.type('ab');

    assert.equal(takeHeldInput(area), 'ab');
    assert.equal(takeHeldInput(area), null);
    advance(500);

    assert.deepEqual(area.pageSaw, []);
});

test('takeHeldInput with nothing held, or for an element that is not watched, answers null', () => {
    const area = watched();
    advance(1000);

    assert.equal(takeHeldInput(area), null);
    assert.equal(takeHeldInput(new FakeTextArea()), null);
    assert.equal(takeHeldInput(null), null);
});

test('takeHeldInput gives the last text raised, once: its event is lost when .NET removed the editor meanwhile', () => {
    const area = watched();
    area.type('a');
    advance(150);
    assert.deepEqual(area.pageSaw, ['a']);

    assert.equal(takeHeldInput(area), 'a');
    assert.equal(takeHeldInput(area), null);
});

test('a text raised too long ago to be on its way is no longer given by takeHeldInput', () => {
    const area = watched();
    area.type('a');
    advance(150);
    advance(35_000);

    assert.equal(takeHeldInput(area), null);
});

test('another text of the page is drawn by Blazor: what was held over the former one goes nowhere, and is told once', () => {
    const area = watched();
    advance(1000);
    area.type('last words');

    area.value = 'another record';
    assert.equal(dropFormerInput(area), true);
    advance(500);
    assert.deepEqual(area.pageSaw, []);
    assert.equal(takeHeldInput(area), null);

    area.value = 'a third one';
    assert.equal(dropFormerInput(area), false, 'nothing was held');
    assert.equal(area.value, 'a third one');
});

test('what is typed in the next text before .NET says it was shown stays there, and goes up', () => {
    const area = watched();
    advance(1000);
    area.type('last words');
    area.value = 'another record';
    area.type('another record x');

    // The call of .NET comes late, over a slow connection.
    assert.equal(dropFormerInput(area), true);
    assert.equal(area.value, 'another record x');
    advance(500);
    assert.deepEqual(area.pageSaw, ['another record x']);
});

test('the pause of a text held over the former one ends after the next one was drawn: nothing is raised', () => {
    const area = watched();
    advance(1000);
    area.type('last words');
    area.value = 'another record';

    advance(500);
    assert.deepEqual(area.pageSaw, []);
    assert.equal(dropFormerInput(area), true);
});

test('the answer to what was typed is shown and raised, so that Blazor knows what the text area holds', () => {
    const area = watched();
    advance(1000);
    area.type('two words');
    advance(200);

    answerInput(area, 'Two\r\nwords', 'two words', 150);
    assert.equal(area.value, 'Two\nwords');
    assert.deepEqual(area.pageSaw, ['two words', 'Two\nwords']);

    // The next one answers the same text: the area holds what .NET wrote, not something typed since.
    answerInput(area, 'TWO', 'two words', 150);
    assert.equal(area.value, 'TWO');
    advance(500);
    assert.deepEqual(area.pageSaw, ['two words', 'Two\nwords', 'TWO']);
});

test('a correction in several places leaves the caret between the same letters, and selects nothing', () => {
    const area = watched();
    advance(1000);
    area.type('<p>twoab</p>');
    advance(200);
    area.setSelectionRange(8, 8);

    answerInput(area, '<p>Twoab</p>\n', '<p>twoab</p>', 150);
    assert.equal(area.value, '<p>Twoab</p>\n');
    assert.deepEqual([area.selectionStart, area.selectionEnd], [8, 8]);
});

test('what is typed after the text that is answered stays, and goes up once', () => {
    const area = watched();
    advance(1000);
    area.type('two');
    advance(200);
    area.type('two words');

    answerInput(area, 'Two', 'two', 150);
    assert.equal(area.value, 'two words');
    advance(500);
    assert.deepEqual(area.pageSaw, ['two', 'two words']);
});

test('an older text put back by the page leaves what is on screen, which is raised again', () => {
    const area = watched();
    advance(1000);
    area.type('two');
    advance(200);
    area.type('two words');
    advance(200);

    document.activeElement = area;
    answerInput(area, 'two', 'two', 150);
    assert.equal(area.value, 'two words');
    assert.deepEqual(area.pageSaw, ['two', 'two words']);
    advance(200);
    assert.deepEqual(area.pageSaw, ['two', 'two words', 'two words'], 'the record had lost it');

    // The reader left the text area for a Cancel button: the page shows a saved text again.
    document.activeElement = document.body;
    answerInput(area, 'two', 'two', 150);
    assert.equal(area.value, 'two');
    advance(200);
    assert.deepEqual(area.pageSaw.slice(3), ['two']);
});

test('watching the same text area twice listens once', () => {
    const area = new FakeTextArea();
    holdInputBursts(area, 150);
    holdInputBursts(area, 150);

    assert.equal(area.captureListeners.length, 1);
});

test('a press anywhere on the page hands the held text to the page at once, before the press is handled', () => {
    const area = watched();
    advance(1000);
    area.type('a');
    advance(1);
    area.type('ab');

    // A host Save button pressed right after typing: the page has the final text before the click runs.
    press();
    assert.deepEqual(area.pageSaw, ['ab']);

    // Released once: neither the timer nor another press raises it again, and the page listener is gone.
    advance(500);
    press();
    assert.deepEqual(area.pageSaw, ['ab']);
    assert.equal(pageListeners.filter(heard => heard.type === 'pointerdown').length, 0);
});

test('leaving the text area hands the held text to the page at once', () => {
    const area = watched();
    advance(1000);
    area.type('abc');

    area.fire('blur');

    assert.deepEqual(area.pageSaw, ['abc']);
    advance(500);
    assert.deepEqual(area.pageSaw, ['abc']);
});

test('a shortcut hands the held text to the page at once, a plain key keeps holding it', () => {
    const area = watched();
    advance(1000);
    area.type('a');

    onPage('keydown', { key: 'b' });
    onPage('keydown', { key: '@', ctrlKey: true, altKey: true, getModifierState: name => name === 'AltGraph' });
    assert.deepEqual(area.pageSaw, [], 'AltGr types a character');

    onPage('keydown', { key: 's', ctrlKey: true });
    assert.deepEqual(area.pageSaw, ['a']);
});

test('Escape hands the held text to the page at once', () => {
    const area = watched();
    area.type('a');

    onPage('keydown', { key: 'Escape' });

    assert.deepEqual(area.pageSaw, ['a']);
});

test('a navigation hands the held text to the page at once, before the address changes', () => {
    const area = watched();
    area.type('a');

    navigation.dispatchEvent({ type: 'navigate' });

    assert.deepEqual(area.pageSaw, ['a']);
});

test('a text area taken out of the page keeps its text for .NET, which finds it by its key', () => {
    const area = new FakeTextArea();
    holdInputBursts(area, 150, 'key-1');
    area.type('last words');
    area.isConnected = false;

    // Nobody hears its events any more: neither the pause nor a blur may use the text up.
    advance(1000);
    area.fire('blur');
    assert.deepEqual(area.pageSaw, []);

    assert.equal(takeHeldInput(null, 'key-1'), 'last words');
    assert.equal(takeHeldInput(null, 'key-1'), null);
});

test('takeHeldInput also stops listening to the page', () => {
    const area = watched();
    advance(1000);
    area.type('a');

    assert.equal(takeHeldInput(area), 'a');

    assert.equal(pageListeners.filter(heard => heard.type === 'pointerdown').length, 0);
});

test('a text typed while the connection is lost stays held, and reaches the page once it is back, without another key', () => {
    const area = watched();
    area.type('a');
    cut();
    area.type('ab');
    advance(150);
    area.fire('blur');
    press();
    assert.deepEqual(area.pageSaw, [], 'Blazor could not send it: it would be lost');

    back();
    assert.deepEqual(area.pageSaw, ['ab']);
    connection.fire();
    advance(1000);
    assert.deepEqual(area.pageSaw, ['ab'], 'once');
});

test('a text held by a lost connection is still handed over by takeHeldInput, which ends the wait', () => {
    // The texts of the tests before are no longer watched.
    advance(35_000);
    const area = watched();
    area.type('a');
    cut();
    advance(150);

    assert.equal(takeHeldInput(area), 'a');
    assert.equal(connection.observers.filter(observer => observer.target).length, 0);
    back();
    assert.deepEqual(area.pageSaw, []);
});

test('a text raised in a connection already dead is raised again once it is back, and waits for nothing after that', () => {
    advance(35_000);
    const area = watched();
    area.type('a');
    advance(150);
    assert.deepEqual(area.pageSaw, ['a']);

    cut();
    connection.fire();
    advance(1000);
    assert.deepEqual(area.pageSaw, ['a'], 'not while it is down');
    back();
    assert.deepEqual(area.pageSaw, ['a', 'a']);

    advance(35_000);
    assert.equal(connection.observers.filter(observer => observer.target).length, 0);
    cut();
    connection.fire();
    back();
    assert.deepEqual(area.pageSaw, ['a', 'a'], 'too old to have been lost');
});

test('a text raised in a dead connection by a text area that left the page since is not held again', () => {
    advance(35_000);
    const area = watched();
    area.type('a');
    advance(150);
    area.isConnected = false;
    cut();
    connection.fire();
    back();
    assert.deepEqual(area.pageSaw, ['a']);
    assert.equal(takeHeldInput(area), 'a', 'left for .NET, which knows whether it came');
});
