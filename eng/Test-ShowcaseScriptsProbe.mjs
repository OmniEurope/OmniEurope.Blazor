// PLAN-014, lot JavaScript: drives, in the published showcase and in a real Chromium through CDP, the
// script paths the other probes leave unexecuted, one page at a time, each step acting as a reader
// would and asserting what the page shows after it. With eng/Test-ShowcaseHost.ps1 -JsCoverage, its
// V8 coverage joins the other probes' in eng/Test-JsCoverage.mjs. It fails on any console error or
// Content Security Policy violation, the showcase being served with `style-src 'self'`.
//
// Usage: node Test-ShowcaseScriptsProbe.mjs --endpoint http://127.0.0.1:<cdp port> --url http://127.0.0.1:<site port>/
// The browser (started with --remote-debugging-port) and the static server are the caller's.
// LYRA_SCRIPTS_ONLY=boards,editor runs only those parts, to work on one of them; the probe then says
// so, and a coverage pass run that way executes less, which the gate reports.

import { openShowcaseSession, probeOptions } from './ShowcaseCdp.mjs';
import { boardSteps } from './scripts-probe/boards.mjs';
import { bootSteps } from './scripts-probe/boot.mjs';
import { chartSteps } from './scripts-probe/charts.mjs';
import { chevronSteps } from './scripts-probe/chevrons.mjs';
import { columnSteps } from './scripts-probe/columns.mjs';
import { caretSteps } from './scripts-probe/caret.mjs';
import { comboSteps } from './scripts-probe/combo.mjs';
import { documentViewerSteps } from './scripts-probe/document-viewer.mjs';
import { editorSteps } from './scripts-probe/editor.mjs';
import { focusSteps } from './scripts-probe/focus.mjs';
import { inkSteps } from './scripts-probe/ink.mjs';
import { keySteps } from './scripts-probe/keys.mjs';
import { leakSteps } from './scripts-probe/leaks.mjs';
import { mapSteps } from './scripts-probe/map.mjs';
import { sortableSteps } from './scripts-probe/sortable.mjs';
import { mediaStageSteps } from './scripts-probe/media-stage.mjs';
import { mediaTileSteps } from './scripts-probe/media-tile.mjs';
import { overlaySteps } from './scripts-probe/overlays.mjs';
import { preferenceSteps } from './scripts-probe/preferences.mjs';
import { requestSteps } from './scripts-probe/requests.mjs';
import { selectOnFocusSteps } from './scripts-probe/select-on-focus.mjs';
import { statTileHelpSteps } from './scripts-probe/stat-tile-help.mjs';
import { appMenuVersionSteps } from './scripts-probe/app-menu-version.mjs';
import { structuredDocumentSteps } from './scripts-probe/structured-document.mjs';
import { treeVirtualSteps } from './scripts-probe/tree-virtual.mjs';
import { backToTopSteps } from './scripts-probe/back-to-top.mjs';
import { systemJournalSteps } from './scripts-probe/system-journal.mjs';
import { fileDownloadSteps } from './scripts-probe/file-download.mjs';
import { veilSteps } from './scripts-probe/veil.mjs';
import { touchTooltipSteps } from './scripts-probe/touch-tooltips.mjs';
import { autoReloadSteps } from './scripts-probe/new-version-auto.mjs';

const parts = { overlays: overlaySteps, editor: editorSteps, boards: boardSteps, charts: chartSteps, keys: keySteps, requests: requestSteps, leaks: leakSteps, preferences: preferenceSteps, boot: bootSteps, columns: columnSteps, caret: caretSteps, combo: comboSteps, chevrons: chevronSteps, focus: focusSteps, veil: veilSteps, ink: inkSteps, structured: structuredDocumentSteps, viewer: documentViewerSteps, treevirtual: treeVirtualSteps, mediastage: mediaStageSteps, mediatile: mediaTileSteps, map: mapSteps, sortable: sortableSteps, stathelp: statTileHelpSteps, selectfocus: selectOnFocusSteps, appversion: appMenuVersionSteps, backtotop: backToTopSteps, journal: systemJournalSteps, download: fileDownloadSteps, touchtip: touchTooltipSteps, autoreload: autoReloadSteps };
const only = process.env.LYRA_SCRIPTS_ONLY?.split(',').map(name => name.trim()).filter(Boolean);
// A name that is no part, or a choice that keeps none, would validate a run that drove nothing.
const unknown = only?.filter(name => !Object.hasOwn(parts, name)) ?? [];
if (unknown.length > 0 || (only && only.length === 0)) {
  console.error(`LYRA_SCRIPTS_ONLY refusé : ${unknown.length > 0 ? `partie inconnue ${unknown.join(', ')}` : 'aucune partie choisie'} ; parties : ${Object.keys(parts).join(', ')}.`);
  process.exit(1);
}
const chosen = only ? Object.entries(parts).filter(([name]) => only.includes(name)) : Object.entries(parts);

const { endpoint, siteUrl } = probeOptions('Test-ShowcaseScriptsProbe.mjs');
const session = await openShowcaseSession(endpoint, 'Scripts');
const results = [];

await session.start(siteUrl);
for (const [, run] of chosen) {
  await run(session, results);
}
await session.finish();

const partial = only ? ` (parties ${chosen.map(([name]) => name).join(', ')} seulement)` : '';
console.log(`Sonde des scripts validée${partial} : ${results.join(', ')} ; aucune violation CSP, console sans erreur.`);
