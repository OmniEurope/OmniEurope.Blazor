// The service worker half of LyraNewVersionBanner, for the application's own worker to import:
//
//     self.importScripts('_content/LyraEuropa.Blazor/lyra-new-version-worker.js');
//     self.addEventListener('message', event => LyraNewVersion.handleMessage(event));
//
//     // The worker's own rules, in one function: the shell for every navigation ('/', '/orders/42'), the build's
//     // files from the cache, the network for what the cache does not hold.
//     async function ownAnswer(request) {
//         const cached = await caches.match(request.mode === 'navigate' ? 'index.html' : request);
//         return cached ?? fetch(request);
//     }
//
//     self.addEventListener('fetch', event => {
//         if (event.request.method === 'GET') {
//             event.respondWith(LyraNewVersion.respond(event, ownAnswer) ?? ownAnswer(event.request));
//         }
//     });
//
// respond(event, fallback, options) returns the promise of an answer, or null when the worker's own rules answer. Its
// fallback is those same rules (request => response): caches.match(request) alone is not enough, a cache that holds
// index.html finds nothing for '/' or '/orders/42'. It must use the request it is given, not the event's: once the
// network has failed, that request is already aborted, so a fetch(request) at the end of the rules ends at once instead
// of asking the server a second time. Only GET requests of the worker's own origin are concerned.
//
// The banner's button. The page asks the worker in control for LYRA_LOAD_FROM_NETWORK and reloads as soon as it
// answers. The next navigation, within a few seconds, is then answered from the network instead of the running build's
// cache, and so are the requests of the page that navigation creates (its client), so the newest index.html does not
// run beside the running build's copies of the files whose names carry no hash (stylesheets, scripts, settings). One
// navigation only: a plain reload of another tab keeps the build it runs. Without the option below, those clients are
// kept in memory, the last few only: a worker the browser stopped while idle forgets them, and the later requests of
// those pages are answered by the worker's own rules. The option has neither limit.
//
// The worker keeps control meanwhile, and the new build's worker finishes installing behind it and takes over at the
// next start: nothing waits for an activation, which is what made a reload through skipWaiting slow.
//
// Every navigation from the network (option everyNavigation). Without it, a plain reload, a link followed again or a new
// tab is answered by the worker's own rules: a worker that keeps the shell in its cache then starts the running build
// again, although a newer one is deployed, until its own successor takes over. With
//
//     LyraNewVersion.respond(event, ownAnswer, { everyNavigation: true })
//
// every navigation this worker handles asks the network first, and each page keeps the build it started with:
// - The worker holds one build in its cache. A page of that same build is answered by the worker's own rules, so it goes
//   on, lazily loaded files included, after a newer build is deployed.
// - A page of another build (deployed since) asks the network first.
// How the build of a page is known: its document, as the server sent it, is compared with the shell the worker's own
// rules give; and, because an index.html may not change from one build to the next, the worker's script on the server is
// read again at each navigation and must still name the build this worker was installed with: options.build, or by
// default the version of the Blazor assets manifest (self.assetsManifest.version), which the SDK writes into the
// published worker. A difference in either one makes another build. A worker that names no build relies on a newer worker
// already found by the browser instead.
// What is kept: only the pages of another build are recorded, in a cache of their own (STORE below), because the browser
// stops an idle worker and its memory with it. A page without a record is of the worker's build: it started from the
// cache, or the network gave that same build, or it was open before this worker took control. The record names the page's
// document and the build it is not, so that a page opened on build B under the worker of build A is known as its own by
// the worker of build B, and keeps B when C is deployed.
//
// Freshness. A navigation is always asked again ('no-cache'). Another file is taken from the HTTP cache when the server
// declares it immutable (a name that carries the hash of its bytes): no request at each launch. The others are asked
// again; a file the host dates without declaring it 'no-cache' costs a second request for that. A request made
// with 'no-store' or 'reload' (the banner's read of the version) always goes to the network first, whatever the page.
//
// When the network does not answer. A request that fails (offline, the server gone), or that the server answers 502, 503
// or 504 (a deployment in progress), is answered by the fallback. For a navigation whose fallback finds nothing, fails
// or gives such a status itself, the cached index.html of the worker's scope answers, or its root, whatever the cache.
// With nothing at all, the server's own answer is given, else a network error. A navigation the server leaves without
// an answer for ANSWER_BOUND_MS gets the same cached answer; without one, it goes on waiting. Every other answer is
// given as the server sent it, 404 and 500 included: the host must therefore answer the application's deep links with
// its shell. One exception: a file the server no longer has (404) and that a cache of this origin holds as immutable is
// given from there; its name says it is the very file asked for.
//
// What is not guaranteed, with the option:
// - a page of the worker's build: a file the worker does not hold comes from the server, so from the build deployed then;
// - a page of another build: a file without a hash comes from the server, so from a third build once that one is
//   deployed; if the network is lost, it comes from the worker's cache. Likewise, a page whose worker was replaced under
//   it (skipWaiting) by another build's gets that build's files without a hash;
// - an index.html the server changes at every request (a nonce) never equals the cached one: its pages are all treated
//   as of another build;
// - a worker that names no build, with an index.html equal in both builds: the first navigation after a deployment may
//   start the cached build, whole; the banner's button and the navigations that follow the new worker's discovery do not;
// - a record that could not be written, or was erased (storage full, cleared, or another script deleting the cache), is
//   lost when the browser stops the worker: that page then counts as of the worker's build, like a frame or a worker
//   without an address of its own (srcdoc, blob:) opened by a page of another build;
// - a browser without resultingClientId on the fetch event (Chrome before 72, Firefox before 65, Safari before 16) cannot
//   tell pages apart: the option is ignored there.
(function (scope) {
    'use strict';

    const MESSAGE = 'LYRA_LOAD_FROM_NETWORK';
    const NAVIGATION_WINDOW_MS = 10000;
    const CLIENTS_KEPT = 20;
    // How long a navigation, or the read of the worker's script, waits for a server that says nothing.
    const ANSWER_BOUND_MS = 5000;
    const STORE = 'lyra-new-version-other-pages';
    const RECORD_KEPT_MS = 24 * 60 * 60 * 1000;
    // Bad gateway, service unavailable, gateway timeout: the server is being replaced.
    const UNAVAILABLE = new Set([502, 503, 504]);
    const IMMUTABLE = /\bimmutable\b/i;
    // A Cache-Control under which the HTTP cache never answers with an old copy.
    const NEVER_STALE = /\b(?:immutable|no-cache|no-store)\b/i;

    let networkNavigationUntil = 0;
    const newestBuildClients = new Set();
    // The pages of another build, by client: the record, read from its cache once per start of the worker.
    let otherPages = null;
    // The pages whose build is being compared, by client: their first requests wait for it.
    const comparing = new Map();
    // The digest of the shell this worker's own rules give, once known.
    let ownShellDigest = null;

    function keepClient(clientId) {
        newestBuildClients.add(clientId);
        while (newestBuildClients.size > CLIENTS_KEPT) {
            newestBuildClients.delete(newestBuildClients.values().next().value);
        }
    }

    // The whole record is in its address, so that reading the keys is enough: the page (client), when it was recorded
    // (since), the digest of its document (shell) and the build it is not (not).
    function recordAddress(clientId, page) {
        const record = new URLSearchParams({ client: clientId, ...page });
        return new URL(`lyra-new-version/other-page?${record}`, scope.registration.scope).href;
    }

    async function readOtherPages() {
        const pages = new Map();
        try {
            // Nothing is created in the storage of an application whose pages were never of another build.
            if (await scope.caches.has(STORE)) {
                const store = await scope.caches.open(STORE);
                for (const { url } of await store.keys()) {
                    const { client, since, shell, not } = Object.fromEntries(new URL(url).searchParams);
                    pages.set(client, { since: Number(since), shell, not });
                }
            }
        } catch (error) {
            console.debug('[lyra-new-version] pages of another build not read:', error);
        }

        return pages;
    }

    const recordedPages = () => otherPages ??= readOtherPages();

    async function recordOtherPage(clientId, shell, not) {
        const pages = await recordedPages();
        const now = Date.now();
        const page = { since: now, shell, not };
        pages.set(clientId, page);
        try {
            const store = await scope.caches.open(STORE);
            await store.put(recordAddress(clientId, page), new Response(''));
            // The records of pages closed long ago. A page kept by the back-forward cache is not listed among the
            // clients, but never for a day.
            for (const [id, old] of pages) {
                if (now - old.since > RECORD_KEPT_MS && !await scope.clients.get(id)) {
                    pages.delete(id);
                    await store.delete(recordAddress(id, old));
                }
            }
        } catch (error) {
            // This worker still knows the page; its next start will not.
            console.debug('[lyra-new-version] page of another build not recorded:', error);
        }
    }

    // What `ask` answers, or null when it finds nothing, fails, or gets the answer of a server being replaced.
    async function usable(ask) {
        try {
            const response = await ask();
            return response && !UNAVAILABLE.has(response.status) ? response : null;
        } catch (error) {
            console.debug('[lyra-new-version] no answer:', error);
            return null;
        }
    }

    // A copy of the request for rules that must not reach the server: a fetch of it fails at once, a cache matches it as
    // usual. A copy of a navigation loses its mode and its destination, which the rules may read.
    function withoutNetwork(request, { mode, destination } = request) {
        const copy = new Request(request, { signal: AbortSignal.abort() });
        return Object.defineProperties(copy, { mode: { value: mode }, destination: { value: destination } });
    }

    // The application's shell, wherever this origin's caches hold it.
    async function cachedShell() {
        return await scope.caches.match(new URL('index.html', scope.registration.scope).href)
            ?? await scope.caches.match(scope.registration.scope);
    }

    // What the worker holds for a request, the server left out.
    async function held(request, fallback) {
        return await usable(() => fallback(request)) ?? (request.mode === 'navigate' ? await usable(cachedShell) : null);
    }

    async function digestOf(response) {
        const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(await response.text()));
        return [...new Uint8Array(digest)].map(byte => byte.toString(16).padStart(2, '0')).join('');
    }

    // The digest of the shell this worker holds, null when it holds none.
    async function ownShell(fallback) {
        if (ownShellDigest === null) {
            const navigation = withoutNetwork(scope.registration.scope, { mode: 'navigate', destination: 'document' });
            const shell = await held(navigation, fallback);
            ownShellDigest = shell && await digestOf(shell);
        }

        return ownShellDigest;
    }

    // Whether the worker's script on the server still names the build of this worker. An answer that says nothing of the
    // build (no answer, a server error) is no newer build: the page then keeps to one whole build, the cached one.
    async function sameBuildOnServer(build) {
        try {
            const response = await fetch(scope.location.href, { cache: 'no-cache', signal: AbortSignal.timeout(ANSWER_BOUND_MS) });
            return response.status >= 500 || (await response.text()).includes(build);
        } catch (error) {
            console.debug('[lyra-new-version] worker script not read:', error);
            return true;
        }
    }

    // Whether the browser has found a newer worker than this one.
    function newerWorkerFound() {
        const { waiting, installing } = scope.registration;
        return [waiting, installing].some(worker => worker && worker !== scope.serviceWorker);
    }

    // Compares the document the network gave to the page `clientId` with this worker's build, and records the page when
    // it is of another one. sameBuild is the promise of sameBuildOnServer, null when the build has no name.
    async function compare(clientId, document, fallback, build, sameBuild, asked) {
        try {
            const [shell, own] = await Promise.all([digestOf(document), ownShell(fallback)]);
            const same = shell === own && (sameBuild ? await sameBuild : !asked && !newerWorkerFound());
            if (!same) {
                await recordOtherPage(clientId, shell, String(build ?? own));
            }
        } catch (error) {
            // The document broke off while it was read: the page did not start either.
            console.debug('[lyra-new-version] page not compared:', error);
        } finally {
            comparing.delete(clientId);
        }
    }

    // Whether the HTTP cache may have given an answer with these headers without asking the server: it was kept for a
    // time the host gave, or, when the host gave none, for a part of the file's age.
    function mayBeOld(headers) {
        const policy = headers.get('Cache-Control') ?? '';
        return !NEVER_STALE.test(policy) && (/\bmax-age=(?!0\b)/i.test(policy) || headers.has('Expires') || headers.has('Last-Modified'));
    }

    // A file of a page from the network: the HTTP cache may answer for an immutable one, the others are asked again.
    async function newestFile(request) {
        if (request.cache !== 'default' && request.cache !== 'no-cache') {
            return fetch(request);
        }

        const response = await fetch(request, { cache: 'default' });
        return response.ok && mayBeOld(response.headers) ? fetch(request, { cache: 'no-cache' }) : response;
    }

    // The answer, or, for a file the server no longer has, the immutable copy a cache of this origin holds.
    async function orImmutableCopy(request, response) {
        const copy = response.status === 404 ? await usable(() => scope.caches.match(request)) : null;
        return copy && IMMUTABLE.test(copy.headers.get('Cache-Control') ?? '') ? copy : response;
    }

    // A file from the network, else what the worker holds, else the server's own answer.
    async function fileFromNetwork(request, fallback) {
        let refused = null;
        const newest = await usable(async () => refused = await newestFile(request));
        return newest
            ? orImmutableCopy(request, newest)
            : await held(withoutNetwork(request), fallback) ?? refused ?? Response.error();
    }

    // A navigation from the network, else what the worker holds, else the server's own answer. `opened` hears of the
    // document the network gave.
    async function navigationFromNetwork(request, fallback, opened) {
        const leaving = new AbortController();
        let refused = null;
        let bound;
        const asked = usable(async () => refused = await fetch(request, { cache: 'no-cache', signal: leaving.signal }));
        const silent = new Promise(resolve => bound = setTimeout(resolve, ANSWER_BOUND_MS, 'silent'));
        let newest = await Promise.race([asked, silent]);
        clearTimeout(bound);
        if (newest === 'silent') {
            const own = await held(withoutNetwork(request), fallback);
            if (own) {
                leaving.abort();
                return own;
            }

            newest = await asked;
        }

        if (newest) {
            opened(newest);
            return newest;
        }

        return await held(withoutNetwork(request), fallback) ?? refused ?? Response.error();
    }

    // With everyNavigation: the navigation from the network, and the page it opens compared with this worker's build.
    function openPage(event, fallback, build, asked) {
        const clientId = event.resultingClientId;
        // Asked beside the document, so that the page's first files do not wait for one more round trip.
        const sameBuild = build ? sameBuildOnServer(build) : null;
        return navigationFromNetwork(event.request, fallback, document => {
            if (clientId && document.type !== 'opaqueredirect' && /\bhtml\b/i.test(document.headers.get('Content-Type') ?? '')) {
                const compared = compare(clientId, document.clone(), fallback, build, sameBuild, asked);
                comparing.set(clientId, compared);
                event.waitUntil(compared);
            }
        });
    }

    // With everyNavigation: a request of a page, answered by the worker's own rules when the page is of its build.
    async function forPage(event, fallback, build) {
        const { request, clientId, resultingClientId } = event;
        await comparing.get(clientId);
        const page = (await recordedPages()).get(clientId);
        if (page && resultingClientId) {
            // A worker the page starts, whose own requests come from a client of their own, is of the page's build.
            await recordOtherPage(resultingClientId, page.shell, page.not);
        }

        const own = page ? await ownShell(fallback) : null;
        const ofThisBuild = !page || (page.shell === own && page.not !== String(build ?? own));
        if (!ofThisBuild || request.cache === 'no-store' || request.cache === 'reload') {
            return fileFromNetwork(request, fallback);
        }

        return orImmutableCopy(request, await fallback(request) ?? await newestFile(request));
    }

    scope.LyraNewVersion = {
        message: MESSAGE,

        // True when the message was the banner's: the next navigation is then answered from the network, and the
        // page is told so on the port it sent, so it reloads only once this is recorded.
        handleMessage(event) {
            if (event?.data?.type !== MESSAGE) {
                return false;
            }

            networkNavigationUntil = Date.now() + NAVIGATION_WINDOW_MS;
            event.ports?.[0]?.postMessage(true);
            return true;
        },

        // The answer for the banner's navigation and for the requests of the page it created, or, with
        // options.everyNavigation, for every navigation and every request of a page; null for every other request,
        // which the worker answers by its own rules. options.build names the build this worker holds, a text its script
        // contains and that changes with every build (the version of the Blazor assets manifest by default).
        respond(event, fallback, options) {
            const request = event.request;
            if (request.method !== 'GET' || new URL(request.url).origin !== scope.location.origin) {
                return null;
            }

            const every = options?.everyNavigation === true && 'resultingClientId' in event;
            const build = options?.build ?? scope.assetsManifest?.version;
            if (request.mode === 'navigate') {
                const asked = Date.now() < networkNavigationUntil;
                if (!every && !asked) {
                    return null;
                }

                networkNavigationUntil = 0;
                return every
                    ? openPage(event, fallback, build, asked)
                    : navigationFromNetwork(request, fallback, () => event.resultingClientId && keepClient(event.resultingClientId));
            }

            if (every) {
                return forPage(event, fallback, build);
            }

            return event.clientId && newestBuildClients.has(event.clientId) ? fileFromNetwork(request, fallback) : null;
        }
    };
}(self));
