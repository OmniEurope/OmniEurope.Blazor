// Zoom and pan of a video picture (OmniMediaTile and its pop-out window), as pure geometry.
//
// The picture at 100 % is the rectangle `base` the video draws in its box (object-fit contain or cover, see
// pictureRect in omni-media-tile.js). At a zoom level above 1 the picture is `level` times larger and the point of the
// picture shown at the centre of the box is (cx, cy), 0 to 1 of the picture. The view never leaves an empty edge: on an
// axis where the zoomed picture is larger than the box it covers the box (the centre is pulled back), on an axis where
// it is smaller it is centred, as at 100 %. The state is relative to the picture, so two views of the same stream of
// different sizes (the tile and its window) show the same part of it.

export const MIN_ZOOM = 1;
/** One step of the buttons and the keys: a quarter more, or a quarter less. */
export const ZOOM_STEP = 1.25;
// How much one pixel of wheel travel zooms: a notch of 100 pixels is about 16 %.
const WHEEL_RATE = 0.0015;
const LINE_HEIGHT = 16;

/** The level kept between MIN_ZOOM and `max` (at least MIN_ZOOM), to the hundredth; MIN_ZOOM for a level that is not a number. */
export function clampZoom(level, max) {
    if (!Number.isFinite(level)) {
        return MIN_ZOOM;
    }

    const top = Number.isFinite(max) && max > MIN_ZOOM ? max : MIN_ZOOM;
    return Math.round(Math.min(top, Math.max(MIN_ZOOM, level)) * 100) / 100;
}

// Where an axis of `size` goes in a box of `box`, centred on `centre` of it: covering the box when larger, centred when smaller.
function place(box, size, centre) {
    return size >= box ? Math.min(0, Math.max(box - size, box / 2 - centre * size)) : (box - size) / 2;
}

/**
 * The rectangle of the picture at `level`, in a box of boxWidth x boxHeight, for the picture `base` at 100 % and the
 * wished centre (cx, cy): { left, top, width, height } relative to the box, and the centre it really shows once kept
 * inside the picture.
 */
export function zoomedRect(base, boxWidth, boxHeight, level, cx, cy) {
    const width = base.width * level;
    const height = base.height * level;
    const left = place(boxWidth, width, cx);
    const top = place(boxHeight, height, cy);
    return { left, top, width, height, cx: (boxWidth / 2 - left) / width, cy: (boxHeight / 2 - top) / height };
}

/**
 * The CSS transform (origin at the top left of the box) that moves the picture drawn at `base` to `rect`: a scale by
 * `level`, then a translation in pixels.
 */
export function zoomTransform(base, rect, level) {
    return { x: rect.left - base.left * level, y: rect.top - base.top * level, scale: level };
}

/**
 * The centre after zooming from the view `from` (a zoomedRect) to `level`, keeping the picture point under (x, y) of the
 * box where it is: the point under the pointer stays under it.
 */
export function zoomAround(base, boxWidth, boxHeight, from, level, x, y) {
    const u = (x - from.left) / from.width;
    const v = (y - from.top) / from.height;
    const width = base.width * level;
    const height = base.height * level;
    return { cx: (boxWidth / 2 - (x - u * width)) / width, cy: (boxHeight / 2 - (y - v * height)) / height };
}

/** The centre after the picture shown as `from` (a zoomedRect) was dragged by (dx, dy) pixels. */
export function panBy(from, dx, dy) {
    return { cx: from.cx - dx / from.width, cy: from.cy - dy / from.height };
}

/** The factor a wheel event zooms by: above 1 towards the user (up), below 1 away; the mode of deltaY (pixels, lines, pages) is taken into account. */
export function wheelFactor(deltaY, deltaMode, pageHeight) {
    const pixels = deltaMode === 1 ? deltaY * LINE_HEIGHT : deltaMode === 2 ? deltaY * (pageHeight > 0 ? pageHeight : 800) : deltaY;
    return Math.exp(-pixels * WHEEL_RATE);
}

/** The zoom command of a key, or null: '+' (and '=', its key without Shift) zooms in, '-' out, '0' back to 100 %. */
export function zoomKey(event) {
    if (event.ctrlKey || event.metaKey || event.altKey) {
        return null;
    }

    switch (event.key) {
        case '+':
        case '=':
        case 'Add':
            return 'in';
        case '-':
        case '_':
        case 'Subtract':
            return 'out';
        case '0':
            return 'reset';
        default:
            return null;
    }
}
