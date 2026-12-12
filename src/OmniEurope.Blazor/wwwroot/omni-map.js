// Map of OmniMap, drawn by the package itself: no map library.
//
// The world is Web Mercator (EPSG:3857) in 256-pixel tiles: at zoom z it is a square of 256 x 2^z pixels, x growing east
// from the date line and y growing south from the northern limit (85.0511 degrees). The view is a centre (latitude and
// longitude) and an integer zoom; the top left corner of the element is the centre's world pixel minus half its size.
//
// From that, at each change of the view, of the content or of the size, this module:
// - keeps in .omni-map__tiles one <img> per tile in view plus one ring around them, created here, positioned by the
//   custom properties --omni-map-tile-x and --omni-map-tile-y through the CSSOM, removed when they leave the ring; a tile
//   shows once loaded and stays hidden when it fails, leaving the surface colour; every layer .NET rendered over them
//   ([data-omni-map-layer], in the order of the visible layers) gets the same from its own template, at its opacity
//   (--omni-map-layer-opacity);
// - writes the "d" of the two paths (casing and stroke) of every line group .NET rendered ([data-omni-map-line], in the
//   order of the lines), in pixels of the element;
// - places every marker button .NET rendered ([data-omni-map-marker], in the order of the markers) through
//   --omni-map-x and --omni-map-y.
// Nothing is a style attribute: custom properties set through the CSSOM and SVG geometry only.
//
// The reader moves the view: a drag pans it (pointer events, so mouse, pen and finger; a press that does not move is a
// click and reports its place), the wheel and a double click zoom one level around the pointer, the arrows pan and + and -
// zoom while the map itself has the focus, and a marker reached by Tab outside the view is brought into it. Every move is
// told to .NET once it is done (OnViewChanged), never animated.
//
// The host may also let the reader move things on the map, which then stays still: a draggable marker
// ([data-omni-map-draggable]) follows the pointer and is told where it was dropped (OnMarkerMoved, and the click that ends
// the drag is swallowed), or moves 10 pixels per arrow key (50 with Shift) on its focused button; a line .NET marks
// clickable ([data-omni-map-line-click]) is told when pressed without a drag (OnLineClick), and a line it marks draggable
// ([data-omni-map-line-drag]) is pulled from the stretch under the pointer, a dashed path ([data-omni-map-pull]) showing
// the bend, then told with that stretch, the place grabbed on it and the place of the release (OnLineDrag).
import { notify } from './shared/notify.js';

const TILE = 256;
const MAX_LATITUDE = 85.0511287798066;
const DRAG_THRESHOLD = 4;
const KEY_STEP = 80;
const WHEEL_STEP = 100;
const FIT_PADDING = 40;
const POINT_ZOOM = 16;
const MARKER_KEY_STEP = 10;
const MARKER_KEY_LEAP = 50;
const CONTROLS = 'button, a, .omni-map__controls, .omni-map__attribution';
const maps = new WeakMap();

// ----- Web Mercator ------------------------------------------------------------------------------------------------

/** The side of the world square at that zoom, in pixels. */
export const worldSize = zoom => TILE * 2 ** zoom;

/** A latitude kept inside the square world of Web Mercator. */
export const clampLatitude = latitude => Math.max(-MAX_LATITUDE, Math.min(MAX_LATITUDE, latitude));

/** A longitude brought back between -180 and 180. */
export const normalizeLongitude = longitude => (longitude >= -180 && longitude <= 180 ? longitude : ((((longitude + 180) % 360) + 360) % 360) - 180);

/** The world pixel of a point at a zoom. */
export function project(latitude, longitude, zoom) {
    const size = worldSize(zoom);
    const phi = clampLatitude(latitude) * Math.PI / 180;
    return {
        x: (longitude + 180) / 360 * size,
        y: (1 - Math.log(Math.tan(phi) + 1 / Math.cos(phi)) / Math.PI) / 2 * size
    };
}

/** The point at a world pixel of a zoom (the inverse of project). */
export function unproject(x, y, zoom) {
    const size = worldSize(zoom);
    const latitude = Math.atan(Math.sinh(Math.PI * (1 - 2 * y / size))) * 180 / Math.PI;
    return { latitude: clampLatitude(latitude), longitude: normalizeLongitude(x / size * 360 - 180) };
}

/** The world pixel of the top left corner of a view of width x height centred on a point. */
export function originOf(view, width, height) {
    const centre = project(view.latitude, view.longitude, view.zoom);
    return { x: centre.x - width / 2, y: centre.y - height / 2 };
}

/**
 * The tiles a view of width x height at that origin needs, with one ring around: their columns and rows, the rows kept
 * inside the world (there is nothing above or below it), the columns not (they repeat, see tileColumn).
 */
export function tileRange(origin, width, height, zoom) {
    const last = 2 ** zoom - 1;
    return {
        minX: Math.floor(origin.x / TILE) - 1,
        maxX: Math.floor((origin.x + width) / TILE) + 1,
        minY: Math.max(0, Math.floor(origin.y / TILE) - 1),
        maxY: Math.min(last, Math.floor((origin.y + height) / TILE) + 1)
    };
}

/** The column of the tile to load for a column of the view: the world repeats east and west. */
export const tileColumn = (column, zoom) => ((column % 2 ** zoom) + 2 ** zoom) % 2 ** zoom;

/** The address of a tile, from a template holding {z}, {x} and {y}. */
export const tileUrl = (template, zoom, column, row) => template.replace('{z}', zoom).replace('{x}', column).replace('{y}', row);

/** The view after moving its centre by dx, dy pixels of the screen (a drag of -dx, -dy). */
export function panBy(view, dx, dy) {
    const centre = project(view.latitude, view.longitude, view.zoom);
    return { ...unproject(centre.x + dx, centre.y + dy, view.zoom), zoom: view.zoom };
}

/** The view at another zoom that keeps the point under (px, py) of a view of width x height where it is. */
export function zoomAround(view, width, height, px, py, zoom) {
    const origin = originOf(view, width, height);
    const anchor = unproject(origin.x + px, origin.y + py, view.zoom);
    const moved = project(anchor.latitude, anchor.longitude, zoom);
    return { ...unproject(moved.x - px + width / 2, moved.y - py + height / 2, zoom), zoom };
}

/**
 * The view that frames points ([latitude, longitude] pairs) in width x height with a margin: the highest zoom between
 * minZoom and maxZoom at which they all fit, centred on their box; a single place is shown at POINT_ZOOM at most. Null
 * without a point.
 */
export function fitView(points, width, height, padding, minZoom, maxZoom) {
    if (points.length === 0) {
        return null;
    }

    let left = Infinity; let right = -Infinity; let top = Infinity; let bottom = -Infinity;
    for (const [latitude, longitude] of points) {
        const pixel = project(latitude, longitude, 0);
        left = Math.min(left, pixel.x);
        right = Math.max(right, pixel.x);
        top = Math.min(top, pixel.y);
        bottom = Math.max(bottom, pixel.y);
    }

    const across = right - left;
    const down = bottom - top;
    const room = Math.min(
        across > 0 ? Math.max(1, width - 2 * padding) / across : Infinity,
        down > 0 ? Math.max(1, height - 2 * padding) / down : Infinity);
    const wanted = Number.isFinite(room) ? Math.floor(Math.log2(room) + 1e-9) : Math.min(maxZoom, POINT_ZOOM);
    const zoom = Math.max(minZoom, Math.min(maxZoom, wanted));
    return { ...unproject((left + right) / 2, (top + bottom) / 2, 0), zoom };
}

// ----- Drawing -----------------------------------------------------------------------------------------------------

const tenth = value => Math.round(value * 10) / 10;
const hundredth = value => Math.round(value * 100) / 100;
const viewOf = map => ({ latitude: map.latitude, longitude: map.longitude, zoom: map.zoom });

function setView(map, view) {
    map.latitude = clampLatitude(view.latitude);
    map.longitude = normalizeLongitude(view.longitude);
    map.zoom = Math.max(map.minZoom, Math.min(map.maxZoom, Math.round(view.zoom)));
}

// The base tiles and every layer: each a holder of a template, the element its tiles go in and the tiles it holds.
function placeTiles(map, origin) {
    placeHolder(map, { template: map.template, container: map.tiles, images: map.images }, origin);
    for (const layer of map.layers) {
        placeHolder(map, layer, origin);
    }
}

function placeHolder(map, holder, origin) {
    const wanted = new Set();
    if (holder.template && map.width > 0 && map.height > 0) {
        const range = tileRange(origin, map.width, map.height, map.zoom);
        for (let row = range.minY; row <= range.maxY; row++) {
            for (let column = range.minX; column <= range.maxX; column++) {
                const key = `${map.zoom}/${column}/${row}`;
                wanted.add(key);
                const image = holder.images.get(key) ?? addTile(holder, key, tileUrl(holder.template, map.zoom, tileColumn(column, map.zoom), row));
                image.style.setProperty('--omni-map-tile-x', `${column * TILE - origin.x}px`);
                image.style.setProperty('--omni-map-tile-y', `${row * TILE - origin.y}px`);
            }
        }
    }

    for (const [key, image] of holder.images) {
        if (!wanted.has(key)) {
            image.remove();
            holder.images.delete(key);
        }
    }
}

function removeTiles(holder) {
    for (const image of holder.images.values()) {
        image.remove();
    }

    holder.images.clear();
}

// The layers .NET rendered, in order, each with its template and opacity: a layer kept on the same element with the same
// template keeps its tiles; any other layer starts empty, and the tiles of a layer that went are removed.
function syncLayers(map, templates, opacities) {
    const elements = [...map.root.querySelectorAll('[data-omni-map-layer]')];
    const layers = [];
    elements.forEach((element, index) => {
        const template = templates[index];
        if (!template) {
            return;
        }

        const kept = map.layers.find(layer => layer.container === element && layer.template === template);
        const layer = kept ?? { template, container: element, images: new Map() };
        element.style.setProperty('--omni-map-layer-opacity', String(opacities[index] ?? 1));
        layers.push(layer);
    });
    for (const layer of map.layers) {
        if (!layers.includes(layer)) {
            removeTiles(layer);
        }
    }

    map.layers = layers;
}

function addTile(holder, key, source) {
    const image = document.createElement('img');
    image.className = 'omni-map__tile';
    image.alt = '';
    image.decoding = 'async';
    image.draggable = false;
    // OpenStreetMap refuses a tile asked without a referrer; the origin alone is sent, whatever the page's policy.
    image.referrerPolicy = 'strict-origin-when-cross-origin';
    image.addEventListener('load', () => image.classList.add('omni-map__tile--loaded'), { once: true });
    image.addEventListener('error', () => image.classList.add('omni-map__tile--failed'), { once: true });
    image.src = source;
    holder.container.append(image);
    holder.images.set(key, image);
    return image;
}

/** The "d" of a line through [latitude, longitude, latitude, longitude...] in pixels of a view at that origin. */
export function pathOf(flat, zoom, origin) {
    const parts = [];
    for (let index = 0; index + 1 < flat.length; index += 2) {
        const pixel = project(flat[index], flat[index + 1], zoom);
        parts.push(`${index === 0 ? 'M' : 'L'}${tenth(pixel.x - origin.x)} ${tenth(pixel.y - origin.y)}`);
    }

    return parts.join(' ');
}

/**
 * The place of a line through [latitude, longitude...] nearest to (px, py) of a view at that origin: the stretch it lies on
 * (the index of the point that starts it) and its pixel in the view.
 */
export function nearestOnLine(flat, zoom, origin, px, py) {
    let best = null;
    for (let index = 0; index + 3 < flat.length; index += 2) {
        const a = project(flat[index], flat[index + 1], zoom);
        const b = project(flat[index + 2], flat[index + 3], zoom);
        const ax = a.x - origin.x; const ay = a.y - origin.y;
        const dx = b.x - a.x; const dy = b.y - a.y;
        const length = dx * dx + dy * dy;
        const t = length > 0 ? Math.max(0, Math.min(1, ((px - ax) * dx + (py - ay) * dy) / length)) : 0;
        const x = ax + t * dx; const y = ay + t * dy;
        const distance = Math.hypot(px - x, py - y);
        if (!best || distance < best.distance) {
            best = { segment: index / 2, x, y, distance };
        }
    }

    return best && { segment: best.segment, x: best.x, y: best.y };
}

// The origin of the drawing, on a whole pixel: the tiles meet without a seam, and the lines, the markers and a click sit
// on the same pixels as the tiles.
function drawnOrigin(map) {
    const exact = originOf(viewOf(map), map.width, map.height);
    return { x: Math.round(exact.x), y: Math.round(exact.y) };
}

function render(map) {
    const origin = drawnOrigin(map);
    placeTiles(map, origin);
    const groups = map.root.querySelectorAll('[data-omni-map-line]');
    groups.forEach((group, index) => {
        const flat = map.lines[index];
        const d = flat ? pathOf(flat, map.zoom, origin) : '';
        group.querySelectorAll('path').forEach(path => path.setAttribute('d', d));
    });
    const buttons = map.root.querySelectorAll('[data-omni-map-marker]');
    map.placed = [];
    buttons.forEach((button, index) => {
        const point = map.markers[index];
        if (!point) {
            return;
        }

        const pixel = project(point[0], point[1], map.zoom);
        const place = { x: hundredth(pixel.x - origin.x), y: hundredth(pixel.y - origin.y) };
        map.placed[index] = place;
        button.style.setProperty('--omni-map-x', `${place.x}px`);
        button.style.setProperty('--omni-map-y', `${place.y}px`);
        button.setAttribute('data-omni-map-placed', '');
    });
}

function tellView(map) {
    const told = map.told;
    if (told && told.latitude === map.latitude && told.longitude === map.longitude && told.zoom === map.zoom) {
        return;
    }

    map.told = viewOf(map);
    notify(map.dotnet, 'OnViewChanged', map.latitude, map.longitude, map.zoom);
}

function frame(map) {
    const points = [...map.markers];
    for (const flat of map.lines) {
        for (let index = 0; index + 1 < flat.length; index += 2) {
            points.push([flat[index], flat[index + 1]]);
        }
    }

    map.pendingFit = false;
    const view = fitView(points, map.width, map.height, FIT_PADDING, map.minZoom, map.maxZoom);
    if (view) {
        setView(map, view);
    }
}

// Moves the view, draws it and tells .NET.
function move(map, view) {
    setView(map, view);
    render(map);
    tellView(map);
}

// ----- Reader input ------------------------------------------------------------------------------------------------

const pointerIn = (map, event) => {
    const box = map.root.getBoundingClientRect();
    return { x: event.clientX - box.left, y: event.clientY - box.top };
};

function capture(element, pointerId) {
    try {
        element.setPointerCapture?.(pointerId);
    } catch (error) {
        // A pointer already released cannot be captured; the gesture still follows it while it is over the map.
        console.debug('[OmniEurope] setPointerCapture refused, the gesture follows the pointer over the map:', error);
    }
}

const indexIn = (map, selector, element) => [...map.root.querySelectorAll(selector)].indexOf(element);

// The point of the map under a pixel of the view.
function placeAt(map, x, y) {
    const origin = drawnOrigin(map);
    return unproject(origin.x + x, origin.y + y, map.zoom);
}

function onPointerDown(map, event) {
    map.swallowClick = false;
    if (event.pointerType === 'mouse' && event.button !== 0) {
        return;
    }

    const marker = event.target?.closest?.('[data-omni-map-marker][data-omni-map-draggable]');
    if (marker) {
        startMarkerDrag(map, marker, event);
        return;
    }

    if (event.target?.closest?.(CONTROLS)) {
        return;
    }

    const group = event.target?.closest?.('[data-omni-map-line]');
    const clickable = !!group?.hasAttribute('data-omni-map-line-click');
    if (group?.hasAttribute('data-omni-map-line-drag')) {
        startPull(map, group, clickable, event);
        return;
    }

    const centre = project(map.latitude, map.longitude, map.zoom);
    const line = clickable ? indexIn(map, '[data-omni-map-line]', group) : -1;
    map.drag = { id: event.pointerId, x: event.clientX, y: event.clientY, centre, moved: false, line };
    capture(map.root, event.pointerId);
}

// ----- Moving a marker ---------------------------------------------------------------------------------------------

function startMarkerDrag(map, button, event) {
    const index = indexIn(map, '[data-omni-map-marker]', button);
    const place = map.placed[index];
    if (!place) {
        return;
    }

    map.markerDrag = { id: event.pointerId, index, button, x: event.clientX, y: event.clientY, place, at: place, moved: false };
    capture(button, event.pointerId);
}

function placeMarker(button, place) {
    button.style.setProperty('--omni-map-x', `${hundredth(place.x)}px`);
    button.style.setProperty('--omni-map-y', `${hundredth(place.y)}px`);
}

// A marker set down at a pixel of the view: kept there by the script and told to .NET.
function setMarkerDown(map, index, place) {
    const point = placeAt(map, place.x, place.y);
    map.markers[index] = [point.latitude, point.longitude];
    render(map);
    notify(map.dotnet, 'OnMarkerMoved', index, point.latitude, point.longitude);
}

/**
 * How far the pointer is from where a gesture started, once it has gone past the drag threshold
 * (the gesture is then marked moved); null while it has not.
 */
function dragDelta(gesture, event) {
    const dx = event.clientX - gesture.x;
    const dy = event.clientY - gesture.y;
    if (!gesture.moved && Math.hypot(dx, dy) < DRAG_THRESHOLD) {
        return null;
    }

    gesture.moved = true;
    return { dx, dy };
}

function moveMarkerDrag(map, event) {
    const drag = map.markerDrag;
    const delta = dragDelta(drag, event);
    if (!delta) {
        return;
    }

    const { dx, dy } = delta;
    drag.button.classList.add('omni-map__marker--moving');
    drag.at = { x: drag.place.x + dx, y: drag.place.y + dy };
    placeMarker(drag.button, drag.at);
}

function endMarkerDrag(map, cancelled) {
    const drag = map.markerDrag;
    map.markerDrag = null;
    drag.button.classList.remove('omni-map__marker--moving');
    if (!drag.moved) {
        return;
    }

    // The click the browser sends after a drag is no press of the marker.
    map.swallowClick = true;
    if (cancelled) {
        render(map);
    } else {
        setMarkerDown(map, drag.index, drag.at);
    }
}

function onMarkerKey(map, event, button) {
    const step = KEYS[event.key];
    if (!step || event.altKey || event.ctrlKey || event.metaKey) {
        return;
    }

    const index = indexIn(map, '[data-omni-map-marker]', button);
    const place = map.placed[index];
    if (!place) {
        return;
    }

    event.preventDefault();
    const scale = (event.shiftKey ? MARKER_KEY_LEAP : MARKER_KEY_STEP) / KEY_STEP;
    setMarkerDown(map, index, { x: place.x + step[0] * scale, y: place.y + step[1] * scale });
}

// ----- Pulling a line ----------------------------------------------------------------------------------------------

function startPull(map, group, clickable, event) {
    const index = indexIn(map, '[data-omni-map-line]', group);
    const flat = map.lines[index];
    if (!flat) {
        return;
    }

    const pointer = pointerIn(map, event);
    const grabbed = nearestOnLine(flat, map.zoom, drawnOrigin(map), pointer.x, pointer.y);
    map.pull = { id: event.pointerId, index, clickable, x: event.clientX, y: event.clientY, grabbed, moved: false };
    capture(map.root, event.pointerId);
}

function pullPath(map) {
    return map.root.querySelector('[data-omni-map-pull]');
}

function movePull(map, event) {
    const pull = map.pull;
    if (!dragDelta(pull, event)) {
        return;
    }

    map.root.classList.add('omni-map--pulling');
    const flat = map.lines[pull.index];
    const origin = drawnOrigin(map);
    const start = project(flat[pull.grabbed.segment * 2], flat[pull.grabbed.segment * 2 + 1], map.zoom);
    const end = project(flat[pull.grabbed.segment * 2 + 2], flat[pull.grabbed.segment * 2 + 3], map.zoom);
    const pointer = pointerIn(map, event);
    pullPath(map)?.setAttribute('d',
        `M${tenth(start.x - origin.x)} ${tenth(start.y - origin.y)} L${tenth(pointer.x)} ${tenth(pointer.y)} L${tenth(end.x - origin.x)} ${tenth(end.y - origin.y)}`);
}

function endPull(map, event, cancelled) {
    const pull = map.pull;
    map.pull = null;
    map.root.classList.remove('omni-map--pulling');
    pullPath(map)?.setAttribute('d', '');
    if (cancelled) {
        return;
    }

    const pointer = pointerIn(map, event);
    if (pull.moved) {
        const from = placeAt(map, pull.grabbed.x, pull.grabbed.y);
        const to = placeAt(map, pointer.x, pointer.y);
        notify(map.dotnet, 'OnLineDrag', pull.index, pull.grabbed.segment, from.latitude, from.longitude, to.latitude, to.longitude);
    } else if (pull.clickable) {
        notify(map.dotnet, 'OnLineClick', pull.index);
    } else {
        const place = placeAt(map, pointer.x, pointer.y);
        notify(map.dotnet, 'OnMapClick', place.latitude, place.longitude);
    }
}

// The click the browser sends at the end of a marker drag is stopped before it reaches the marker's handler.
function onClick(map, event) {
    if (map.swallowClick) {
        map.swallowClick = false;
        event.stopPropagation();
        event.preventDefault();
    }
}

// ----- Moving the map ----------------------------------------------------------------------------------------------

function onPointerMove(map, event) {
    if (map.markerDrag?.id === event.pointerId) {
        moveMarkerDrag(map, event);
        return;
    }

    if (map.pull?.id === event.pointerId) {
        movePull(map, event);
        return;
    }

    const drag = map.drag;
    if (!drag || drag.id !== event.pointerId) {
        return;
    }

    const delta = dragDelta(drag, event);
    if (!delta) {
        return;
    }

    const { dx, dy } = delta;
    map.root.classList.add('omni-map--dragging');
    setView(map, { ...unproject(drag.centre.x - dx, drag.centre.y - dy, map.zoom), zoom: map.zoom });
    render(map);
}

function onPointerUp(map, event, cancelled) {
    if (map.markerDrag?.id === event.pointerId) {
        endMarkerDrag(map, cancelled);
        return;
    }

    if (map.pull?.id === event.pointerId) {
        endPull(map, event, cancelled);
        return;
    }

    const drag = map.drag;
    if (!drag || drag.id !== event.pointerId) {
        return;
    }

    map.drag = null;
    map.root.classList.remove('omni-map--dragging');
    if (drag.moved) {
        tellView(map);
    } else if (!cancelled && drag.line >= 0) {
        notify(map.dotnet, 'OnLineClick', drag.line);
    } else if (!cancelled) {
        const pointer = pointerIn(map, event);
        const place = placeAt(map, pointer.x, pointer.y);
        notify(map.dotnet, 'OnMapClick', place.latitude, place.longitude);
    }
}

function zoomAt(map, pointer, delta) {
    const zoom = Math.max(map.minZoom, Math.min(map.maxZoom, map.zoom + delta));
    if (zoom !== map.zoom) {
        move(map, zoomAround(viewOf(map), map.width, map.height, pointer.x, pointer.y, zoom));
    }
}

function onWheel(map, event) {
    event.preventDefault();
    const unit = event.deltaMode === 1 ? 40 : event.deltaMode === 2 ? 800 : 1;
    map.wheel += event.deltaY * unit;
    if (Math.abs(map.wheel) < WHEEL_STEP) {
        return;
    }

    const delta = map.wheel < 0 ? 1 : -1;
    map.wheel = 0;
    zoomAt(map, pointerIn(map, event), delta);
}

function onDoubleClick(map, event) {
    if (event.target?.closest?.(CONTROLS)) {
        return;
    }

    event.preventDefault();
    zoomAt(map, pointerIn(map, event), event.shiftKey ? -1 : 1);
}

const KEYS = {
    ArrowLeft: [-KEY_STEP, 0], ArrowRight: [KEY_STEP, 0], ArrowUp: [0, -KEY_STEP], ArrowDown: [0, KEY_STEP]
};

function onKeyDown(map, event) {
    const marker = event.target?.matches?.('[data-omni-map-marker][data-omni-map-draggable]') ? event.target : null;
    if (marker) {
        onMarkerKey(map, event, marker);
        return;
    }

    if (event.target !== map.root || event.altKey || event.ctrlKey || event.metaKey) {
        return;
    }

    const step = KEYS[event.key];
    if (step) {
        event.preventDefault();
        move(map, panBy(viewOf(map), step[0], step[1]));
    } else if (event.key === '+' || event.key === '=' || event.key === '-' || event.key === '_') {
        event.preventDefault();
        zoomAt(map, { x: map.width / 2, y: map.height / 2 }, event.key === '+' || event.key === '=' ? 1 : -1);
    }
}

// A marker reached by Tab while it is outside the view comes into it: the view centres on it.
function onFocusIn(map, event) {
    const target = event.target;
    if (!target?.matches?.('[data-omni-map-marker]')) {
        return;
    }

    const index = [...map.root.querySelectorAll('[data-omni-map-marker]')].indexOf(target);
    const place = map.placed[index];
    if (place && (place.x < 0 || place.y < 0 || place.x > map.width || place.y > map.height)) {
        const point = map.markers[index];
        move(map, { latitude: point[0], longitude: point[1], zoom: map.zoom });
    }
}

function onResize(map) {
    const width = map.root.clientWidth;
    const height = map.root.clientHeight;
    if (width === map.width && height === map.height) {
        return;
    }

    map.width = width;
    map.height = height;
    const fitting = map.pendingFit && width > 0 && height > 0;
    if (fitting) {
        frame(map);
    }

    render(map);
    if (fitting) {
        tellView(map);
    }
}

// ----- .NET entry points -------------------------------------------------------------------------------------------

// The wheel is not passive (it keeps the page from scrolling); the click is caught on its way down, before the handler of
// the marker it ends on.
const listenerOptions = type => (type === 'wheel' ? { passive: false } : type === 'click' ? { capture: true } : undefined);

/** Starts drawing the map in its element and following the reader's input; .NET then gives it its view and content by update. */
export function attach(root, dotnet) {
    const tiles = root?.querySelector('.omni-map__tiles');
    if (!tiles || maps.has(root)) {
        return;
    }

    const map = {
        root, dotnet, tiles, images: new Map(), template: null, minZoom: 0, maxZoom: 22, latitude: 0, longitude: 0, zoom: 0,
        lines: [], markers: [], placed: [], width: root.clientWidth, height: root.clientHeight, drag: null, wheel: 0,
        pendingFit: false, told: null, layers: [], markerDrag: null, pull: null, swallowClick: false
    };
    const handlers = {
        pointerdown: event => onPointerDown(map, event),
        pointermove: event => onPointerMove(map, event),
        pointerup: event => onPointerUp(map, event, false),
        pointercancel: event => onPointerUp(map, event, true),
        wheel: event => onWheel(map, event),
        dblclick: event => onDoubleClick(map, event),
        keydown: event => onKeyDown(map, event),
        focusin: event => onFocusIn(map, event),
        click: event => onClick(map, event)
    };
    for (const [type, handler] of Object.entries(handlers)) {
        root.addEventListener(type, handler, listenerOptions(type));
    }

    const observer = new ResizeObserver(() => onResize(map));
    observer.observe(root);
    map.stop = () => {
        for (const [type, handler] of Object.entries(handlers)) {
            root.removeEventListener(type, handler, listenerOptions(type));
        }

        observer.disconnect();
    };
    maps.set(root, map);
}

/**
 * Takes what .NET changed: the tile template and the zoom range (always), the lines (flat [latitude, longitude...] arrays)
 * and the markers ([latitude, longitude] pairs) when they changed, else null, the view [latitude, longitude, zoom] it asks
 * for, else null, whether to frame the content (now if the map has a size, else as soon as it has one), and the templates
 * and opacities of the visible layers when they changed, else null. Draws, and tells .NET the view when it differs from
 * the one asked (a zoom kept in range, a framing).
 */
export function update(root, template, minZoom, maxZoom, lines, markers, view, fit, layerTemplates = null, layerOpacities = null) {
    const map = root ? maps.get(root) : undefined;
    if (!map) {
        return;
    }

    map.template = template;
    map.minZoom = minZoom;
    map.maxZoom = maxZoom;
    if (lines) {
        map.lines = lines;
    }

    if (markers) {
        map.markers = markers;
    }

    if (layerTemplates) {
        syncLayers(map, layerTemplates, layerOpacities ?? []);
    }

    if (view) {
        setView(map, { latitude: view[0], longitude: view[1], zoom: view[2] });
        // .NET holds this view already: telling it back would be an echo.
        map.told = viewOf(map);
    } else {
        setView(map, viewOf(map));
    }

    if (fit) {
        map.pendingFit = true;
        if (map.width > 0 && map.height > 0) {
            frame(map);
        }
    }

    render(map);
    tellView(map);
}

/** Zooms by delta levels around the centre of the view (the + and - buttons). */
export function zoomBy(root, delta) {
    const map = root ? maps.get(root) : undefined;
    if (map) {
        zoomAt(map, { x: map.width / 2, y: map.height / 2 }, delta);
    }
}

/** Stops following the input and the size, and removes the tiles. */
export function detach(root) {
    const map = root ? maps.get(root) : undefined;
    if (!map) {
        return;
    }

    map.stop();
    removeTiles({ images: map.images });
    for (const layer of map.layers) {
        removeTiles(layer);
    }

    map.layers = [];
    maps.delete(root);
}
