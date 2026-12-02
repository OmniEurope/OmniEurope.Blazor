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
    const picture = tile.root.querySelector('[data-omni-media-picture]');
    if (!picture) {
        return;
    }

    const box = tile.video.getBoundingClientRect();
    const rect = tile.video.srcObject
        ? pictureRect(box.width, box.height, tile.video.videoWidth, tile.video.videoHeight, tile.root.dataset.omniMediaFit)
        : null;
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

    const tile = { root, video, dotnet, fullscreen: false, release: null, popup: null, popOutName: null, title: '', stopWaiting: null };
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
    for (const [name, value] of [['width', '100vw'], ['height', '100vh'], ['object-fit', 'contain'], ['display', 'block']]) {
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
        stop: () => {
            clearInterval(check);
            win.removeEventListener('pagehide', onClosed);
            window.removeEventListener('pagehide', onPageHide);
        }
    };
    setPopOutTitle(tile);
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
