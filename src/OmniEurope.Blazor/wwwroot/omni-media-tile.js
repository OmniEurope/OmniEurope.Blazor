// Video tile of OmniMediaTile.
//
// The application owns the MediaStream (a WebRTC peer, a screen share, a camera): .NET passes a reference to it and
// this module only sets it as the srcObject of the tile's <video>; it never stops, clones or adds a track. It also
// keeps the one thing CSS cannot: where the video picture really is inside the element. The <video> fills the stage
// and object-fit (contain or cover, data-omni-media-fit on the root) draws the picture inside it, so the picture is the
// element box minus the letterbox bands (contain) or larger than the box (cover). From the box and videoWidth x
// videoHeight (loadedmetadata, resize, a ResizeObserver on the video) this module computes that rectangle and writes it
// as the custom properties --omni-media-picture-left, -top, -width and -height on the picture element (the drawing
// overlay), through the CSSOM, the one path a strict style-src leaves open. Without a picture the properties are removed and the
// overlay has no size. The strokes of the overlay are 0..1 of that rectangle, so they mean the same on every tile size.
//
// Full screen is the tile root's, so the overlay and the chips go with the video; the state is told to .NET
// (OnFullscreenChanged) on every change, whoever caused it (the button, Escape, the browser). Export draws the current
// video frame at its native resolution, capped at 8192 on the longest side, then the strokes with the renderer the
// drawing pad uses (shared/ink-render.js). The pop-out window (popOut, below) shows the same stream in a window of its own.
import { unpack, paint, THEME_COLOR } from './shared/ink-render.js';
import { notify, whenCircuitBack } from './shared/notify.js';
import { MIN_ZOOM, ZOOM_STEP, clampZoom, panBy, wheelFactor, zoomAround, zoomedRect, zoomKey, zoomTransform } from './shared/media-zoom.js';

const MAX_SIDE = 8192;
// A stroke in the theme colour is black in an export: there is no theme in an image.
const EXPORT_THEME_COLOR = '#000000';
const PICTURE_PROPERTIES = ['left', 'top', 'width', 'height'].map(name => `--omni-media-picture-${name}`);
const tiles = new WeakMap();

/**
 * The rectangle the video picture occupies in a box of boxWidth x boxHeight, relative to the box, for a video of
 * mediaWidth x mediaHeight: fit "cover" fills the box and overflows it on one axis, anything else ("contain") keeps the
 * whole picture and leaves bands on one axis. Centred, as object-position is by default. Null when a size is not above zero.
 */
export function pictureRect(boxWidth, boxHeight, mediaWidth, mediaHeight, fit) {
    if (!(boxWidth > 0 && boxHeight > 0 && mediaWidth > 0 && mediaHeight > 0)) {
        return null;
    }

    const horizontal = boxWidth / mediaWidth;
    const vertical = boxHeight / mediaHeight;
    const scale = fit === 'cover' ? Math.max(horizontal, vertical) : Math.min(horizontal, vertical);
    const width = mediaWidth * scale;
    const height = mediaHeight * scale;
    return { left: (boxWidth - width) / 2, top: (boxHeight - height) / 2, width, height };
}

/** The export size of a frame of width x height: itself, or scaled down with its ratio so the longest side is MAX_SIDE. */
export function exportSize(width, height) {
    const longest = Math.max(width, height);
    if (longest <= MAX_SIDE) {
        return { width, height };
    }

    const scale = MAX_SIDE / longest;
    return { width: Math.max(1, Math.round(width * scale)), height: Math.max(1, Math.round(height * scale)) };
}

const hundredth = value => Math.round(value * 100) / 100;

function layout(tile) {
    applyZoom(tile);
    const picture = tile.root.querySelector('[data-omni-media-picture]');
    if (!picture) {
        return;
    }

    // The stage, never the video: a zoomed video is transformed, and its client rectangle with it.
    const rect = tile.surface.base(tile.surface.box());
    const values = rect ? [rect.left, rect.top, rect.width, rect.height] : null;
    PICTURE_PROPERTIES.forEach((name, index) => {
        if (values) {
            picture.style.setProperty(name, `${hundredth(values[index])}px`);
        } else {
            picture.style.removeProperty(name);
        }
    });
}

// Tells .NET through the shared notify: no call while the connection is lost, a refusal reported, never thrown.
function tell(tile, method, ...values) {
    notify(tile.dotnet, method, ...values);
}

// Tells .NET the pop-out window is closed. A full-screen change is told again by the next one, but nothing follows a
// window the user closed: lost while the connection is down, .NET would keep it open forever. So the close waits for
// the connection to come back, once (detach and a new window stop the waiting).
function tellPopOutClosed(tile) {
    tile.stopWaiting?.();
    tile.stopWaiting = null;
    if (notify(tile.dotnet, 'OnPopOutChanged', false)) {
        return;
    }

    let back = false;
    const stop = whenCircuitBack(() => {
        back = true;
        tile.stopWaiting = null;
        tellPopOutClosed(tile);
    });
    if (!back) {
        tile.stopWaiting = stop;
    }
}

// Playing may be refused (a sound that was not asked for by a gesture): the next press or key retries, once.
function play(tile) {
    tile.release?.();
    const attempt = tile.video.play();
    attempt?.catch?.(error => {
        if (error?.name !== 'NotAllowedError') {
            // Aborted by a newer source (AbortError) or a stream without playable track: nothing to retry.
            console.debug('[OmniEurope] the tile video did not start playing:', error);
            return;
        }

        const retry = () => {
            tile.release?.();
            tile.video.play()?.catch?.(retryError => {
                console.debug('[OmniEurope] the tile video still did not start playing after a press or a key:', retryError);
            });
        };
        document.addEventListener('pointerdown', retry);
        document.addEventListener('keydown', retry);
        tile.release = () => {
            document.removeEventListener('pointerdown', retry);
            document.removeEventListener('keydown', retry);
            tile.release = null;
        };
    });
}

/** Starts following the video, its box and the full-screen state of the tile root. */
export function attach(root, dotnet) {
    const video = root?.querySelector('video');
    if (!video || tiles.has(root)) {
        return;
    }

    const tile = {
        root, video, dotnet, stage: root.querySelector('[data-omni-media-stage]'), fullscreen: false, release: null, popup: null,
        popOutName: null, title: '', stopWaiting: null, zoom: { enabled: false, level: MIN_ZOOM, max: MIN_ZOOM, cx: 0.5, cy: 0.5 }, zoomShown: null
    };
    tile.surface = tileSurface(tile);
    const unbindZoom = tile.stage ? bindZoom(tile, tile.surface) : null;
    const relayout = () => layout(tile);
    const onFullscreen = () => {
        const now = document.fullscreenElement === root;
        if (now !== tile.fullscreen) {
            tile.fullscreen = now;
            tell(tile, 'OnFullscreenChanged', now);
        }
    };

    video.addEventListener('loadedmetadata', relayout);
    video.addEventListener('resize', relayout);
    video.addEventListener('emptied', relayout);
    document.addEventListener('fullscreenchange', onFullscreen);
    const observer = new ResizeObserver(relayout);
    observer.observe(video);
    tile.stop = () => {
        video.removeEventListener('loadedmetadata', relayout);
        video.removeEventListener('resize', relayout);
        video.removeEventListener('emptied', relayout);
        document.removeEventListener('fullscreenchange', onFullscreen);
        observer.disconnect();
        tile.release?.();
        unbindZoom?.();
        clearTimeout(tile.zoomShown);
    };
    tiles.set(root, tile);
}

/** Stops following and lets go of the stream: srcObject is cleared, the tracks are left running (they are the application's). */
export function detach(root) {
    const tile = root ? tiles.get(root) : undefined;
    if (!tile) {
        return;
    }

    shutPopOut(tile, false);
    tile.stopWaiting?.();
    tile.stopWaiting = null;
    tile.stop();
    tile.video.srcObject = null;
    tiles.delete(root);
}

/** Shows the stream (a MediaStream the application made), or no stream when it is null. */
export function setStream(root, stream) {
    const tile = root ? tiles.get(root) : undefined;
    if (!tile) {
        return;
    }

    tile.video.srcObject = stream ?? null;
    if (stream) {
        play(tile);
        if (tile.popup) {
            tile.popup.video.srcObject = stream;
        }
    } else {
        // Nothing left to show: the window closes; .NET closes its state itself, as it gave the null stream.
        shutPopOut(tile, false);
    }

    layout(tile);
}

/** The sound of the video: muted, or not. */
export function setMuted(root, muted) {
    const tile = root ? tiles.get(root) : undefined;
    if (tile) {
        tile.video.muted = muted;
    }
}

/** Places the drawing overlay again: the fit or the overlay itself changed. */
export function refresh(root) {
    const tile = root ? tiles.get(root) : undefined;
    if (tile) {
        layout(tile);
    }
}

/**
 * Enters or leaves full screen for the tile root. A refusal (no user gesture, no support) is not an error here: the
 * result says whether the tile is full screen afterwards, and the change event keeps .NET informed.
 */
export async function toggleFullscreen(root) {
    try {
        if (document.fullscreenElement === root) {
            await document.exitFullscreen();
        } else if (root?.requestFullscreen) {
            await root.requestFullscreen();
        }
    } catch (error) {
        // Refused by the browser: reported by the returned state.
        console.debug('[OmniEurope] fullscreen change refused, the returned state reports it:', error);
    }

    return document.fullscreenElement === root;
}

/**
 * The current video frame at its native size, the strokes over it, as the bytes of a PNG. Null when there is no
 * frame to draw yet (no stream, or no picture decoded).
 */
export async function exportPng(root, colors, widths, points) {
    const video = root ? tiles.get(root)?.video : undefined;
    if (!video || !video.srcObject || video.readyState < 2 || !(video.videoWidth > 0 && video.videoHeight > 0)) {
        return null;
    }

    const { width, height } = exportSize(video.videoWidth, video.videoHeight);
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const context = canvas.getContext('2d');
    context.drawImage(video, 0, 0, width, height);
    paint(context, unpack(colors, widths, points), width, height, color => (color === THEME_COLOR ? EXPORT_THEME_COLOR : color));
    const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
    if (!blob) {
        throw new Error('The browser could not encode the video frame as a PNG image.');
    }

    return new Uint8Array(await blob.arrayBuffer());
}

// ----- Zoom and pan --------------------------------------------------------------------------------------------------
//
// With zoom on (setZoom), the picture can be shown up to `max` times larger and dragged, without ever leaving an empty
// edge (shared/media-zoom.js). The video and the drawing overlay move together: the same transform (the custom
// properties --omni-media-zoom-x, -y and -scale on the stage, read by the style sheet) applies to both, with its origin
// at the top left of the stage, so a stroke stays on the same point of the picture and its coordinates (0 to 1 of the
// picture) do not change; an export draws the native frame and never depends on the zoom. Ctrl + wheel (and a trackpad
// pinch, which the browser reports as one) zooms around the pointer; '+', '-' and '0' zoom in, out and back to 100 %
// when the focus is in the tile, or on the main item of an OmniMediaStage holding it; a drag pans the zoomed picture
// (the middle button over an editable drawing, whose drag draws), and two touches pinch and pan. Every level change made
// here is told to .NET (OnZoomChanged); the level is shown briefly (data-omni-media-zoom-shown on the root). The pop-out
// window shows the same part of the picture, and takes the same commands.

const ZOOM_PROPERTIES = ['x', 'y', 'scale'].map(name => `--omni-media-zoom-${name}`);
const ZOOM_SHOWN_MS = 1200;
const NOT_A_DRAG = 'button, a, input, select, textarea, [role="toolbar"]';
const EDITABLE_DRAWING = '[data-omni-media-picture]:not(.omni-media-tile__picture--readonly)';
const TYPING = 'input, textarea, select, [contenteditable="true"]';

// The picture at 100 % and the box of a surface (the tile's stage or the pop-out window), and where the zoom shows it.
function viewIn(tile, surface) {
    const box = surface.box();
    const base = surface.base(box);
    const { level, cx, cy } = tile.zoom;
    return { box, base, view: base ? zoomedRect(base, box.width, box.height, level, cx, cy) : null };
}

function transformText({ x, y, scale }) {
    return `translate(${hundredth(x)}px, ${hundredth(y)}px) scale(${scale})`;
}

// Moves the video and the overlay of the tile, and the video of the pop-out window, to the current zoom and centre.
function applyZoom(tile) {
    const { zoom, stage } = tile;
    const zoomed = zoom.enabled && zoom.level > MIN_ZOOM;
    if (!zoomed) {
        zoom.cx = 0.5;
        zoom.cy = 0.5;
    }

    const { base, view } = zoomed ? viewIn(tile, tile.surface) : { base: null, view: null };
    if (view) {
        zoom.cx = view.cx;
        zoom.cy = view.cy;
        const transform = zoomTransform(base, view, zoom.level);
        stage?.style.setProperty(ZOOM_PROPERTIES[0], `${hundredth(transform.x)}px`);
        stage?.style.setProperty(ZOOM_PROPERTIES[1], `${hundredth(transform.y)}px`);
        stage?.style.setProperty(ZOOM_PROPERTIES[2], String(transform.scale));
        tile.root.dataset.omniMediaZoomed = '';
    } else {
        ZOOM_PROPERTIES.forEach(name => stage?.style.removeProperty(name));
        delete tile.root.dataset.omniMediaZoomed;
    }

    applyPopOutZoom(tile);
}

function applyPopOutZoom(tile) {
    const popup = tile.popup;
    if (!popup) {
        return;
    }

    const { base, view } = tile.zoom.enabled && tile.zoom.level > MIN_ZOOM ? viewIn(tile, popup.surface) : { base: null, view: null };
    if (view) {
        popup.video.style.setProperty('transform-origin', '0 0');
        popup.video.style.setProperty('transform', transformText(zoomTransform(base, view, tile.zoom.level)));
    } else {
        popup.video.style.removeProperty('transform');
        popup.video.style.removeProperty('transform-origin');
    }
}

function showLevel(tile) {
    clearTimeout(tile.zoomShown);
    tile.root.dataset.omniMediaZoomShown = '';
    tile.zoomShown = setTimeout(() => {
        tile.zoomShown = null;
        delete tile.root.dataset.omniMediaZoomShown;
    }, ZOOM_SHOWN_MS);
}

// Zooms to `level` (kept within the bounds), around `point` of the surface when given, else around the centre shown;
// tells .NET. False when the level does not change.
function zoomTo(tile, surface, level, point) {
    const next = clampZoom(level, tile.zoom.max);
    if (!tile.zoom.enabled || next === tile.zoom.level) {
        return false;
    }

    const { box, base, view } = viewIn(tile, surface);
    if (point && base && view) {
        const centre = zoomAround(base, box.width, box.height, view, next, point.x, point.y);
        tile.zoom.cx = centre.cx;
        tile.zoom.cy = centre.cy;
    }

    tile.zoom.level = next;
    applyZoom(tile);
    showLevel(tile);
    tell(tile, 'OnZoomChanged', next);
    return true;
}

function panTo(tile, surface, dx, dy) {
    const { view } = viewIn(tile, surface);
    if (!view || tile.zoom.level <= MIN_ZOOM || (dx === 0 && dy === 0)) {
        return;
    }

    const centre = panBy(view, dx, dy);
    tile.zoom.cx = centre.cx;
    tile.zoom.cy = centre.cy;
    applyZoom(tile);
}

function stepZoom(tile, surface, command) {
    const level = command === 'in' ? tile.zoom.level * ZOOM_STEP : command === 'out' ? tile.zoom.level / ZOOM_STEP : MIN_ZOOM;
    zoomTo(tile, surface, level);
}

// The centre and the spread of the pointers down on a surface.
function gesture(pointers) {
    const points = [...pointers.values()];
    const x = points.reduce((sum, point) => sum + point.x, 0) / points.length;
    const y = points.reduce((sum, point) => sum + point.y, 0) / points.length;
    const distance = points.length >= 2 ? Math.hypot(points[0].x - points[1].x, points[0].y - points[1].y) : 0;
    return { x, y, distance };
}

/**
 * Listens to the zoom commands on a surface: `surface.element` takes the wheel and the pointers, `surface.keys` the
 * keys; `surface.ownsKey(event)` and `surface.grabs(event)` say whether a key or a press is the surface's. Returns the
 * function that stops listening.
 */
function bindZoom(tile, surface) {
    const { element, keys } = surface;
    const pointers = new Map();
    let last = null;
    const local = event => {
        const box = surface.box();
        return { x: event.clientX - (box.left ?? 0), y: event.clientY - (box.top ?? 0) };
    };
    const onWheel = event => {
        if (!tile.zoom.enabled || !event.ctrlKey) {
            return;
        }

        event.preventDefault();
        zoomTo(tile, surface, tile.zoom.level * wheelFactor(event.deltaY, event.deltaMode, surface.box().height), local(event));
    };
    const onKey = event => {
        const command = tile.zoom.enabled ? zoomKey(event) : null;
        if (!command || !surface.ownsKey(event)) {
            return;
        }

        event.preventDefault();
        stepZoom(tile, surface, command);
    };
    const onDown = event => {
        if (!tile.zoom.enabled || !surface.grabs(event) || (pointers.size === 0 && tile.zoom.level <= MIN_ZOOM)) {
            return;
        }

        pointers.set(event.pointerId, local(event));
        element.setPointerCapture?.(event.pointerId);
        last = gesture(pointers);
    };
    const onMove = event => {
        if (!pointers.has(event.pointerId)) {
            return;
        }

        pointers.set(event.pointerId, local(event));
        const now = gesture(pointers);
        if (now.distance > 0 && last.distance > 0) {
            zoomTo(tile, surface, tile.zoom.level * (now.distance / last.distance), now);
        }

        panTo(tile, surface, now.x - last.x, now.y - last.y);
        last = now;
    };
    const onUp = event => {
        if (pointers.delete(event.pointerId)) {
            last = pointers.size > 0 ? gesture(pointers) : null;
        }
    };
    const wheelOptions = { passive: false };
    element.addEventListener('wheel', onWheel, wheelOptions);
    element.addEventListener('pointerdown', onDown);
    element.addEventListener('pointermove', onMove);
    element.addEventListener('pointerup', onUp);
    element.addEventListener('pointercancel', onUp);
    keys.addEventListener('keydown', onKey);
    return () => {
        element.removeEventListener('wheel', onWheel, wheelOptions);
        element.removeEventListener('pointerdown', onDown);
        element.removeEventListener('pointermove', onMove);
        element.removeEventListener('pointerup', onUp);
        element.removeEventListener('pointercancel', onUp);
        keys.removeEventListener('keydown', onKey);
        pointers.clear();
    };
}

// A press the tile pans with: the primary button or a touch on the picture, or the middle button even over an editable
// drawing (whose own drag draws); never on a button, a field or a toolbar.
function tileGrabs(event) {
    const target = event.target;
    if (event.pointerType === 'mouse' && event.button !== 0 && event.button !== 1) {
        return false;
    }

    if (target?.closest?.(NOT_A_DRAG)) {
        return false;
    }

    return event.button === 1 || !target?.closest?.(EDITABLE_DRAWING);
}

// A key for the tile: the focus is in it (but not in a field), or on the main item of an OmniMediaStage that holds it.
function tileOwnsKey(root, event) {
    const target = event.target;
    if (!target || target.closest?.(TYPING)) {
        return false;
    }

    return root.contains(target) || (target.classList?.contains('omni-media-stage__item--main') && target.contains(root));
}

function tileSurface(tile) {
    const measured = tile.stage ?? tile.video;
    return {
        element: tile.stage,
        keys: document,
        box: () => measured.getBoundingClientRect(),
        base: box => (tile.video.srcObject
            ? pictureRect(box.width, box.height, tile.video.videoWidth, tile.video.videoHeight, tile.root.dataset.omniMediaFit)
            : null),
        grabs: tileGrabs,
        ownsKey: event => tileOwnsKey(tile.root, event)
    };
}

function popOutSurface(tile, win, video) {
    return {
        element: video,
        keys: win.document,
        box: () => ({ left: 0, top: 0, width: win.innerWidth, height: win.innerHeight }),
        base: box => pictureRect(box.width, box.height, tile.video.videoWidth, tile.video.videoHeight, 'contain'),
        grabs: event => event.pointerType !== 'mouse' || event.button === 0 || event.button === 1,
        ownsKey: () => true
    };
}

/**
 * Turns the zoom on or off and sets its level (kept between 1 and `max`) and its upper bound, as .NET holds them; a level
 * given here is not told back. Off, the picture is back to 100 % and the commands do nothing.
 */
export function setZoom(root, enabled, level, max) {
    const tile = root ? tiles.get(root) : undefined;
    if (!tile) {
        return;
    }

    const next = enabled ? clampZoom(level, max) : MIN_ZOOM;
    const changed = next !== tile.zoom.level;
    tile.zoom.enabled = Boolean(enabled);
    tile.zoom.max = max;
    tile.zoom.level = next;
    applyZoom(tile);
    if (changed && tile.zoom.enabled) {
        showLevel(tile);
    }
}

// ----- Pop-out window ------------------------------------------------------------------------------------------------
//
// The tile can show its stream in a window of its own (a second screen) while the page stays open. The window is a
// blank popup of the same origin, built here by DOM calls (no markup, no inline script, styles through the CSSOM): one
// <video> whose srcObject is the very MediaStream of the tile, no clone and no new connection, always muted (the sound
// stays with the tile: two players of one stream would echo). It closes with the stream (null), the tile (detach), the
// page (pagehide) or .NET (closePopOut); a window the user closes is told to .NET (OnPopOutChanged false, once the
// connection is back when it is lost), seen by its pagehide and, should that never come, by a check of `closed` every
// second, or by popOut itself when the browser then refuses a new window.

const POPOUT_WIDTH = 960;
const POPOUT_SCREEN_SHARE = 0.9;
const POPOUT_CHECK_MS = 1000;
let popOutSequence = 0;

/**
 * The inner size of the pop-out window for a video of videoWidth x videoHeight (16:9 when its size is not known yet):
 * POPOUT_WIDTH wide, at most nine tenths of the screen on each side, with the ratio of the video.
 */
export function popOutSize(videoWidth, videoHeight, screenWidth, screenHeight) {
    const ratio = videoWidth > 0 && videoHeight > 0 ? videoWidth / videoHeight : 16 / 9;
    let width = screenWidth > 0 ? Math.min(POPOUT_WIDTH, screenWidth * POPOUT_SCREEN_SHARE) : POPOUT_WIDTH;
    let height = width / ratio;
    const highest = screenHeight > 0 ? screenHeight * POPOUT_SCREEN_SHARE : Number.POSITIVE_INFINITY;
    if (height > highest) {
        height = highest;
        width = height * ratio;
    }

    return { width: Math.max(1, Math.round(width)), height: Math.max(1, Math.round(height)) };
}

function copyAttribute(name, from, to) {
    const value = from?.getAttribute?.(name);
    if (value) {
        to.setAttribute(name, value);
    } else {
        to.removeAttribute(name);
    }
}

// Closes the window of the tile, if any: listeners removed, the video lets go of the stream (its tracks keep running,
// they are the application's), the window closed. `toldToDotNet` tells .NET, for a close it did not ask for.
function shutPopOut(tile, toldToDotNet) {
    const popup = tile.popup;
    if (!popup) {
        return;
    }

    tile.popup = null;
    popup.stop();
    popup.video.srcObject = null;
    if (!popup.window.closed) {
        popup.window.close();
    }

    if (toldToDotNet) {
        tellPopOutClosed(tile);
    }
}

function setPopOutTitle(tile) {
    const popup = tile.popup;
    if (popup) {
        popup.window.document.title = tile.title;
        popup.video.setAttribute('aria-label', tile.title);
    }
}

function fillPopOut(tile, win) {
    const page = win.document;
    copyAttribute('lang', document.documentElement, page.documentElement);
    copyAttribute('dir', document.documentElement, page.documentElement);
    const body = page.body ?? page.documentElement.appendChild(page.createElement('body'));
    body.style.setProperty('margin', '0');
    body.style.setProperty('background', '#000');
    body.style.setProperty('overflow', 'hidden');
    const video = page.createElement('video');
    video.autoplay = true;
    video.playsInline = true;
    video.muted = true;
    video.setAttribute('muted', '');
    for (const [name, value] of [['width', '100vw'], ['height', '100vh'], ['object-fit', 'contain'], ['display', 'block'], ['touch-action', 'none']]) {
        video.style.setProperty(name, value);
    }

    video.srcObject = tile.video.srcObject;
    body.replaceChildren(video);
    return video;
}

/**
 * Opens the pop-out window of the tile, or brings the open one to the front, titled `title`. True when a window is open
 * afterwards, false when the browser refused to open one (a popup blocker), null when the tile shows no stream (not
 * attached, or the stream not given yet): there is nothing to show.
 */
export function popOut(root, title) {
    const tile = root ? tiles.get(root) : undefined;
    if (!tile || !tile.video.srcObject) {
        return null;
    }

    tile.title = title;
    if (tile.popup && !tile.popup.window.closed) {
        setPopOutTitle(tile);
        tile.popup.window.focus();
        return true;
    }

    // A known window here is one the user closed and the check has not seen yet (it runs every POPOUT_CHECK_MS).
    const closedByUser = tile.popup !== null;
    shutPopOut(tile, false);
    tile.popOutName ??= `omni-media-tile-${++popOutSequence}-${Math.random().toString(36).slice(2, 10)}`;
    const { width, height } = popOutSize(tile.video.videoWidth, tile.video.videoHeight, window.screen?.availWidth, window.screen?.availHeight);
    const win = window.open('', tile.popOutName, `popup,width=${width},height=${height}`);
    if (!win) {
        // No window is open any more: .NET, which still counts the closed one as open, learns it is gone.
        if (closedByUser) {
            tellPopOutClosed(tile);
        }

        return false;
    }

    // A close still waiting for the connection is stale once a new window is open.
    tile.stopWaiting?.();
    tile.stopWaiting = null;

    const video = fillPopOut(tile, win);
    const surface = popOutSurface(tile, win, video);
    const unbindZoom = bindZoom(tile, surface);
    const onResize = () => applyPopOutZoom(tile);
    win.addEventListener('resize', onResize);
    const onClosed = () => shutPopOut(tile, true);
    const onPageHide = () => shutPopOut(tile, false);
    const check = setInterval(() => {
        if (win.closed) {
            onClosed();
        }
    }, POPOUT_CHECK_MS);
    win.addEventListener('pagehide', onClosed);
    window.addEventListener('pagehide', onPageHide);
    tile.popup = {
        window: win,
        video,
        surface,
        stop: () => {
            clearInterval(check);
            unbindZoom();
            win.removeEventListener('resize', onResize);
            win.removeEventListener('pagehide', onClosed);
            window.removeEventListener('pagehide', onPageHide);
        }
    };
    setPopOutTitle(tile);
    applyPopOutZoom(tile);
    video.play()?.catch?.(error => {
        console.debug('[OmniEurope] the pop-out video did not start playing, the window shows it once the browser allows:', error);
    });
    win.focus();
    return true;
}

/** Closes the pop-out window of the tile, if one is open; .NET asked for it, so nothing is told back. */
export function closePopOut(root) {
    const tile = root ? tiles.get(root) : undefined;
    if (tile) {
        shutPopOut(tile, false);
    }
}

/** The title of the pop-out window (the tile's name), kept for the next window when none is open. */
export function retitlePopOut(root, title) {
    const tile = root ? tiles.get(root) : undefined;
    if (tile) {
        tile.title = title;
        setPopOutTitle(tile);
    }
}
