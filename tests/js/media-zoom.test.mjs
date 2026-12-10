import assert from 'node:assert/strict';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';

// The zoom of OmniMediaTile: the geometry (shared/media-zoom.js: bounds, the rectangle of the zoomed picture that never
// leaves an empty edge, the transform shared by the video and the drawing layer, the zoom around the pointer, the drag,
// the wheel and the keys), then the tile script on a stand-in tile (omni-media-tile.js: setZoom, Ctrl + wheel, '+', '-'
// and '0', the drag, the pinch, the drawing layer left where it is, the pop-out window). What a real browser paints stays
// with the showcase probe (eng/scripts-probe/media-tile.mjs).
const wwwroot = path.resolve(import.meta.dirname, '../../src/OmniEurope.Blazor/wwwroot');
const zoom = await import(pathToFileURL(path.join(wwwroot, 'shared', 'media-zoom.js')).href);
const mediaTile = await import(pathToFileURL(path.join(wwwroot, 'omni-media-tile.js')).href);
const { clampZoom, zoomedRect, zoomTransform, zoomAround, panBy, wheelFactor, zoomKey } = zoom;

const close = (actual, expected, label = '') => assert.ok(Math.abs(actual - expected) < 1e-6, `${label} ${actual} is not ${expected}`);

// A 4:3 video contained in a 1600 x 900 box: the picture at 100 % is 1200 x 900, with bands of 200 on the sides.
const BOX = { width: 1600, height: 900 };
const BASE = { left: 200, top: 0, width: 1200, height: 900 };

// ----- Geometry ----------------------------------------------------------------------------------------------------

test('a level is kept between 1 and the maximum, to the hundredth, and 1 when it is not a number', () => {
    assert.equal(clampZoom(0.5, 4), 1);
    assert.equal(clampZoom(9, 4), 4);
    assert.equal(clampZoom(1.23456, 4), 1.23);
    assert.equal(clampZoom(Number.NaN, 4), 1);
    assert.equal(clampZoom(3, 0.5), 1);
});

test('at 100 % the picture is where the video draws it', () => {
    const rect = zoomedRect(BASE, BOX.width, BOX.height, 1, 0.5, 0.5);
    assert.deepEqual([rect.left, rect.top, rect.width, rect.height], [200, 0, 1200, 900]);
});

test('zoomed, the picture is larger and centred on the wished point', () => {
    const rect = zoomedRect(BASE, BOX.width, BOX.height, 2, 0.5, 0.5);
    assert.deepEqual([rect.left, rect.top, rect.width, rect.height], [-400, -450, 2400, 1800]);
    close(rect.cx, 0.5);
    close(rect.cy, 0.5);
});

test('the zoomed picture never leaves an empty edge: a centre too near a side is pulled back', () => {
    for (const [cx, cy] of [[0, 0], [1, 1], [-3, 7], [0.02, 0.98]]) {
        const rect = zoomedRect(BASE, BOX.width, BOX.height, 2, cx, cy);
        assert.ok(rect.left <= 0 && rect.left + rect.width >= BOX.width, `x at ${cx}`);
        assert.ok(rect.top <= 0 && rect.top + rect.height >= BOX.height, `y at ${cy}`);
    }

    const corner = zoomedRect(BASE, BOX.width, BOX.height, 2, 0, 0);
    assert.deepEqual([corner.left, corner.top], [0, 0]);
    close(corner.cx, 800 / 2400);
});

test('an axis still smaller than the box stays centred, as at 100 %', () => {
    // A portrait picture of 253.125 x 450 in an 800 x 450 box: twice as large it is 506.25 wide, still narrower.
    const base = { left: (800 - 253.125) / 2, top: 0, width: 253.125, height: 450 };
    const rect = zoomedRect(base, 800, 450, 2, 0.1, 0.9);
    close(rect.left, (800 - 506.25) / 2);
    assert.ok(rect.top <= 0 && rect.top + rect.height >= 450);
});

test('cover at 100 % stays centred whatever the wished centre', () => {
    const base = { left: 0, top: -150, width: 1600, height: 1200 };
    const rect = zoomedRect(base, 1600, 900, 1, 0.5, 0.5);
    assert.deepEqual([rect.left, rect.top], [0, -150]);
});

test('the transform takes every point of the picture at 100 % to the same point of the zoomed picture', () => {
    const rect = zoomedRect(BASE, BOX.width, BOX.height, 2.5, 0.3, 0.7);
    const transform = zoomTransform(BASE, rect, 2.5);
    for (const [u, v] of [[0, 0], [1, 1], [0.25, 0.8]]) {
        close((BASE.left + u * BASE.width) * transform.scale + transform.x, rect.left + u * rect.width, 'x');
        close((BASE.top + v * BASE.height) * transform.scale + transform.y, rect.top + v * rect.height, 'y');
    }
});

// The drawing box starts at the picture's left and top, and the style sheet puts its transform origin back at the top
// left of the stage: a point of the box ends where the same point of the video picture ends.
const overlayPoint = (base, transform, u, v) => {
    const origin = { x: -base.left, y: -base.top };
    const local = { x: u * base.width, y: v * base.height };
    return {
        x: base.left + origin.x + transform.scale * (local.x - origin.x) + transform.x,
        y: base.top + origin.y + transform.scale * (local.y - origin.y) + transform.y
    };
};

test('a stroke stays on its point of the picture: the drawing layer and the video move together', () => {
    const rect = zoomedRect(BASE, BOX.width, BOX.height, 2, 0.7, 0.4);
    const transform = zoomTransform(BASE, rect, 2);
    // A stroke point is 0 to 1 of the picture; the drawing pad reads it from its transformed box (getBoundingClientRect).
    const stroke = { x: 0.3, y: 0.6 };
    const onScreen = overlayPoint(BASE, transform, stroke.x, stroke.y);
    close(onScreen.x, (BASE.left + stroke.x * BASE.width) * 2 + transform.x);
    close(onScreen.y, (BASE.top + stroke.y * BASE.height) * 2 + transform.y);
    // Drawn at 200 % where the pointer is, the stroke is that point of the picture, which 100 % shows at its own place.
    const read = { x: (onScreen.x - rect.left) / rect.width, y: (onScreen.y - rect.top) / rect.height };
    close(read.x, stroke.x);
    close(read.y, stroke.y);
});

test('zooming around a point keeps the picture point under it', () => {
    const from = zoomedRect(BASE, BOX.width, BOX.height, 1, 0.5, 0.5);
    const pointer = { x: 500, y: 300 };
    const u = (pointer.x - from.left) / from.width;
    const v = (pointer.y - from.top) / from.height;
    const centre = zoomAround(BASE, BOX.width, BOX.height, from, 2, pointer.x, pointer.y);
    const to = zoomedRect(BASE, BOX.width, BOX.height, 2, centre.cx, centre.cy);
    close(to.left + u * to.width, pointer.x);
    close(to.top + v * to.height, pointer.y);
});

test('a drag moves the centre against the pointer, by the size of the zoomed picture', () => {
    const from = zoomedRect(BASE, BOX.width, BOX.height, 2, 0.5, 0.5);
    const centre = panBy(from, 240, -180);
    close(centre.cx, 0.5 - 240 / 2400);
    close(centre.cy, 0.5 + 180 / 1800);
});

test('the wheel zooms in towards the user, out away from them, in pixels, lines or pages', () => {
    assert.ok(wheelFactor(-100, 0, 800) > 1);
    assert.ok(wheelFactor(100, 0, 800) < 1);
    close(wheelFactor(3, 1, 800), wheelFactor(48, 0, 800));
    close(wheelFactor(1, 2, 500), wheelFactor(500, 0, 800));
    close(wheelFactor(-100, 0, 800) * wheelFactor(100, 0, 800), 1);
});

test("'+' and '=' zoom in, '-' out, '0' back to 100 %; with a modifier, or another key, nothing", () => {
    assert.equal(zoomKey({ key: '+' }), 'in');
    assert.equal(zoomKey({ key: '=' }), 'in');
    assert.equal(zoomKey({ key: 'Add' }), 'in');
    assert.equal(zoomKey({ key: '-' }), 'out');
    assert.equal(zoomKey({ key: '0' }), 'reset');
    assert.equal(zoomKey({ key: '+', ctrlKey: true }), null);
    assert.equal(zoomKey({ key: '-', metaKey: true }), null);
    assert.equal(zoomKey({ key: '0', altKey: true }), null);
    assert.equal(zoomKey({ key: 'a' }), null);
});

// ----- The tile ----------------------------------------------------------------------------------------------------

class FakeNode {
    listeners = {};
    properties = new Map();
    classList = { contains: name => this.classes.includes(name) };
    style = { setProperty: (name, value) => this.properties.set(name, value), removeProperty: name => this.properties.delete(name) };
    constructor(name, { parent = null, classes = [], matches = [] } = {}) {
        this.name = name;
        this.parent = parent;
        this.classes = classes;
        this.matching = matches;
    }

    addEventListener(type, listener) { this.listeners[type] = listener; }
    removeEventListener(type) { delete this.listeners[type]; }
    setPointerCapture(id) { this.captured = id; }
    contains(node) {
        for (let current = node; current; current = current.parent) {
            if (current === this) {
                return true;
            }
        }

        return false;
    }

    // closest(selector): this node or an ancestor declared as matching that selector.
    closest(selector) {
        for (let current = this; current; current = current.parent) {
            if (current.matching.includes(selector)) {
                return current;
            }
        }

        return null;
    }
}

const NOT_A_DRAG = 'button, a, input, select, textarea, [role="toolbar"]';
const EDITABLE_DRAWING = '[data-omni-media-picture]:not(.omni-media-tile__picture--readonly)';
const TYPING = 'input, textarea, select, [contenteditable="true"]';

const installPage = () => {
    const state = { documentListeners: {} };
    globalThis.ResizeObserver = class {
        observe() { }
        disconnect() { }
    };
    globalThis.document = {
        fullscreenElement: null,
        addEventListener: (type, listener) => { state.documentListeners[type] = listener; },
        removeEventListener: type => { delete state.documentListeners[type]; }
    };
    return state;
};

// A tile with a 4:3 video contained in a 1600 x 900 stage at (100, 50) of the page, a drawing layer, a field and a button.
const makeTile = ({ drawingReadOnly = false } = {}) => {
    const page = installPage();
    const root = new FakeNode('root');
    root.dataset = { omniMediaFit: 'contain' };
    const stage = new FakeNode('stage', { parent: root });
    stage.getBoundingClientRect = () => ({ left: 100, top: 50, width: 1600, height: 900 });
    const video = {
        srcObject: null, muted: true, videoWidth: 640, videoHeight: 480, readyState: 4,
        addEventListener() { }, removeEventListener() { }, play: () => Promise.resolve()
    };
    const picture = new FakeNode('picture', { parent: stage, matches: drawingReadOnly ? [] : [EDITABLE_DRAWING] });
    const field = new FakeNode('field', { parent: root, matches: [NOT_A_DRAG, TYPING] });
    const button = new FakeNode('button', { parent: root, matches: [NOT_A_DRAG] });
    root.querySelector = selector => ({ video, '[data-omni-media-stage]': stage, '[data-omni-media-picture]': picture })[selector] ?? null;
    const told = [];
    mediaTile.attach(root, { invokeMethodAsync: (method, ...values) => { told.push([method, ...values]); return Promise.resolve(); } });
    mediaTile.setStream(root, { id: 'stream' });
    return { page, root, stage, video, picture, field, button, told };
};

const zoomOf = stage => ({
    x: stage.properties.get('--omni-media-zoom-x'),
    y: stage.properties.get('--omni-media-zoom-y'),
    scale: stage.properties.get('--omni-media-zoom-scale')
});

const event = (target, values = {}) => {
    const result = { target, prevented: false, preventDefault() { this.prevented = true; }, ...values };
    return result;
};

const pointer = (stage, type, target, id, clientX, clientY, values = {}) =>
    stage.listeners[type](event(target, { pointerId: id, pointerType: 'mouse', button: 0, clientX, clientY, ...values }));

test('setZoom moves the video and the drawing layer through the stage, marks the tile zoomed and shows the level', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, stage } = makeTile();

    mediaTile.setZoom(root, true, 2, 4);

    assert.deepEqual(zoomOf(stage), { x: '-800px', y: '-450px', scale: '2' });
    assert.ok('omniMediaZoomed' in root.dataset);
    assert.ok('omniMediaZoomShown' in root.dataset);
    t.mock.timers.tick(1200);
    assert.ok(!('omniMediaZoomShown' in root.dataset));
    mediaTile.detach(root);
});

test('the drawing box keeps its place at 100 %: the zoom only transforms it, so the strokes keep their coordinates', () => {
    const { root, picture } = makeTile();
    const before = [...picture.properties];

    mediaTile.setZoom(root, true, 3, 4);

    assert.deepEqual([...picture.properties], before);
    assert.equal(picture.properties.get('--omni-media-picture-width'), '1200px');
    mediaTile.detach(root);
});

test('setZoom keeps the level within the bounds, and off brings the picture back to 100 %', () => {
    const { root, stage } = makeTile();

    mediaTile.setZoom(root, true, 9, 2.5);
    assert.equal(zoomOf(stage).scale, '2.5');

    mediaTile.setZoom(root, false, 2, 4);
    assert.deepEqual(zoomOf(stage), { x: undefined, y: undefined, scale: undefined });
    assert.ok(!('omniMediaZoomed' in root.dataset));
    mediaTile.detach(root);
});

test('Ctrl + wheel zooms around the pointer and tells .NET; without Ctrl or without zoom the page keeps the wheel', () => {
    const { root, stage, told } = makeTile();
    const plain = event(stage, { ctrlKey: false, deltaY: -100, deltaMode: 0, clientX: 600, clientY: 350 });
    stage.listeners.wheel(plain);
    assert.equal(plain.prevented, false);

    const before = event(stage, { ctrlKey: true, deltaY: -500, deltaMode: 0, clientX: 600, clientY: 350 });
    stage.listeners.wheel(before);
    assert.equal(before.prevented, false, 'zoom is off');
    assert.deepEqual(told, []);

    mediaTile.setZoom(root, true, 1, 4);
    const wheel = event(stage, { ctrlKey: true, deltaY: -500, deltaMode: 0, clientX: 600, clientY: 350 });
    stage.listeners.wheel(wheel);

    assert.equal(wheel.prevented, true);
    const level = clampZoom(Math.exp(500 * 0.0015), 4);
    assert.deepEqual(told, [['OnZoomChanged', level]]);
    // The picture point under the pointer (500, 300 in the stage) is still under it.
    const { x, scale } = zoomOf(stage);
    close(Number.parseFloat(x) + (200 + (300 / 1200) * 1200) * Number(scale), 500, 'x');
    mediaTile.detach(root);
});

test("'+', '-' and '0' zoom while the focus is in the tile or on the stage's main item holding it, never in a field", () => {
    const { page, root, field, told } = makeTile();
    mediaTile.setZoom(root, true, 1, 4);
    const key = (target, value) => {
        const result = event(target, { key: value });
        page.documentListeners.keydown(result);
        return result;
    };

    assert.equal(key(root, '+').prevented, true);
    assert.equal(key(root, '+').prevented, true);
    assert.equal(key(root, '-').prevented, true);
    assert.equal(key(field, '+').prevented, false);
    assert.equal(key(new FakeNode('elsewhere'), '+').prevented, false);
    const main = new FakeNode('main', { classes: ['omni-media-stage__item--main'] });
    root.parent = main;
    assert.equal(key(main, '0').prevented, true);

    assert.deepEqual(told.map(call => call[1]), [1.25, 1.56, 1.25, 1]);
    mediaTile.detach(root);
});

test('a drag pans the zoomed picture and stops at its edges; at 100 % it does nothing', () => {
    const { root, stage, button, told } = makeTile({ drawingReadOnly: true });
    pointer(stage, 'pointerdown', stage, 1, 500, 500);
    pointer(stage, 'pointermove', stage, 1, 700, 500);
    assert.equal(zoomOf(stage).x, undefined);

    mediaTile.setZoom(root, true, 2, 4);
    pointer(stage, 'pointerdown', stage, 1, 500, 500);
    assert.equal(stage.captured, 1);
    pointer(stage, 'pointermove', stage, 1, 600, 450);
    assert.deepEqual(zoomOf(stage), { x: '-700px', y: '-500px', scale: '2' });

    // Far beyond the left edge: the picture's left side stops at the stage's.
    pointer(stage, 'pointermove', stage, 1, 5000, 450);
    assert.equal(zoomOf(stage).x, '-400px');
    pointer(stage, 'pointerup', stage, 1, 5000, 450);
    pointer(stage, 'pointermove', stage, 1, 100, 100);
    assert.equal(zoomOf(stage).x, '-400px', 'the drag ended');

    pointer(stage, 'pointerdown', button, 2, 500, 500);
    pointer(stage, 'pointermove', button, 2, 300, 500);
    assert.equal(zoomOf(stage).x, '-400px', 'a press on a button is not a drag');
    assert.deepEqual(told, []);
    mediaTile.detach(root);
});

test('over an editable drawing the primary button draws, and the middle button pans', () => {
    const { root, stage, picture } = makeTile();
    mediaTile.setZoom(root, true, 2, 4);

    pointer(stage, 'pointerdown', picture, 1, 500, 500);
    pointer(stage, 'pointermove', picture, 1, 600, 500);
    assert.equal(zoomOf(stage).x, '-800px');

    pointer(stage, 'pointerdown', picture, 2, 500, 500, { button: 1 });
    pointer(stage, 'pointermove', picture, 2, 600, 500, { button: 1 });
    assert.equal(zoomOf(stage).x, '-700px');
    mediaTile.detach(root);
});

test('two touches pinch: spreading them zooms in and tells .NET', () => {
    const { root, stage, told } = makeTile({ drawingReadOnly: true });
    mediaTile.setZoom(root, true, 1.5, 4);
    const touch = { pointerType: 'touch' };
    pointer(stage, 'pointerdown', stage, 1, 700, 500, touch);
    pointer(stage, 'pointerdown', stage, 2, 900, 500, touch);
    pointer(stage, 'pointermove', stage, 2, 1100, 500, touch);

    assert.equal(told.length, 1);
    assert.equal(told[0][0], 'OnZoomChanged');
    close(told[0][1], clampZoom(1.5 * 2, 4));
    mediaTile.detach(root);
});

test('detach stops listening to the wheel, the pointers and the keys', () => {
    const { page, root, stage } = makeTile();
    mediaTile.detach(root);
    assert.deepEqual(Object.keys(stage.listeners), []);
    assert.equal(page.documentListeners.keydown, undefined);
});

// ----- The pop-out window ------------------------------------------------------------------------------------------

test('the pop-out window shows the same part of the picture and takes the keys', () => {
    const { root, told } = makeTile();
    const video = new FakeNode('popup-video');
    const popupDocument = Object.assign(new FakeNode('popup-document'), {
        title: '',
        documentElement: { setAttribute() { }, removeAttribute() { } },
        body: { style: { setProperty() { } }, replaceChildren() { } },
        createElement: () => Object.assign(video, { setAttribute() { }, play: () => Promise.resolve() })
    });
    const win = Object.assign(new FakeNode('popup'), { document: popupDocument, innerWidth: 800, innerHeight: 600, closed: false, focus() { }, close() { this.closed = true; } });
    globalThis.document.documentElement = { getAttribute: () => null };
    globalThis.window = { screen: {}, open: () => win, addEventListener() { }, removeEventListener() { } };
    mediaTile.setZoom(root, true, 2, 4);

    assert.equal(mediaTile.popOut(root, 'Écran'), true);

    // 4:3 in 800 x 600 fills it: twice as large and centred, the picture starts at (-400, -300).
    assert.equal(video.properties.get('transform'), 'translate(-400px, -300px) scale(2)');
    popupDocument.listeners.keydown(event(video, { key: '0' }));
    assert.equal(video.properties.get('transform'), undefined);
    assert.deepEqual(told, [['OnZoomChanged', 1]]);

    mediaTile.closePopOut(root);
    assert.deepEqual(Object.keys(popupDocument.listeners), []);
    mediaTile.detach(root);
});
