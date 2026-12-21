// The service worker half of LyraNewVersionBanner, for the application's own worker to import:
//
//     self.importScripts('_content/LyraEuropa.Blazor/lyra-new-version-worker.js');
//     self.addEventListener('message', event => LyraNewVersion.handleMessage(event));
//     self.addEventListener('fetch', event => {
//         const newest = LyraNewVersion.respond(event, request => caches.match(request));
//         if (newest) {
//             event.respondWith(newest);
//             return;
//         }
//         // ... the worker's own rules: the shell and the build's files from its cache.
//     });
//
// When the banner's button is pressed, the page asks the worker in control for LYRA_LOAD_FROM_NETWORK and reloads as
// soon as it answers. The next navigation of that window, within a few seconds, is then answered from the network
// instead of the running build's cache, and so are the requests of the page that navigation creates (its client),
// so the newest index.html never runs beside the running build's copies of the files whose names carry no hash
// (stylesheets, scripts, settings). One navigation only: a plain reload of another tab keeps the build it runs. The
// clients are kept in memory, the last few only; a worker stopped while idle forgets them, and those pages fall back
// to the worker's own rules. When the network fails, the fallback the worker gives answers instead (its cache).
//
// The worker keeps control meanwhile, and the new build's worker finishes installing behind it and takes over at the
// next start: nothing waits for an activation, which is what made a reload through skipWaiting slow.
//
// Every navigation from the network (option everyNavigation). Without the message, a plain reload, a link followed
// again or a new tab is answered by the worker's own rules: a worker that keeps the shell in its cache then starts the
// running build again, although a newer one is deployed, until its own successor takes over. With
//
//         const newest = LyraNewVersion.respond(event, request => caches.match(request), { everyNavigation: true });
//
// every navigation of the worker's origin is answered from the network first, as after the message, and so are the
// requests of the page it creates: a load, a reload or a return to the link always runs the build the server holds,
// and the worker's cache only answers when the network fails (offline). The worker's own rules still answer the pages
// whose navigation the network did not answer.
(function (scope) {
    'use strict';

    const MESSAGE = 'LYRA_LOAD_FROM_NETWORK';
    const NAVIGATION_WINDOW_MS = 10000;
    const CLIENTS_KEPT = 20;

    let networkNavigationUntil = 0;
    const newestBuildClients = new Set();

    function keepClient(clientId) {
        newestBuildClients.add(clientId);
        while (newestBuildClients.size > CLIENTS_KEPT) {
            newestBuildClients.delete(newestBuildClients.values().next().value);
        }
    }

    async function fromNetwork(request, fallback, resultingClientId) {
        // Offline or the server gone: the worker's own answer below.
        const response = await fetch(request, { cache: 'no-cache' }).catch(error => {
            console.debug('[lyra-new-version] newest build not reached, the worker answers:', error);
            return null;
        });
        if (response?.ok || response?.type === 'opaqueredirect') {
            if (resultingClientId) {
                keepClient(resultingClientId);
            }

            return response;
        }

        return (await fallback(request)) ?? Response.error();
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

        // The answer from the network for the banner's navigation (every navigation with options.everyNavigation)
        // and for the requests of the page it created; null for every other request, which the worker answers by
        // its own rules. Only GET requests of the worker's own origin are concerned.
        respond(event, fallback, options) {
            const request = event.request;
            if (request.method !== 'GET' || new URL(request.url).origin !== scope.location.origin) {
                return null;
            }

            if (request.mode === 'navigate') {
                if (options?.everyNavigation !== true && Date.now() >= networkNavigationUntil) {
                    return null;
                }

                networkNavigationUntil = 0;
                return fromNetwork(request, fallback, event.resultingClientId);
            }

            return event.clientId && newestBuildClients.has(event.clientId)
                ? fromNetwork(request, fallback, null)
                : null;
        }
    };
}(self));
