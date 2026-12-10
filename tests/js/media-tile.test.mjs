import assert from 'node:assert/strict';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';
import { installMutationObserver } from './dom-stub.mjs';

// The video tile script (omni-media-tile.js): the rectangle the video picture occupies in its box (contain and cover,
// landscape and portrait videos in landscape and portrait boxes), the export size cap, and the module on a stand-in tile
// (the stream set and cleared, the rectangle written as custom properties on the overlay and removed without a picture,
// the full-screen state told to .NET, the export refused without a frame). What a real video decodes, where the browser puts
// the picture and the pixels of an export stay with the showcase probe (eng/scripts-probe/media-tile.mjs).
const wwwroot = path.resolve(import.meta.dirname, '../../src/OmniEurope.Blazor/wwwroot');
const mediaTile = await import(pathToFileURL(path.join(wwwroot, 'omni-media-tile.js')).href);
const { pictureRect, exportSize } = mediaTile;

const close = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-9, `${actual} is not ${expected}`);
const assertRect = (actual, expected) => {
    close(actual.left, expected.left);
    close(actual.top, expected.top);
    close(actual.width, expected.width);
    close(actual.height, expected.height);
};

// ----- pictureRect -----------------------------------------------------------------------------------------------

test('contain: a 4:3 video in a 16:9 box keeps its height and leaves bands on the sides', () => {
    assertRect(pictureRect(1600, 900, 640, 480, 'contain'), { left: 200, top: 0, width: 1200, height: 900 });
});

test('cover: a 4:3 video in a 16:9 box keeps its width and overflows above and below', () => {
    assertRect(pictureRect(1600, 900, 640, 480, 'cover'), { left: 0, top: -150, width: 1600, height: 1200 });
});

test('contain: a 16:9 video in a 16:9 box fills it, whatever the size', () => {
    assertRect(pictureRect(320, 180, 1920, 1080, 'contain'), { left: 0, top: 0, width: 320, height: 180 });
});

test('contain: a landscape video in a portrait box has bands above and below', () => {
    assertRect(pictureRect(300, 600, 1600, 900, 'contain'), { left: 0, top: 215.625, width: 300, height: 168.75 });
});

test('cover: a landscape video in a portrait box overflows on the sides', () => {
    assertRect(pictureRect(300, 600, 1600, 900, 'cover'), { left: -(1066.6666666666667 - 300) / 2, top: 0, width: 1066.6666666666667, height: 600 });
});

test('contain: a portrait video in a landscape box has bands on the sides', () => {
    assertRect(pictureRect(800, 450, 720, 1280, 'contain'), { left: (800 - 253.125) / 2, top: 0, width: 253.125, height: 450 });
});

test('cover: a portrait video in a landscape box overflows above and below', () => {
    assertRect(pictureRect(800, 450, 720, 1280, 'cover'), { left: 0, top: (450 - 1422.2222222222222) / 2, width: 800, height: 1422.2222222222222 });
});

test('contain and cover agree when the video and the box have the same ratio', () => {
    assertRect(pictureRect(400, 400, 1080, 1080, 'contain'), pictureRect(400, 400, 1080, 1080, 'cover'));
});

test('contain is the fit of anything that is not cover', () => {
    assertRect(pictureRect(1600, 900, 640, 480, undefined), pictureRect(1600, 900, 640, 480, 'contain'));
    assertRect(pictureRect(1600, 900, 640, 480, 'fill'), pictureRect(1600, 900, 640, 480, 'contain'));
});

test('the picture is centred: the bands on both sides are equal, and so are the cut-off parts', () => {
    const contain = pictureRect(1000, 500, 300, 300, 'contain');
    close(contain.left, 1000 - contain.left - contain.width);
    const cover = pictureRect(1000, 500, 300, 300, 'cover');
    close(cover.top, 500 - cover.top - cover.height);
});

test('there is no rectangle while a size is not above zero', () => {
    assert.equal(pictureRect(0, 900, 640, 480, 'contain'), null);
    assert.equal(pictureRect(1600, 0, 640, 480, 'contain'), null);
    assert.equal(pictureRect(1600, 900, 0, 480, 'contain'), null);
    assert.equal(pictureRect(1600, 900, 640, 0, 'cover'), null);
    assert.equal(pictureRect(Number.NaN, 900, 640, 480, 'cover'), null);
});

// ----- exportSize ------------------------------------------------------------------------------------------------

test('the export keeps the native size up to 8192 on the longest side', () => {
    assert.deepEqual(exportSize(640, 480), { width: 640, height: 480 });
    assert.deepEqual(exportSize(8192, 4000), { width: 8192, height: 4000 });
});

test('the export scales a larger frame down with its ratio so the longest side is 8192', () => {
    assert.deepEqual(exportSize(16384, 8192), { width: 8192, height: 4096 });
    assert.deepEqual(exportSize(4000, 12288), { width: 2667, height: 8192 });
});

test('the export never has a side under one pixel', () => {
    assert.deepEqual(exportSize(100000, 1), { width: 8192, height: 1 });
});

// ----- The module on a stand-in tile -----------------------------------------------------------------------------

class FakeOverlay {
    properties = new Map();
    style = {
        setProperty: (name, value) => this.properties.set(name, value),
        removeProperty: name => this.properties.delete(name)
    };
}

const makeTile = ({ boxWidth = 1600, boxHeight = 900, videoWidth = 640, videoHeight = 480, fit = 'contain' } = {}) => {
    const listeners = {};
    const video = {
        srcObject: null,
        muted: true,
        videoWidth,
        videoHeight,
        readyState: 4,
        played: 0,
        addEventListener: (type, listener) => { listeners[type] = listener; },
        removeEventListener: type => { delete listeners[type]; },
        getBoundingClientRect: () => ({ width: boxWidth, height: boxHeight }),
        play() { this.played++; return Promise.resolve(); }
    };
    const overlay = new FakeOverlay();
    const root = {
        dataset: { omniMediaFit: fit },
        querySelector: selector => (selector === 'video' ? video : selector === '[data-omni-media-picture]' ? overlay : null),
        withoutOverlay() { this.querySelector = selector => (selector === 'video' ? video : null); }
    };
    return { root, video, overlay, listeners };
};

const installPage = () => {
    const state = { observed: [], disconnected: 0, documentListeners: {}, fullscreenElement: null };
    globalThis.ResizeObserver = class {
        constructor(callback) { state.callback = callback; }
        observe(element) { state.observed.push(element); }
        disconnect() { state.disconnected++; }
    };
    globalThis.document = {
        get fullscreenElement() { return state.fullscreenElement; },
        addEventListener: (type, listener) => { state.documentListeners[type] = listener; },
        removeEventListener: type => { delete state.documentListeners[type]; },
        exitFullscreen: async () => { state.fullscreenElement = null; }
    };
    return state;
};

const dotnetOf = told => ({ invokeMethodAsync: (method, ...values) => { told.push([method, ...values]); return Promise.resolve(); } });

test('setStream sets the stream as srcObject, plays it and places the overlay on the picture', () => {
    installPage();
    const { root, video, overlay } = makeTile();
    mediaTile.attach(root, dotnetOf([]));
    const stream = { id: 'stream' };

    mediaTile.setStream(root, stream);

    assert.equal(video.srcObject, stream);
    assert.equal(video.played, 1);
    assert.equal(overlay.properties.get('--omni-media-picture-left'), '200px');
    assert.equal(overlay.properties.get('--omni-media-picture-top'), '0px');
    assert.equal(overlay.properties.get('--omni-media-picture-width'), '1200px');
    assert.equal(overlay.properties.get('--omni-media-picture-height'), '900px');
});

test('cover writes the whole picture, overflowing the box', () => {
    installPage();
    const { root, overlay } = makeTile({ fit: 'cover' });
    mediaTile.attach(root, dotnetOf([]));

    mediaTile.setStream(root, {});

    assert.equal(overlay.properties.get('--omni-media-picture-top'), '-150px');
    assert.equal(overlay.properties.get('--omni-media-picture-height'), '1200px');
});

test('clearing the stream removes the rectangle: the overlay has no size without a picture', () => {
    installPage();
    const { root, video, overlay } = makeTile();
    mediaTile.attach(root, dotnetOf([]));
    mediaTile.setStream(root, {});

    mediaTile.setStream(root, null);

    assert.equal(video.srcObject, null);
    assert.equal(overlay.properties.size, 0);
});

test('a video without a size yet has no rectangle, and the metadata event places the overlay', () => {
    installPage();
    const { root, video, overlay, listeners } = makeTile({ videoWidth: 0, videoHeight: 0 });
    mediaTile.attach(root, dotnetOf([]));
    mediaTile.setStream(root, {});
    assert.equal(overlay.properties.size, 0);

    video.videoWidth = 640;
    video.videoHeight = 480;
    listeners.loadedmetadata();

    assert.equal(overlay.properties.get('--omni-media-picture-width'), '1200px');
});

test('a change of the video size (resize event) and of the box (observer) places the overlay again', () => {
    const page = installPage();
    const { root, video, overlay, listeners } = makeTile({ boxWidth: 800, boxHeight: 450 });
    mediaTile.attach(root, dotnetOf([]));
    mediaTile.setStream(root, {});
    assert.equal(overlay.properties.get('--omni-media-picture-width'), '600px');

    video.videoWidth = 1280;
    video.videoHeight = 720;
    listeners.resize();
    assert.equal(overlay.properties.get('--omni-media-picture-width'), '800px');

    video.getBoundingClientRect = () => ({ width: 400, height: 400 });
    page.callback();
    assert.equal(overlay.properties.get('--omni-media-picture-width'), '400px');
    assert.equal(overlay.properties.get('--omni-media-picture-height'), '225px');
    assert.deepEqual(page.observed, [video]);
});

test('refresh places the overlay again after the fit changed, and does nothing without an overlay', () => {
    installPage();
    const tile = makeTile();
    mediaTile.attach(tile.root, dotnetOf([]));
    mediaTile.setStream(tile.root, {});
    tile.root.dataset.omniMediaFit = 'cover';

    mediaTile.refresh(tile.root);
    assert.equal(tile.overlay.properties.get('--omni-media-picture-height'), '1200px');

    tile.root.withoutOverlay();
    assert.doesNotThrow(() => mediaTile.refresh(tile.root));
});

test('setMuted sets the muted state of the video', () => {
    installPage();
    const { root, video } = makeTile();
    mediaTile.attach(root, dotnetOf([]));

    mediaTile.setMuted(root, false);
    assert.equal(video.muted, false);
    mediaTile.setMuted(root, true);
    assert.equal(video.muted, true);
});

test('a refused play waits for a press or a key and retries once', async () => {
    const page = installPage();
    const { root, video } = makeTile();
    mediaTile.attach(root, dotnetOf([]));
    let attempts = 0;
    video.play = () => { attempts++; return attempts === 1 ? Promise.reject(Object.assign(new Error('blocked'), { name: 'NotAllowedError' })) : Promise.resolve(); };

    mediaTile.setStream(root, {});
    await new Promise(resolve => setImmediate(resolve));
    assert.ok(page.documentListeners.pointerdown && page.documentListeners.keydown);

    page.documentListeners.pointerdown();
    assert.equal(attempts, 2);
    assert.equal(page.documentListeners.pointerdown, undefined);
    assert.equal(page.documentListeners.keydown, undefined);
});

test('the full-screen state is told to .NET at each change, and only when it changes', () => {
    const page = installPage();
    const { root } = makeTile();
    const told = [];
    mediaTile.attach(root, dotnetOf(told));

    page.documentListeners.fullscreenchange();
    assert.deepEqual(told, []);

    page.fullscreenElement = root;
    page.documentListeners.fullscreenchange();
    page.documentListeners.fullscreenchange();
    page.fullscreenElement = null;
    page.documentListeners.fullscreenchange();

    assert.deepEqual(told, [['OnFullscreenChanged', true], ['OnFullscreenChanged', false]]);
});

test('toggleFullscreen enters full screen, leaves it, and reports a refusal by its result', async () => {
    const page = installPage();
    const { root } = makeTile();
    root.requestFullscreen = async () => { page.fullscreenElement = root; };

    assert.equal(await mediaTile.toggleFullscreen(root), true);
    assert.equal(await mediaTile.toggleFullscreen(root), false);

    root.requestFullscreen = async () => { throw new Error('not allowed'); };
    assert.equal(await mediaTile.toggleFullscreen(root), false);

    delete root.requestFullscreen;
    assert.equal(await mediaTile.toggleFullscreen(root), false);
});

test('detach clears the stream, stops observing and forgets the tile', () => {
    const page = installPage();
    const { root, video, listeners } = makeTile();
    mediaTile.attach(root, dotnetOf([]));
    mediaTile.setStream(root, {});

    mediaTile.detach(root);

    assert.equal(video.srcObject, null);
    assert.equal(page.disconnected, 1);
    assert.deepEqual(Object.keys(listeners), []);
    assert.equal(page.documentListeners.fullscreenchange, undefined);
    mediaTile.setStream(root, {});
    assert.equal(video.srcObject, null);
});

test('attaching twice to the same tile attaches once', () => {
    const page = installPage();
    const { root } = makeTile();

    mediaTile.attach(root, dotnetOf([]));
    mediaTile.attach(root, dotnetOf([]));

    assert.equal(page.observed.length, 1);
});

test('the export gives nothing while there is no stream or no decoded frame', async () => {
    installPage();
    const { root, video } = makeTile();
    mediaTile.attach(root, dotnetOf([]));
    assert.equal(await mediaTile.exportPng(root, [], [], []), null);

    mediaTile.setStream(root, {});
    video.readyState = 1;
    assert.equal(await mediaTile.exportPng(root, [], [], []), null);

    video.readyState = 4;
    video.videoWidth = 0;
    assert.equal(await mediaTile.exportPng(root, [], [], []), null);
    assert.equal(await mediaTile.exportPng({}, [], [], []), null);
});

test('the export draws the frame at its native size, then the strokes with the shared renderer, and encodes a PNG', async () => {
    installPage();
    const { root, video } = makeTile({ videoWidth: 640, videoHeight: 480 });
    mediaTile.attach(root, dotnetOf([]));
    mediaTile.setStream(root, {});
    const calls = [];
    const context = {
        drawImage: (...values) => calls.push(['drawImage', values[0] === video, ...values.slice(1)]),
        beginPath: () => calls.push(['beginPath']),
        moveTo: (...values) => calls.push(['moveTo', ...values]),
        lineTo: (...values) => calls.push(['lineTo', ...values]),
        quadraticCurveTo: () => { },
        arc: () => { },
        stroke() { calls.push(['stroke', this.strokeStyle, this.lineWidth]); },
        fill: () => { }
    };
    const canvas = { getContext: () => context, toBlob: callback => callback({ arrayBuffer: async () => Uint8Array.of(137, 80, 78, 71).buffer }) };
    globalThis.document.createElement = tag => { assert.equal(tag, 'canvas'); return canvas; };

    const png = await mediaTile.exportPng(root, ['currentColor'], [6], [[0, 0, -1, 1, 1, -1]]);

    assert.deepEqual([canvas.width, canvas.height], [640, 480]);
    assert.deepEqual(calls[0], ['drawImage', true, 0, 0, 640, 480]);
    // A stroke in the theme colour is black in an export; its width is 6 / 600 of the 640 pixels of the frame.
    assert.deepEqual(calls.find(call => call[0] === 'stroke'), ['stroke', '#000000', 6 * (640 / 600)]);
    assert.deepEqual([...png], [137, 80, 78, 71]);
});

// ----- Pop-out window ----------------------------------------------------------------------------------------------

test('the pop-out size has the ratio of the video, 960 wide, 16:9 without a size, and fits the screen', () => {
    assert.deepEqual(mediaTile.popOutSize(640, 480, 1920, 1080), { width: 960, height: 720 });
    assert.deepEqual(mediaTile.popOutSize(0, 0, 1920, 1080), { width: 960, height: 540 });
    assert.deepEqual(mediaTile.popOutSize(1280, 720, 800, 600), { width: 720, height: 405 });
    assert.deepEqual(mediaTile.popOutSize(720, 1280, 1920, 1080), { width: 547, height: 972 });
    assert.deepEqual(mediaTile.popOutSize(640, 480, undefined, undefined), { width: 960, height: 720 });
});

class FakeElement {
    attributes = new Map();
    properties = new Map();
    children = [];
    listeners = {};
    style = { setProperty: (name, value) => this.properties.set(name, value), removeProperty: name => this.properties.delete(name) };
    constructor(tag) { this.tag = tag; }
    addEventListener(type, listener) { this.listeners[type] = listener; }
    removeEventListener(type) { delete this.listeners[type]; }
    setAttribute(name, value) { this.attributes.set(name, String(value)); }
    getAttribute(name) { return this.attributes.get(name) ?? null; }
    removeAttribute(name) { this.attributes.delete(name); }
    appendChild(child) { this.children.push(child); return child; }
    replaceChildren(...children) { this.children = children; }
}

const makePopup = () => {
    const listeners = {};
    const video = Object.assign(new FakeElement('video'), { played: 0, play() { this.played++; return Promise.resolve(); } });
    const page = Object.assign(new FakeElement('document'), { title: '', documentElement: new FakeElement('html'), body: new FakeElement('body'), createElement: tag => (tag === 'video' ? video : new FakeElement(tag)) });
    return {
        video,
        listeners,
        window: {
            document: page,
            innerWidth: 960,
            innerHeight: 720,
            closed: false,
            focused: 0,
            focus() { this.focused++; },
            close() { this.closed = true; },
            addEventListener: (type, listener) => { listeners[type] = listener; },
            removeEventListener: type => { delete listeners[type]; }
        }
    };
};

// The opening page: window.open hands out the next popup (none left = blocked), its root element has a lang and a dir.
const installOpener = popups => {
    const state = installPage();
    const html = new FakeElement('html');
    html.setAttribute('lang', 'fr');
    html.setAttribute('dir', 'ltr');
    globalThis.document.documentElement = html;
    state.opened = [];
    state.windowListeners = {};
    globalThis.window = {
        screen: { availWidth: 1920, availHeight: 1080 },
        open: (...values) => { state.opened.push(values); return popups.shift()?.window ?? null; },
        addEventListener: (type, listener) => { state.windowListeners[type] = listener; },
        removeEventListener: type => { delete state.windowListeners[type]; }
    };
    return state;
};

const openedTile = popups => {
    const page = installOpener(popups);
    const tile = makeTile();
    const told = [];
    mediaTile.attach(tile.root, dotnetOf(told));
    const stream = { id: 'stream' };
    mediaTile.setStream(tile.root, stream);
    return { page, tile, told, stream };
};

// The user closed the window and .NET was told once: no listener is left on the window nor on the page, and detaching
// the tile tells nothing more.
const assertClosedOnceAndDetach = ({ page, tile, told }, popup) => {
    assert.deepEqual(told, [['OnPopOutChanged', false]]);
    assert.deepEqual(popup.listeners, {});
    assert.deepEqual(page.windowListeners, {});
    mediaTile.detach(tile.root);
};

test('popOut opens a sized popup showing the same stream, muted, titled, in the language of the page', () => {
    const popup = makePopup();
    const { page, tile, told, stream } = openedTile([popup]);

    assert.equal(mediaTile.popOut(tile.root, 'Ada Lovelace'), true);

    const [[url, name, features]] = page.opened;
    assert.equal(url, '');
    assert.match(name, /^omni-media-tile-\d+-/);
    assert.equal(features, 'popup,width=960,height=720');
    assert.equal(popup.video.srcObject, stream);
    assert.equal(popup.video.muted, true);
    assert.equal(popup.video.autoplay, true);
    assert.equal(popup.video.playsInline, true);
    assert.equal(popup.video.played, 1);
    assert.equal(popup.video.getAttribute('aria-label'), 'Ada Lovelace');
    assert.equal(popup.video.properties.get('object-fit'), 'contain');
    assert.equal(popup.video.properties.get('width'), '100vw');
    assert.equal(popup.window.document.title, 'Ada Lovelace');
    assert.equal(popup.window.document.documentElement.getAttribute('lang'), 'fr');
    assert.equal(popup.window.document.documentElement.getAttribute('dir'), 'ltr');
    assert.equal(popup.window.document.body.properties.get('background'), '#000');
    assert.deepEqual(popup.window.document.body.children, [popup.video]);
    assert.equal(tile.video.muted, true);
    assert.deepEqual(told, []);
    mediaTile.detach(tile.root);
});

test('popOut again brings the open window to the front, without a second window', () => {
    const popup = makePopup();
    const { page, tile } = openedTile([popup, makePopup()]);
    mediaTile.popOut(tile.root, 'Ada');

    assert.equal(mediaTile.popOut(tile.root, 'Ada'), true);

    assert.equal(page.opened.length, 1);
    assert.equal(popup.window.focused, 2);
    mediaTile.detach(tile.root);
});

test('a blocked popup is reported by false, and a tile without a stream has nothing to show (null)', () => {
    const { tile } = openedTile([]);
    assert.equal(mediaTile.popOut(tile.root, 'Ada'), false);

    mediaTile.setStream(tile.root, null);
    assert.equal(mediaTile.popOut(tile.root, 'Ada'), null);
    assert.equal(mediaTile.popOut({}, 'Ada'), null);
    mediaTile.detach(tile.root);
});

test('a replaced stream goes to the window too, and a null stream closes it without telling .NET', () => {
    const popup = makePopup();
    const { page, tile, told } = openedTile([popup]);
    mediaTile.popOut(tile.root, 'Ada');
    const next = { id: 'next' };

    mediaTile.setStream(tile.root, next);
    assert.equal(popup.video.srcObject, next);

    mediaTile.setStream(tile.root, null);
    assert.equal(popup.window.closed, true);
    assert.equal(popup.video.srcObject, null);
    assert.deepEqual(popup.listeners, {});
    assert.deepEqual(page.windowListeners, {});
    assert.deepEqual(told, []);
    mediaTile.detach(tile.root);
});

test('the user closing the window is told to .NET once, and the listeners are gone', () => {
    const popup = makePopup();
    const { page, tile, told } = openedTile([popup]);
    mediaTile.popOut(tile.root, 'Ada');
    assert.ok(popup.listeners.pagehide && page.windowListeners.pagehide);

    popup.window.closed = true;
    popup.listeners.pagehide();

    assertClosedOnceAndDetach({ page, tile, told }, popup);
    assert.deepEqual(told, [['OnPopOutChanged', false]]);
});

test('a closed window is also seen by the periodic check, when its pagehide never came', t => {
    t.mock.timers.enable({ apis: ['setInterval'] });
    const popup = makePopup();
    const { tile, told } = openedTile([popup]);
    mediaTile.popOut(tile.root, 'Ada');

    t.mock.timers.tick(1000);
    assert.deepEqual(told, []);
    popup.window.closed = true;
    t.mock.timers.tick(1000);

    assert.deepEqual(told, [['OnPopOutChanged', false]]);
    mediaTile.detach(tile.root);
});

test('leaving the page, closePopOut and detach close the window without telling .NET', () => {
    const closings = [
        ({ page }) => page.windowListeners.pagehide(),
        ({ tile }) => mediaTile.closePopOut(tile.root),
        ({ tile }) => mediaTile.detach(tile.root)
    ];
    for (const close of closings) {
        const popup = makePopup();
        const opened = openedTile([popup]);
        mediaTile.popOut(opened.tile.root, 'Ada');

        close(opened);

        assert.equal(popup.window.closed, true);
        assert.deepEqual(popup.listeners, {});
        assert.deepEqual(opened.page.windowListeners, {});
        assert.deepEqual(opened.told, []);
        mediaTile.detach(opened.tile.root);
    }
});

test('retitlePopOut renames the open window and its video', () => {
    const popup = makePopup();
    const { tile } = openedTile([popup]);
    mediaTile.popOut(tile.root, 'Ada');

    mediaTile.retitlePopOut(tile.root, 'Grace');

    assert.equal(popup.window.document.title, 'Grace');
    assert.equal(popup.video.getAttribute('aria-label'), 'Grace');
    mediaTile.detach(tile.root);
});

// The reconnection display of Blazor Server (shared/notify.js reads its classes) and a MutationObserver double the test
// fires by hand: no call to .NET is made while it shows the connection as lost.
const installReconnect = () => {
    const classes = new Set();
    const indicator = { classList: { contains: name => classes.has(name) } };
    globalThis.document.getElementById = id => (id === 'components-reconnect-modal' ? indicator : null);
    const { observers, fire } = installMutationObserver();
    return {
        lose() { classes.add('components-reconnect-show'); },
        restore() { classes.delete('components-reconnect-show'); fire(); },
        watching: () => observers.filter(observer => observer.target).length
    };
};

// A popped-out tile whose window the user closed while the connection was lost.
const closedWhileLost = () => {
    const popup = makePopup();
    const opened = openedTile([popup]);
    const reconnect = installReconnect();
    mediaTile.popOut(opened.tile.root, 'Ada');
    reconnect.lose();
    popup.window.closed = true;
    popup.listeners.pagehide();
    return { ...opened, reconnect };
};

test('a window the user closes while the connection is lost is told to .NET once the connection is back', () => {
    const { tile, told, reconnect } = closedWhileLost();
    assert.deepEqual(told, []);

    reconnect.restore();

    assert.deepEqual(told, [['OnPopOutChanged', false]]);
    assert.equal(reconnect.watching(), 0);
    mediaTile.detach(tile.root);
    assert.deepEqual(told, [['OnPopOutChanged', false]]);
});

test('a close waiting for the connection is dropped when the tile is detached', () => {
    const { tile, told, reconnect } = closedWhileLost();

    mediaTile.detach(tile.root);
    reconnect.restore();

    assert.equal(reconnect.watching(), 0);
    assert.deepEqual(told, []);
});

test('a window closed but not yet seen, then a blocked new window: .NET learns no window is open', () => {
    const popup = makePopup();
    const { page, tile, told } = openedTile([popup]);
    mediaTile.popOut(tile.root, 'Ada');

    // Closed by the user, before its pagehide or the periodic check: the tile still knows it.
    popup.window.closed = true;
    assert.equal(mediaTile.popOut(tile.root, 'Ada'), false);

    assert.equal(page.opened.length, 2);
    assertClosedOnceAndDetach({ page, tile, told }, popup);
});

test('a window closed but not yet seen, then a new window opened: nothing is told, a window is open', () => {
    const first = makePopup();
    const second = makePopup();
    const { page, tile, told } = openedTile([first, second]);
    mediaTile.popOut(tile.root, 'Ada');
    first.window.closed = true;

    assert.equal(mediaTile.popOut(tile.root, 'Ada'), true);

    assert.equal(page.opened.length, 2);
    assert.deepEqual(told, []);
    assert.ok(second.listeners.pagehide);
    mediaTile.detach(tile.root);
});
