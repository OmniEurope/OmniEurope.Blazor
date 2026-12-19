// The probes' service worker (eng/scripts-probe/new-version-auto.mjs), served by the probe host only
// (eng/Serve-StaticWithHeaders.mjs, /__probe/service-worker.js) and never published with the showcase. It is the worker an
// application writes for OmniNewVersionBanner (see omni-new-version-worker.js): it imports the package's helper, lets it
// answer the banner's message and the navigation that follows, and takes control of the open pages at once so the probe
// does not wait for a second load. Every other request goes to the network as without a worker. Registered with
// `silent=1`, it is a worker that does not import the helper's message handling: it never answers the banner.
// Its own answer when the network fails (the helper's fallback, an application's cache) is a page of its own for
// /__probe/offline, the address the probe host drops; any other request goes to the network again.
const OFFLINE_PATH = '/__probe/offline';
const fallback = request => new URL(request.url).pathname === OFFLINE_PATH
    ? new Response('<!doctype html><html><head><link rel="icon" href="data:,"><title>probe worker fallback</title></head><body>probe worker fallback</body></html>', { headers: { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' } })
    : fetch(request);
self.importScripts('/_content/OmniEurope.Blazor/omni-new-version-worker.js');
if (!new URL(self.location.href).searchParams.has('silent')) {
    self.addEventListener('message', event => OmniNewVersion.handleMessage(event));
}

self.addEventListener('fetch', event => {
    const newest = OmniNewVersion.respond(event, fallback);
    if (newest) {
        event.respondWith(newest);
    }
});
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));
