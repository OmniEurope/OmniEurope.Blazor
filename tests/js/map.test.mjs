import assert from 'node:assert/strict';
import { test } from 'node:test';
import { dotnetRecorder, installDom, packageScriptUrl } from './dom-stub.mjs';

// The map script (lyra-map.js): the Web Mercator arithmetic (a point to its world pixel and back at every zoom, the tiles a
// view needs with their ring, the column of a tile across the date line, the framing of a set of points, a zoom that keeps
// the point under the pointer, a pan), then the module on a stand-in map element (tiles created, placed, kept to the view
// and its ring, hidden when they fail; lines and markers placed; drag, click, wheel, double click, keys, zoom buttons and
// focus told to .NET). Where the browser really draws the tiles and what real input does stay with the showcase probe
// (eng/scripts-probe/map.mjs).
const map = await import(packageScriptUrl('lyra-map.js'));
const { project, unproject, worldSize, clampLatitude, normalizeLongitude, tileRange, tileColumn, tileUrl, fitView, zoomAround, panBy, originOf, pathOf, nearestOnLine, midpointOf } = map;

const close = (actual, expected, tolerance = 1e-6) => assert.ok(Math.abs(actual - expected) <= tolerance, `${actual} is not ${expected} (within ${tolerance})`);
const BRUSSELS = { latitude: 50.8466, longitude: 4.3528 };

// ----- Web Mercator ------------------------------------------------------------------------------------------------

test('the world is 256 pixels at zoom 0 and doubles at every level', () => {
    assert.equal(worldSize(0), 256);
    assert.equal(worldSize(1), 512);
    assert.equal(worldSize(13), 256 * 8192);
});

test('the centre of the world is (0, 0) and its corners are the date line at the Mercator limits', () => {
    const middle = project(0, 0, 0);
    close(middle.x, 128);
    close(middle.y, 128);
    const northWest = project(85.0511287798066, -180, 0);
    close(northWest.x, 0);
    close(northWest.y, 0, 1e-6);
    const southEast = project(-85.0511287798066, 180, 2);
    close(southEast.x, 1024);
    close(southEast.y, 1024, 1e-6);
});

test('a point goes to its pixel and back at every zoom, to a millionth of a degree', () => {
    for (const [latitude, longitude] of [[50.8466, 4.3528], [0, 0], [-33.8688, 151.2093], [64.1466, -21.9426], [-84.9, -179.9]]) {
        for (const zoom of [0, 2, 9, 13, 19, 22]) {
            const pixel = project(latitude, longitude, zoom);
            const back = unproject(pixel.x, pixel.y, zoom);
            close(back.latitude, latitude, 1e-6);
            close(back.longitude, longitude, 1e-6);
        }
    }
});

test('a pixel goes to its point and back', () => {
    const point = unproject(1_100_000.25, 700_000.75, 13);
    const pixel = project(point.latitude, point.longitude, 13);
    close(pixel.x, 1_100_000.25, 1e-4);
    close(pixel.y, 700_000.75, 1e-4);
});

test('a latitude beyond the Mercator limit is drawn on it, and a longitude is brought back between -180 and 180', () => {
    assert.equal(clampLatitude(89), 85.0511287798066);
    assert.equal(clampLatitude(-90), -85.0511287798066);
    assert.equal(clampLatitude(50), 50);
    close(project(89, 0, 0).y, project(85.0511287798066, 0, 0).y);
    assert.equal(normalizeLongitude(190), -170);
    assert.equal(normalizeLongitude(-190), 170);
    assert.equal(normalizeLongitude(540), 180 - 360);
    assert.equal(normalizeLongitude(12.5), 12.5);
});

test('Brussels at zoom 13 is in tile 4195, 2748 (x = (lon + 180) / 360, y = (1 - ln(tan + sec) / pi) / 2, times 8192)', () => {
    const pixel = project(BRUSSELS.latitude, BRUSSELS.longitude, 13);
    assert.deepEqual([Math.floor(pixel.x / 256), Math.floor(pixel.y / 256)], [4195, 2748]);
});

// ----- Tiles -------------------------------------------------------------------------------------------------------

test('the tiles of a view are the ones it shows plus one ring around them', () => {
    // Columns 3.9 to 7.0 and rows 1.95 to 4.3 are in view: 3..7 and 1..4, then the ring.
    assert.deepEqual(tileRange({ x: 1000, y: 500 }, 800, 600, 3), { minX: 2, maxX: 8, minY: 0, maxY: 5 });
});

test('the rows stop at the edges of the world, the columns do not', () => {
    assert.deepEqual(tileRange({ x: -300, y: -200 }, 800, 900, 1), { minX: -3, maxX: 2, minY: 0, maxY: 1 });
});

test('a column outside the world loads the tile of the same place one world over', () => {
    assert.equal(tileColumn(-1, 3), 7);
    assert.equal(tileColumn(8, 3), 0);
    assert.equal(tileColumn(5, 3), 5);
    assert.equal(tileColumn(-17, 3), 7);
});

test('the tile address fills the three placeholders', () => {
    assert.equal(tileUrl('https://tile.openstreetmap.org/{z}/{x}/{y}.png', 13, 4195, 2742), 'https://tile.openstreetmap.org/13/4195/2742.png');
    assert.equal(tileUrl('/tiles/{y}/{x}@{z}', 2, 1, 3), '/tiles/3/1@2');
});

// ----- Framing, zoom and pan ---------------------------------------------------------------------------------------

const route = [[50.8466, 4.3528], [50.8503, 4.3517], [50.8355, 4.3330], [50.8270, 4.3720]];

test('fitting frames every point inside the margin, at the highest zoom that does', () => {
    const width = 800;
    const height = 400;
    const view = fitView(route, width, height, 40, 2, 19);
    const origin = originOf(view, width, height);
    for (const [latitude, longitude] of route) {
        const pixel = project(latitude, longitude, view.zoom);
        assert.ok(pixel.x - origin.x >= 40 - 1e-6 && pixel.x - origin.x <= width - 40 + 1e-6, `x ${pixel.x - origin.x} outside the margin`);
        assert.ok(pixel.y - origin.y >= 40 - 1e-6 && pixel.y - origin.y <= height - 40 + 1e-6, `y ${pixel.y - origin.y} outside the margin`);
    }

    // One level more and the box no longer fits.
    const across = project(50.8270, 4.3720, view.zoom + 1).x - project(50.8355, 4.3330, view.zoom + 1).x;
    const down = project(50.8270, 4.3720, view.zoom + 1).y - project(50.8503, 4.3517, view.zoom + 1).y;
    assert.ok(across > width - 80 || down > height - 80, 'the next zoom would still fit: the framing is not the highest');
    assert.equal(view.zoom, 13);
});

test('fitting centres the view on the middle of the box of the points', () => {
    const view = fitView([[10, 20], [20, 40]], 1000, 1000, 0, 0, 19);
    const middle = unproject((project(10, 20, 0).x + project(20, 40, 0).x) / 2, (project(10, 20, 0).y + project(20, 40, 0).y) / 2, 0);
    close(view.latitude, middle.latitude);
    close(view.longitude, middle.longitude);
});

test('fitting a single place shows it at zoom 16, or the highest allowed below', () => {
    assert.equal(fitView([[50.85, 4.35]], 800, 400, 40, 2, 19).zoom, 16);
    assert.equal(fitView([[50.85, 4.35], [50.85, 4.35]], 800, 400, 40, 2, 12).zoom, 12);
});

test('fitting keeps the zoom inside the allowed range, and has nothing to frame without a point', () => {
    assert.equal(fitView([[-60, -170], [70, 170]], 400, 300, 40, 3, 19).zoom, 3);
    assert.equal(fitView([[50.8466, 4.3528], [50.8466001, 4.3528001]], 800, 600, 40, 2, 15).zoom, 15);
    assert.equal(fitView([], 800, 600, 40, 2, 19), null);
});

test('zooming around a point keeps that point under the pointer', () => {
    const view = { ...BRUSSELS, zoom: 13 };
    for (const [px, py, zoom] of [[100, 50, 14], [700, 380, 12], [400, 200, 15]]) {
        const before = originOf(view, 800, 400);
        const anchor = unproject(before.x + px, before.y + py, 13);
        const zoomed = zoomAround(view, 800, 400, px, py, zoom);
        assert.equal(zoomed.zoom, zoom);
        const after = originOf(zoomed, 800, 400);
        const pixel = project(anchor.latitude, anchor.longitude, zoom);
        close(pixel.x - after.x, px, 1e-4);
        close(pixel.y - after.y, py, 1e-4);
    }
});

test('zooming around the centre keeps the centre', () => {
    const zoomed = zoomAround({ ...BRUSSELS, zoom: 13 }, 800, 400, 400, 200, 14);
    close(zoomed.latitude, BRUSSELS.latitude, 1e-9);
    close(zoomed.longitude, BRUSSELS.longitude, 1e-9);
});

test('panning moves the centre by the pixels asked, at the same zoom', () => {
    const view = { ...BRUSSELS, zoom: 13 };
    const moved = panBy(view, 80, -40);
    const before = project(view.latitude, view.longitude, 13);
    const after = project(moved.latitude, moved.longitude, 13);
    close(after.x - before.x, 80, 1e-6);
    close(after.y - before.y, -40, 1e-6);
    assert.equal(moved.zoom, 13);
});

test('a line is a path through its points in pixels of the view', () => {
    const origin = { x: 100, y: 200 };
    const d = pathOf([0, 0, 0, 90], 0, origin);
    assert.equal(d, 'M28 -72 L92 -72');
});

test('the middle of a line is at half of its length along it, not the mean of its points', () => {
    const origin = { x: 100, y: 200 };
    // Zoom 0: 256 pixels for 360 degrees, so two stretches of about 43 and 78 pixels along the equator.
    const flat = [0, 0, 0, 60, 0, 170];
    const first = project(0, 0, 0); const second = project(0, 60, 0); const third = project(0, 170, 0);
    const lengths = [Math.hypot(second.x - first.x, second.y - first.y), Math.hypot(third.x - second.x, third.y - second.y)];
    const half = (lengths[0] + lengths[1]) / 2;
    const middle = midpointOf(flat, 0, origin);
    // The middle lies on the second stretch, (half - lengths[0]) pixels after its start.
    close(middle.x, second.x - origin.x + (half - lengths[0]), 1e-6);
    close(middle.y, second.y - origin.y, 1e-6);
    assert.ok(Math.abs(middle.x - ((first.x + second.x + third.x) / 3 - origin.x)) > 1, 'it is not the mean of the points');
});

test('the middle of a two point line is the middle of its segment, a line of one place is that place, an empty one has none', () => {
    const origin = { x: 0, y: 0 };
    const a = project(10, 20, 5); const b = project(12, 26, 5);
    const middle = midpointOf([10, 20, 12, 26], 5, origin);
    close(middle.x, (a.x + b.x) / 2, 1e-6);
    close(middle.y, (a.y + b.y) / 2, 1e-6);
    const same = midpointOf([10, 20, 10, 20], 5, origin);
    close(same.x, a.x, 1e-6);
    assert.equal(midpointOf([], 5, origin), null);
});

// ----- The module on a stand-in map --------------------------------------------------------------------------------

function makeMap(page, { width = 800, height = 400, lines = 1, markers = 2, lineAttributes = [], markerAttributes = [], layers = 0, texts = [] } = {}) {
    const tiles = page.el('div', { class: 'lyra-map__tiles' });
    const overlays = Array.from({ length: layers }, () => page.el('div', { class: 'lyra-map__layer', 'data-lyra-map-layer': '' }));
    const svg = page.el('svg');
    for (let index = 0; index < lines; index++) {
        const attributes = lineAttributes[index] ?? {};
        const paths = [page.el('path', { class: 'lyra-map__casing' }), page.el('path', { class: 'lyra-map__stroke' })];
        if (Object.keys(attributes).length > 0) {
            paths.push(page.el('path', { class: 'lyra-map__hit' }));
        }

        svg.append(page.el('g', { 'data-lyra-map-line': '', ...attributes }, ...paths));
    }

    const pull = page.el('path', { class: 'lyra-map__pull', 'data-lyra-map-pull': '' });
    svg.append(pull);
    const plates = page.el('div', { class: 'lyra-map__labels' });
    for (const line of texts) {
        plates.append(page.el('span', { class: 'lyra-map__line-text', 'data-lyra-map-line-text': String(line) }));
    }

    const layer = page.el('div');
    for (let index = 0; index < markers; index++) {
        layer.append(page.el('button', { 'data-lyra-map-marker': '', ...(markerAttributes[index] ?? {}) }));
    }

    const controls = page.el('div', { class: 'lyra-map__controls' }, page.el('button', { class: 'lyra-map__zoom' }));
    const root = page.el('div', { class: 'lyra-map' }, tiles, ...overlays, svg, plates, layer, controls);
    const listeners = new Map();
    root.addEventListener = (type, handler, options) => listeners.set(type, { handler, options });
    root.removeEventListener = type => listeners.delete(type);
    root.captured = [];
    root.setPointerCapture = id => root.captured.push(id);
    root.rect = { left: 10, top: 20, right: 10 + width, bottom: 20 + height, width, height };
    Object.defineProperty(root, 'clientWidth', { get: () => root.rect.width });
    Object.defineProperty(root, 'clientHeight', { get: () => root.rect.height });
    page.body.append(root);
    const fire = (type, event = {}) => {
        const entry = listeners.get(type);
        assert.ok(entry, `no ${type} listener`);
        const record = { target: root, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; }, ...event };
        entry.handler(record);
        return record;
    };
    return { root, tiles, overlays, svg, pull, layer, controls, listeners, fire };
}

const installPage = () => {
    const page = installDom();
    globalThis.Element.prototype.remove ??= function remove() {
        if (this.parentElement) {
            this.parentElement.children = this.parentElement.children.filter(child => child !== this);
            this.parentElement = null;
        }
    };
    const observers = [];
    globalThis.ResizeObserver = class {
        constructor(callback) { this.callback = callback; this.disconnected = false; observers.push(this); }
        observe(element) { this.element = element; }
        disconnect() { this.disconnected = true; }
    };
    return { page, observers };
};

const TEMPLATE = 'https://tile.example/{z}/{x}/{y}.png';
const LINE = [50.8466, 4.3528, 50.8355, 4.3330];
const MARKERS = [[50.8466, 4.3528], [50.8355, 4.3330]];
const lastView = calls => calls.filter(call => call[0] === 'OnViewChanged').at(-1);

// Where the script draws a point of a view: its pixel minus the origin of the view, the origin on a whole pixel as drawn.
const drawnAt = (latitude, longitude, view, width = 800, height = 400) => {
    const origin = originOf(view, width, height);
    const pixel = project(latitude, longitude, view.zoom);
    return { x: Math.round((pixel.x - Math.round(origin.x)) * 100) / 100, y: Math.round((pixel.y - Math.round(origin.y)) * 100) / 100 };
};

// The place a marker was given, read back from its two custom properties.
const placeOf = element => ({
    x: Number.parseFloat(element.style.getPropertyValue('--lyra-map-x')),
    y: Number.parseFloat(element.style.getPropertyValue('--lyra-map-y'))
});

// A map attached to a .NET recorder and drawn on Brussels, as most tests start.
const drawnMap = ({ maxZoom = 19, lines = [], markers = [], zoom = 13, shape = {} } = {}) => {
    const { page } = installPage();
    const stand = makeMap(page, shape);
    const dotnet = dotnetRecorder();
    map.attach(stand.root, dotnet);
    map.update(stand.root, TEMPLATE, 2, maxZoom, lines, markers, [BRUSSELS.latitude, BRUSSELS.longitude, zoom], false);
    return { stand, dotnet };
};

test('update places the tiles of the view and its ring, each at its pixel, with an empty alternative text', () => {
    const { stand, dotnet } = drawnMap({ lines: [LINE], markers: MARKERS });

    const origin = originOf({ ...BRUSSELS, zoom: 13 }, 800, 400);
    const range = tileRange({ x: Math.round(origin.x), y: Math.round(origin.y) }, 800, 400, 13);
    const images = stand.tiles.children;
    assert.equal(images.length, (range.maxX - range.minX + 1) * (range.maxY - range.minY + 1));
    const first = images[0];
    assert.equal(first.alt, '');
    assert.equal(first.referrerPolicy, 'strict-origin-when-cross-origin');
    assert.equal(first.src, `https://tile.example/13/${range.minX}/${range.minY}.png`);
    assert.equal(first.style.getPropertyValue('--lyra-map-tile-x'), `${range.minX * 256 - Math.round(origin.x)}px`);
    assert.equal(first.style.getPropertyValue('--lyra-map-tile-y'), `${range.minY * 256 - Math.round(origin.y)}px`);
    // .NET gave this view: nothing to tell back.
    assert.deepEqual(dotnet.calls, []);
});

test('update writes the path of each line on its casing and its stroke, and places each marker by its custom properties', () => {
    const { stand } = drawnMap({ lines: [LINE], markers: MARKERS });

    const view = { ...BRUSSELS, zoom: 13 };
    const origin = originOf(view, 800, 400);
    const [casing, stroke] = stand.svg.children[0].children;
    assert.equal(casing.getAttribute('d'), pathOf(LINE, 13, { x: Math.round(origin.x), y: Math.round(origin.y) }));
    assert.match(casing.getAttribute('d'), /^M\d+(\.\d)? \d+(\.\d)? L\d+(\.\d)? \d+(\.\d)?$/);
    assert.equal(stroke.getAttribute('d'), casing.getAttribute('d'));
    const [start, end] = stand.layer.children;
    // The centre of the view is the middle of the element, to the rounding of the origin.
    const centre = drawnAt(BRUSSELS.latitude, BRUSSELS.longitude, view);
    assert.ok(Math.abs(centre.x - 400) <= 0.5 && Math.abs(centre.y - 200) <= 0.5);
    assert.deepEqual(placeOf(start), centre);
    assert.ok(start.hasAttribute('data-lyra-map-placed'));
    assert.deepEqual(placeOf(end), drawnAt(50.8355, 4.3330, view));
});

test('update places the permanent text of a line, found by its line index, at the middle of that line along its length', () => {
    const second = [50.8270, 4.3720, 50.8355, 4.3330, 50.8503, 4.3517];
    const { stand } = drawnMap({ lines: [LINE, second], shape: { lines: 2, texts: [1] } });

    const view = { ...BRUSSELS, zoom: 13 };
    const origin = originOf(view, 800, 400);
    const rounded = { x: Math.round(origin.x), y: Math.round(origin.y) };
    const expected = midpointOf(second, 13, rounded);
    const [plate] = stand.svg.parentElement.querySelectorAll('[data-lyra-map-line-text]');
    assert.deepEqual(placeOf(plate), { x: Math.round(expected.x * 100) / 100, y: Math.round(expected.y * 100) / 100 });
    assert.ok(plate.hasAttribute('data-lyra-map-placed'));
    // The plate of a line the script does not know stays unplaced rather than landing at the corner.
    const lone = makeMap(installPage().page, { lines: 1, texts: [5] });
    map.attach(lone.root, dotnetRecorder());
    map.update(lone.root, TEMPLATE, 2, 19, [LINE], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false);
    assert.equal(lone.root.querySelectorAll('[data-lyra-map-line-text]')[0].hasAttribute('data-lyra-map-placed'), false);
});

test('a tile that fails stays hidden, one that loads is shown', () => {
    const { page } = installPage();
    const stand = makeMap(page);
    const created = [];
    const createElement = document.createElement;
    document.createElement = name => {
        const element = createElement(name);
        const handlers = {};
        element.addEventListener = (type, handler) => { handlers[type] = handler; };
        element.fire = type => handlers[type]();
        created.push(element);
        return element;
    };
    map.attach(stand.root, dotnetRecorder());

    map.update(stand.root, TEMPLATE, 2, 19, [], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false);
    created[0].fire('error');
    created[1].fire('load');

    assert.ok(created[0].classList.contains('lyra-map__tile--failed'));
    assert.ok(!created[0].classList.contains('lyra-map__tile--loaded'));
    assert.ok(created[1].classList.contains('lyra-map__tile--loaded'));
    document.createElement = createElement;
});

test('only the tiles of the view and its ring stay: a move removes the ones left behind and reuses the others', () => {
    const { stand } = drawnMap();
    const before = [...stand.tiles.children];

    stand.fire('keydown', { key: 'ArrowRight' });
    stand.fire('keydown', { key: 'ArrowRight' });
    stand.fire('keydown', { key: 'ArrowRight' });
    stand.fire('keydown', { key: 'ArrowRight' });

    const after = [...stand.tiles.children];
    assert.ok(after.some(image => before.includes(image)), 'no tile was reused');
    assert.ok(before.some(image => !after.includes(image)), 'no tile left the page');
    assert.equal(after.length, before.length);
});

test('fitting frames the content once the map has a size, and tells .NET the new view', () => {
    const { page, observers } = installPage();
    const stand = makeMap(page, { width: 0, height: 0 });
    const dotnet = dotnetRecorder();
    map.attach(stand.root, dotnet);
    map.update(stand.root, TEMPLATE, 2, 19, [LINE], MARKERS, [BRUSSELS.latitude, BRUSSELS.longitude, 13], true);
    assert.deepEqual(dotnet.calls, [], 'framed before the map had a size');

    stand.root.rect = { left: 0, top: 0, right: 800, bottom: 400, width: 800, height: 400 };
    observers[0].callback();

    const wanted = fitView([...MARKERS, [LINE[0], LINE[1]], [LINE[2], LINE[3]]], 800, 400, 40, 2, 19);
    const told = lastView(dotnet.calls);
    assert.deepEqual(told.slice(1), [wanted.latitude, wanted.longitude, wanted.zoom]);
    assert.ok(stand.tiles.children.length > 0);
});

test('a zoom out of the allowed range is brought back into it and told to .NET', () => {
    const { stand, dotnet } = drawnMap({ zoom: 18 });

    map.update(stand.root, TEMPLATE, 2, 15, null, null, null, false);

    assert.equal(lastView(dotnet.calls)[3], 15);
});

test('a drag pans the view with the pointer and tells .NET once it is released, never a click', () => {
    const { stand, dotnet } = drawnMap({ lines: [LINE], markers: MARKERS });
    const before = project(BRUSSELS.latitude, BRUSSELS.longitude, 13);

    stand.fire('pointerdown', { pointerId: 7, pointerType: 'touch', button: 0, clientX: 300, clientY: 200 });
    stand.fire('pointermove', { pointerId: 7, clientX: 302, clientY: 201 });
    const still = placeOf(stand.layer.children[0]);
    assert.deepEqual(still, drawnAt(BRUSSELS.latitude, BRUSSELS.longitude, { ...BRUSSELS, zoom: 13 }), 'moved under the threshold');
    stand.fire('pointermove', { pointerId: 7, clientX: 250, clientY: 260 });
    assert.ok(stand.root.classList.contains('lyra-map--dragging'));
    // The marker follows the pointer, 50 left and 60 down, to the whole pixel the origin is drawn on.
    const dragged = placeOf(stand.layer.children[0]);
    assert.ok(Math.abs(dragged.x - still.x + 50) <= 1 && Math.abs(dragged.y - still.y - 60) <= 1, `the marker did not follow: ${JSON.stringify({ still, dragged })}`);
    assert.deepEqual(dotnet.calls, [], 'told before the release');
    stand.fire('pointerup', { pointerId: 7, clientX: 250, clientY: 260 });

    assert.ok(!stand.root.classList.contains('lyra-map--dragging'));
    assert.deepEqual(stand.root.captured, [7]);
    assert.equal(dotnet.calls.length, 1);
    const [, latitude, longitude, zoom] = dotnet.calls[0];
    const after = project(latitude, longitude, zoom);
    close(after.x - before.x, 50, 1e-6);
    close(after.y - before.y, -60, 1e-6);
});

test('a press that does not move is a click: .NET gets the place under the pointer', () => {
    const { stand, dotnet } = drawnMap();

    // The element starts at (10, 20): the middle of the map is (410, 220) on the screen.
    stand.fire('pointerdown', { pointerId: 1, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 1, clientX: 411, clientY: 221 });

    assert.equal(dotnet.calls.length, 1);
    const [method, latitude, longitude] = dotnet.calls[0];
    assert.equal(method, 'OnMapClick');
    const origin = originOf({ ...BRUSSELS, zoom: 13 }, 800, 400);
    const wanted = unproject(Math.round(origin.x) + 401, Math.round(origin.y) + 201, 13);
    close(latitude, wanted.latitude, 1e-9);
    close(longitude, wanted.longitude, 1e-9);
});

test('a press on a button or the attribution neither pans nor clicks the map, nor does a right press', () => {
    const { stand, dotnet } = drawnMap({ markers: MARKERS });
    const marker = stand.layer.children[0];

    stand.fire('pointerdown', { target: marker, pointerId: 2, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointermove', { pointerId: 2, clientX: 300, clientY: 100 });
    stand.fire('pointerup', { pointerId: 2, clientX: 300, clientY: 100 });
    stand.fire('pointerdown', { pointerId: 3, pointerType: 'mouse', button: 2, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 3, clientX: 410, clientY: 220 });

    assert.deepEqual(dotnet.calls, []);
});

test('a cancelled press is no click, a cancelled drag still tells its view', () => {
    const { stand, dotnet } = drawnMap();

    stand.fire('pointerdown', { pointerId: 4, pointerType: 'touch', clientX: 100, clientY: 100 });
    stand.fire('pointercancel', { pointerId: 4, clientX: 100, clientY: 100 });
    assert.deepEqual(dotnet.calls, []);
    stand.fire('pointerdown', { pointerId: 5, pointerType: 'touch', clientX: 100, clientY: 100 });
    stand.fire('pointermove', { pointerId: 5, clientX: 140, clientY: 100 });
    stand.fire('pointercancel', { pointerId: 5, clientX: 140, clientY: 100 });
    assert.equal(dotnet.calls.length, 1);
    assert.equal(dotnet.calls[0][0], 'OnViewChanged');
});

test('the wheel zooms one level per notch around the pointer and keeps the page from scrolling', () => {
    const { stand, dotnet } = drawnMap();
    assert.deepEqual(stand.listeners.get('wheel').options, { passive: false });

    const small = stand.fire('wheel', { deltaY: -40, deltaMode: 0, clientX: 110, clientY: 70 });
    assert.ok(small.defaultPrevented);
    assert.deepEqual(dotnet.calls, [], 'a small turn zoomed');
    stand.fire('wheel', { deltaY: -80, deltaMode: 0, clientX: 110, clientY: 70 });

    const [, latitude, longitude, zoom] = lastView(dotnet.calls);
    assert.equal(zoom, 14);
    const wanted = zoomAround({ ...BRUSSELS, zoom: 13 }, 800, 400, 100, 50, 14);
    close(latitude, wanted.latitude, 1e-9);
    close(longitude, wanted.longitude, 1e-9);
    stand.fire('wheel', { deltaY: 3, deltaMode: 1, clientX: 110, clientY: 70 });
    assert.equal(lastView(dotnet.calls)[3], 13);
});

test('a double click zooms in around the pointer, with Shift it zooms out, never past the range', () => {
    const { stand, dotnet } = drawnMap({ maxZoom: 14 });

    assert.ok(stand.fire('dblclick', { clientX: 210, clientY: 120 }).defaultPrevented);
    assert.equal(lastView(dotnet.calls)[3], 14);
    stand.fire('dblclick', { clientX: 210, clientY: 120 });
    assert.equal(dotnet.calls.length, 1, 'zoomed past the highest level');
    stand.fire('dblclick', { clientX: 210, clientY: 120, shiftKey: true });
    assert.equal(lastView(dotnet.calls)[3], 13);
});

test('the arrows pan and + and - zoom while the map itself has the focus, not from a marker or with Ctrl', () => {
    const { stand, dotnet } = drawnMap({ markers: MARKERS });
    const before = project(BRUSSELS.latitude, BRUSSELS.longitude, 13);

    assert.ok(stand.fire('keydown', { key: 'ArrowLeft' }).defaultPrevented);
    stand.fire('keydown', { key: 'ArrowDown' });
    const [, latitude, longitude] = lastView(dotnet.calls);
    const after = project(latitude, longitude, 13);
    close(after.x - before.x, -80, 1e-6);
    close(after.y - before.y, 80, 1e-6);

    stand.fire('keydown', { key: '+' });
    assert.equal(lastView(dotnet.calls)[3], 14);
    stand.fire('keydown', { key: '-' });
    stand.fire('keydown', { key: '-' });
    assert.equal(lastView(dotnet.calls)[3], 12);

    const count = dotnet.calls.length;
    assert.ok(!stand.fire('keydown', { key: 'ArrowLeft', target: stand.layer.children[0] }).defaultPrevented);
    assert.ok(!stand.fire('keydown', { key: '+', ctrlKey: true }).defaultPrevented);
    assert.ok(!stand.fire('keydown', { key: 'a' }).defaultPrevented);
    assert.equal(dotnet.calls.length, count);
});

test('zoomBy zooms around the centre, as the buttons ask', () => {
    const { stand, dotnet } = drawnMap();

    map.zoomBy(stand.root, 1);

    const [, latitude, longitude, zoom] = lastView(dotnet.calls);
    assert.equal(zoom, 14);
    close(latitude, BRUSSELS.latitude, 1e-9);
    close(longitude, BRUSSELS.longitude, 1e-9);
    assert.match(stand.tiles.children[0].src, /\/14\//);
});

test('a marker reached by Tab outside the view brings the view onto it; one inside leaves the view alone', () => {
    const { stand, dotnet } = drawnMap({ markers: [[50.8466, 4.3528], [50.6, 4.9]] });
    const [inside, outside] = stand.layer.children;

    stand.fire('focusin', { target: inside });
    assert.deepEqual(dotnet.calls, []);
    stand.fire('focusin', { target: outside });

    const [, latitude, longitude] = lastView(dotnet.calls);
    close(latitude, 50.6, 1e-9);
    close(longitude, 4.9, 1e-9);
    assert.ok(Math.abs(placeOf(outside).x - 400) <= 0.5 && Math.abs(placeOf(outside).y - 200) <= 0.5);
});

test('detach stops every listener and the observer, and removes the tiles', () => {
    const { page, observers } = installPage();
    const stand = makeMap(page);
    map.attach(stand.root, dotnetRecorder());
    map.update(stand.root, TEMPLATE, 2, 19, [], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false);
    assert.equal(stand.listeners.size, 9);
    assert.deepEqual(stand.listeners.get('click').options, { capture: true });

    map.detach(stand.root);

    assert.equal(stand.listeners.size, 0);
    assert.ok(observers[0].disconnected);
    assert.equal(stand.tiles.children.length, 0);
    assert.doesNotThrow(() => map.update(stand.root, TEMPLATE, 2, 19, [], [], null, false));
    assert.doesNotThrow(() => map.zoomBy(stand.root, 1));
    assert.doesNotThrow(() => map.detach(stand.root));
});

test('attaching twice attaches once, and an element without its tile layer is left alone', () => {
    const { page, observers } = installPage();
    const stand = makeMap(page);
    map.attach(stand.root, dotnetRecorder());
    map.attach(stand.root, dotnetRecorder());
    map.attach(page.el('div'), dotnetRecorder());
    map.attach(null, dotnetRecorder());

    assert.equal(observers.length, 1);
});

// ----- Layers, movable markers, clickable and draggable lines ------------------------------------------------------

const RADAR = 'https://radar.example/{z}/{x}/{y}.png';
const TRAFFIC = '/tiles/traffic/{z}/{x}/{y}.png';
const ROUTE = [50.8466, 4.3528, 50.8466, 4.3728, 50.8566, 4.3728];

test('each layer gets the tiles of the view from its own template, at its opacity, over the base tiles', () => {
    const { page } = installPage();
    const stand = makeMap(page, { layers: 2 });
    map.attach(stand.root, dotnetRecorder());
    map.update(stand.root, TEMPLATE, 2, 19, [], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false, [TRAFFIC, RADAR], [0.8, 0.5]);

    const [traffic, radar] = stand.overlays;
    assert.equal(traffic.children.length, stand.tiles.children.length);
    assert.equal(radar.children.length, stand.tiles.children.length);
    const base = stand.tiles.children[0].src.replace('https://tile.example/', '');
    assert.equal(traffic.children[0].src, `/tiles/traffic/${base}`);
    assert.equal(radar.children[0].src, `https://radar.example/${base}`);
    assert.equal(radar.children[0].style.getPropertyValue('--lyra-map-tile-x'), stand.tiles.children[0].style.getPropertyValue('--lyra-map-tile-x'));
    assert.equal(traffic.style.getPropertyValue('--lyra-map-layer-opacity'), '0.8');
    assert.equal(radar.style.getPropertyValue('--lyra-map-layer-opacity'), '0.5');
});

test('a layer kept on its element with its template keeps its tiles; a changed one starts again; a gone one is emptied', () => {
    const { page } = installPage();
    const stand = makeMap(page, { layers: 2 });
    map.attach(stand.root, dotnetRecorder());
    map.update(stand.root, TEMPLATE, 2, 19, [], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false, [TRAFFIC, RADAR], [1, 1]);
    const [traffic, radar] = stand.overlays;
    const kept = traffic.children[0];

    map.update(stand.root, TEMPLATE, 2, 19, null, null, null, false, [TRAFFIC, 'https://other.example/{z}/{x}/{y}.png'], [0.3, 1]);
    assert.equal(traffic.children[0], kept);
    assert.equal(traffic.style.getPropertyValue('--lyra-map-layer-opacity'), '0.3');
    assert.match(radar.children[0].src, /^https:\/\/other\.example\//);
    assert.equal(radar.children.length, stand.tiles.children.length, 'the old radar tiles are gone');

    map.update(stand.root, TEMPLATE, 2, 19, null, null, null, false, [TRAFFIC], [1]);
    assert.equal(radar.children.length, 0);
    assert.ok(traffic.children.length > 0);
    map.detach(stand.root);
    assert.equal(traffic.children.length, 0);
});

test('a layer moves with the view, and an update without layers leaves them as they are', () => {
    const { page } = installPage();
    const stand = makeMap(page, { layers: 1 });
    map.attach(stand.root, dotnetRecorder());
    map.update(stand.root, TEMPLATE, 2, 19, [], [], [BRUSSELS.latitude, BRUSSELS.longitude, 13], false, [RADAR], [0.6]);

    map.zoomBy(stand.root, 1);

    assert.match(stand.overlays[0].children[0].src, /\/14\//);
    assert.equal(stand.overlays[0].style.getPropertyValue('--lyra-map-layer-opacity'), '0.6');
});

test('the nearest place of a line is on the stretch closest to the pointer, clamped to its ends', () => {
    const origin = { x: 0, y: 0 };
    // At zoom 0, longitude 0 to 90 along the equator is x 128 to 192 at y 128.
    const flat = [0, 0, 0, 90, 45, 90];
    const onFirst = nearestOnLine(flat, 0, origin, 150, 140);
    assert.equal(onFirst.segment, 0);
    close(onFirst.x, 150, 1e-9);
    close(onFirst.y, 128, 1e-9);
    const beyond = nearestOnLine(flat, 0, origin, 100, 128);
    assert.equal(beyond.segment, 0);
    close(beyond.x, 128, 1e-9);
    const onSecond = nearestOnLine(flat, 0, origin, 200, 110);
    assert.equal(onSecond.segment, 1);
    close(onSecond.x, 192, 1e-9);
    assert.equal(nearestOnLine([10, 10], 0, origin, 0, 0), null);
});

/** A map whose first marker can be dragged, with that marker and where it is drawn. */
function draggableMarker() {
    const { stand, dotnet } = drawnMap({ markers: MARKERS, shape: { markerAttributes: [{ 'data-lyra-map-draggable': '' }] } });
    const marker = stand.layer.children[0];
    return { stand, dotnet, marker, start: placeOf(marker) };
}

test('a draggable marker follows the pointer while the map stays still, and its drop is told without a click', () => {
    const { stand, dotnet, marker, start } = draggableMarker();

    stand.fire('pointerdown', { target: marker, pointerId: 3, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointermove', { pointerId: 3, clientX: 470, clientY: 190 });
    close(placeOf(marker).x, start.x + 60, 0.01);
    close(placeOf(marker).y, start.y - 30, 0.01);
    assert.ok(marker.classList.contains('lyra-map__marker--moving'));
    assert.ok(!stand.root.classList.contains('lyra-map--dragging'), 'the map was dragged');
    stand.fire('pointerup', { pointerId: 3, clientX: 470, clientY: 190 });

    assert.ok(!marker.classList.contains('lyra-map__marker--moving'));
    assert.deepEqual(dotnet.calls.map(call => call[0]), ['OnMarkerMoved'], 'the view moved or the map was clicked');
    const [, index, latitude, longitude] = dotnet.calls[0];
    assert.equal(index, 0);
    const origin = originOf({ ...BRUSSELS, zoom: 13 }, 800, 400);
    const wanted = unproject(Math.round(origin.x) + start.x + 60, Math.round(origin.y) + start.y - 30, 13);
    close(latitude, wanted.latitude, 1e-9);
    close(longitude, wanted.longitude, 1e-9);
    close(placeOf(marker).x, start.x + 60, 0.01);
    close(placeOf(marker).y, start.y - 30, 0.01);

    let stopped = 0;
    const click = stand.fire('click', { target: marker, stopPropagation: () => stopped++ });
    assert.equal(stopped, 1);
    assert.ok(click.defaultPrevented);
    stand.fire('click', { target: marker, stopPropagation: () => stopped++ });
    assert.equal(stopped, 1, 'a later click was swallowed too');
});

test('a draggable marker pressed without moving is a plain press; a cancelled drag puts it back', () => {
    const { stand, dotnet, marker, start } = draggableMarker();

    stand.fire('pointerdown', { target: marker, pointerId: 4, pointerType: 'touch', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 4, clientX: 411, clientY: 221 });
    let stopped = 0;
    stand.fire('click', { target: marker, stopPropagation: () => stopped++ });
    assert.equal(stopped, 0);

    stand.fire('pointerdown', { target: marker, pointerId: 5, pointerType: 'touch', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointermove', { pointerId: 5, clientX: 300, clientY: 100 });
    stand.fire('pointercancel', { pointerId: 5, clientX: 300, clientY: 100 });

    assert.deepEqual(placeOf(marker), start);
    assert.deepEqual(dotnet.calls, []);
});

test('the arrows move a focused draggable marker by 10 pixels, 50 with Shift, and tell .NET each move', () => {
    const { stand, dotnet } = drawnMap({ markers: MARKERS, shape: { markerAttributes: [{ 'data-lyra-map-draggable': '' }] } });
    const [movable, fixed] = stand.layer.children;
    const start = placeOf(movable);

    assert.ok(stand.fire('keydown', { key: 'ArrowRight', target: movable }).defaultPrevented);
    stand.fire('keydown', { key: 'ArrowUp', target: movable, shiftKey: true });

    const moved = placeOf(movable);
    close(moved.x, start.x + 10, 0.01);
    close(moved.y, start.y - 50, 0.01);
    assert.deepEqual(dotnet.calls.map(call => call[0]), ['OnMarkerMoved', 'OnMarkerMoved']);
    const origin = originOf({ ...BRUSSELS, zoom: 13 }, 800, 400);
    const wanted = unproject(Math.round(origin.x) + start.x + 10, Math.round(origin.y) + start.y - 50, 13);
    close(dotnet.calls[1][2], wanted.latitude, 1e-9);
    close(dotnet.calls[1][3], wanted.longitude, 1e-9);
    assert.ok(!stand.fire('keydown', { key: 'ArrowRight', target: fixed }).defaultPrevented);
    assert.ok(!stand.fire('keydown', { key: 'ArrowRight', target: movable, ctrlKey: true }).defaultPrevented);
    assert.equal(dotnet.calls.length, 2);
});

test('a press on a clickable line is a line click, not a map click; a drag from it still pans the map', () => {
    const { stand, dotnet } = drawnMap({ lines: [LINE], shape: { lineAttributes: [{ 'data-lyra-map-line-click': '' }] } });
    const hit = stand.svg.children[0].children[2];

    stand.fire('pointerdown', { target: hit, pointerId: 6, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 6, clientX: 411, clientY: 220 });
    assert.deepEqual(dotnet.calls, [['OnLineClick', 0]]);

    stand.fire('pointerdown', { target: hit, pointerId: 7, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointermove', { pointerId: 7, clientX: 360, clientY: 220 });
    stand.fire('pointerup', { pointerId: 7, clientX: 360, clientY: 220 });
    assert.deepEqual(dotnet.calls.slice(1).map(call => call[0]), ['OnViewChanged']);
});

test('a draggable line is pulled from the stretch under the pointer, the map still, and its release is told', () => {
    const { stand, dotnet } = drawnMap({ lines: [ROUTE], shape: { lineAttributes: [{ 'data-lyra-map-line-drag': '' }] } });
    const view = { ...BRUSSELS, zoom: 13 };
    const origin = originOf(view, 800, 400);
    const drawn = { x: Math.round(origin.x), y: Math.round(origin.y) };
    // A press just below the middle of the second stretch (it runs north along longitude 4.3728).
    const middle = project(50.8516, 4.3728, 13);
    const press = { x: middle.x - drawn.x + 3, y: middle.y - drawn.y };
    const hit = stand.svg.children[0].children[2];

    stand.fire('pointerdown', { target: hit, pointerId: 8, pointerType: 'mouse', button: 0, clientX: 10 + press.x, clientY: 20 + press.y });
    stand.fire('pointermove', { pointerId: 8, clientX: 10 + press.x + 70, clientY: 20 + press.y + 40 });
    assert.ok(stand.root.classList.contains('lyra-map--pulling'));
    assert.match(stand.pull.getAttribute('d'), /^M\S+ \S+ L\S+ \S+ L\S+ \S+$/);
    stand.fire('pointerup', { pointerId: 8, clientX: 10 + press.x + 70, clientY: 20 + press.y + 40 });

    assert.ok(!stand.root.classList.contains('lyra-map--pulling'));
    assert.equal(stand.pull.getAttribute('d'), '');
    assert.equal(dotnet.calls.length, 1, 'the view moved or something else was told');
    const [method, index, segment, fromLatitude, fromLongitude, toLatitude, toLongitude] = dotnet.calls[0];
    assert.deepEqual([method, index, segment], ['OnLineDrag', 0, 1]);
    close(fromLongitude, 4.3728, 1e-4);
    close(fromLatitude, 50.8516, 1e-4);
    const to = unproject(drawn.x + press.x + 70, drawn.y + press.y + 40, 13);
    close(toLatitude, to.latitude, 1e-9);
    close(toLongitude, to.longitude, 1e-9);
});

test('a draggable line pressed without a drag is a line click when clickable, else a map click; a cancelled pull tells nothing', () => {
    const { stand, dotnet } = drawnMap({
        lines: [ROUTE, LINE],
        shape: { lines: 2, lineAttributes: [{ 'data-lyra-map-line-drag': '', 'data-lyra-map-line-click': '' }, { 'data-lyra-map-line-drag': '' }] }
    });
    const [first, second] = stand.svg.children;

    stand.fire('pointerdown', { target: first.children[2], pointerId: 9, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 9, clientX: 410, clientY: 220 });
    stand.fire('pointerdown', { target: second.children[2], pointerId: 10, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointerup', { pointerId: 10, clientX: 410, clientY: 220 });
    stand.fire('pointerdown', { target: second.children[2], pointerId: 11, pointerType: 'mouse', button: 0, clientX: 410, clientY: 220 });
    stand.fire('pointermove', { pointerId: 11, clientX: 300, clientY: 220 });
    stand.fire('pointercancel', { pointerId: 11, clientX: 300, clientY: 220 });

    assert.deepEqual(dotnet.calls.map(call => call[0]), ['OnLineClick', 'OnMapClick']);
    assert.equal(dotnet.calls[0][1], 0);
    assert.equal(stand.pull.getAttribute('d'), '');
});