// The probes' service worker (eng/scripts-probe/new-version-auto.mjs), served by the probe host only
// (eng/Serve-StaticWithHeaders.mjs, /__probe/service-worker.js) and never published with the showcase. It is the worker an
// application writes for LyraNewVersionBanner (see lyra-new-version-worker.js): it imports the package's helper, lets it
// answer the banner's message and the navigation that follows, and takes control of the open pages at once so the probe
// does not wait for a second load. Every other request goes to the network as without a worker. Registered with
// `silent=1`, it is a worker that does not import the helper's message handling: it never answers the banner.
// Registered with `every=1`, it asks the helper for every navigation from the network (everyNavigation); `build=<name>`
// names the build it holds, which the host writes into the script it serves (see eng/Serve-StaticWithHeaders.mjs).
// Its own answer (the helper's fallback, an application's cache) is a page of its own for /__probe/offline, an address the
// probe host drops, and a text of its own for /__probe/copy, which the host does not have, and for the files of the build A
// of the probe host (/__probe/build/file.txt and file.A.txt); any other request goes to the network again.
const OFFLINE_PATH = '/__probe/offline';
const COPY_PATH = '/__probe/copy';
const BUILD_FILES = ['/__probe/build/file.txt', '/__probe/build/file.A.txt'];
const parameters = new URL(self.location.href).searchParams;
const options = { everyNavigation: parameters.has('every'), build: parameters.get('build') ?? undefined };
if (options.build) {
    // As service-worker-assets.js gives it: the host's manifest of the same name says which index.html its build has.
    self.assetsManifest = { version: options.build, assets: [{ hash: 'sha256-probe', url: 'index.html' }] };
}

const fallback = request => [COPY_PATH, ...BUILD_FILES].includes(new URL(request.url).pathname)
    ? new Response('worker copy', { headers: { 'Content-Type': 'text/plain; charset=utf-8', 'Cache-Control': 'no-store' } })
    : new URL(request.url).pathname === OFFLINE_PATH
    ? new Response('<!doctype html><html><head><link rel="icon" href="data:,"><title>probe worker fallback</title></head><body>probe worker fallback</body></html>', { headers: { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' } })
    : fetch(request);
self.importScripts('/_content/LyraEuropa.Blazor/lyra-new-version-worker.js');
if (!parameters.has('silent')) {
    self.addEventListener('message', event => {
        // Only a page of this origin can reach a service worker; said here too, so that the worker does not rest on it.
        if (event.origin === self.location.origin) {
            LyraNewVersion.handleMessage(event);
        }
    });
}

self.addEventListener('fetch', event => {
    const newest = LyraNewVersion.respond(event, fallback, options);
    if (newest) {
        event.respondWith(newest);
    }
});
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));
