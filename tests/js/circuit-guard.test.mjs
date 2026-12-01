import assert from 'node:assert/strict';
import { test } from 'node:test';
import { dotnetRecorder, installDom, packageScriptUrl } from './dom-stub.mjs';

// The scripts that call .NET on their own (the grid, the board, the log viewer) make no call while Blazor
// Server shows its connection as lost. The send failure itself happens inside blazor.web.js, where no catch
// of the package reaches it, and the promise of the call is then never settled: what is proved here is that
// no call is made during the cut, and that nothing stays held once the connection is back.
const load = file => import(packageScriptUrl(file));

// A page with the reconnection display of Blazor Server (the host's own element), shown or hidden by the test.
const fixture = () => {
    const dom = installDom();
    const indicator = dom.el('div', { id: 'components-reconnect-modal' });
    dom.body.append(indicator);
    return {
        dom,
        cut: () => indicator.classList.add('components-reconnect-show'),
        back: () => indicator.classList.remove('components-reconnect-show')
    };
};

// Listeners kept by type, so a test can fire the one the script set.
const listening = element => {
    const handlers = new Map();
    element.addEventListener = (type, handler) => handlers.set(type, handler);
    return (type, event) => handlers.get(type)?.(event);
};

test('notifyDotNet of the grid makes no call while the connection is lost, and calls again once it is back', async () => {
    const { notifyDotNet } = await load('grid/notify.js');
    const { cut, back } = fixture();
    const dotnet = dotnetRecorder();

    cut();
    notifyDotNet(() => true, dotnet, 'OnColumnResizedAsync', 'name', 120);
    assert.deepEqual(dotnet.calls, []);

    back();
    notifyDotNet(() => true, dotnet, 'OnColumnResizedAsync', 'name', 120);
    assert.deepEqual(dotnet.calls, [['OnColumnResizedAsync', 'name', 120]]);
});

test('a column asked to fit while the connection is lost is not left measuring: it fits once the connection is back', async () => {
    const { attachResize, autoFitColumn } = await load('grid/resize.js');
    const { dom, cut, back } = fixture();
    const viewport = dom.el('div');
    dom.body.append(viewport);
    // As Blazor does when its send failed: the call is recorded, its promise never settles.
    const calls = [];
    const dotnet = { invokeMethodAsync: (method, ...args) => { calls.push([method, ...args]); return new Promise(() => { }); } };
    attachResize(viewport, dotnet, 48);

    cut();
    autoFitColumn(viewport, 'name');
    assert.deepEqual(calls, [], 'no question is asked that could never be answered');

    back();
    autoFitColumn(viewport, 'name');
    assert.deepEqual(calls, [['GetColumnAutoFitTexts', 'name']], 'the column was not left measuring by the request made during the cut');
});

test('a key on a kanban card is still kept from the page during the cut, and is not sent to .NET', async () => {
    const { attach } = await load('omni-kanban.js');
    const { dom, cut, back } = fixture();
    const card = dom.el('div', { 'data-omni-kanban-card': 'card-1' });
    const root = dom.el('div', {}, dom.el('div', { 'data-omni-kanban-column': 'todo' }, card));
    dom.body.append(root);
    const fire = listening(root);
    const dotnet = dotnetRecorder();
    attach(root, dotnet);
    const press = () => {
        const event = { key: 'Enter', target: card, prevented: false, preventDefault() { this.prevented = true; } };
        fire('keydown', event);
        return event;
    };

    cut();
    assert.ok(press().prevented, 'Enter on a card never activates or scrolls the page');
    assert.deepEqual(dotnet.calls, []);

    back();
    press();
    assert.deepEqual(dotnet.calls, [['OnCardKey', 'card-1', 'Enter']]);
});

test('the log viewer reports no scroll while the connection is lost, and reports the next one once it is back', async () => {
    const { attach } = await load('omni-log-viewer.js');
    const { dom, cut, back } = fixture();
    const viewport = dom.el('div');
    Object.assign(viewport, { scrollTop: 0, scrollHeight: 400, clientHeight: 100 });
    dom.body.append(viewport);
    const fire = listening(viewport);
    const dotnet = dotnetRecorder();
    attach(viewport, dotnet, false);
    const scrollTo = top => {
        viewport.scrollTop = top;
        fire('scroll', {});
        dom.runFrames();
    };

    cut();
    scrollTo(50);
    assert.deepEqual(dotnet.calls, []);

    back();
    scrollTo(80);
    assert.deepEqual(dotnet.calls, [['OnViewportChangedAsync', 80, 100, false, false]]);
});

// A call to .NET the page cannot deliver any more (the reference already disposed, or the call refused
// once the circuit or the component is gone) is reported at the debug level with its method and error,
// never thrown and never left as an unhandled rejection.
const debugged = async run => {
    const original = console.debug;
    const lines = [];
    console.debug = (...values) => lines.push(values);
    try {
        await run();
        // The rejection handlers run as microtasks: a few turns let every one of them settle (the page's timers are stubbed).
        for (let turn = 0; turn < 5; turn++) await Promise.resolve();
    } finally {
        console.debug = original;
    }
    return lines;
};

test('invokeDotNet reports a reference already disposed and a refused call, and lets a delivered call through', async () => {
    const { invokeDotNet } = await load('shared/notify.js');
    const disposed = new Error('no tracked object');
    const refused = new Error('circuit gone');
    const delivered = dotnetRecorder();

    const lines = await debugged(() => {
        invokeDotNet({ invokeMethodAsync: () => { throw disposed; } }, 'OnFirst', 1);
        invokeDotNet({ invokeMethodAsync: () => Promise.reject(refused) }, 'OnSecond', 2);
        invokeDotNet(delivered, 'OnThird', 3);
    });

    assert.deepEqual(lines.map(([text, error]) => [text.includes('OnFirst') || text.includes('OnSecond'), error]), [[true, disposed], [true, refused]]);
    assert.deepEqual(delivered.calls, [['OnThird', 3]]);
});

test('notify makes no call during the cut and reports a refusal once the connection is back', async () => {
    const { notify } = await load('shared/notify.js');
    const { cut, back } = fixture();
    const refused = new Error('component released');
    let calls = 0;
    const dotnet = { invokeMethodAsync: () => { calls++; return Promise.reject(refused); } };

    cut();
    assert.equal(notify(dotnet, 'OnChanged'), false);
    assert.equal(calls, 0);

    back();
    let made;
    const lines = await debugged(() => { made = notify(dotnet, 'OnChanged'); });
    assert.equal(made, true);
    assert.equal(calls, 1);
    assert.equal(lines.length, 1);
    assert.ok(lines[0][0].includes('OnChanged'));
    assert.equal(lines[0][1], refused);
});

test('notifyDotNet of the grid reports the refusal of a call that lands after the detachment', async () => {
    const { notifyDotNet } = await load('grid/notify.js');
    fixture();
    const refused = new Error('no tracked object');
    const reference = { invokeMethodAsync: () => Promise.reject(refused) };

    const lines = await debugged(() => notifyDotNet(() => false, reference, 'OnViewportChangedAsync', 0, 100));
    assert.equal(lines.length, 1);
    assert.ok(lines[0][0].includes('OnViewportChangedAsync'));
});
