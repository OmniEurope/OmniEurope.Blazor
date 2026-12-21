// The pure geometry of LyraMap: Web Mercator (EPSG:3857) in 256-pixel tiles, the framing of points, and the drawing of a
// line in pixels of a view (its path, the place nearest to a pointer, its middle). No DOM, no state: lyra-map.js draws
// with it and re-exports it for its tests.

export const TILE = 256;
export const MAX_LATITUDE = 85.0511287798066;
const POINT_ZOOM = 16;

/** A length rounded to a tenth of a pixel, as written in a path. */
export const tenth = value => Math.round(value * 10) / 10;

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

// ----- Lines -------------------------------------------------------------------------------------------------------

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
 * The middle of a line through [latitude, longitude...] in pixels of a view at that origin: the point at half of its length
 * measured along its stretches (not the mean of its points, which can lie off the line), or null for a line without a point.
 */
export function midpointOf(flat, zoom, origin) {
    const points = [];
    for (let index = 0; index + 1 < flat.length; index += 2) {
        const pixel = project(flat[index], flat[index + 1], zoom);
        points.push({ x: pixel.x - origin.x, y: pixel.y - origin.y });
    }

    if (points.length === 0) {
        return null;
    }

    let total = 0;
    for (let index = 1; index < points.length; index++) {
        total += Math.hypot(points[index].x - points[index - 1].x, points[index].y - points[index - 1].y);
    }

    let remaining = total / 2;
    for (let index = 1; index < points.length; index++) {
        const a = points[index - 1];
        const b = points[index];
        const length = Math.hypot(b.x - a.x, b.y - a.y);
        if (remaining <= length && length > 0) {
            const t = remaining / length;
            return { x: a.x + t * (b.x - a.x), y: a.y + t * (b.y - a.y) };
        }

        remaining -= length;
    }

    return points[0];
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
