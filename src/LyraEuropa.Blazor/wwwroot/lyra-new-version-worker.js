// The service worker half of LyraNewVersionBanner, for the application's own worker to import:
//
//     self.importScripts('_content/LyraEuropa.Blazor/lyra-new-version-worker.js');
//     self.addEventListener('message', event => LyraNewVersion.handleMessage(event));
//
//     // The worker's own rules, in one function: the network for the addresses the server answers itself, the shell for
//     // every other navigation ('/', '/orders/42'), the build's files from the cache, the network for the rest.
//     const SERVER_PATHS = ['/api/', '/signin-'];
//     // The cache the worker's install filled, under the name it gave it (the Blazor template already declares it).
//     const cacheName = `offline-cache-${self.assetsManifest.version}`;
//     async function ownAnswer(request) {
//         if (SERVER_PATHS.some(path => new URL(request.url).pathname.startsWith(path))) return fetch(request);
//         const cached = await caches.match(request.mode === 'navigate' ? 'index.html' : request, { cacheName });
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
// index.html finds nothing for '/' or '/orders/42'. It must use the request it is given, not the event's: when the rules
// are asked what the worker holds, that request is already aborted, so its fetch fails at once and the server is not
// asked a second time. Only GET requests of the worker's own origin are concerned.
//
// The banner's button. The page asks the worker in control for LYRA_LOAD_FROM_NETWORK and reloads as soon as it
// answers. The next navigation, within a few seconds, and the requests of the page it creates (its client) are then
// answered from the network instead of the running build's cache. One navigation only: a plain reload of another tab keeps
// the build it runs. Without the option below, those clients are kept in memory, the last few only, until the browser
// stops the idle worker. The worker keeps control meanwhile and the new build's worker takes over at the next start:
// nothing waits for an activation, which made a reload through skipWaiting slow.
//
// Every navigation from the network: respond(event, ownAnswer, { everyNavigation: true }). Each page keeps the build it
// started with: the worker holds one build in its cache, whose pages its own rules answer; a page of another build
// (deployed since) is answered by the network first. Only the pages of another build are recorded, in a cache (STORE
// below) that outlives the worker: a page without a record started from the cache, or was given by the network as the
// worker's build, or was open before this worker took control. How the build of a page is known, in compare() below:
// - its document, as the server sent it, is not the shell the worker's own rules give: another build;
// - the same document, because an index.html may not change from one build to the next: another build when the worker's
//   script on the server no longer names this worker's build (options.build, or by default self.assetsManifest.version,
//   which the SDK writes into the published worker), or, without a name or an answer, when the browser has found a newer
//   worker; and always after the button;
// - except when the assets manifest on the server names another index.html than this worker's: the document is then of
//   this build, given by a server that is changing builds, and so are its files.
// The first files of a page wait for that, COMPARE_BOUND_MS after its document began to arrive at the most: a document
// still arriving then, or received but whose digest is not known yet, counts as of another build, and its files come
// from the server that sends it.
//
// When the network does not answer. A request that fails, or that the server answers 502, 503 or 504 (a deployment in
// progress), is answered by the worker's own rules, a navigation also by the cached index.html of the scope, or its root,
// when they give nothing. A navigation left without an answer for ANSWER_BOUND_MS gets what the rules hold for it; when
// they send it to the network, it goes on waiting and is not cut. Every other answer is given as the server sent it, 404
// and 500 included, except a file the server no longer has (404) and that a cache of this origin holds as immutable.
//
// What is not guaranteed, and what the application must do or avoid: README.md, "New version banner". Browsers: the syntax
// needs Chrome 80, Firefox 74 or Safari 13.1; the option also needs FetchEvent.resultingClientId (Safari 16) and
// crypto.subtle, and is ignored without them, as pages cannot be told apart.
(function (scope) {
    'use strict';

    const MESSAGE = 'LYRA_LOAD_FROM_NETWORK';
    const NAVIGATION_WINDOW_MS = 10000;
    const CLIENTS_KEPT = 20;
    // How long a navigation waits for a server that says nothing before it gets what the worker holds.
    const ANSWER_BOUND_MS = 5000;
    // How long the first files of a page wait for its build to be known.
    const COMPARE_BOUND_MS = 1000;
    const STORE = 'lyra-new-version-other-pages';
    const RECORD_KEPT_MS = 24 * 60 * 60 * 1000;
    // Bad gateway, service unavailable, gateway timeout: the server is being replaced.
    const UNAVAILABLE = new Set([502, 503, 504]);
    const IMMUTABLE = /\bimmutable\b/i;
    // A Cache-Control under which the HTTP cache never answers with an old copy.
    const NEVER_STALE = /\b(?:immutable|no-cache|no-store)\b/i;
    // The signal of a request that must not reach the server.
    const gone = new AbortController();
    gone.abort();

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

    function recordedPages() {
        otherPages = otherPages ?? readOtherPages();
        return otherPages;
    }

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

    // What `ask` answers; null when it finds nothing, undefined when it fails or gets the answer of a server being replaced.
    async function usable(ask) {
        try {
            const response = await ask();
            return !response ? null : UNAVAILABLE.has(response.status) ? undefined : response;
        } catch (error) {
            console.debug('[lyra-new-version] no answer:', error);
            return undefined;
        }
    }

    // A copy of the request for rules that must not reach the server: a fetch of it fails at once, a cache matches it as
    // usual. A copy of a navigation loses its mode and its destination, which the rules may read.
    function withoutNetwork(request, { mode, destination } = request) {
        const copy = new Request(request, { signal: gone.signal });
        return Object.defineProperties(copy, { mode: { value: mode }, destination: { value: destination } });
    }

    // The application's shell, wherever this origin's caches hold it.
    async function cachedShell() {
        return await scope.caches.match(new URL('index.html', scope.registration.scope).href)
            ?? await scope.caches.match(scope.registration.scope);
    }

    // What the worker holds for a request, the server left out. `expected`: the server may still answer, so the shell does
    // not stand in for an address the worker's rules send to the network.
    async function held(request, fallback, expected = false) {
        const own = await usable(() => fallback(withoutNetwork(request)));
        return own ?? (request.mode === 'navigate' && !(expected && own === undefined) ? await usable(cachedShell) : null);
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

    // The text of an address of the server, null when it does not answer.
    async function textOnServer(address, signal) {
        try {
            const response = await fetch(address, { cache: 'no-cache', signal });
            return response.status < 500 ? await response.text() : null;
        } catch (error) {
            console.debug('[lyra-new-version] not read on the server:', address, error);
            return null;
        }
    }

    // Whether the worker's script on the server still names this worker's build, null when it does not answer. The name is
    // whole: 1.0.1 is not in 1.0.10, nor in 1.0.1-beta.
    async function sameBuildOnServer(build, signal) {
        const name = String(build).replace(/\W/g, '\\$&');
        const script = await textOnServer(scope.location.href, signal);
        return script === null ? null : new RegExp(`(?:^|[^\\w.+/=-])${name}(?![\\w.+/=-])`).test(script);
    }

    const shellHash = manifest => manifest?.assets?.find(asset => asset.url === 'index.html')?.hash;

    // Whether the assets manifest on the server names another index.html than this worker's: the two builds then never
    // give the same document.
    async function otherShellOnServer(signal) {
        const own = shellHash(scope.assetsManifest);
        const text = own ? await textOnServer(new URL('service-worker-assets.js', scope.location.href).href, signal) : null;
        try {
            const deployed = text && shellHash(JSON.parse(text.slice(text.indexOf('{'), text.lastIndexOf('}') + 1)));
            return Boolean(deployed) && deployed !== own;
        } catch (error) {
            console.debug('[lyra-new-version] no assets manifest on the server:', error);
            return false;
        }
    }

    // Compares the document the network gave to the page `clientId` with this worker's build (see the top of this file),
    // and records the page when it is of another one. `sameBuild` is the promise of sameBuildOnServer, or null.
    async function compare(clientId, document, fallback, build, sameBuild, asked, signal) {
        const bound = new Promise(resolve => setTimeout(resolve, COMPARE_BOUND_MS));
        const inTime = answer => Promise.race([answer, bound]);
        try {
            const [shell, own] = await Promise.all([inTime(digestOf(document)), ownShell(fallback)]);
            let other = shell !== own;
            if (!other && (asked || !(await inTime(sameBuild) ?? !(scope.registration.waiting ?? scope.registration.installing)))) {
                other = !await inTime(otherShellOnServer(signal));
            }

            if (other) {
                await recordOtherPage(clientId, shell ?? '', String(build ?? own));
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

    // A file of a page from the network: the HTTP cache may answer for an immutable one, the others are asked again. A part
    // of a file (a video) is asked as it is: a request given options loses its Range header.
    async function newestFile(request) {
        if (request.headers.has('Range') || (request.cache !== 'default' && request.cache !== 'no-cache')) {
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

    // What `ask` gets from the server, else what the worker holds, else the server's own refusal.
    async function networkFirst(request, fallback, ask) {
        let refused = null;
        return await usable(async () => refused = await ask()) ?? await held(request, fallback) ?? refused ?? Response.error();
    }

    const fileFromNetwork = async (request, fallback) =>
        orImmutableCopy(request, await networkFirst(request, fallback, () => newestFile(request)));

    // A navigation, network first. `opened` hears of the document when it is the server's.
    async function navigationFromNetwork(request, fallback, opened) {
        const leaving = new AbortController();
        let document = null;
        let bound;
        const answer = networkFirst(request, fallback, async () => document = await fetch(request, { cache: 'no-cache', signal: leaving.signal }));
        const silent = new Promise(resolve => bound = setTimeout(resolve, ANSWER_BOUND_MS));
        const inTime = await Promise.race([answer, silent]);
        clearTimeout(bound);
        const given = inTime ?? await held(request, fallback, true) ?? await answer;
        if (given !== document) {
            leaving.abort();
        } else if (!UNAVAILABLE.has(given.status)) {
            opened(given);
        }

        return given;
    }

    // With everyNavigation: the navigation from the network, and the page it opens compared with this worker's build.
    function openPage(event, fallback, build, asked) {
        const clientId = event.resultingClientId;
        const reads = new AbortController();
        // Asked beside the document, so that the page's first files do not wait for one more round trip.
        const sameBuild = build && !asked ? sameBuildOnServer(build, reads.signal) : null;
        const answer = navigationFromNetwork(event.request, fallback, document => {
            if (clientId && document.type !== 'opaqueredirect' && /\bhtml\b/i.test(document.headers.get('Content-Type') ?? '')) {
                comparing.set(clientId, compare(clientId, document.clone(), fallback, build, sameBuild, asked, reads.signal));
            }
        });
        event.waitUntil(answer.then(() => comparing.get(clientId)).then(() => reads.abort()));
        return answer;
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
        // which the worker answers by its own rules. options.build names the build this worker holds, a text that stands
        // between quotes or spaces in its script and changes with every build (the version of the assets manifest by default).
        respond(event, fallback, options) {
            const request = event.request;
            if (request.method !== 'GET' || new URL(request.url).origin !== scope.location.origin) {
                return null;
            }

            const every = options?.everyNavigation === true && 'resultingClientId' in event && Boolean(crypto.subtle);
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
