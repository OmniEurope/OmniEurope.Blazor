// The probes' service worker (eng/scripts-probe/new-version-auto.mjs), served by the probe host only
// (eng/Serve-StaticWithHeaders.mjs, /__probe/service-worker.js) and never published with the showcase. It is the worker an
// application writes for OmniNewVersionBanner (see omni-new-version-worker.js): it imports the package's helper, lets it
// answer the banner's message and the navigation that follows, and takes control of the open pages at once so the probe
// does not wait for a second load. Every other request goes to the network as without a worker. Registered with
// `silent=1`, it is a worker that does not import the helper's message handling: it never answers the banner.
self.importScripts('/_content/OmniEurope.Blazor/omni-new-version-worker.js');
if (!new URL(self.location.href).searchParams.has('silent')) {
    self.addEventListener('message', event => OmniNewVersion.handleMessage(event));
}

self.addEventListener('fetch', event => {
    const newest = OmniNewVersion.respond(event, request => fetch(request));
    if (newest) {
        event.respondWith(newest);
    }
});
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));
