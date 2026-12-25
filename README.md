```text
   ██████╗ ██╗      █████╗ ███████╗ ██████╗ ██████╗
   ██╔══██╗██║     ██╔══██╗╚══███╔╝██╔═══██╗██╔══██╗
   ██████╔╝██║     ███████║  ███╔╝ ██║   ██║██████╔╝
   ██╔══██╗██║     ██╔══██║ ███╔╝  ██║   ██║██╔══██╗
   ██████╔╝███████╗██║  ██║███████╗╚██████╔╝██║  ██║
   ╚═════╝ ╚══════╝╚═╝  ╚═╝╚══════╝ ╚═════╝ ╚═╝  ╚═╝
Strict CSP  ·  Accessible  ·  Themeable  ·  24 languages
```

# LyraEuropa.Blazor

**Accessible, themeable Blazor components that run under a strict Content Security Policy.**

[![NuGet](https://img.shields.io/nuget/v/LyraEuropa.Blazor.svg)](https://www.nuget.org/packages/LyraEuropa.Blazor)
[![License: EUPL-1.2](https://img.shields.io/badge/license-EUPL--1.2-blue.svg)](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/LICENSE)

More than 150 components, one static stylesheet, no inline style, no `unsafe-eval`, and a theme you drive end to end with CSS variables. Built for teams that lock down their applications and refuse to trade security or accessibility for a nicer widget.

- **Demo site**: coming soon
- **Documentation**: coming soon
- **Package**: https://www.nuget.org/packages/LyraEuropa.Blazor

## Why LyraEuropa.Blazor

- **Strict CSP by design.** Components never emit `style` attributes, `<style>` tags, or inline event handlers. `default-src 'self'; script-src 'self'; style-src 'self'` is a tested target, not an aspiration.
- **Accessibility built in.** Keyboard navigation, focus containment and restoration, ARIA states, targets of at least 24 px (44 px for the small dedicated controls such as pager, tree and close buttons; grid row actions match the status badge height and rely on the WCAG spacing exception), and reduced-motion support are part of every component, not an option you enable.
- **Fully tokenised theme.** Colours, type, spacing, radii, shadows, and the chart palette are CSS variables. Light and dark modes ship out of the box, with fifteen themes (shape) and fifteen palettes (colour) that combine freely and a three-step density; your own palette is a stylesheet away.
- **Localised from the start.** The texts ship in the 24 official languages of the European Union (French as the neutral culture, then English, Bulgarian, Croatian, Czech, Danish, Dutch, Estonian, Finnish, German, Greek, Hungarian, Irish, Italian, Latvian, Lithuanian, Maltese, Polish, Portuguese, Romanian, Slovak, Slovenian, Spanish and Swedish); override any text through standard .NET resources, or pass your own text to any component.
- **Every Blazor host.** Server, WebAssembly, Interactive Auto, and MAUI Blazor Hybrid, verified on each in continuous integration.
- **Ready-made pages.** `LyraSystemJournalPage` is a whole page for the logs of an application, live updates included: you give it a source, it does the rest. See [docs/system-journal.md](docs/system-journal.md).
- **No JavaScript framework.** A single static stylesheet and a few small JavaScript modules, each loaded on demand by the component that needs it. Nothing to bundle, nothing to trust.

## What is in the box

| Family | Highlights |
| --- | --- |
| Actions | Buttons, split buttons, toggle buttons, copy-to-clipboard button, overflow menus; one `LyraMenuItem` for every menu of the package |
| Layout | Application shell (layout, header, sidebar, body), rows and columns, stacks, cards, accordions, tile grids, fieldsets, settings sections with a danger zone, boot splash, scoped themes |
| Theming | Appearance settings and a movable appearance window (mode, theme, palette, font, backdrop, text size, density, control size, content width), remembered per user |
| Preferences | User preferences service with a browser cache, optional sync to your own database and across tabs; appearance and grid layouts use it |
| Typography | Headings and text with consistent scale and tone |
| Forms | Text, multi-line, numeric and password inputs, checkboxes and switches (nullable too), labels, form fields, template forms with an unsaved-changes guard, form action rows, schema-driven forms, duration picker, cron expression editor, validators |
| Selection | Dropdowns, list boxes, multi-select, autocomplete, radio and checkbox lists, select bars, selectable cards and card groups, rating, sliders, date, time and date-time pickers, colour picker, upload |
| Data | Data grid with virtualisation, sorting, filtering, grouping, paging, frozen columns, column reorder, hide and reset, editing and a loading bar; data lists, trees, pagers, spreadsheet, kanban board, sortable lists and drop zones, log viewer, Markdown export |
| Navigation | Panel menus, profile menus, application menu, sidebars, tabs, steps, breadcrumbs, links, site search, back-to-top button |
| Overlays | Dialogs, notifications, tooltips, popovers, context and overflow menus |
| Feedback | Alerts, badges, status badges and strips, icons, images, country flags, progress and loading bars, logo loader, page veil, skeletons, new-version banner |
| Charts | Line, area, column and horizontal bar series (stackable), pie and donut, arc gauges, with axes, legends, markers, data labels and an accessible data table |
| Scheduling | Scheduler with day, week and month views, timelines, Gantt chart, step timeline |
| Editor | Extensible HTML editor with sanitised output, code editor, diff viewer, code viewer and code block, unified diff, ink canvas, mail template editor, document editor and viewer, special character palette |
| Diagram | Mind map, layered graph layout, commit graph |
| Maps | Tile map without a third-party map library: markers, lines, tile layers, keyboard and touch navigation |
| Media | Video tile for a `MediaStream` the application owns, drawing layer, media stage with a main item and thumbnails |
| Pages | Page header with breadcrumb service, detail shell, login shell, connection overlay, empty state, stat tile, wizard, description list, relative time |

## Getting started

Requires .NET 10 or .NET 11: the package ships `lib/net10.0` (built against the ASP.NET Core 10.0 packages) and `lib/net11.0` (ASP.NET Core 11.0), and NuGet picks the one matching the consuming project. Building this repository itself needs the .NET 11 SDK.

Install the package:

```xml
<PackageReference Include="LyraEuropa.Blazor" Version="1.2.0" />
```

A host that used the package under its former name finds every rename in the [changelog](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/CHANGELOG.md).

Register the services:

```csharp
builder.Services.AddLyraEuropaBlazor();
```

Reference the stylesheet in your host page:

```html
<link rel="stylesheet" href="_content/LyraEuropa.Blazor/lyraeuropa.blazor.css" />
```

Import the namespace in `_Imports.razor`:

```razor
@using LyraEuropa.Blazor.Components
```

Use a component:

```razor
<LyraButton Variant="LyraButtonVariant.Primary" OnClick="SaveAsync">
    Save
</LyraButton>
```

## Unknown parameters

The components capture the attributes they do not declare and write them on their markup, so a parameter that was removed or misspelled would otherwise become an HTML attribute without a word. Two guards stop it:

- **At build time**, the package ships a Roslyn analyzer. `OE0001` is an error, reported at its line in the `.razor` file, for a PascalCase attribute that a LyraEuropa.Blazor component has no parameter for: `LyraBadge has no parameter 'IconName'`. It also reports a lowercase `class` or `id` (write `Class` and `Id`) and any unknown attribute on a component that captures none. Other lowercase HTML attributes (`aria-*`, `data-*`) and `@attributes` splats are never reported.
- **At render time**, the component throws `InvalidOperationException` with the same message for such an attribute, including one that only exists at run time (a dictionary given to `@attributes`), and refuses `class` and `id` in any casing.

A `ProjectReference` to the library does not bring the analyzer packed in the NuGet package. A project that references the source adds one line beside that reference:

```xml
<ProjectReference Include="path/to/src/LyraEuropa.Blazor.Analyzers/LyraEuropa.Blazor.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

Several checkouts (or worktrees) that build the same LyraEuropa.Blazor sources at once do not share its `obj` and `bin`: built from a consumer's `.sln` or `.slnx`, each project of the library writes under `obj/consumers/<solution>-<hash>/` and `bin/consumers/<solution>-<hash>/`, keyed by the consumer's solution directory, so there is nothing to set. A build without a solution (`dotnet build App.csproj`) keeps the shared `obj` and `bin`; such a consumer passes `-p:LyraEuropaConsumerId=<name>` to get its own folders.

## New version banner

`LyraNewVersionBanner` tells a running tab that a newer build is deployed and reloads it on that build. Place it once in the layout, with the version the tab runs and the address that gives the deployed one:

```razor
<LyraNewVersionBanner CurrentVersion="@AppVersion" VersionUrl="appsettings.json" VersionProperty="App.Version" />
```

It reads the address on its first render (every load or reload of the page), then every minute (`CheckInterval`) while the tab is visible and at once when the reader comes back to the tab (visible again, focused, or shown again from the back-forward cache), and shows its Reload button as soon as another version is read. Under a service worker, the button asks the running worker to serve that reload from the network, so the page leaves at once on the new build. The application's worker imports the package's worker script and lets it go first; in a worker that already listens to `fetch`, as the one of the Blazor template does, this listener replaces that one:

```js
self.importScripts('_content/LyraEuropa.Blazor/lyra-new-version-worker.js');
self.addEventListener('message', event => LyraNewVersion.handleMessage(event));

// The worker's own rules, in one function: the network for the addresses the server answers itself, the shell for every
// other navigation ('/', '/orders/42'), the build's files from the cache, the network for what the cache does not hold.
const SERVER_PATHS = ['/api/', '/signin-'];
// `cacheName` is the cache the worker's install filled, under the name it gave it. The worker of the Blazor template
// already declares it, and a second `const` would stop the script; a worker of your own declares it once, above.
async function ownAnswer(request) {
    if (SERVER_PATHS.some(path => new URL(request.url).pathname.startsWith(path))) return fetch(request);
    const cached = await caches.match(request.mode === 'navigate' ? 'index.html' : request, { cacheName });
    return cached ?? fetch(request);
}

self.addEventListener('fetch', event => {
    if (event.request.method === 'GET') {
        event.respondWith(LyraNewVersion.respond(event, ownAnswer, { everyNavigation: true }) ?? ownAnswer(event.request));
    }
});
```

A script of the application that must know the button's reload is about to happen (for example to note that the next load comes from the network) listens to the public `lyra-new-version:reload` event on `window`, never to the banner's CSS classes: `window.addEventListener('lyra-new-version:reload', event => { /* event.detail.version: the deployed version */ });`. It is a `CustomEvent` dispatched synchronously, once per button press, before the service worker is asked and before the page reloads; `OnReload` (`EventCallback<string>`) is raised at the same moment for a .NET host. An automatic reload (`AutoReload`) does not dispatch it.

`respond` returns the promise of an answer, or null when the worker's own rules answer. Its second argument is those same rules, for when the network does not answer; `caches.match(request)` alone is not enough, a cache that holds `index.html` finds nothing for `/` or `/orders/42`.

- **`{ everyNavigation: true }`**: once this worker is in control, every navigation asks the network first, so a load, a reload or a return to the link runs the build the server holds even when the worker keeps the shell in its cache. Each page then keeps the build it started with: a page of the build the worker holds gets its files by the worker's own rules, those it loads late included, after a newer build is deployed; a page of another build gets them from the network. This holds after the browser stopped the idle worker and whatever the number of tabs. Without the option, only the reload of the banner's button takes the network, for the last 20 pages so created and until the browser stops the worker.
- **How the build of a page is known**: its document is compared with the shell the worker holds, and the worker's script, read again on the server at each navigation, must still contain the name of the worker's build. That name is `self.assetsManifest.version` when the worker imports `service-worker-assets.js` (the SDK writes it into the published worker); any other worker gives it as `{ everyNavigation: true, build: '...' }`, the same text in every call, different in every build, and written between quotes or spaces in its script: the name is compared whole (`1.0.1` is found neither in `1.0.10` nor in `v1.0.1`). The banner's button takes the network whatever the names say. The first files of a page wait for this comparison, one second at the most.
- **When the network does not answer**: a request that fails (offline), or that the server answers 502, 503 or 504 (a deployment in progress), gets the worker's own answer; a navigation for which that finds nothing gets the cached `index.html`. With the option, the page so started keeps the cached files until its next navigation, even once the server is back. The rules must use the request they are given (`fetch(request)`, not `fetch(event.request)`): it is already aborted then, so the server is not asked twice.
- **When the server is slow**: a navigation left without an answer for 5 seconds gets what the rules hold for it (the shell). One the rules send to the network (a report, an export, `/signin-...`) is waited for and never cut: list those addresses in the rules, and do not catch their `fetch` to give a page instead, or that page is what the reader gets after 5 seconds.
- **Every other answer is shown as the server sent it**, 404 and 500 included: the host must answer the application's deep links with its shell. A 404 for a file that a cache still holds as `immutable` gets that copy.
- **Freshness**: a file the server declares `immutable` comes from the HTTP cache without a request; any other one the network answers is asked again. Give every response a `Cache-Control`: a file with a date and none costs two requests.

Do not use the option with an `index.html` the server changes at every request (a nonce): it never equals the cached one, so no page is ever answered from the cache while online, and none keeps its build. Avoid `skipWaiting` with it, conditional or not: the option makes it useless (a reload already runs the new build), and an open page whose worker is replaced by another build's gets that build's files without a hash.

Limits, with the option:

- a file the worker does not hold, or a file without a hash asked by a page of another build, comes from the server, so from the build deployed at that moment: after a third deployment, a page of B can get a late file of C under a fixed name;
- while a deployment is changing the files (two servers, or files copied one by one), a document of the new build can get files of the old one that are not hashed, or a 404 for a hashed one, until it is over. A document still of the old build keeps to the old files, provided the published worker's assets manifest is on the server under its name, `service-worker-assets.js`, beside the worker; without it, and with the worker's script already new, it gets the new files;
- a page of another build that loses the network gets its later files from the worker's cache;
- a document still arriving one second after its beginning (sent as a stream, or a very slow network), or received but not yet compared by then (a very busy device), counts as of another build: its files come from the server;
- when the worker's script does not answer within that second, or without a name for the build, and with the same `index.html` in both builds, a navigation after a deployment may start the cached build, whole, until the browser has found the new worker; the banner's button does not;
- while a new worker is taking over, a reload can give the previous build once, whole, the button included; the next reload gives the new one;
- the record of a page of another build (a cache named `lyra-new-version-other-pages`) lost with the storage full or cleared, once the browser has stopped the worker, makes that page count as of the worker's build; so does a frame or a worker without an address of its own (`srcdoc`, `blob:`).

Browsers: the worker script needs Chrome 80, Firefox 74 or Safari 13.1 (its syntax). The option also needs Safari 16 (`FetchEvent.resultingClientId`) and `crypto.subtle`; without one of them it is ignored, and the worker's own rules answer.

Without a service worker, nothing more is needed. Details: [docs/feedback-components.md](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/docs/feedback-components.md).

### Application updates and release notes

One module brings the tabs left open during a deployment onto the new version, without losing what the users typed, and tells them what changed. An application adopts it in four steps:

1. **Write the release notes** for the users (sentences, not commit messages) in `wwwroot/release-notes.json`, newest first, and serve the file, like the runtime settings, with `Cache-Control: no-store` (`LyraReleaseInfo.CacheControl`):

   ```json
   { "entries": [
       { "version": "2.4.0", "date": "2026-12-19", "title": "Exports plus rapides",
         "changes": [ "L'export Excel d'un grand tableau prend deux fois moins de temps." ] } ] }
   ```

   A server that prefers an endpoint answers the same format, with the running version and its deployment moment, from `new LyraReleaseInfo(version, deployedAt, entries).ToJson()`.
2. **Register them**: `builder.Services.AddLyraEuropaReleaseNotes();` (after `AddLyraEuropaBlazor`; `options => options.Url = "..."` for another address).
3. **Reload on its own**: `<LyraNewVersionBanner CurrentVersion="@AppVersion" VersionUrl="appsettings.json" VersionProperty="App.Version" AutoReload="true" />`. A newer deployment then reloads the tab at the first safe moment: no field the user typed into is still unsaved, and the host does not set `HoldReload` (for unsaved work no field shows). Submitting a form does not count as saving (a validation error or a failed save keep the typed value), and neither does a field leaving the DOM (a wizard step not shown, a collapsed section, a dialog closed: its value often waits in the model). A typed field stops counting only when its value, in the page, comes back to the one it had (a save that empties the form), when a navigation to another path finds it out of the page (a change of query or fragment only keeps the page), or when the host tells its save succeeded: `await banner.MarkSavedAsync()` forgets the fields out of the page, and `var mark = await banner.BeginSaveAsync();` before the save then `await banner.MarkSavedAsync(region, mark)` after it forgets the fields of that region (an `ElementReference` around a wizard, a form, a dialog), still shown or not; a field elsewhere in the page, or a key pressed during the save, still counts. `LyraCodeEditor` with the Monaco engine reports its own changes. A tab reloads on its own once per deployed version: a page that comes back still running an older build (a stale cache, a deployment not finished) keeps the banner and its button instead of reloading again. Otherwise the tab waits, at worst until the user presses the button. Out of reach, so covered by `HoldReload`: fields inside an iframe or a closed shadow root; on Blazor Server a `HoldReload` set on the server reaches the page one render later, so an attempt already under way in that short window may still reload. The banner and its button stay meanwhile. On the first load of a new version the banner shows a success alert and a small "Quoi de neuf" window listing the entries the user has not seen, once per version (the browser remembers the version it last ran).
4. **Show the history**: keep `Version` and `DeployedAt` on `LyraAppMenu`. With the release notes registered, the version becomes a button ("Deployed on ..." stays its tooltip) that opens a dialog listing every entry.

## Content Security Policy

The library targets, at minimum, a policy that grants neither `'unsafe-inline'` to `style-src` nor `'unsafe-eval'` to `script-src`. WebAssembly and Interactive Auto hosts add `'wasm-unsafe-eval'` to `script-src` for the .NET runtime itself; nothing broader is required by the rest of the library.

One opt-in exception: `LyraCodeEditor` and `LyraDiffViewer` with their default `Monaco` engine load a Monaco editor served by the host, and Monaco writes `style` elements at runtime, so that page needs `style-src 'unsafe-inline'`. Under the strict policy, `Engine="LyraCodeEditorEngine.PlainText"` keeps a plain text area without Monaco, which is also the fallback when Monaco fails to load. See [docs/contracts/csp-contract.md](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/docs/contracts/csp-contract.md).

## License

LyraEuropa.Blazor is distributed under the [EUPL-1.2](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/LICENSE). The third-party components and their licenses are listed in [NOTICE.md](https://github.com/LyraEuropa/LyraEuropa.Blazor/blob/main/NOTICE.md).
