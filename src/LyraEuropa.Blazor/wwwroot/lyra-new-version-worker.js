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
// index.html finds nothing for '/' or '/orders/42'. Only GET requests of the worker's own origin are concerned.
//
// The banner's button. The page asks the worker in control for LYRA_LOAD_FROM_NETWORK and reloads as soon as it
// answers. The next navigation, within a few seconds, is then answered from the network instead of the running build's
// cache, and so are the requests of the page that navigation creates (its client), so the newest index.html does not
// run beside the running build's copies of the files whose names carry no hash (stylesheets, scripts, settings). One
// navigation only: a plain reload of another tab keeps the build it runs. Those clients are kept in memory, the last
// few only: a worker the browser stopped while idle forgets them, and the later requests of those pages are answered by
// the worker's own rules. The option below has neither limit.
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
// every navigation this worker handles asks the network first, and so does every request of every page, except the
// pages whose navigation the fallback answered: those are answered by the fallback first, then the network, so a page
// started from the cache keeps the cached build when the server comes back. Only those pages are recorded, in a cache of
// their own (STORE below), because the browser stops an idle worker and its memory with it; a page without a record is a
// page of the network, whatever the number of tabs. The new build's worker may delete that cache with the previous
// build's when it activates: the pages it recorded then ask the network. A browser that does not give the fetch event's
// resultingClientId records nothing: its pages started from the cache ask the network again once the server is back.
//
// When the network does not answer. A request that fails (offline, the server gone), or that the server answers 502, 503
// or 504 (a deployment in progress), is answered by the fallback. For a navigation whose fallback finds nothing, fails
// or gives such a status itself, the cached index.html of the worker's scope answers, or its root, whatever the cache.
// With nothing at all, the server's own answer is given, else a network error. Every other answer is given as the server
// sent it, 404 and 500 included: the host must therefore answer the application's deep links with its shell.
//
// What stays possible: a page of the network that loses the network gets its later files from the cache, which still
// holds the previous build until the new worker has replaced it.
(function (scope) {
    'use strict';

    const MESSAGE = 'LYRA_LOAD_FROM_NETWORK';
    const NAVIGATION_WINDOW_MS = 10000;
    const CLIENTS_KEPT = 20;
    const STORE = 'lyra-new-version-cached-pages';
    const RECORD_KEPT_MS = 24 * 60 * 60 * 1000;
    // Bad gateway, service unavailable, gateway timeout: the server is being replaced.
    const UNAVAILABLE = new Set([502, 503, 504]);

    let networkNavigationUntil = 0;
    const newestBuildClients = new Set();
    // The clients the fallback answered: the record, read from its cache once per start of the worker.
    let cachedPages = null;

    function keepClient(clientId) {
        newestBuildClients.add(clientId);
        while (newestBuildClients.size > CLIENTS_KEPT) {
            newestBuildClients.delete(newestBuildClients.values().next().value);
        }
    }

    // The client and the time are in the address of the record, so that reading the keys is enough.
    function recordAddress(clientId, since) {
        return new URL(`lyra-new-version/cached-page?client=${encodeURIComponent(clientId)}&since=${since}`, scope.registration.scope).href;
    }

    async function readCachedPages() {
        const pages = new Map();
        try {
            // Nothing is created in the storage of an application that never started offline.
            if (await scope.caches.has(STORE)) {
                const store = await scope.caches.open(STORE);
                for (const { url } of await store.keys()) {
                    const record = new URL(url).searchParams;
                    pages.set(record.get('client'), Number(record.get('since')));
                }
            }
        } catch (error) {
            console.debug('[lyra-new-version] cached pages not read:', error);
        }

        return pages;
    }

    async function recordCachedPage(clientId) {
        const pages = await (cachedPages ??= readCachedPages());
        const now = Date.now();
        pages.set(clientId, now);
        try {
            const store = await scope.caches.open(STORE);
            await store.put(recordAddress(clientId, now), new Response(''));
            // The records of pages closed long ago. A page kept by the back-forward cache is not listed among the
            // clients, but never for a day.
            for (const [id, since] of pages) {
                if (now - since > RECORD_KEPT_MS && !await scope.clients.get(id)) {
                    pages.delete(id);
                    await store.delete(recordAddress(id, since));
                }
            }
        } catch (error) {
            // This worker still knows the page; its next start will not.
            console.debug('[lyra-new-version] cached page not recorded:', error);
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

    // The application's shell, wherever this origin's caches hold it.
    async function cachedShell() {
        return await scope.caches.match(new URL('index.html', scope.registration.scope).href)
            ?? await scope.caches.match(scope.registration.scope);
    }

    async function fromNetwork(event, fallback, every) {
        const request = event.request;
        const navigation = request.mode === 'navigate';
        const created = navigation ? event.resultingClientId : '';
        let refused = null;
        const newest = await usable(async () => refused = await fetch(request, { cache: 'no-cache' }));
        if (newest) {
            if (created && !every) {
                keepClient(created);
            }

            return newest;
        }

        const own = await usable(() => fallback(request)) ?? (navigation ? await usable(cachedShell) : null);
        if (own && created && every) {
            await recordCachedPage(created);
        }

        return own ?? refused ?? Response.error();
    }

    // A request of a page, with everyNavigation: a page the fallback answered keeps to the fallback, and so does a
    // worker it starts, whose own requests come from a client of their own.
    async function forPage(event, fallback) {
        const pages = await (cachedPages ??= readCachedPages());
        if (!pages.has(event.clientId)) {
            return fromNetwork(event, fallback, true);
        }

        if (event.resultingClientId) {
            await recordCachedPage(event.resultingClientId);
        }

        return await usable(() => fallback(event.request)) ?? fetch(event.request);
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
        // which the worker answers by its own rules.
        respond(event, fallback, options) {
            const request = event.request;
            if (request.method !== 'GET' || new URL(request.url).origin !== scope.location.origin) {
                return null;
            }

            const every = options?.everyNavigation === true;
            if (request.mode === 'navigate') {
                if (!every && Date.now() >= networkNavigationUntil) {
                    return null;
                }

                networkNavigationUntil = 0;
                return fromNetwork(event, fallback, every);
            }

            if (every) {
                return forPage(event, fallback);
            }

            return event.clientId && newestBuildClients.has(event.clientId) ? fromNetwork(event, fallback, false) : null;
        }
    };
}(self));
