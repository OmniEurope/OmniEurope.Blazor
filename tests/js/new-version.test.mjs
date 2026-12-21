import assert from 'node:assert/strict';
import { test } from 'node:test';
import { packageScriptUrl } from './dom-stub.mjs';

// LyraNewVersionBanner, its two scripts. The page module (lyra-new-version.js) reads the version endpoint at once
// when the watch starts, then on its timer while the tab is visible, when the tab returns and when a new service
// worker is found, and reports the first other version once; its reload asks the worker in control to answer from the
// network and leaves as soon as the worker answers. The worker helper (lyra-new-version-worker.js) answers that
// message and serves the one navigation, then the requests of the page it created, from the network. Everything the
// browser provides is a double here; the real reload is proved in a browser on the showcase.

// The clock, the timers, the document and the window the page module sees.
let now = 1_000_000;
Date.now = () => now;
const intervals = new Map();
let nextInterval = 0;
globalThis.setInterval = (callback, ms) => {
    intervals.set(++nextInterval, { callback, ms });
    return nextInterval;
};
globalThis.clearInterval = id => intervals.delete(id);
const tick = () => [...intervals.values()].forEach(interval => interval.callback());

const listeners = target => {
    const handlers = new Map();
    return {
        handlers,
        addEventListener: (type, handler) => handlers.set(type, [...(handlers.get(type) ?? []), handler]),
        removeEventListener: (type, handler) => handlers.set(type, (handlers.get(type) ?? []).filter(item => item !== handler)),
        dispatch: (type, event) => (handlers.get(type) ?? []).slice().forEach(handler => handler(event)),
        count: type => (handlers.get(type) ?? []).length,
        ...target
    };
};
globalThis.document = listeners({ visibilityState: 'visible' });
globalThis.window = listeners({});
// A real CustomEvent, delivered to the listeners of its type synchronously, as a browser's dispatchEvent does.
window.dispatchEvent = event => window.dispatch(event.type, event);

// What the scripts log at the debug level, the only level they use, for their failures.
const debugged = [];
console.debug = (...args) => debugged.push(args[0]);

let reloads = 0;
globalThis.location = { reload: () => { reloads++; } };

// The version endpoint: each read takes the next answer (a body, an error status, or a thrown failure).
let answers = [];
const reads = [];
globalThis.fetch = async (url, options) => {
    reads.push({ url, options });
    const answer = answers.length > 1 ? answers.shift() : answers[0];
    if (answer instanceof Error) {
        throw answer;
    }

    return { ok: answer.status === undefined || answer.status === 200, text: async () => answer.body };
};

// The service worker container: an optional controller and a registration that hears updatefound.
const registration = listeners({ updates: 0, update: async () => { registration.updates++; } });
const installServiceWorker = controller => {
    Object.defineProperty(globalThis, 'navigator', {
        configurable: true,
        value: { serviceWorker: { controller, getRegistration: async () => registration } }
    });
};
installServiceWorker(null);

const settle = () => new Promise(resolve => setImmediate(resolve));
const bridge = () => {
    const calls = [];
    return { calls, invokeMethodAsync: (method, ...args) => { calls.push([method, ...args]); return Promise.resolve(); } };
};

const page = await import(packageScriptUrl('lyra-new-version.js'));

const reset = () => {
    reads.length = 0;
    answers = [{ body: '{"version":"1.0.0"}' }];
    registration.updates = 0;
    reloads = 0;
    document.visibilityState = 'visible';
    now += 60_000;
};

test('the version is read at once when the watch starts, from the network, and an equal one is not reported', async () => {
    reset();
    const dotnet = bridge();

    await page.watch('a', dotnet, 'version.json', 'version', ' 1.0.0 ', 60000);

    assert.equal(reads.length, 1, 'the first read happens before any tick of the timer');
    assert.deepEqual(reads[0], { url: 'version.json', options: { cache: 'no-store', credentials: 'same-origin' } });
    assert.deepEqual(dotnet.calls, []);
    assert.equal([...intervals.values()].at(-1).ms, 60000);
    page.stop('a');
});

test('another version is reported once, at the first read, and the watch then stops and looks for the new worker', async () => {
    reset();
    installServiceWorker({ postMessage: () => { } });
    answers = [{ body: '{"version":"1.1.0"}' }];
    const dotnet = bridge();

    await page.watch('b', dotnet, 'version.json', 'version', '1.0.0', 60000);
    await settle();

    assert.deepEqual(dotnet.calls, [['OnNewVersion', '1.1.0']]);
    assert.equal(registration.updates, 1, 'the new worker starts installing before the button is pressed');
    assert.equal(intervals.size, 0, 'no read is left to happen');
    assert.equal(document.count('visibilitychange'), 0);
    assert.equal(window.count('online'), 0);
    tick();
    assert.equal(reads.length, 1);
    page.stop('b');
    installServiceWorker(null);
});

test('the deployed version is compared as a release: build metadata and case are ignored', async () => {
    reset();
    answers = [{ body: '{"version":"2.4.0+def456"}' }];
    const dotnet = bridge();
    await page.watch('meta', dotnet, 'version.json', 'version', '2.4.0+ABC123', 60000);
    for (let i = 0; i < 5; i++) await settle();
    assert.deepEqual(dotnet.calls, [], 'the same release with another build is not a new version');

    answers = [{ body: '{"version":"2.4.0-RC1"}' }];
    tick();
    for (let i = 0; i < 5; i++) await settle();
    assert.deepEqual(dotnet.calls, [['OnNewVersion', '2.4.0-RC1']]);
    page.stop('meta');
    assert.equal(page.sameVersion('2.4.0-rc1', ' 2.4.0-RC1+x '), true);
    assert.equal(page.sameVersion(null, '2.4.0'), false);
    assert.equal(page.sameVersion('', ''), false);
});

test('the timer reads again while the tab is visible, never while it is hidden', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('c', dotnet, 'version.json', 'version', '1.0.0', 60000);

    document.visibilityState = 'hidden';
    tick();
    assert.equal(reads.length, 1);

    document.visibilityState = 'visible';
    answers = [{ body: '{"version":"2.0.0"}' }];
    tick();
    await settle();
    assert.equal(reads.length, 2);
    assert.deepEqual(dotnet.calls, [['OnNewVersion', '2.0.0']]);
    page.stop('c');
});

test('a tab coming back to the foreground or online reads at once, unless a read has just run', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('d', dotnet, 'version.json', 'version', '1.0.0', 60000);

    document.dispatch('visibilitychange');
    assert.equal(reads.length, 1, 'a read ran a moment ago');

    now += 5000;
    document.visibilityState = 'hidden';
    document.dispatch('visibilitychange');
    assert.equal(reads.length, 1, 'a tab going to the background is not read for');

    document.visibilityState = 'visible';
    document.dispatch('visibilitychange');
    await settle();
    assert.equal(reads.length, 2);

    now += 5000;
    window.dispatch('online');
    await settle();
    assert.equal(reads.length, 3);
    page.stop('d');
});

test('a reader coming back to the window (focus) reads at once, unless a read has just run', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('focus', dotnet, 'version.json', 'version', '1.0.0', 60000);

    window.dispatch('focus');
    assert.equal(reads.length, 1, 'a read ran a moment ago');

    now += 5000;
    answers = [{ body: '{"version":"1.2.0"}' }];
    window.dispatch('focus');
    await settle();
    assert.equal(reads.length, 2);
    assert.deepEqual(dotnet.calls, [['OnNewVersion', '1.2.0']]);
    assert.equal(window.count('focus'), 0, 'the watch lets go of the focus once it has reported');
    assert.equal(window.count('pageshow'), 0, 'and of pageshow');
    page.stop('focus');
});

test('a page shown again from the back-forward cache reads at once, even right after a read', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('bfcache', dotnet, 'version.json', 'version', '1.0.0', 60000);

    window.dispatch('pageshow', { persisted: false });
    assert.equal(reads.length, 1, 'a page shown normally keeps the spacing');

    answers = [{ body: '{"version":"1.3.0"}' }];
    window.dispatch('pageshow', { persisted: true });
    await settle();
    assert.equal(reads.length, 2, 'the restored page reads without waiting for the spacing');
    assert.deepEqual(dotnet.calls, [['OnNewVersion', '1.3.0']]);
    page.stop('bfcache');
});

test('a page shown normally after the spacing reads at once, a hidden one does not', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('shown', dotnet, 'version.json', 'version', '1.0.0', 60000);

    now += 5000;
    document.visibilityState = 'hidden';
    window.dispatch('pageshow', { persisted: false });
    window.dispatch('focus');
    assert.equal(reads.length, 1);

    document.visibilityState = 'visible';
    window.dispatch('pageshow', { persisted: false });
    await settle();
    assert.equal(reads.length, 2);
    page.stop('shown');
    assert.equal(window.count('focus'), 0, 'a stopped watch lets go of the focus');
    assert.equal(window.count('pageshow'), 0, 'and of pageshow');
});

test('a new service worker found by the browser is read for at once', async () => {
    reset();
    const dotnet = bridge();
    installServiceWorker({ postMessage: () => { } });
    await page.watch('e', dotnet, 'version.json', 'version', '1.0.0', 60000);
    await settle();

    answers = [{ body: '{"version":"3.0.0"}' }];
    registration.dispatch('updatefound');
    await settle();

    assert.deepEqual(dotnet.calls, [['OnNewVersion', '3.0.0']]);
    assert.equal(registration.count('updatefound'), 0, 'the watch lets go of the registration once it has reported');
    page.stop('e');
    installServiceWorker(null);
});

test('a failed read, an error status or an unreadable body is not a new version', async () => {
    reset();
    const dotnet = bridge();
    answers = [new Error('offline')];
    await page.watch('f', dotnet, 'version.json', 'version', '1.0.0', 60000);

    answers = [{ status: 503, body: '{"version":"9.9.9"}' }];
    tick();
    await settle();
    answers = [{ body: '<html>maintenance</html>' }];
    tick();
    await settle();

    assert.equal(reads.length, 3);
    assert.deepEqual(dotnet.calls, []);
    assert.ok(debugged.includes('[lyra-new-version] version not read:'), 'the failed read is logged at the debug level');
    page.stop('f');
});

test('a stopped watch reads nothing more and lets go of every listener', async () => {
    reset();
    const dotnet = bridge();
    installServiceWorker({ postMessage: () => { } });
    await page.watch('g', dotnet, 'version.json', 'version', '1.0.0', 60000);
    await settle();
    assert.equal(registration.count('updatefound'), 1);

    page.stop('g');
    page.stop('g');
    tick();
    document.dispatch('visibilitychange');

    assert.equal(reads.length, 1);
    assert.equal(intervals.size, 0);
    assert.equal(document.count('visibilitychange'), 0);
    assert.equal(window.count('online'), 0);
    assert.equal(registration.count('updatefound'), 0);
    installServiceWorker(null);
});

test('a watch started again under the same id replaces the first one', async () => {
    reset();
    const dotnet = bridge();
    await page.watch('h', dotnet, 'version.json', 'version', '1.0.0', 60000);
    await page.watch('h', dotnet, 'version.json', 'version', '1.0.0', 30000);

    assert.equal(intervals.size, 1);
    assert.equal([...intervals.values()][0].ms, 30000);
    assert.equal(document.count('visibilitychange'), 1);
    page.stop('h');
});

test('a page gone before it could be told ends its watch quietly', async () => {
    reset();
    answers = [{ body: '{"version":"4.0.0"}' }];
    const gone = { invokeMethodAsync: () => Promise.reject(new Error('circuit gone')) };

    await page.watch('i', gone, 'version.json', 'version', '1.0.0', 60000);

    assert.equal(intervals.size, 0);
    page.stop('i');
});


test('the version is read at a dotted path, as the whole body, or not at all', () => {
    assert.equal(page.readVersion('{"App":{"Version":" 2.1.0 "}}', 'App.Version'), '2.1.0');
    assert.equal(page.readVersion('{"version":42}', 'version'), '42');
    assert.equal(page.readVersion('"2.2.0"', null), '2.2.0');
    assert.equal(page.readVersion('2.3.0-preview\n', ''), '2.3.0-preview');
    assert.equal(page.readVersion('{"App":{}}', 'App.Version'), null);
    assert.equal(page.readVersion('{"App":["x"]}', 'App.0'), null);
    assert.equal(page.readVersion('{"version":"  "}', 'version'), null);
    assert.equal(page.readVersion('not json', 'version'), null);
    assert.equal(page.readVersion('   ', null), null);
    assert.equal(page.readVersion(undefined, null), null);
});

test('without a service worker, the reload happens at once', async () => {
    reset();
    installServiceWorker(null);

    await page.reload();

    assert.equal(reloads, 1);
});

test('under a service worker, the worker in control is asked first and the page leaves as soon as it answers', async () => {
    reset();
    const posted = [];
    installServiceWorker({
        postMessage: (message, [port]) => {
            posted.push(message);
            assert.equal(reloads, 0, 'the page waits for the answer');
            port.postMessage(true);
        }
    });

    const started = performance.now();
    await page.reload();

    assert.deepEqual(posted, [{ type: page.LOAD_FROM_NETWORK }]);
    assert.equal(reloads, 1);
    assert.ok(performance.now() - started < 500, 'the answer, not the bound, lets the page go');
    installServiceWorker(null);
});

test('a worker that never answers delays the reload by the bound only', async () => {
    reset();
    installServiceWorker({ postMessage: () => { } });
    const realSetTimeout = globalThis.setTimeout;
    const bounds = [];
    globalThis.setTimeout = (callback, ms) => {
        bounds.push(ms);
        return realSetTimeout(callback, 0);
    };

    try {
        await page.reload();
    } finally {
        globalThis.setTimeout = realSetTimeout;
    }

    assert.deepEqual(bounds, [1000]);
    assert.equal(reloads, 1);
    installServiceWorker(null);
});

test('a worker that cannot be asked still lets the page reload', async () => {
    reset();
    installServiceWorker({ postMessage: () => { throw new Error('gone'); } });

    await page.reload();

    assert.equal(reloads, 1);
    installServiceWorker(null);
});

test('the public reload event is dispatched once on window, synchronously, before the worker is asked and before the page reloads', async () => {
    reset();
    const heard = [];
    const order = [];
    const listener = event => {
        heard.push(event);
        order.push(['heard', reloads, posted.length]);
    };
    const posted = [];
    installServiceWorker({
        postMessage: (message, [port]) => {
            posted.push(message);
            order.push(['asked', reloads, posted.length]);
            port.postMessage(true);
        }
    });
    window.addEventListener(page.RELOAD_EVENT, listener);

    try {
        const reloading = page.reload('2.0.0');
        // reload() is async, yet its first statement ran: the listener has been called before any await.
        assert.equal(heard.length, 1, 'the listener ran synchronously inside the call');
        assert.equal(reloads, 0, 'the page has not left');
        await reloading;
    } finally {
        window.removeEventListener(page.RELOAD_EVENT, listener);
        installServiceWorker(null);
    }

    assert.equal(page.RELOAD_EVENT, 'lyra-new-version:reload');
    assert.equal(heard.length, 1, 'once per reload');
    assert.ok(heard[0] instanceof CustomEvent);
    assert.equal(heard[0].type, 'lyra-new-version:reload');
    assert.deepEqual(heard[0].detail, { version: '2.0.0' });
    assert.deepEqual(order, [['heard', 0, 0], ['asked', 0, 1]], 'heard first, then the worker, with no reload yet');
    assert.equal(reloads, 1);
});

test('the public reload event also fires without a service worker and without a version, and a second reload fires it again', async () => {
    reset();
    installServiceWorker(null);
    const details = [];
    const listener = event => details.push([event.detail, reloads]);
    window.addEventListener(page.RELOAD_EVENT, listener);

    try {
        await page.reload();
        await page.reload('3.1.0+abc');
    } finally {
        window.removeEventListener(page.RELOAD_EVENT, listener);
    }

    assert.deepEqual(details, [[{ version: null }, 0], [{ version: '3.1.0+abc' }, 1]], 'each event precedes its own reload call');
    assert.equal(reloads, 2);
});

// The worker helper, loaded as the application's worker loads it, in a worker scope of its own.
globalThis.self = { location: { origin: 'https://app.test' } };
await import(packageScriptUrl('lyra-new-version-worker.js'));
const helper = globalThis.self.LyraNewVersion;

const request = (url, mode = 'cors', method = 'GET') => ({ url: `https://app.test${url}`, mode, method });
const fetchEvent = (req, { clientId = '', resultingClientId = '' } = {}) => ({ request: req, clientId, resultingClientId });
const cached = async () => 'from cache';
const network = [];
const serve = answer => {
    network.length = 0;
    globalThis.fetch = async (req, options) => {
        network.push({ url: req.url, options });
        if (answer instanceof Error) {
            throw answer;
        }

        return answer;
    };
};

test('the worker answers the banner message on the port it was sent, and no other message', () => {
    const answered = [];
    assert.equal(helper.handleMessage({ data: 'something-else', ports: [] }), false);
    assert.equal(helper.handleMessage({ data: { type: 'SKIP_WAITING' }, ports: [] }), false);
    assert.equal(helper.handleMessage(undefined), false);
    assert.equal(helper.handleMessage({ data: { type: helper.message }, ports: [{ postMessage: value => answered.push(value) }] }), true);
    assert.deepEqual(answered, [true]);
    assert.equal(helper.message, page.LOAD_FROM_NETWORK);
});

test('after the message, one navigation and the requests of the page it creates come from the network', async () => {
    serve({ ok: true, type: 'basic', body: 'newest' });
    now += 10_000; // The window opened by the test above is over.
    assert.equal(helper.respond(fetchEvent(request('/', 'navigate')), cached), null, 'no message, no network');

    helper.handleMessage({ data: { type: helper.message } });
    const navigation = await helper.respond(fetchEvent(request('/orders', 'navigate'), { resultingClientId: 'new-page' }), cached);
    assert.equal(navigation.body, 'newest');
    assert.deepEqual(network, [{ url: 'https://app.test/orders', options: { cache: 'no-cache' } }]);

    const style = await helper.respond(fetchEvent(request('/css/site.css'), { clientId: 'new-page' }), cached);
    assert.equal(style.body, 'newest');
    assert.equal(helper.respond(fetchEvent(request('/css/site.css'), { clientId: 'other-tab' }), cached), null);
    assert.equal(helper.respond(fetchEvent(request('/', 'navigate')), cached), null, 'one navigation only');
    assert.equal(helper.respond(fetchEvent(request('/api', 'cors', 'POST'), { clientId: 'new-page' }), cached), null);
    assert.equal(helper.respond(fetchEvent({ url: 'https://api.test/data', mode: 'cors', method: 'GET' }, { clientId: 'new-page' }), cached), null);
});

test('the message is good for a few seconds only', () => {
    helper.handleMessage({ data: { type: helper.message } });
    now += 10_000;

    assert.equal(helper.respond(fetchEvent(request('/', 'navigate')), cached), null);
});

test('a failed or refused network answer falls back to the worker, and keeps no client', async () => {
    globalThis.Response = { error: () => 'network error' };
    serve(new Error('offline'));
    helper.handleMessage({ data: { type: helper.message } });
    assert.equal(await helper.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: 'offline-page' }), cached), 'from cache');
    assert.equal(helper.respond(fetchEvent(request('/app.js'), { clientId: 'offline-page' }), cached), null);

    serve({ ok: false, type: 'basic' });
    helper.handleMessage({ data: { type: helper.message } });
    assert.equal(await helper.respond(fetchEvent(request('/', 'navigate')), async () => undefined), 'network error');
});

test('with everyNavigation, every navigation and the requests of its page come from the network, without the message', async () => {
    serve({ ok: true, type: 'basic', body: 'newest' });
    now += 10_000; // No message window is open.
    const options = { everyNavigation: true };
    assert.equal(helper.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: 'x' }), cached), null, 'without the option, the worker answers');

    for (const [path, client] of [['/', 'load-1'], ['/', 'load-2'], ['/orders/42', 'load-3']]) {
        const navigation = await helper.respond(fetchEvent(request(path, 'navigate'), { resultingClientId: client }), cached, options);
        assert.equal(navigation.body, 'newest', `the navigation to ${path} comes from the network`);
        assert.deepEqual(network.at(-1), { url: `https://app.test${path}`, options: { cache: 'no-cache' } });
    }

    const script = await helper.respond(fetchEvent(request('/app.js'), { clientId: 'load-3' }), cached, options);
    assert.equal(script.body, 'newest', 'the requests of a page served from the network come from the network too');
    assert.equal(helper.respond(fetchEvent(request('/app.js'), { clientId: 'old-page' }), cached, options), null, 'a page the worker served keeps its rules');
    assert.equal(helper.respond(fetchEvent(request('/', 'navigate', 'POST')), cached, options), null);
    assert.equal(helper.respond(fetchEvent({ url: 'https://other.test/', mode: 'navigate', method: 'GET' }), cached, options), null);
    assert.equal(helper.respond(fetchEvent(request('/', 'navigate')), cached, { everyNavigation: 'yes' }), null, 'only true turns it on');

    serve(new Error('offline'));
    assert.equal(await helper.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: 'offline' }), cached, options), 'from cache', 'offline, the worker answers');
    assert.equal(helper.respond(fetchEvent(request('/app.js'), { clientId: 'offline' }), cached, options), null, 'and the page it served keeps its rules');
});

test('a redirected navigation is passed on, and only the last clients are kept', async () => {
    serve({ ok: false, type: 'opaqueredirect' });
    for (let page = 0; page < 21; page++) {
        helper.handleMessage({ data: { type: helper.message } });
        const answer = await helper.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: `page-${page}` }), cached);
        assert.equal(answer.type, 'opaqueredirect');
    }

    assert.equal(helper.respond(fetchEvent(request('/app.js'), { clientId: 'page-0' }), cached), null, 'the oldest client is forgotten');
    assert.notEqual(helper.respond(fetchEvent(request('/app.js'), { clientId: 'page-20' }), cached), null);
});

// The release notes and the automatic reload, on the page module: the notes are read from the network, the version
// last run is remembered once per version, and a field the reader typed into holds the reload until its value is put
// back or it leaves the page (a submission or a navigation alone forgets nothing); the automatic reload checks and
// leaves in one call.
test('the release notes are read from the network, and a failed read gives null', async () => {
    const asked = [];
    globalThis.fetch = async (url, options) => {
        asked.push({ url, options });
        return { ok: true, text: async () => '{"entries":[]}' };
    };
    assert.equal(await page.readText('release-notes.json'), '{"entries":[]}');
    assert.deepEqual(asked, [{ url: 'release-notes.json', options: { cache: 'no-store', credentials: 'same-origin' } }]);

    globalThis.fetch = async () => ({ ok: false, text: async () => 'not found' });
    assert.equal(await page.readText('release-notes.json'), null);
    globalThis.fetch = async () => { throw new Error('offline'); };
    assert.equal(await page.readText('release-notes.json'), null);
});

test('the version run is remembered: null on a first visit, the previous one once, then the same one', () => {
    const store = new Map();
    globalThis.localStorage = { getItem: key => store.get(key) ?? null, setItem: (key, value) => store.set(key, value) };

    assert.equal(page.rememberVersion('1.0.0'), null, 'a first visit shows nothing');
    assert.equal(page.rememberVersion('1.1.0'), '1.0.0', 'the first load of a new version gives the one before');
    assert.equal(page.rememberVersion('1.1.0'), '1.1.0', 'the next load of it gives itself: nothing new to show');
    assert.equal(store.get(page.SEEN_VERSION_KEY), '1.1.0');

    globalThis.localStorage = { getItem: () => { throw new Error('refused'); }, setItem: () => { } };
    assert.equal(page.rememberVersion('1.2.0'), null, 'a refused storage shows nothing rather than every time');
});

// A field of the page, as the tracking sees it; gone() takes it out of the page and navigates away, which is how a
// test forgets it.
const fieldNamed = (value, extra = {}) => ({ tagName: 'INPUT', type: 'text', value, isConnected: true, ...extra });
const typeInto = (field, value, event = {}) => {
    document.dispatch('beforeinput', { isTrusted: true, target: field, ...event });
    field.value = value;
    document.dispatch('input', { isTrusted: true, target: field, ...event });
};
const gone = (...fields) => {
    fields.forEach(field => { field.isConnected = false; });
    page.forgetDetached();
};

// The tab's session storage, where the version an automatic reload went for is kept; each attempt below goes for a
// deployment of its own, as a tab meets them one after the other.
const tabSession = new Map();
globalThis.sessionStorage = {
    getItem: key => tabSession.get(key) ?? null,
    setItem: (key, value) => tabSession.set(key, String(value))
};
let deployments = 0;
const nextTarget = () => `9.${++deployments}.0`;

test('an automatic reload goes once for a version: a page that comes back still older waits for the button', async () => {
    reset();
    installServiceWorker(null);
    page.trackInput();

    assert.equal(await page.reloadIfClean('2.5.0+abc'), true);
    assert.equal(reloads, 1);
    // The reloaded page still runs the older build (a stale cache, a deployment not finished): same target, no loop.
    assert.equal(await page.reloadIfClean('2.5.0+def'), false, 'the same release, another build: already tried');
    assert.equal(await page.reloadIfClean('2.5.0'), false);
    assert.equal(reloads, 1);
    assert.equal(await page.reloadIfClean('2.6.0'), true, 'a later deployment is tried once again');
    assert.equal(reloads, 2);
    assert.equal(await page.reloadIfClean(''), false, 'no version, no automatic reload');

    // A storage that refuses (private mode, a policy) cannot guard against a loop: the banner's button only.
    const storage = globalThis.sessionStorage;
    globalThis.sessionStorage = { getItem: () => { throw new Error('refused'); }, setItem: () => { throw new Error('refused'); } };
    try {
        assert.equal(await page.reloadIfClean('2.7.0'), false);
    } finally {
        globalThis.sessionStorage = storage;
    }
    assert.equal(reloads, 2);
});

test('a field typed into and then taken out of the page stays unsaved until a navigation or the host marks it saved', () => {
    page.trackInput();
    // A wizard step: the reader types in step 1, Next renders step 2 only, and the step 1 field leaves the DOM while its
    // value waits in the .NET model for Finish.
    const step1 = fieldNamed('');
    typeInto(step1, 'Dupont');
    step1.isConnected = false;
    assert.equal(page.hasUnsavedInput(), true, 'a field gone from the DOM may still hold its value in the model');
    assert.equal(page.hasUnsavedInput(), true, 'asking again forgets nothing');

    // Its value put back while out of the page proves nothing either: only a field in the page is compared.
    step1.value = '';
    assert.equal(page.hasUnsavedInput(), true);

    // A real navigation leaves the page: the fields out of it go, the ones still in it stay.
    step1.value = 'Dupont';
    const layout = fieldNamed('');
    typeInto(layout, 'recherche');
    page.forgetDetached();
    assert.equal(page.hasUnsavedInput(), true, 'the layout field is still in the page');
    layout.value = '';
    assert.equal(page.hasUnsavedInput(), false, 'the wizard field went with the navigation');

    // The host says its save is done, without a region: only the fields out of the page, typed before, are forgotten; a
    // field still in the page (another form, "Bob" not saved) stays.
    const other = fieldNamed('');
    const hidden = fieldNamed('');
    typeInto(other, 'Bob');
    typeInto(hidden, 'b');
    hidden.isConnected = false;
    page.forgetSaved(null, null);
    assert.equal(page.hasUnsavedInput(), true, 'the field of the other form is never forgotten by a save it was not part of');
    other.value = '';
    assert.equal(page.hasUnsavedInput(), false, 'the field out of the page went with the save');
});

test('a save of a region forgets the fields typed in it before the save began, and nothing typed after or elsewhere', () => {
    page.trackInput();
    const region = { tagName: 'DIV', parentNode: null };
    const inside = (value, extra = {}) => fieldNamed(value, { parentNode: { tagName: 'DIV', parentNode: region }, ...extra });
    const saved = inside('');
    const typedDuringSave = inside('');
    const stepOut = inside('');
    const elsewhere = fieldNamed('');
    const elsewhereOut = fieldNamed('');
    typeInto(saved, 'a');
    typeInto(typedDuringSave, 'b');
    typeInto(stepOut, 'c');
    typeInto(elsewhere, 'd');
    typeInto(elsewhereOut, 'e');
    stepOut.isConnected = false;
    elsewhereOut.isConnected = false;

    // The save begins: the mark of the input typed so far; the reader keeps typing while it runs.
    const mark = page.inputMark();
    typeInto(typedDuringSave, 'bb');
    page.forgetSaved(region, mark);

    // Left: the field typed into during the save, the field of another part of the page, the field out of the page that
    // was not in the region.
    elsewhere.value = '';
    typedDuringSave.value = '';
    assert.equal(page.hasUnsavedInput(), true, 'the field out of the page outside the region stays');
    page.forgetDetached();
    assert.equal(page.hasUnsavedInput(), false, 'the others were the field typed during the save and the other part');
    typeInto(typedDuringSave, 'x');
    typeInto(elsewhere, 'y');
    page.forgetSaved(region, mark);
    assert.equal(page.hasUnsavedInput(), true, 'a mark taken before the input forgets none of it');
    gone(typedDuringSave, elsewhere);

    // Without a mark nothing in the region is forgotten: a save that could not take one keeps everything.
    const kept = inside('');
    typeInto(kept, 'k');
    page.forgetSaved(region, 0);
    assert.equal(page.hasUnsavedInput(), true);
    gone(kept);
});

test('an editor that announces its own unsaved input (Monaco) counts, whatever its hidden text area shows', () => {
    page.trackInput();
    const host = { tagName: 'DIV', isConnected: true, parentNode: null };
    document.dispatch(page.UNSAVED_INPUT_EVENT, { type: page.UNSAVED_INPUT_EVENT, isTrusted: false, target: host, composedPath: () => [host] });
    assert.equal(page.hasUnsavedInput(), true);
    gone(host);
    assert.equal(page.hasUnsavedInput(), false);
});

test('a field typed into is unsaved until its value is put back or it leaves the page', () => {
    page.trackInput();
    const field = fieldNamed('Dupont');
    const button = { tagName: 'INPUT', type: 'submit', value: 'OK', isConnected: true };
    assert.equal(page.hasUnsavedInput(), false);

    document.dispatch('beforeinput', { isTrusted: true, target: button });
    document.dispatch('input', { isTrusted: true, target: button });
    assert.equal(page.hasUnsavedInput(), false, 'a button is not a field');

    document.dispatch('beforeinput', { isTrusted: false, target: field });
    document.dispatch('input', { isTrusted: false, target: field });
    assert.equal(page.hasUnsavedInput(), false, 'a script setting a value is not the reader typing');

    typeInto(field, 'Dupond');
    assert.equal(page.hasUnsavedInput(), true);

    field.value = 'Dupont';
    assert.equal(page.hasUnsavedInput(), false, 'the value put back is nothing to lose');

    const editor = { tagName: 'P', textContent: 'a', isConnected: true, closest: () => editor };
    document.dispatch('input', { isTrusted: true, target: editor });
    assert.equal(page.hasUnsavedInput(), true, 'editable content counts, from its first input');
    gone(editor);
    assert.equal(page.hasUnsavedInput(), false);

    const select = { tagName: 'SELECT', value: 'b', isConnected: true };
    document.dispatch('change', { isTrusted: true, target: select });
    assert.equal(page.hasUnsavedInput(), true);
    gone(select);
    assert.equal(page.hasUnsavedInput(), false, 'a field the navigation took out of the page holds nothing');
});

test('a submitted form keeps its typed fields unsaved: a refused or failed save loses nothing', () => {
    page.trackInput();
    const form = { tagName: 'FORM', isConnected: true };
    const name = fieldNamed('', { form });
    typeInto(name, 'D');

    // A Blazor EditForm with a validation error: the submit event fires, the typed value stays in the field.
    document.dispatch('submit', { isTrusted: true, target: form });
    assert.equal(page.hasUnsavedInput(), true, 'the submission alone does not prove the value was saved');

    // The save empties the form (its value comes back to the one before the first input), or the page leaves it.
    name.value = '';
    assert.equal(page.hasUnsavedInput(), false);
    typeInto(name, 'Durand');
    document.dispatch('submit', { isTrusted: true, target: form });
    gone(name);
    assert.equal(page.hasUnsavedInput(), false);
});

test('a field inside an open shadow root is found through the event path', () => {
    page.trackInput();
    const inner = fieldNamed('');
    const host = { tagName: 'LYRA-FIELD', isConnected: true, closest: () => null };
    typeInto(inner, 'x', { target: host, composedPath: () => [inner, host] });

    assert.equal(page.hasUnsavedInput(), true, 'the event reaches the document retargeted to the host, the path keeps the field');
    gone(inner);
});

test('the safe-moment reload checks and leaves in one call, and a field still in the page holds it', async () => {
    reset();
    installServiceWorker(null);
    page.trackInput();
    const kept = fieldNamed('');
    const left = fieldNamed('');
    typeInto(kept, 'still here');
    typeInto(left, 'on the page left');

    // A navigation takes one field away: only that one is forgotten, the other one, still in the page, holds.
    gone(left);
    assert.equal(await page.reloadIfClean(nextTarget()), false);
    assert.equal(reloads, 0);

    gone(kept);
    assert.equal(await page.reloadIfClean(nextTarget()), true);
    assert.equal(reloads, 1);
});

test('an automatic reload does not fire the public reload event', async () => {
    reset();
    installServiceWorker(null);
    let heard = 0;
    const listener = () => heard++;
    window.addEventListener(page.RELOAD_EVENT, listener);

    try {
        assert.equal(await page.reloadIfClean(nextTarget()), true);
    } finally {
        window.removeEventListener(page.RELOAD_EVENT, listener);
    }

    assert.equal(heard, 0);
    assert.equal(reloads, 1);
});

test('two safe moments at once leave once, and input or a hold arriving while the worker answers keeps the page', async () => {
    reset();
    page.trackInput();
    let answer;
    installServiceWorker({ postMessage: (message, [port]) => { answer = () => port.postMessage(true); } });

    const first = page.reloadIfClean(nextTarget());
    const second = page.reloadIfClean(nextTarget());
    answer();
    assert.deepEqual(await Promise.all([first, second]), [true, true]);
    assert.equal(reloads, 1, 'the second signal joins the first attempt instead of reloading again');

    const field = fieldNamed('');
    const typing = page.reloadIfClean(nextTarget());
    typeInto(field, 'typed while the worker answered');
    answer();
    assert.equal(await typing, false);
    assert.equal(reloads, 1);
    gone(field);

    const holding = page.reloadIfClean(nextTarget());
    page.holdReload('banner', true);
    answer();
    assert.equal(await holding, false, 'a hold set by the host while the worker answered keeps the page');
    assert.equal(reloads, 1);

    page.holdReload('banner', false);
    const released = page.reloadIfClean(nextTarget());
    answer();
    assert.equal(await released, true);
    assert.equal(reloads, 2);

    page.holdReload('stopped', true);
    page.stop('stopped');
    const afterStop = page.reloadIfClean(nextTarget());
    answer();
    assert.equal(await afterStop, true, 'a stopped banner holds nothing any more');
    installServiceWorker(null);
});

test('the automatic reload asks .NET on every occasion and every ten seconds, until stopped', async () => {
    const dotnet = bridge();
    const before = intervals.size;
    page.armAutoReload('auto', dotnet);
    assert.equal(intervals.size, before + 1);
    assert.equal([...intervals.values()].at(-1).ms, 10000);

    document.dispatch('visibilitychange', {});
    document.dispatch('focusout', {});
    [...intervals.values()].at(-1).callback();
    assert.equal(dotnet.calls.length, 3);
    assert.ok(dotnet.calls.every(call => call[0] === 'OnSafeMoment'));

    page.stop('auto');
    assert.equal(intervals.size, before);
    document.dispatch('visibilitychange', {});
    assert.equal(dotnet.calls.length, 3, 'nothing is asked once stopped');
});

test('a safe moment that cannot reach .NET (a circuit reconnecting) keeps the arming, and the next one asks again', async () => {
    let reachable = false;
    const calls = [];
    const flaky = {
        invokeMethodAsync: method => {
            calls.push(method);
            return reachable ? Promise.resolve() : Promise.reject(new Error('circuit reconnecting'));
        }
    };
    const before = intervals.size;
    page.armAutoReload('flaky', flaky);

    document.dispatch('focusout', {});
    await settle();
    assert.equal(intervals.size, before + 1, 'the ten-second poll is still there');
    assert.ok(debugged.includes('[lyra-new-version] safe moment not delivered:'), 'the failure is logged at the debug level');

    reachable = true;
    [...intervals.values()].at(-1).callback();
    document.dispatch('visibilitychange', {});
    await settle();
    assert.deepEqual(calls, ['OnSafeMoment', 'OnSafeMoment', 'OnSafeMoment']);
    page.stop('flaky');
    assert.equal(intervals.size, before);
});
