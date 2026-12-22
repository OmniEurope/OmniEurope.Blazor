# CSP contract

## Library guarantee

The code shipped by `LyraEuropa.Blazor` must not:

- emit an HTML `style` attribute;
- inject a `<style>` tag at run time;
- emit an HTML event handler as a string (`onclick="…"`, etc.);
- use `eval`, `new Function` or an equivalent API;
- automatically load a resource from a remote origin.

Only exception, named: `LyraMap` loads its tile images from `LyraMap.TileUrl`, by default `https://tile.openstreetmap.org` (a map does not exist without them; owner decision of 2026-11-19). These are `img` images created by `lyra-map.js`, never a script, a stylesheet or a font: the host that displays a map adds the origin of its tiles to `img-src`, and nothing else (the showcase: `img-src 'self' data: https://tile.openstreetmap.org`). A page without `LyraMap` loads nothing remote.

Dynamic visual variations go through a finite set of CSS classes, `data-*` attributes, ARIA states and, for SVG, allowed geometric or presentation attributes; no inline style is generated. The values that only the browser can know go through the CSSOM (`element.style`), never through an attribute written in the markup: custom properties (`setProperty('--lyra-…')`), standard properties (`style.left`, `style.top`, `style.inlineSize`, `style.insetInlineStart`…) and, for a measurement probe, `style.cssText`. The modules concerned:

- `lyra-grid.js`: height of the virtualized table (a grid spacer row takes its own from the `height` attribute of its cell, without style), log spacers (`--lyra-grid-spacer`), bottom margin set for the time of a fill measurement (`margin-bottom`, as `!important`, removed before painting), width and offset of the frozen columns, column widths and measurement probe of the fit to content (`cssText`), position of the filter panels and of the suggestion list of the `Combo` filter (`--lyra-popover-x`, `--lyra-popover-y`, `--lyra-popover-min`, `--lyra-anchor-x`, `--lyra-anchor-y`, `--lyra-anchor-w`), spacers of `LyraDataList` (`--lyra-data-list-spacer`);
- `lyra-dialog.js`: moving a dragged dialog (`style.left`, `style.top`; never `transform`, which would make the dialog the origin of the fixed surfaces it contains) and, with `FreezeScale`, computed dimensions frozen in pixels on the dialog and its descendants (margins, spacings, borders, through `setProperty` on standard properties), the frozen height being given back (`removeProperty`) to the containers of a row that arrives or leaves; free width of `LyraDialog.Width` (`--lyra-dialog-width`, value checked on the server side: a number and a unit only) and the `data-lyra-dialog-width-ready` mark that ends the transparent wait;
- `lyra-tooltip.js`: position of a tracked or re-framed bubble (`--lyra-tooltip-x`, `--lyra-tooltip-y`…);
- `lyra-theme.js`: tokens of a preset applied to a scope (custom properties, set and removed), `data-lyra-theme-resolved` attribute in system mode;
- `lyra-boot.js`: before Blazor, tokens of the scope snapshot (`LyraThemeScope.SnapshotKey`) set on the root and on the scope, then removed at the handover;
- `lyra-map.js`: position of each tile (`--lyra-map-tile-x`, `--lyra-map-tile-y`) and of each marker (`--lyra-map-x`, `--lyra-map-y`) of `LyraMap`; the paths are SVG `d` attributes;
- `lyra-code-editor.js`: editor height (`--lyra-code-editor-height`);
- `lyra-html-editor.js`: number of lines of the surface (`--lyra-html-editor-rows`);
- `lyra-document-viewer.js`: zoom of the document viewer (`--lyra-document-zoom` on the page area) and size of each page (`--lyra-document-page-width`, `--lyra-document-page-height`), written through `setProperty`;
- `lyra-focus.js`: position of every menu of the common engine, under its trigger or at the pointer (`--lyra-menu-x`, `--lyra-menu-y`), offset of a popover re-framed inside the window (`--lyra-popover-shift-x`) and position of the panel of a date or time picker under its field (`--lyra-picker-x`, `--lyra-picker-y`, set on the panel, which leaves the page with them);
- `lyra-black-hole.js`: color of a theme token read by a hidden probe (`style.color`), removed as soon as read; the backdrop of Trou noir is drawn by WebGL on the `canvas` of `LyraThemeScope`, without style.
- `lyra-pixel-stars.js`: color of two tokens of the Octet backdrop read by a hidden probe (`style.color`), removed as soon as read; the stars are drawn on the 2D `canvas` of `LyraThemeScope` through the canvas API, without style.

`lyra-page-header.js` (title scrolling, collapsing of the badges and actions of the page header when line 1 overflows, at any width) and `lyra-stat-tile.js` (label of `LyraStatTile` reduced then truncated through `data-fit`, whole text in `title`) only measure and toggle attributes; they write no style. `lyra-select-on-focus.js` (`SelectOnFocus` of the text fields) sets its selection through `select()` on entering the field and cancels once the `mouseup` of the click that gave focus; it touches neither attribute nor style.

`lyra-mindmap.js` does not even go through the CSSOM: during a gesture, it writes only SVG attributes (`transform`, `d`, lasso geometry) and classes. CSSOM writes are not subject to `style-src` and no `style` attribute or `<style>` tag is produced; the CSP scan covers these files. The stylesheet `_content/LyraEuropa.Blazor/lyraeuropa.blazor.css` is a static resource that the application can allow through `'self'`.

`LyraMailRenderer` writes `style` attributes in the document it renders: a mail client reads nothing else. This document goes to the application's sender, never into the page; it is built by the AngleSharp DOM on the server side, so that the CSP scan of the sources sees no literal `style` attribute, and the page CSP does not apply to it. The preview of `LyraMailTemplateEditor` shows it without relaxing the policy. The CSP refuses a `style` attribute even in a document read apart by `DOMParser` (observed by the Scripts probe on 2026-10-13): for the preview, the server writes each declaration in `data-lyra-mail-look` instead of `style`. `lyra-mail-preview.js` reads this document with `DOMParser` (no script executed), removes what could execute or load a resource, inserts the elements into a shadow root and renders their declarations through `element.style.cssText`, a CSSOM write. Step 10 of `eng/scripts-probe/requests.mjs` checks the preview under `style-src 'self'`, any CSP violation making it fail.

## Exception: LyraCodeEditor and LyraDiffViewer with Monaco

`LyraCodeEditor` and `LyraDiffViewer`, which shares its Monaco and its script, are the only components that can leave this guarantee, and only if the host asks for it: its `Monaco` engine (by default) loads the Monaco editor that the host serves from its own origin (`MonacoPath`), and Monaco writes `style` elements at run time. The page must then allow `style-src 'unsafe-inline'`; `script-src 'self'` and `worker-src 'self'` are enough, the workers being started from the served file rather than by a `blob:` URL. The package does not embed Monaco and refuses an address on another origin. Under the strict policy, `Engine="LyraCodeEditorEngine.PlainText"` keeps a text area (or, for the comparison, two panes) without Monaco, and it is also the fallback when Monaco does not load. The package files, `lyra-code-editor.js` included, remain covered by the CSP scan without exclusion. Details in [editor-components.md](../editor-components.md).

## Responsibility of the host application

The host must load the static stylesheet and, if it uses the saved appearance or the startup screen, `_content/LyraEuropa.Blazor/lyra-boot.js` as a classic script in the `<head>`, before Blazor (file served from the origin, no inline script, therefore compatible with `script-src 'self'`). It must also define its own CSP headers and avoid passing a `style` attribute or an inline HTML handler. The base components reject these attributes when they arrive through the additional attributes dictionary; the same guard (`CspAttributeGuard`) also refuses `class` and `id` in any case, which go through the `Class` and `Id` parameters.

Indicative validation policy:

```text
default-src 'self';
script-src 'self';
style-src 'self';
img-src 'self' data:;
font-src 'self';
object-src 'none';
base-uri 'self';
frame-ancestors 'none'
```

This policy is a test objective of the library, not a universal header ready to copy for all applications. A WebAssembly host, including an Interactive Auto host that downloads the client runtime, must add the targeted CSP source `'wasm-unsafe-eval'` to `script-src`. It allows WebAssembly compilation without allowing the broader and forbidden source `'unsafe-eval'`.

## State of verification

CI scans the Razor, C#, JavaScript and HTML sources for inline styles, style tags created at run time, HTML `on*=` handlers, `javascript:` URIs, remote static resources, remote imports and dynamic JavaScript evaluations. Fixtures prove that safe Razor constructs remain accepted and that dangerous forms are rejected. The scanner remains a static defense and not a proof of execution.

The WebAssembly probe publishes a `_headers` manifest that notably imposes `frame-ancestors 'none'`; this directive was removed from the `meta` tag, where browsers ignore it. Each static host must apply this manifest or translate it into its native configuration. CI checks its presence in the published artifact.

The `/csp-status` check queries a bounded collector and only exposes the counter. Its empty state before any interactive navigation still does not prove the absence of a violation at run time. A complete proof requires a real browser that waits for interactivity, exercises the components and checks the CSP reports as well as the console.

