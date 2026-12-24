import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { runInThisContext } from 'node:vm';
import { packageScriptUrl } from './dom-stub.mjs';

// LyraNewVersionBanner, its two scripts. The page module (lyra-new-version.js) reads the version endpoint at once
// when the watch starts, then on its timer while the tab is visible, when the tab returns and when a new service
// worker is found, and reports the first other version once; its reload asks the worker in control to answer from the
// network and leaves as soon as the worker answers. The worker helper (lyra-new-version-worker.js) answers that
// message and serves the one navigation, then the requests of the page it created, from the network, or, with the
// everyNavigation option, every navigation, each page keeping the build it started with. Everything the browser and the
// server provide is a double here; the real reload is proved in a browser on the showcase.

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
// Awaits an answer that must come, whatever a test does with the timers; the deadline only tells a hang.
const unheldTimeout = globalThis.setTimeout;
const answered = promise => Promise.race([promise, new Promise(resolve => unheldTimeout(resolve, 10_000, 'no answer').unref())]);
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

    // The bound is armed but never runs: only the answer can end the wait, however long it takes to arrive.
    const { setTimeout, clearTimeout } = globalThis;
    const bounds = [];
    globalThis.setTimeout = (_, ms) => bounds.push({ ms, cleared: false });
    globalThis.clearTimeout = id => { bounds[id - 1].cleared = true; };
    try {
        assert.notEqual(await answered(page.reload()), 'no answer', 'the page never left');
    } finally {
        Object.assign(globalThis, { setTimeout, clearTimeout });
    }

    assert.deepEqual(posted, [{ type: page.LOAD_FROM_NETWORK }]);
    assert.equal(reloads, 1);
    assert.deepEqual(bounds, [{ ms: 1000, cleared: true }], 'the answer, not the bound, lets the page go');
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

// The storage of the browser, which outlives the worker: the caches by name, each one a map of answers by address.
const storage = new Map();
const addressOf = key => new URL(typeof key === 'string' ? key : key.url, 'https://app.test/').href;
const cacheNamed = name => ({
    keys: async () => [...storage.get(name).keys()].map(url => ({ url })),
    put: async (key, response) => { storage.get(name).set(addressOf(key), response); },
    delete: async key => storage.get(name).delete(addressOf(key))
});
const caches = {
    has: async name => storage.has(name),
    open: async name => {
        if (!storage.has(name)) {
            storage.set(name, new Map());
        }

        return cacheNamed(name);
    },
    match: async key => [...storage.values()].map(entries => entries.get(addressOf(key))).find(Boolean)?.clone()
};
const clientsOpen = new Set();

// The requests of the browser: a copy of a navigation loses its mode and its destination, as in a browser, where a script
// cannot make a request whose mode is 'navigate'.
globalThis.Request = class {
    constructor(input, init = {}) {
        const from = typeof input === 'string' ? { url: addressOf(input), mode: 'cors', method: 'GET', cache: 'default', headers: new Headers() } : input;
        Object.assign(this, { url: from.url, method: from.method, cache: from.cache, headers: from.headers, signal: init.signal ?? from.signal });
        for (const [name, value] of [['mode', from.mode === 'navigate' ? 'same-origin' : from.mode], ['destination', '']]) {
            Object.defineProperty(this, name, { configurable: true, value });
        }
    }
};
const request = (path, mode = 'cors', extra = {}) =>
    ({ url: `https://app.test${path}`, mode, method: 'GET', cache: 'default', headers: new Headers(), destination: mode === 'navigate' ? 'document' : '', ...extra });

// The server: the build it holds, and how it answers ('' normally, 'offline', 'silent', or an HTTP status for everything).
// Every build has a stylesheet whose name carries no hash and a script whose name does; the shell names the build unless
// `sameShell`. `asked` lists what reached the server; `kept` is the browser's HTTP cache, for the immutable files.
const server = { build: 'A', mode: '', sameShell: false, asked: [], kept: new Map() };
const html = { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' };
const immutable = { 'Cache-Control': 'public, max-age=31536000, immutable' };
const shellOf = build => server.sameShell ? 'the shell' : `shell ${build}`;
function answerOf(path) {
    const { build } = server;
    const found = {
        '/app.css': [`css ${build}`, { 'Cache-Control': 'no-cache' }],
        [`/late.${build}.js`]: [`late ${build}`, immutable],
        '/version.json': [build, { 'Cache-Control': 'no-store' }],
        '/dated.txt': [`dated ${build}`, { 'Last-Modified': 'Mon, 21 Dec 2026 10:00:00 GMT' }],
        '/api/orders': [`orders ${build}`, {}],
        '/service-worker.js': [`/* rules */\n/* Manifest version: build-${build} */`, { 'Cache-Control': 'no-cache' }]
    }[path];
    if (found) {
        return new Response(found[0], { headers: found[1] });
    }

    return /\.\w+$/.test(path) ? new Response('not found', { status: 404 }) : new Response(shellOf(build), { headers: html });
}

function serverFetch(input, options = {}) {
    const url = new URL(typeof input === 'string' ? input : input.url);
    const signal = options.signal ?? input.signal;
    const cache = options.cache ?? input.cache ?? 'default';
    if (signal?.aborted) {
        return Promise.reject(signal.reason);
    }

    if (cache === 'default' && server.kept.has(url.pathname)) {
        return Promise.resolve(server.kept.get(url.pathname).clone());
    }

    server.asked.push(url.pathname);
    if (server.mode === 'offline') {
        return Promise.reject(new TypeError('Failed to fetch'));
    }

    if (server.mode === 'silent') {
        return new Promise((_, reject) => signal?.addEventListener('abort', () => reject(signal.reason)));
    }

    const response = typeof server.mode === 'number'
        ? new Response(`server ${server.mode}`, { status: server.mode, headers: html })
        : answerOf(url.pathname);
    if (/immutable/.test(response.headers.get('Cache-Control'))) {
        server.kept.set(url.pathname, response.clone());
    }

    return Promise.resolve(response);
}
const asking = async action => {
    server.asked.length = 0;
    const answer = await action();
    return [answer, [...server.asked]];
};

// The worker helper, loaded as the application's worker loads it, in a worker scope of its own. Loading it again is the
// browser starting the worker again after it stopped it: the memory is new, the storage is the same. `build` names the
// one of the Blazor assets manifest, none for a worker without it.
const workerSource = readFileSync(new URL(packageScriptUrl('lyra-new-version-worker.js')), 'utf8');
function startWorker(build, registration = {}) {
    globalThis.self = {
        location: { origin: 'https://app.test', href: 'https://app.test/service-worker.js' },
        registration: { scope: 'https://app.test/', ...registration },
        caches,
        clients: { get: async id => clientsOpen.has(id) ? { id } : undefined },
        ...(build ? { assetsManifest: { version: `build-${build}` } } : {})
    };
    runInThisContext(workerSource);
    return globalThis.self.LyraNewVersion;
}
const helper = startWorker();

// What the install of the worker of `build` leaves in the storage: that build, whole.
function install(build) {
    storage.set(`app-${build}`, new Map([
        ['https://app.test/index.html', new Response(shellOf(build), { headers: html })],
        ['https://app.test/app.css', new Response(`css ${build}`)],
        [`https://app.test/late.${build}.js`, new Response(`late ${build}`, { headers: immutable })]
    ]));
}

// A browser whose worker holds build A, and the server as `state` says.
function site(state = {}) {
    storage.clear();
    clientsOpen.clear();
    server.kept.clear();
    background.length = 0; // A test that failed leaves work that never ends.
    Object.assign(server, { build: 'A', mode: '', sameShell: false, ...state });
    globalThis.fetch = serverFetch;
    install('A');
    now += 10_000; // No message window is open.
}

const background = [];
const fetchEvent = (req, { clientId = '', resultingClientId = '' } = {}) =>
    ({ request: req, clientId, resultingClientId, waitUntil: work => background.push(work) });
// The worker's own rules, as the README gives them.
const rules = async req => await caches.match(req.mode === 'navigate' ? 'index.html' : req) ?? fetch(req);
const every = { everyNavigation: true };
const text = async answer => {
    const response = await answer;
    return response.status === 200 ? response.text() : `HTTP ${response.status}`;
};
const load = (worker, path, client, options = every, own = rules) =>
    text(worker.respond(fetchEvent(request(path, 'navigate'), { resultingClientId: client }), own, options));
// `null` stands for no option at all.
const loadPlainly = (worker, path, client) => load(worker, path, client, null);
const ask = (worker, path, client, extra = {}, own = rules) =>
    text(worker.respond(fetchEvent(request(path, 'cors', extra), { clientId: client }), own, every));
const press = worker => worker.handleMessage({ data: { type: worker.message } });
const recorded = () => [...(storage.get('lyra-new-version-other-pages')?.keys() ?? [])].map(url => new URL(url).searchParams.get('client'));
const withoutScript = asked => asked.filter(path => path !== '/service-worker.js');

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
    site({ build: 'B' });
    const worker = startWorker('A');
    const navigation = (path, client) => worker.respond(fetchEvent(request(path, 'navigate'), { resultingClientId: client }), rules);
    const file = (client, extra = {}) => worker.respond(fetchEvent({ ...request('/app.css'), ...extra }, { clientId: client }), rules);
    assert.equal(navigation('/', 'early'), null, 'no message, no network');

    press(worker);
    assert.equal(await text(navigation('/orders', 'new-page')), 'shell B');
    assert.equal(await text(file('new-page')), 'css B');
    assert.equal(file('other-tab'), null);
    assert.equal(navigation('/', 'late'), null, 'one navigation only');
    assert.equal(file('new-page', { method: 'POST' }), null);
    assert.equal(file('new-page', { url: 'https://api.test/data' }), null);
    assert.deepEqual(recorded(), [], 'without the option, nothing is recorded in the storage');
});

test('the message is good for a few seconds only', () => {
    site();
    const worker = startWorker('A');
    press(worker);
    now += 10_000;

    assert.equal(worker.respond(fetchEvent(request('/', 'navigate')), rules), null);
});

test('without the option, a network that fails falls back to the worker and keeps no client; only the last clients are kept', async () => {
    site({ mode: 'offline' });
    const worker = startWorker('A');
    const file = client => worker.respond(fetchEvent(request('/app.css'), { clientId: client }), rules);
    press(worker);
    assert.equal(await loadPlainly(worker, '/', 'offline-page'), 'shell A');
    assert.equal(file('offline-page'), null);

    storage.clear();
    press(worker);
    assert.equal((await worker.respond(fetchEvent(request('/', 'navigate')), rules)).type, 'error', 'with no cache at all, a network error');

    server.mode = '';
    for (let page = 0; page < 21; page++) {
        press(worker);
        await loadPlainly(worker, '/', `page-${page}`);
    }

    assert.equal(file('page-0'), null, 'the oldest client is forgotten');
    assert.equal(await text(file('page-20')), 'css A');
});

test('a 4xx or 500 is shown as the server sent it; 502, 503 and 504 fall back to the worker; one request each time', async () => {
    site();
    const worker = startWorker('A');
    await load(worker, '/', 'page of A');
    server.build = 'B';
    await load(worker, '/', 'page of B');
    for (const status of [400, 401, 403, 404, 410, 500, 501, 502, 503, 504]) {
        server.mode = status;
        const replaced = status >= 502;
        const [navigation, navigated] = await asking(() => load(worker, '/report', 'refused'));
        assert.equal(navigation, replaced ? 'shell A' : `HTTP ${status}`, `${status}, a navigation`);
        assert.deepEqual(withoutScript(navigated), ['/report'], `${status}, a navigation, one request`);
        for (const page of ['page of A', 'page of B']) {
            const [answer, asked] = await asking(() => ask(worker, '/api/report', page));
            assert.equal(answer, `HTTP ${status}`, `${status}, a request of the ${page}`);
            assert.deepEqual(asked, ['/api/report'], `${status}, a request of the ${page}, one request`);
        }

        assert.equal(await ask(worker, '/app.css', 'page of B'), replaced ? 'css A' : `HTTP ${status}`);
        press(worker);
        assert.equal(await loadPlainly(worker, '/report', 'refused'), replaced ? 'shell A' : `HTTP ${status}`, `${status}, after the button`);
    }

    storage.clear();
    server.mode = 503;
    const [answer, asked] = await asking(() => load(startWorker('A'), '/', 'nothing kept'));
    assert.equal(answer, 'HTTP 503', "nothing in the cache: the server's answer");
    assert.deepEqual(withoutScript(asked), ['/'], 'rules that end in a fetch ask nothing more');
    assert.equal(await load(worker, '/', 'nothing kept', every, async () => { throw new Error('nothing'); }), 'HTTP 503');
});

test('with everyNavigation, every navigation gives the build of the server, without the message', async () => {
    site();
    const worker = startWorker('A');
    assert.equal(worker.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: 'x' }), rules), null, 'without the option, the worker answers');
    assert.equal(await load(worker, '/', 'load-1'), 'shell A');
    server.build = 'B';
    for (const [path, client] of [['/', 'load-2'], ['/orders/42', 'load-3']]) {
        assert.equal(await load(worker, path, client), 'shell B', path);
        assert.equal(await ask(worker, '/app.css', client), 'css B');
        assert.equal(await ask(worker, '/late.B.js', client), 'late B');
    }

    assert.equal(worker.respond(fetchEvent(request('/', 'navigate', { method: 'POST' })), rules, every), null);
    assert.equal(worker.respond(fetchEvent({ ...request('/', 'navigate'), url: 'https://other.test/' }), rules, every), null);
    assert.equal(worker.respond(fetchEvent(request('/', 'navigate')), rules, { everyNavigation: 'yes' }), null, 'only true turns it on');
    const { resultingClientId: _, ...older } = fetchEvent(request('/', 'navigate'));
    assert.equal(worker.respond(older, rules, every), null, 'a browser that does not name the page a navigation opens');
});

test('page A open, B deployed: the page keeps the files of A, hashed, fixed and imported late, after the worker stopped too', async () => {
    for (const sameShell of [false, true]) {
        site({ sameShell });
        let worker = startWorker('A');
        await load(worker, '/', 'page A');
        server.build = 'B';
        for (const state of ['deployed', 'deployed, the worker started again']) {
            const label = what => `${state}, ${sameShell ? 'the same shell in both builds' : 'a shell per build'}: ${what}`;
            assert.equal(await ask(worker, '/late.A.js', 'page A'), 'late A', label('the hashed file'));
            assert.equal(await ask(worker, '/late.A.js', 'page A', { cache: 'no-cache', destination: 'script' }), 'late A', label('its late import'));
            assert.equal(await ask(worker, '/app.css', 'page A'), 'css A', label('the fixed name'));
            assert.deepEqual((await asking(() => ask(worker, '/app.css', 'page A')))[1], [], label('a file the worker holds costs no request'));
            assert.equal(await ask(worker, '/app.css', 'open before the worker'), 'css A', label('the page of the first visit'));
            assert.equal(await ask(worker, '/version.json', 'page A', { cache: 'no-store' }), 'B', label('the banner reads the version deployed'));
            assert.equal(await ask(worker, '/missing.js', 'page A'), 'HTTP 404', label('a file no build has'));

            assert.equal(await load(worker, '/', 'page B'), shellOf('B'));
            assert.equal(await ask(worker, '/app.css', 'page B'), 'css B', label('a page opened now, beside it'));
            worker = startWorker('A');
        }
    }
});

test('a version file the worker holds is still read from the network by the banner', async () => {
    site({ build: 'B' });
    storage.get('app-A').set('https://app.test/version.json', new Response('A'));
    const worker = startWorker('A');
    assert.equal(await ask(worker, '/version.json', 'page A', { cache: 'no-store' }), 'B');
    assert.equal(await ask(worker, '/version.json', 'page A', { cache: 'reload' }), 'B');
    assert.equal(await ask(worker, '/version.json', 'page A'), 'A');
});

test('a page of another build stays on it after the worker stopped, whatever the number of tabs', async () => {
    site({ build: 'B' });
    let worker = startWorker('A');
    for (let tab = 0; tab < 30; tab++) {
        await load(worker, '/', `tab-${tab}`);
    }

    // A worker of the page (new Worker) has a client of its own, and stays on the same build.
    const started = worker.respond(fetchEvent(request('/late.B.js'), { clientId: 'tab-0', resultingClientId: 'its worker' }), rules, every);
    assert.equal(await text(started), 'late B');
    await Promise.all(background);

    worker = startWorker('A');
    for (let tab = 0; tab < 30; tab++) {
        assert.equal(await ask(worker, '/app.css', `tab-${tab}`), 'css B', `tab ${tab}, the worker started again`);
    }

    assert.equal(await ask(worker, '/app.css', 'its worker'), 'css B');
});

test('two deployments in a row, and the worker of B taking over: a page of B keeps B', async () => {
    for (const sameShell of [false, true]) {
        site({ build: 'B', sameShell });
        let worker = startWorker('A');
        await load(worker, '/', 'page B');
        install('B');
        server.build = 'C';
        assert.equal(await ask(worker, '/late.B.js', 'page B'), 'late B', 'the hashed file the server no longer has, held by the waiting worker');
        assert.equal(await ask(worker, '/late.Z.js', 'page B'), 'HTTP 404');
        await Promise.all(background);

        storage.delete('app-A');
        worker = startWorker('B');
        assert.equal(await load(worker, '/', 'page C'), shellOf('C'));
        assert.equal(await ask(worker, '/app.css', 'page B'), 'css B', 'the worker of B knows its page');
        assert.equal(await ask(worker, '/app.css', 'page C'), 'css C');
        assert.equal(await ask(worker, '/late.C.js', 'page C'), 'late C');
    }
});

test('a worker that names no build relies on the shell, the button and the newer worker found', async () => {
    site({ build: 'B', sameShell: true });
    let worker = startWorker();
    await load(worker, '/', 'first');
    assert.equal(await ask(worker, '/app.css', 'first'), 'css A', 'nothing tells the builds apart: one whole build');
    press(worker);
    await load(worker, '/', 'pressed');
    assert.equal(await ask(worker, '/app.css', 'pressed'), 'css B');

    worker = startWorker(undefined, { waiting: {} });
    await load(worker, '/', 'found');
    assert.equal(await ask(worker, '/app.css', 'found'), 'css B');

    worker = startWorker();
    const named = { everyNavigation: true, build: 'build-A' };
    await load(worker, '/', 'named', named);
    const file = worker.respond(fetchEvent(request('/app.css'), { clientId: 'named' }), rules, named);
    assert.equal(await text(file), 'css B', 'options.build names it');
});

test('a page started from the cache keeps the cached build when the server is back, after the worker stopped too', async () => {
    site();
    let worker = startWorker('A');
    server.mode = 'offline';
    for (const path of ['/', '/orders/42']) {
        assert.equal(await load(worker, path, 'offline page'), 'shell A', path);
    }

    server.mode = '';
    server.build = 'B';
    for (let start = 0; start < 2; start++) {
        assert.equal(await ask(worker, '/app.css', 'offline page'), 'css A');
        assert.equal(await ask(worker, '/late.A.js', 'offline page'), 'late A');
        assert.equal(await ask(worker, '/api/orders', 'offline page'), 'orders B', 'what the cache does not hold comes from the network');
        worker = startWorker('A');
    }

    assert.equal(await load(worker, '/', 'reloaded page'), 'shell B', 'the next navigation takes the newest build');
});

test('offline, a navigation whose fallback finds nothing gets the cached shell', async () => {
    site({ mode: 'offline' });
    const worker = startWorker('A');
    for (const own of [req => caches.match(req), async () => { throw new Error('offline'); }, async () => new Response('', { status: 503 })]) {
        assert.equal(await load(worker, '/orders/42', 'started offline', every, own), 'shell A');
    }

    assert.equal(await ask(worker, '/app.css', 'started offline', {}, req => caches.match(req)), 'css A');
    await assert.rejects(ask(worker, '/missing.js', 'started offline'), TypeError, 'only a navigation gets the shell');

    storage.set('app-A', new Map([['https://app.test/', new Response('the root')]]));
    assert.equal(await load(worker, '/orders/42', 'started offline'), 'the root', 'a cache that holds the root only');
});

test('a server that accepts and never answers: the cached build after the bound; without one, the wait goes on', async () => {
    const realTimeout = globalThis.setTimeout;
    const bounds = [];
    globalThis.setTimeout = (callback, ms, ...args) => {
        bounds.push(ms);
        return realTimeout(callback, 0, ...args);
    };
    try {
        site();
        const worker = startWorker('A');
        server.mode = 'silent';
        const [answer, asked] = await asking(() => Promise.race([
            load(worker, '/orders/42', 'silent'),
            new Promise(resolve => realTimeout(resolve, 500, 'still waiting'))
        ]));
        assert.equal(answer, 'shell A');
        assert.deepEqual(bounds, [5000]);
        assert.deepEqual(withoutScript(asked), ['/orders/42'], 'the rules do not ask the silent server again');
        server.mode = '';
        server.build = 'B';
        assert.equal(await ask(worker, '/app.css', 'silent'), 'css A', 'the page keeps the build it started with');

        storage.clear();
        let settle;
        globalThis.fetch = (input, options) => typeof input === 'string' || options?.signal?.aborted || input.signal?.aborted
            ? serverFetch(input, options)
            : new Promise(resolve => settle = resolve);
        const waiting = load(worker, '/', 'nothing kept');
        await new Promise(resolve => realTimeout(resolve, 20));
        settle(answerOf('/'));
        assert.equal(await waiting, 'shell B');
    } finally {
        globalThis.setTimeout = realTimeout;
    }
});

test('an immutable file of another build comes from the HTTP cache at the next launches; the others are asked again', async () => {
    site({ build: 'B' });
    const worker = startWorker('A');
    const launch = async client => {
        await load(worker, '/', client);
        const counts = [];
        for (const [path, cache] of [['/late.B.js', 'default'], ['/late.B.js', 'no-cache'], ['/app.css', 'default'], ['/api/orders', 'default'], ['/dated.txt', 'default'], ['/version.json', 'no-store']]) {
            const [, asked] = await asking(() => ask(worker, path, client, { cache }));
            counts.push(`${path} ${cache} ${asked.length}`);
        }

        return counts;
    };
    const others = ['/app.css default 1', '/api/orders default 1', '/dated.txt default 2', '/version.json no-store 1'];
    assert.deepEqual(await launch('first'), ['/late.B.js default 1', '/late.B.js no-cache 0', ...others]);
    assert.deepEqual(await launch('second'), ['/late.B.js default 0', '/late.B.js no-cache 0', ...others]);
});

test('the script of the worker not read says nothing of the build: the page keeps to the cached one, whole', async () => {
    site({ sameShell: true, build: 'B' });
    const worker = startWorker('A');
    const scriptAnswers = answer => (input, options) => typeof input === 'string' ? answer() : serverFetch(input, options);
    for (const [client, answer] of [['failed', async () => { throw new TypeError('Failed to fetch'); }], ['refused', async () => new Response('', { status: 500 })]]) {
        globalThis.fetch = scriptAnswers(answer);
        await load(worker, '/', client);
        assert.equal(await ask(worker, '/app.css', client), 'css A', client);
    }

    globalThis.fetch = scriptAnswers(async () => new Response('', { status: 404 }));
    await load(worker, '/', 'removed');
    assert.equal(await ask(worker, '/app.css', 'removed'), 'css B', 'a script gone from the server is no longer this build');
});

test('an answer that opens no page of the application is not compared', async () => {
    site({ build: 'B' });
    const worker = startWorker('A');
    const cutOff = Object.assign(new Response('', { headers: html }), { clone: () => ({ text: async () => { throw new Error('cut off'); } }) });
    for (const [client, answer] of [
        ['redirected', Object.defineProperty(new Response('', { headers: html }), 'type', { value: 'opaqueredirect' })],
        ['downloaded', new Response('a file', { headers: { 'Content-Type': 'application/pdf' } })],
        ['untyped', new Response(new Uint8Array(1))],
        ['cut off', cutOff]
    ]) {
        globalThis.fetch = async input => typeof input === 'string' ? serverFetch(input) : answer;
        assert.equal(await worker.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: client }), rules, every), answer);
    }

    await Promise.all(background);
    assert.deepEqual(recorded(), []);
});

test('the records of pages closed for a day are removed, those of open pages stay', async () => {
    site({ build: 'B' });
    const worker = startWorker('A');
    const open = async client => {
        await load(worker, '/', client);
        await Promise.all(background);
    };
    await open('closed');
    await open('open');
    clientsOpen.add('open');
    now += 24 * 60 * 60 * 1000;
    await open('the same day');
    now += 1;
    await open('today');
    assert.deepEqual(recorded(), ['open', 'the same day', 'today']);
});

test('a storage that refuses the record: the page is known until the worker stops, then counts as of its build', async () => {
    site({ build: 'B' });
    const { has, open } = caches;
    const refused = async () => { throw new Error('storage refused'); };
    Object.assign(caches, { has: refused, open: refused });
    try {
        const worker = startWorker('A');
        await load(worker, '/', 'refused storage');
        assert.equal(await ask(worker, '/app.css', 'refused storage'), 'css B');
        assert.equal(await ask(startWorker('A'), '/app.css', 'refused storage'), 'css A');
    } finally {
        Object.assign(caches, { has, open });
    }
});

test('the name of the build is compared whole, and the button takes the network whatever the names say', async () => {
    const versions = [['1.0.1', '1.0.10', B => `const BUILD = '${B}';`], ['1.0.1', '11.0.1', B => `/* ${B} */`], ['1', '11', B => B],
        ['1.0.1', '1.0.1-beta', B => `"${B}"`], ['k3Jd+9aQ', 'k3Jd+9aQ/', B => `/* Manifest version: ${B} */`]];
    for (const [a, b, script] of versions) {
        site({ sameShell: true });
        let deployed = a;
        globalThis.fetch = (input, options) => typeof input === 'string' ? Promise.resolve(new Response(script(deployed))) : serverFetch(input, options);
        const worker = startWorker();
        const named = { everyNavigation: true, build: a };
        const css = client => text(worker.respond(fetchEvent(request('/app.css'), { clientId: client }), rules, named));
        await load(worker, '/', 'before', named);
        await css('before');
        server.build = 'B';
        assert.equal(await css('before'), 'css A', `${a}: its own name is found`);
        deployed = b;
        await load(worker, '/', 'after', named);
        assert.equal(await css('after'), 'css B', `${a}, then ${b}`);
        deployed = a;
        press(worker);
        await load(worker, '/', 'pressed', named);
        assert.equal(await css('pressed'), 'css B', 'the button, while the script still names the running build');
    }
});

test('a slow navigation the rules send to the network is waited for, never replaced nor cut', async () => {
    const realTimeout = globalThis.setTimeout;
    globalThis.setTimeout = (callback, ms, ...args) => realTimeout(callback, 0, ...args);
    try {
        const own = async req => new URL(req.url).pathname.startsWith('/api/') ? fetch(req) : rules(req);
        for (const options of [every, null]) {
            site();
            const worker = startWorker('A');
            let answer;
            let signal;
            globalThis.fetch = (input, init) => typeof input === 'string' || init === undefined
                ? serverFetch(input, init)
                : new Promise(resolve => { answer = resolve; signal = init.signal; });
            press(worker);
            const report = load(worker, '/api/export', 'report', options, own);
            assert.equal(await Promise.race([report, new Promise(resolve => realTimeout(resolve, 50, 'still waiting'))]), 'still waiting');
            assert.equal(signal.aborted, false);
            answer(new Response('the report', { headers: html }));
            assert.equal(await report, 'the report');
            assert.equal(signal.aborted, false);

            press(worker);
            assert.equal(await load(worker, '/orders/42', 'page', options, own), 'shell A', 'an address of the application');
            assert.equal(signal.aborted, true);
            press(worker);
            assert.equal(await load(worker, '/orders/42', 'page', options, req => caches.match(req)), 'shell A', 'rules that find nothing');
        }
    } finally {
        globalThis.setTimeout = realTimeout;
    }
});

// The comparison of a page's build, with the bound of its first files run by hand, and the digests it compares given in
// the order the test says: they come from another thread, at a moment no pause can tell. `compared` waits until the
// document and the shell of the worker are both known, and all that follows from it has run; `hold` keeps every digest
// until the function it returns is called. `settled` pauses only to see that an answer does not come.
async function underBound(action) {
    const realTimeout = globalThis.setTimeout;
    const { digest } = crypto.subtle;
    const bounds = [];
    let held = null;
    let known = 0;
    let bothKnown;
    const both = new Promise(resolve => bothKnown = resolve);
    crypto.subtle.digest = async (...given) => {
        const result = await digest.apply(crypto.subtle, given);
        await held;
        if (++known === 2) {
            bothKnown();
        }

        return result;
    };
    const compared = async () => {
        assert.notEqual(await answered(both), 'no answer', 'the two digests never came');
        await settle();
    };
    const hold = () => {
        let release;
        held = new Promise(resolve => release = resolve);
        return release;
    };
    globalThis.setTimeout = (callback, ms) => {
        bounds.push({ callback, ms });
        return bounds.length;
    };
    const pause = () => new Promise(resolve => realTimeout(resolve, 10));
    const settled = promise => Promise.race([promise, pause().then(() => 'waiting')]);
    try {
        await action(settled, () => bounds.filter(({ ms }) => ms === 1000).forEach(({ callback }) => callback()), { compared, hold });
    } finally {
        globalThis.setTimeout = realTimeout;
        crypto.subtle.digest = digest;
    }
}

test('a document still arriving holds its first files for a second only, then they come from its server', async () => {
    await underBound(async (settled, expire) => {
        site({ build: 'B', sameShell: true });
        let worker = startWorker('A');
        let end;
        const stream = new ReadableStream({ start: controller => {
            controller.enqueue(new TextEncoder().encode('the sh'));
            end = () => controller.close();
        } });
        globalThis.fetch = (input, init) => input.mode === 'navigate' ? Promise.resolve(new Response(stream, { headers: html })) : serverFetch(input, init);
        await worker.respond(fetchEvent(request('/', 'navigate'), { resultingClientId: 'streamed' }), rules, every);
        const first = ask(worker, '/app.css', 'streamed');
        assert.equal(await settled(first), 'waiting');
        expire();
        assert.equal(await answered(first), 'css B');
        end();
        worker = startWorker('A');
        assert.equal(await ask(worker, '/app.css', 'streamed'), 'css B', 'after the worker stopped too');
    });
});

test('a script of the worker that is slow holds the first files for a second only, and leaves the page whole', async () => {
    await underBound(async (settled, expire, { compared }) => {
        site({ sameShell: true });
        const worker = startWorker('A');
        let signal;
        globalThis.fetch = (input, init) => typeof input === 'string'
            ? new Promise((_, reject) => { signal = init.signal; signal.addEventListener('abort', () => reject(signal.reason)); })
            : serverFetch(input, init);
        await load(worker, '/', 'slow script');
        const first = ask(worker, '/app.css', 'slow script');
        await compared();
        assert.equal(await settled(first), 'waiting');
        server.build = 'B';
        expire();
        assert.equal(await answered(first), 'css A');
        await Promise.all(background);
        assert.equal(signal.aborted, true, 'the read is let go');
    });
});

test('a document not known within the second counts as of another build, for good: all its files come from the server', async () => {
    for (const build of ['A', 'B']) {
        await underBound(async (settled, expire, { compared, hold }) => {
            site({ sameShell: true });
            const worker = startWorker('A');
            const release = hold();
            await load(worker, '/', 'late digest');
            const first = ask(worker, '/app.css', 'late digest');
            assert.equal(await settled(first), 'waiting');
            server.build = build;
            expire();
            await settle();
            release();
            await compared();
            assert.equal(await answered(first), `css ${build}`);
            await Promise.all(background);
            assert.deepEqual(recorded(), ['late digest']);
            const [again, asked] = await asking(() => ask(worker, '/app.css', 'late digest'));
            assert.equal(again, `css ${build}`, 'the digest known since then changes nothing');
            assert.deepEqual(asked, ['/app.css'], 'from the server, not from the cache');
            assert.equal(await ask(startWorker('A'), '/app.css', 'late digest'), `css ${build}`, 'after the worker stopped too');
        });
    }
});

test('a server changing builds: a document of A stays with the files of A when the manifest of B names another index.html', async () => {
    const manifestOf = hash => `self.assetsManifest = ${JSON.stringify({ version: 'build-B', assets: [{ hash: 'sha256-x', url: 'app.css' }, { hash, url: 'index.html' }] }, null, 2)};`;
    for (const [manifest, expected, what] of [
        [manifestOf('sha256-of/B='), 'css A', 'another index.html'],
        [manifestOf('sha256-of/A='), 'css B', 'the same index.html in both builds'],
        ['<html>the shell</html>', 'css B', 'an answer that is no manifest'],
        [null, 'css B', 'no manifest on the server']
    ]) {
        site({ sameShell: true, build: 'B' });
        const worker = startWorker('A');
        globalThis.self.assetsManifest.assets = [{ hash: 'sha256-of/A=', url: 'index.html' }];
        globalThis.fetch = (input, init) => manifest && String(input).endsWith('/service-worker-assets.js') ? Promise.resolve(new Response(manifest)) : serverFetch(input, init);
        await load(worker, '/', 'page');
        assert.equal(await ask(worker, '/app.css', 'page'), expected, what);
    }
});

test('a part of a file of a page of another build is asked with the request itself, which keeps its Range header', async () => {
    site({ build: 'B' });
    const worker = startWorker('A');
    await load(worker, '/', 'page');
    const part = request('/film', 'no-cors', { headers: new Headers({ Range: 'bytes=0-' }) });
    const asked = [];
    globalThis.fetch = async (...given) => {
        asked.push(given);
        return new Response('part', { status: 206, headers: { 'Last-Modified': 'Mon, 21 Dec 2026 10:00:00 GMT' } });
    };
    const answer = await worker.respond(fetchEvent(part, { clientId: 'page' }), rules, every);
    assert.equal(answer.status, 206);
    assert.deepEqual(asked, [[part]]);
});

test('a browser without what tells pages apart ignores the option; the static methods of AbortSignal are not needed', async () => {
    site({ build: 'B' });
    const { crypto } = globalThis;
    const { abort, timeout } = AbortSignal;
    try {
        Object.assign(AbortSignal, { abort: undefined, timeout: undefined });
        const worker = startWorker('A');
        await load(worker, '/', 'page B');
        assert.equal(await ask(worker, '/app.css', 'page B'), 'css B');
        server.mode = 'offline';
        assert.equal(await load(worker, '/', 'offline'), 'shell A');

        server.mode = '';
        Object.defineProperty(globalThis, 'crypto', { configurable: true, value: {} });
        const navigation = fetchEvent(request('/', 'navigate'), { resultingClientId: 'x' });
        assert.equal(worker.respond(navigation, rules, every), null);
        press(worker);
        assert.equal(await text(worker.respond(navigation, rules, every)), 'shell B', 'the button does not need it');
    } finally {
        Object.defineProperty(globalThis, 'crypto', { configurable: true, value: crypto });
        Object.assign(AbortSignal, { abort, timeout });
    }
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

test('editable content is compared by its markup: a change that leaves its text alone stays unsaved', () => {
    page.trackInput();
    const content = innerHTML => {
        const editor = { tagName: 'DIV', innerHTML, get textContent() { return this.innerHTML.replace(/<[^>]*>/g, ''); }, isConnected: true, closest: () => editor };
        return editor;
    };
    const edit = (editor, markup) => {
        document.dispatch('beforeinput', { isTrusted: true, target: editor });
        editor.innerHTML = markup;
        document.dispatch('input', { isTrusted: true, target: editor });
    };

    const bold = content('Bonjour');
    edit(bold, '<b>Bonjour</b>');
    assert.equal(page.hasUnsavedInput(), true, 'a word made bold has the same text and is not saved');
    edit(bold, 'Bonjour');
    assert.equal(page.hasUnsavedInput(), false, 'the markup put back is nothing to lose');

    const emptied = content('');
    edit(emptied, 'x');
    edit(emptied, '<br>');
    assert.equal(page.hasUnsavedInput(), false, 'the line break a browser leaves in emptied content is no value');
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
