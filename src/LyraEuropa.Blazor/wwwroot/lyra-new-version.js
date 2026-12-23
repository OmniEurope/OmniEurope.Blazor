// LyraNewVersionBanner: tells a running tab that a newer build of its application is deployed, and reloads it on the
// new build at once when the reader asks.
//
// Detection. watch() reads the version endpoint at once (the component calls it on its first interactive render), then
// every interval while the tab is visible, and again, without waiting for the next tick, when the reader comes back to
// the tab (it becomes visible, the window gets the focus, or the browser shows it again from its back-forward cache),
// when it comes back online, or when the browser finds a new service worker (a new worker is a new deployment). Every
// read asks the network (cache 'no-store'), so neither the HTTP cache nor a service worker that honours the cache
// mode answers it with an old copy. The first read whose version differs from the one the tab started with is
// reported to .NET once (OnNewVersion); the watch then stops reading and asks the browser to look for the new worker
// (registration.update()), so it is usually installed and waiting by the time the button is pressed. A failed read
// (offline, a file being replaced, a body that is not what was expected) is not a new version: the next one tries
// again; a request that fails is logged at the debug level only.
//
// Reload. A plain reload is not enough under a service worker: the worker of the running build answers the
// navigation from its cache while the worker of the new build waits, so the tab would come back on the old build. And
// asking the new worker to take over first (skipWaiting, then a reload on controllerchange) is slow: a navigation
// reaching a worker that is activating waits for the activation to end, about a second measured in Chromium. So
// reload() asks the worker in control to answer the next navigation of this window, then the requests of the page
// it creates, from the network (lyra-new-version-worker.js, which the application's worker imports), and reloads as
// soon as it answers: the page leaves a few tens of milliseconds after the click, on the build the server holds now,
// while the new worker finishes installing behind it and takes over at the next start. Without a worker, the page
// simply reloads. The button's reload first dispatches the public event RELOAD_EVENT on window (see reload()), the
// supported hook for a script of the application that must know a reload is coming.
import { UNSAVED_INPUT_EVENT } from './shared/unsaved-input.js';

export { UNSAVED_INPUT_EVENT };

const watches = new Map();

// Read when the tab returns to the foreground or online: a check that ran this recently is not repeated.
const RECHECK_SPACING_MS = 5000;

const serviceWorkers = () => (typeof navigator !== 'undefined' && navigator.serviceWorker) || null;

// The version in the body: the property at the dotted path (App.Version) of a JSON object, or the whole body (a JSON
// string or plain text) when no path is given. Anything else is no version.
export function readVersion(body, property) {
    const text = typeof body === 'string' ? body.trim() : '';
    if (!text) {
        return null;
    }

    let value;
    try {
        value = JSON.parse(text);
    } catch {
        return property ? null : text;
    }

    if (property) {
        for (const segment of property.split('.')) {
            value = value !== null && typeof value === 'object' && !Array.isArray(value) ? value[segment] : undefined;
        }
    }

    if (typeof value === 'number') {
        value = String(value);
    }

    return typeof value === 'string' && value.trim() ? value.trim() : null;
}

// The release a version names: trimmed, without its build metadata (+abc123), in lower case; as
// LyraReleaseInfo.SameVersion compares them on the .NET side.
function releaseOf(version) {
    const text = typeof version === 'string' ? version.trim() : '';
    const plus = text.indexOf('+');
    return (plus < 0 ? text : text.slice(0, plus)).toLowerCase();
}

/** Whether two versions name the same release, build metadata and case ignored; false when either is blank. */
export function sameVersion(left, right) {
    const release = releaseOf(left);
    return release !== '' && release === releaseOf(right);
}

async function readDeployed(watch) {
    const response = await fetch(watch.url, { cache: 'no-store', credentials: 'same-origin' });
    if (!response.ok) {
        return null;
    }

    return readVersion(await response.text(), watch.property);
}

async function check(watch) {
    if (watch.found || watch.stopped || watch.reading) {
        return;
    }

    watch.reading = true;
    watch.lastCheck = Date.now();
    // Offline, a file being replaced: not known, so not a new version; the next read tries again.
    const deployed = await readDeployed(watch).catch(error => {
        console.debug('[lyra-new-version] version not read:', error);
        return null;
    });
    watch.reading = false;
    if (deployed === null || sameVersion(deployed, watch.current) || watch.found || watch.stopped) {
        return;
    }

    watch.found = true;
    unhook(watch);
    lookForNewWorker();
    // A page going away cannot be told any more: its watch ends there.
    await watch.bridge.invokeMethodAsync('OnNewVersion', deployed).catch(() => {
        watch.stopped = true;
    });
}

// The reload still works without it: it then looks for the worker itself.
function lookForNewWorker() {
    const workers = serviceWorkers();
    if (!workers?.controller) {
        return null;
    }

    return workers.getRegistration()
        .then(registration => registration?.update())
        .catch(error => console.debug('[lyra-new-version] no update check:', error));
}

function unhook(watch) {
    clearInterval(watch.timer);
    document.removeEventListener('visibilitychange', watch.onReturn);
    window.removeEventListener('online', watch.onReturn);
    window.removeEventListener('focus', watch.onReturn);
    window.removeEventListener('pageshow', watch.onShow);
    watch.registration?.removeEventListener('updatefound', watch.onWorker);
}

/**
 * Starts watching the version endpoint for the component identified by id: a first read now (the page's load or
 * reload), then one every intervalMs while the tab is visible, and one when the reader returns to the tab (visible
 * again, focused, shown again from the back-forward cache), when it is online again, or when a new service worker is
 * found.
 */
export function watch(id, bridge, url, property, current, intervalMs) {
    stop(id);
    const state = {
        bridge,
        url,
        property: property || null,
        current: (current ?? '').trim(),
        found: false,
        stopped: false,
        reading: false,
        lastCheck: 0,
        registration: null
    };
    state.onReturn = () => {
        if (document.visibilityState !== 'hidden' && Date.now() - state.lastCheck >= RECHECK_SPACING_MS) {
            void check(state);
        }
    };
    // A page the browser shows again from its back-forward cache (back, forward, or the link followed again) kept the
    // state it had when it was left, possibly long ago: it reads at once, whatever the spacing.
    state.onShow = event => {
        if (event?.persisted) {
            void check(state);
        } else {
            state.onReturn();
        }
    };
    state.onWorker = () => void check(state);
    state.timer = setInterval(() => {
        if (document.visibilityState !== 'hidden') {
            void check(state);
        }
    }, intervalMs);
    document.addEventListener('visibilitychange', state.onReturn);
    window.addEventListener('online', state.onReturn);
    window.addEventListener('focus', state.onReturn);
    window.addEventListener('pageshow', state.onShow);
    // Without a registration, the reads alone find the deployment.
    serviceWorkers()?.getRegistration()
        .catch(error => {
            console.debug('[lyra-new-version] no service worker registration:', error);
            return null;
        })
        .then(registration => {
            if (registration && !state.stopped && !state.found) {
                state.registration = registration;
                registration.addEventListener('updatefound', state.onWorker);
            }
        });
    watches.set(id, state);
    return check(state);
}

/** Stops the watch of the component identified by id; nothing is read or reported after it. */
export function stop(id) {
    disarm(id);
    holds.delete(id);
    const state = watches.get(id);
    if (!state) {
        return;
    }

    state.stopped = true;
    unhook(state);
    watches.delete(id);
}

/**
 * The text at url, read from the network (never from a cache), or null when it cannot be read (offline, not found).
 * The release notes are read this way.
 */
export async function readText(url) {
    try {
        const response = await fetch(url, { cache: 'no-store', credentials: 'same-origin' });
        return response.ok ? await response.text() : null;
    } catch (error) {
        console.debug('[lyra-new-version] not read:', url, error);
        return null;
    }
}

// The version this browser last ran, kept to show what is new once per version.
export const SEEN_VERSION_KEY = 'lyraeuropa.release.seen';

/**
 * Records version as the one this browser runs and returns the one it ran before: null on a first visit, or when the
 * storage is refused (private browsing, a policy), in which case nothing is shown rather than shown on every load.
 */
export function rememberVersion(version) {
    try {
        const previous = localStorage.getItem(SEEN_VERSION_KEY);
        if (previous !== version) {
            localStorage.setItem(SEEN_VERSION_KEY, version);
        }

        return previous;
    } catch (error) {
        console.debug('[lyra-new-version] seen version not kept:', error);
        return null;
    }
}

// Unsaved input. An automatic reload must never throw away what the reader typed. A field counts as unsaved from the
// first input the reader makes in it (a trusted input or change event), and it is forgotten in three cases only:
// - its value, while it is in the page, comes back to the one it had before that first input (a save that empties the
//   form, the reader undoing);
// - a navigation to another path (forgetDetached, called by the component when the path changes; a change of query or
//   fragment only keeps the page) finds it out of the page: the page it belonged to is gone. A field still in the page
//   (a search box of the layout) stays;
// - the host says its save is done (forgetSaved, through the component's MarkSavedAsync): without a region, the fields
//   out of the page typed into before that call; with a region and the mark taken when the save began (inputMark,
//   through BeginSaveAsync), the fields that were in that region when typed into, in the page or not, and only as far
//   as the mark: a key pressed during the save, or a field of another part of the page, is never forgotten by it.
// A field taken out of the page otherwise stays unsaved: in Blazor its value often waits in the .NET model (a wizard
// step not shown, a section collapsed, a grid row back to reading, a dialog whose OK adds to a list not saved yet). Nor
// does a form submission forget anything: a validation error, a refused or failed save leave the typed value in place.
// Fields are input, textarea, select and any content-editable element, found through the event's path so that a field
// inside an open shadow root counts; buttons and hidden inputs never count. A package component whose input no field
// shows (Monaco), or a change its script writes without an input event (the commands of the HTML editor), is announced
// from its host element (UNSAVED_INPUT_EVENT): that element counts as a field changed. Out of
// reach: fields inside a closed shadow root or an iframe, whose events reach the document without the field (the host
// sets HoldReload for those), and input made before the banner's first interactive render.
//
// Each field keeps the value before its first input (null when unknown: it counts as changed), the number of its last
// input in the page's sequence of inputs, and the elements it was inside when first typed into (its region, even once
// out of the page).
const touched = new Map();
let tracking = false;
let sequence = 0;

const NOT_FIELDS = new Set(['button', 'submit', 'reset', 'image', 'hidden']);

// The element the reader acted on: the first of the event's path, inside an open shadow root too, where event.target
// is the shadow host by the time the event reaches the document.
function originOf(event) {
    return (typeof event.composedPath === 'function' ? event.composedPath()[0] : null) ?? event.target;
}

function fieldOf(event) {
    // A component's own announcement names its host; any other input counts only from the reader (a trusted event).
    if (event.type === UNSAVED_INPUT_EVENT) {
        return originOf(event) ?? null;
    }

    const target = event.isTrusted ? originOf(event) : null;
    if (!target || typeof target.tagName !== 'string') {
        return null;
    }

    const tag = target.tagName;
    if (tag === 'TEXTAREA' || tag === 'SELECT' || (tag === 'INPUT' && !NOT_FIELDS.has((target.type || '').toLowerCase()))) {
        return target;
    }

    return target.closest?.('[contenteditable=""], [contenteditable="true"], [contenteditable="plaintext-only"]') ?? null;
}

// The value of a field that receives beforeinput, the only event that records one: a text input, a text area or
// editable content. A browser never sends beforeinput to a select, a checkbox or a radio (they fire input and change
// only), so those count as changed without a value to compare and no branch reads theirs.
// Editable content is compared by its markup: an empty line added, a word made bold or an image dropped leaves
// its text as it was. A lone line break is what a browser leaves in content emptied by hand.
function valueOf(field) {
    if (field.tagName === 'INPUT' || field.tagName === 'TEXTAREA') {
        return field.value;
    }

    return field.innerHTML === '<br>' ? '' : field.innerHTML;
}

// The elements a field is inside, its shadow hosts included, up to the document.
function ancestorsOf(field) {
    const ancestors = [];
    for (let node = field.parentNode ?? field.host; node; node = node.parentNode ?? node.host) {
        ancestors.push(node);
    }

    return ancestors;
}

// An input in field: the next number of the sequence; on the first one, the value before it and the field's region.
function record(field, before) {
    sequence++;
    const entry = touched.get(field);
    if (entry) {
        entry.last = sequence;
    } else {
        touched.set(field, { before, last: sequence, within: ancestorsOf(field) });
    }
}

// Before the input lands the value is still the old one: beforeinput records it for text fields. A field whose first
// event is the input itself (a select, a checkbox, a browser without beforeinput, a component's announcement) is
// recorded as changed.
function onBeforeInput(event) {
    const field = fieldOf(event);
    if (field) {
        record(field, valueOf(field));
    }
}

function onInput(event) {
    const field = fieldOf(event);
    if (field) {
        record(field, null);
    }
}

/** Starts noticing the reader's input; idempotent. The banner calls it on its first render, whatever AutoReload says. */
export function trackInput() {
    if (tracking || typeof document === 'undefined') {
        return;
    }

    tracking = true;
    document.addEventListener('beforeinput', onBeforeInput, true);
    document.addEventListener('input', onInput, true);
    document.addEventListener('change', onInput, true);
    document.addEventListener(UNSAVED_INPUT_EVENT, onInput, true);
}

/**
 * True while a field the reader typed into is not known to be saved: out of the page since the last navigation, or in
 * it with a value other than the one it had.
 */
export function hasUnsavedInput() {
    for (const [field, entry] of touched) {
        if (field.isConnected && entry.before !== null && valueOf(field) === entry.before) {
            touched.delete(field);
        }
    }

    return touched.size > 0;
}

/** Forgets the fields typed into that are no longer in the page: a navigation to another path left it. */
export function forgetDetached() {
    for (const field of touched.keys()) {
        if (!field.isConnected) {
            touched.delete(field);
        }
    }
}

/** The number of the last input so far: the mark a save takes when it begins (BeginSaveAsync). */
export function inputMark() {
    return sequence;
}

/**
 * Forgets what a save of the host covered: without a region, the fields out of the page; with a region, the fields that
 * were inside it when first typed into, in the page or not. Only those whose last input is not after since, the mark the
 * save took when it began (inputMark; 0 forgets nothing), or this call when since is null. A field of another part of
 * the page, in it, is never forgotten.
 */
export function forgetSaved(region, since) {
    const upTo = since === null || since === undefined ? sequence : Number(since) || 0;
    for (const [field, entry] of touched) {
        const covered = region ? entry.within.includes(region) : !field.isConnected;
        if (covered && entry.last <= upTo) {
            touched.delete(field);
        }
    }
}

// The banners whose host holds the reload (HoldReload), by id: the script knows it too, so that a hold set while the
// worker is being asked still keeps the page.
const holds = new Set();

/** Records whether the host of the banner identified by id holds the reload (HoldReload). */
export function holdReload(id, held) {
    if (held) {
        holds.add(id);
    } else {
        holds.delete(id);
    }
}

// Automatic reload. Once a newer version is found, the component asks for the next safe moment: the script calls it
// back on every occasion where the reader may have finished (a form submitted, the tab hidden or shown again, the
// focus leaving a field) and at least every AUTO_RELOAD_POLL_MS; the component then calls reloadIfClean, which leaves
// unless something is unsaved.
const armed = new Map();
const AUTO_RELOAD_POLL_MS = 10000;

/**
 * Calls bridge.OnSafeMoment on every occasion to reload, until disarmed or stopped. A call that fails (a Blazor Server
 * circuit reconnecting) keeps the arming: the next occasion, at the latest the next poll, asks again. Only the
 * component's disposal (stop) ends it.
 */
export function armAutoReload(id, bridge) {
    disarm(id);
    const state = { bridge };
    state.signal = () => {
        void bridge.invokeMethodAsync('OnSafeMoment')
            .catch(error => console.debug('[lyra-new-version] safe moment not delivered:', error));
    };
    state.onSubmit = () => setTimeout(state.signal, 0);
    state.timer = setInterval(state.signal, AUTO_RELOAD_POLL_MS);
    document.addEventListener('visibilitychange', state.signal);
    document.addEventListener('submit', state.onSubmit, true);
    document.addEventListener('focusout', state.signal, true);
    armed.set(id, state);
}

function disarm(id) {
    const state = armed.get(id);
    if (!state) {
        return;
    }

    clearInterval(state.timer);
    document.removeEventListener('visibilitychange', state.signal);
    document.removeEventListener('submit', state.onSubmit, true);
    document.removeEventListener('focusout', state.signal, true);
    armed.delete(id);
}

// The message the worker's helper (lyra-new-version-worker.js) answers; the answer comes back on a MessageChannel.
export const LOAD_FROM_NETWORK = 'LYRA_LOAD_FROM_NETWORK';

// The answer normally arrives within a few milliseconds. The bound only covers a worker that does not import the
// helper and never answers: the page then reloads anyway, a second later.
const ANSWER_BOUND_MS = 1000;

function askController(controller) {
    return new Promise(resolve => {
        const channel = new MessageChannel();
        const settle = answer => {
            channel.port1.close();
            resolve(answer);
        };
        const bound = setTimeout(() => settle(false), ANSWER_BOUND_MS);
        channel.port1.onmessage = event => {
            clearTimeout(bound);
            settle(event.data === true);
        };
        controller.postMessage({ type: LOAD_FROM_NETWORK }, [channel.port2]);
    });
}

// Leaves for the build the server holds now. Under a service worker, the worker in control is first asked to answer
// that one navigation, then the requests of the page it creates, from the network rather than from the running build's
// cache; a worker that cannot be asked leaves the plain reload: at worst it comes back on the running build, and the
// banner shows again. stillSafe is asked last, right before the page goes, after the only wait.
async function leave(stillSafe) {
    const controller = serviceWorkers()?.controller;
    if (controller) {
        await askController(controller).catch(error => console.debug('[lyra-new-version] worker not asked:', error));
    }

    if (!stillSafe()) {
        return false;
    }

    location.reload();
    return true;
}

const isClean = () => holds.size === 0 && !hasUnsavedInput();

// The public hook of the button: a consumer's own script (window.addEventListener(RELOAD_EVENT, ...)) hears it before
// anything else happens, for example to note that the coming reload is a reload from the network. It is the
// component's contract, so the CSS classes of the banner are never the way to detect the click.
export const RELOAD_EVENT = 'lyra-new-version:reload';

/**
 * Reloads the page on the build the server holds now, as the reader asked (the button). First it dispatches
 * RELOAD_EVENT on window, a CustomEvent whose detail is { version }, the deployed version the banner shows (null when
 * the caller does not give one); the event is dispatched synchronously, so every listener has run before the worker is
 * asked and before the page reloads. A listener that throws is reported by the browser and stops nothing. Without a
 * worker, the page then reloads at once; under one, as soon as the worker answers.
 */
export async function reload(version) {
    window.dispatchEvent(new CustomEvent(RELOAD_EVENT, { detail: { version: version ?? null } }));
    await leave(() => true);
}

// The attempt in flight: a second safe moment arriving meanwhile joins it instead of starting another.
let leaving = null;

// The version the tab's last automatic reload went for, in its session storage. A page that comes back still running
// an older build (a worker without the helper, a stale cache or CDN, a deployment not finished) finds the same version
// deployed again: reloading once more would loop, so it is left to the banner's button.
export const AUTO_RELOAD_KEY = 'lyraeuropa.release.autoReload';

function alreadyTried(target) {
    try {
        return sameVersion(sessionStorage.getItem(AUTO_RELOAD_KEY), target);
    } catch (error) {
        // A storage that refuses cannot guard against a loop: no automatic reload, the button stays.
        console.debug('[lyra-new-version] automatic reload not recorded:', error);
        return true;
    }
}

function rememberTarget(target) {
    try {
        sessionStorage.setItem(AUTO_RELOAD_KEY, target);
        return true;
    } catch (error) {
        console.debug('[lyra-new-version] automatic reload not recorded:', error);
        return false;
    }
}

/**
 * The automatic reload for the deployed version target, checked and done in one call: true when the page is leaving,
 * false when something is unsaved (a typed field still in the page, a hold of the host) or when an automatic reload of
 * this tab already went for that release (build metadata ignored). Under a service worker the check is made again once
 * the worker has answered, so input or a hold arriving during that wait keeps the page; the target is recorded right
 * before the page goes.
 */
export function reloadIfClean(target) {
    if (!leaving) {
        const release = releaseOf(target);
        const allowed = () => release !== '' && !alreadyTried(target) && isClean();
        leaving = (allowed() ? leave(() => allowed() && rememberTarget(String(target).trim())) : Promise.resolve(false)).finally(() => {
            leaving = null;
        });
    }

    return leaving;
}
