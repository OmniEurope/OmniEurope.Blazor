// OmniNewVersionBanner: tells a running tab that a newer build of its application is deployed, and reloads it on the
// new build at once when the reader asks.
//
// Detection. watch() reads the version endpoint at once (the component calls it on its first interactive render), then
// every interval while the tab is visible, and again, without waiting for the next tick, when the tab comes back to
// the foreground or online or when the browser finds a new service worker (a new worker is a new deployment). Every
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
// it creates, from the network (omni-new-version-worker.js, which the application's worker imports), and reloads as
// soon as it answers: the page leaves a few tens of milliseconds after the click, on the build the server holds now,
// while the new worker finishes installing behind it and takes over at the next start. Without a worker, the page
// simply reloads.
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
        console.debug('[omni-new-version] version not read:', error);
        return null;
    });
    watch.reading = false;
    if (deployed === null || deployed === watch.current || watch.found || watch.stopped) {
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
        .catch(error => console.debug('[omni-new-version] no update check:', error));
}

function unhook(watch) {
    clearInterval(watch.timer);
    document.removeEventListener('visibilitychange', watch.onReturn);
    window.removeEventListener('online', watch.onReturn);
    watch.registration?.removeEventListener('updatefound', watch.onWorker);
}

/**
 * Starts watching the version endpoint for the component identified by id: a first read now, then one every
 * intervalMs while the tab is visible, and one when the tab returns or a new service worker is found.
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
    state.onWorker = () => void check(state);
    state.timer = setInterval(() => {
        if (document.visibilityState !== 'hidden') {
            void check(state);
        }
    }, intervalMs);
    document.addEventListener('visibilitychange', state.onReturn);
    window.addEventListener('online', state.onReturn);
    // Without a registration, the reads alone find the deployment.
    serviceWorkers()?.getRegistration()
        .catch(error => {
            console.debug('[omni-new-version] no service worker registration:', error);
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
        console.debug('[omni-new-version] not read:', url, error);
        return null;
    }
}

// The version this browser last ran, kept to show what is new once per version.
export const SEEN_VERSION_KEY = 'omnieurope.release.seen';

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
        console.debug('[omni-new-version] seen version not kept:', error);
        return null;
    }
}

// Unsaved input. An automatic reload must never throw away what the reader typed. A field counts as unsaved from the
// first input the reader makes in it (a trusted input or change event), and it is forgotten in three cases only:
// - its value, while it is in the page, comes back to the one it had before that first input (a save that empties the
//   form, the reader undoing);
// - a navigation of the application (forgetDetached, called by the component on every location change) finds it out of
//   the page: the page it belonged to is gone. A field still in the page (a search box of the layout, a form kept
//   through a change of address) stays;
// - the host says what was typed is saved (clearUnsaved, through the component's MarkSavedAsync).
// A field taken out of the page otherwise stays unsaved: in Blazor its value often waits in the .NET model (a wizard
// step not shown, a section collapsed, a grid row back to reading, a dialog whose OK adds to a list not saved yet). Nor
// does a form submission forget anything: a validation error, a refused or failed save leave the typed value in place.
// Fields are input, textarea, select and any content-editable element, found through the event's path so that a field
// inside an open shadow root counts; buttons and hidden inputs never count. Out of reach: fields inside a closed shadow
// root or an iframe, whose events reach the document without the field (the host sets HoldReload for those), and input
// made before the banner's first interactive render.
const touched = new Map();
let tracking = false;

const NOT_FIELDS = new Set(['button', 'submit', 'reset', 'image', 'hidden']);

// The element the reader acted on: the first of the event's path, inside an open shadow root too, where event.target
// is the shadow host by the time the event reaches the document.
function originOf(event) {
    return (typeof event.composedPath === 'function' ? event.composedPath()[0] : null) ?? event.target;
}

function fieldOf(event) {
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

function valueOf(field) {
    if (field.tagName === 'INPUT' && (field.type === 'checkbox' || field.type === 'radio')) {
        return String(field.checked);
    }

    if (field.tagName === 'SELECT' && field.multiple) {
        return Array.from(field.selectedOptions, option => option.value).join('\u0000');
    }

    return field.tagName === 'INPUT' || field.tagName === 'TEXTAREA' || field.tagName === 'SELECT'
        ? field.value
        : field.textContent;
}

// Before the input lands the value is still the old one: beforeinput records it for text fields. A field whose first
// event is the input itself (a select, a checkbox, a browser without beforeinput) is recorded as changed for as long
// as it stays in the page.
function onBeforeInput(event) {
    const field = fieldOf(event);
    if (field && !touched.has(field)) {
        touched.set(field, valueOf(field));
    }
}

function onInput(event) {
    const field = fieldOf(event);
    if (field && !touched.has(field)) {
        touched.set(field, null);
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
}

/**
 * True while a field the reader typed into is not known to be saved: out of the page since the last navigation, or in
 * it with a value other than the one it had.
 */
export function hasUnsavedInput() {
    for (const [field, before] of touched) {
        if (field.isConnected && before !== null && valueOf(field) === before) {
            touched.delete(field);
        }
    }

    return touched.size > 0;
}

/** Forgets the fields typed into that are no longer in the page: a navigation of the application left it. */
export function forgetDetached() {
    for (const field of touched.keys()) {
        if (!field.isConnected) {
            touched.delete(field);
        }
    }
}

/** Forgets every field typed into, in the page or not: the host saved what was typed. */
export function clearUnsaved() {
    touched.clear();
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
            .catch(error => console.debug('[omni-new-version] safe moment not delivered:', error));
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

// The message the worker's helper (omni-new-version-worker.js) answers; the answer comes back on a MessageChannel.
export const LOAD_FROM_NETWORK = 'OMNI_LOAD_FROM_NETWORK';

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
        await askController(controller).catch(error => console.debug('[omni-new-version] worker not asked:', error));
    }

    if (!stillSafe()) {
        return false;
    }

    location.reload();
    return true;
}

const isClean = () => holds.size === 0 && !hasUnsavedInput();

/**
 * Reloads the page on the build the server holds now, as the reader asked (the button). Without a worker, the page
 * reloads at once; under one, as soon as the worker answers.
 */
export async function reload() {
    await leave(() => true);
}

// The attempt in flight: a second safe moment arriving meanwhile joins it instead of starting another.
let leaving = null;

/**
 * The automatic reload, checked and done in one call: true when the page is leaving, false when something is unsaved
 * (a typed field still in the page, a hold of the host). Under a service worker the check is made again once the
 * worker has answered, so input or a hold arriving during that wait keeps the page.
 */
export function reloadIfClean() {
    if (!leaving) {
        leaving = (isClean() ? leave(isClean) : Promise.resolve(false)).finally(() => {
            leaving = null;
        });
    }

    return leaving;
}
