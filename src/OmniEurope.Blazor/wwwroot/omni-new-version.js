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
// first input the reader makes in it (a trusted input or change event) while its value differs from the value it had
// before that first input, as long as it is still in the page; a form submission and a navigation (clearUnsaved,
// called by the component on every location change) forget every field. Fields are input, textarea, select and any
// content-editable element; buttons and hidden inputs never count.
const touched = new Map();
let tracking = false;

const NOT_FIELDS = new Set(['button', 'submit', 'reset', 'image', 'hidden']);

function fieldOf(target) {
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
// event is the input itself (a select, a checkbox, a browser without beforeinput) is recorded as changed.
function onBeforeInput(event) {
    const field = event.isTrusted ? fieldOf(event.target) : null;
    if (field && !touched.has(field)) {
        touched.set(field, valueOf(field));
    }
}

function onInput(event) {
    const field = event.isTrusted ? fieldOf(event.target) : null;
    if (field && !touched.has(field)) {
        touched.set(field, null);
    }
}

function onSubmit() {
    touched.clear();
}

/** Starts noticing the reader's input; idempotent. */
export function trackInput() {
    if (tracking || typeof document === 'undefined') {
        return;
    }

    tracking = true;
    document.addEventListener('beforeinput', onBeforeInput, true);
    document.addEventListener('input', onInput, true);
    document.addEventListener('change', onInput, true);
    document.addEventListener('submit', onSubmit, true);
}

/** True while a field the reader typed into is still in the page with a value other than the one it had. */
export function hasUnsavedInput() {
    for (const [field, before] of touched) {
        if (!field.isConnected || (before !== null && valueOf(field) === before)) {
            touched.delete(field);
        }
    }

    return touched.size > 0;
}

/** Forgets every field typed into: the page they belonged to is gone (a navigation). */
export function clearUnsaved() {
    touched.clear();
}

// Automatic reload. Once a newer version is found, the component asks for the next safe moment: the script calls it
// back on every occasion where the reader may have finished (a form submitted, the tab hidden or shown again, the
// focus leaving a field) and at least every AUTO_RELOAD_POLL_MS; the component then reloads unless something is unsaved.
const armed = new Map();
const AUTO_RELOAD_POLL_MS = 10000;

/** Calls bridge.OnSafeMoment on every occasion to reload, until disarmed or stopped. */
export function armAutoReload(id, bridge) {
    disarm(id);
    const state = { bridge };
    state.signal = () => {
        // A page going away cannot be told any more: the arming ends there.
        void bridge.invokeMethodAsync('OnSafeMoment').catch(() => disarm(id));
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

/**
 * Reloads the page on the build the server holds now. Under a service worker, the worker in control is first asked
 * to answer that one navigation, then the requests of the page it creates, from the network rather than from the
 * running build's cache; the page leaves as soon as it answers. Without a worker, the page reloads at once.
 */
export async function reload() {
    const controller = serviceWorkers()?.controller;
    if (controller) {
        // A worker that cannot be asked leaves the plain reload: at worst it comes back on the running build, and the
        // banner shows again.
        await askController(controller).catch(error => console.debug('[omni-new-version] worker not asked:', error));
    }

    location.reload();
}
