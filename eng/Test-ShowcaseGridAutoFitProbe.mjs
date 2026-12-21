// Drives the fit to content of a data grid column in the published showcase, in a real Chromium
// through CDP with trusted input events: a double click on the column edge, the long value of a
// virtualized row far off screen, the column that opts out, a drag then Enter on the handle. It fails
// on any console error or Content Security Policy violation, the showcase being served with
// `style-src 'self'`.
//
// Usage: node Test-ShowcaseGridAutoFitProbe.mjs --endpoint http://127.0.0.1:<cdp port> --url http://127.0.0.1:<site port>/
// The browser (started with --remote-debugging-port) and the static server are the caller's.


import { check, openShowcaseSession, pause, probeOptions } from './ShowcaseCdp.mjs';

const { endpoint, siteUrl } = probeOptions('Test-ShowcaseGridAutoFitProbe.mjs');
const { send, evaluate, waitFor, mouse, start: startShowcase, finish } = await openShowcaseSession(endpoint, 'AutoFit');


const grid = '#demo-grid-capped-long';
const longText = 'Établissement public de coopération intercommunale du Grand Est';
const headerWidth = key => evaluate(`document.querySelector('${grid} th[data-lyra-col="${key}"]').getBoundingClientRect().width`);
const handleCenter = key => evaluate(`(() => { const box = document.querySelector('${grid} th[data-lyra-col="${key}"] .lyra-data-grid__resize-handle').getBoundingClientRect(); return { x: box.left + box.width / 2, y: box.top + box.height / 2 }; })()`);
const doubleClick = async point => {
  await mouse('mouseMoved', point, { button: 'none' });
  await mouse('mousePressed', point, { clickCount: 1 });
  await mouse('mouseReleased', point, { clickCount: 1 });
  await mouse('mousePressed', point, { clickCount: 2 });
  await mouse('mouseReleased', point, { clickCount: 2 });
};
// Width the long value needs in a cell of this grid: the text laid out with the cell's own font and
// padding, measured on a canvas, independently of lyra-grid.js and without touching the page's styles.
const neededWidth = () => evaluate(`(() => {
  const cell = document.querySelector('${grid} tbody td[data-lyra-col="Applicant"]');
  const style = getComputedStyle(cell);
  const context = document.createElement('canvas').getContext('2d');
  context.font = [style.fontStyle, style.fontWeight, style.fontSize, style.fontFamily].join(" ");
  return context.measureText(${JSON.stringify(longText)}).width + parseFloat(style.paddingInlineStart) + parseFloat(style.paddingInlineEnd);
})()`);
const hasLongText = `[...document.querySelectorAll('${grid} tbody td')].some(cell => cell.textContent.trim() === ${JSON.stringify(longText)})`;

// Starts from the shipped look: the probe that ran before in this browser (the contrast probe) leaves
// its last theme in the showcase storage, and the widths measured below depend on the theme's font.
await startShowcase(siteUrl);
await pause(1500);
await evaluate("Blazor.navigateTo('/components/data-grid-variants')");
await waitFor('la grille virtualisée de la vitrine', `document.querySelectorAll('${grid} tbody tr[data-lyra-row-index]').length > 3`);
await evaluate(`document.querySelector('${grid}').scrollIntoView({ block: 'center' })`);
await pause(300);
const results = [];

// Where the gesture is offered: Demandeur follows the grid, Référence opts out; both keep the drag.
const handles = await evaluate(`(() => {
  const read = key => { const handle = document.querySelector('${grid} th[data-lyra-col="' + key + '"] .lyra-data-grid__resize-handle'); return { autofit: handle.hasAttribute('data-lyra-autofit'), drag: handle.hasAttribute('data-lyra-drag') }; };
  return { reference: read('Reference'), applicant: read('Applicant') };
})()`);
check(handles.applicant.autofit && handles.applicant.drag, `Poignée Demandeur inattendue : ${JSON.stringify(handles.applicant)}.`);
check(!handles.reference.autofit && handles.reference.drag, `Poignée Référence inattendue : ${JSON.stringify(handles.reference)}.`);
results.push('options grille et colonne');

// The long value lives in row 7777, never rendered at this point.
check(!(await evaluate(hasLongText)), 'La valeur longue est déjà dans la page : le test ne prouverait rien.');
const needed = await neededWidth();
const before = await headerWidth('Applicant');
check(before < needed, `La colonne est déjà assez large (${before} px pour ${needed} px) : le test ne prouverait rien.`);

const referenceBefore = await headerWidth('Reference');
await doubleClick(await handleCenter('Reference'));
await pause(500);
const referenceAfter = await headerWidth('Reference');
check(Math.abs(referenceAfter - referenceBefore) < 1, `Référence (AutoFit="false") a changé au double clic : ${referenceBefore} puis ${referenceAfter} px.`);
results.push('colonne retirée inchangée');

await doubleClick(await handleCenter('Applicant'));
await waitFor('l\'ajustement de Demandeur', `document.querySelector('${grid} th[data-lyra-col="Applicant"]').getBoundingClientRect().width >= ${needed}`);
await pause(500);
const fitted = await headerWidth('Applicant');
check(fitted >= needed && fitted <= needed + 8, `Largeur ajustée ${fitted} px pour un besoin de ${needed} px.`);
results.push(`double clic ${Math.round(before)} -> ${Math.round(fitted)} px (besoin ${Math.round(needed)} px)`);

// Scroll the long row into the window: its cell is not clipped.
await evaluate(`(() => { const viewport = document.querySelector('${grid} .lyra-data-grid__viewport'); viewport.scrollTop = viewport.scrollHeight * 7776 / 10000; })()`);
await waitFor('la ligne D-07777', hasLongText);
const clip = await evaluate(`(() => { const cell = [...document.querySelectorAll('${grid} tbody td')].find(candidate => candidate.textContent.trim() === ${JSON.stringify(longText)}); return { scroll: cell.scrollWidth, client: cell.clientWidth }; })()`);
check(clip.scroll <= clip.client, `La valeur longue reste coupée : ${clip.scroll} px pour ${clip.client} px.`);
results.push('ligne 7777 entière');

// The drag still works on its own, then Enter on the focused handle fits the column again.
const start = await handleCenter('Applicant');
await mouse('mouseMoved', start, { button: 'none' });
await mouse('mousePressed', start);
for (let step = 1; step <= 10; step++) {
  await mouse('mouseMoved', { x: start.x - (step * 20), y: start.y }, { buttons: 1 });
  await pause(16);
}
await mouse('mouseReleased', { x: start.x - 200, y: start.y });
await pause(500);
const dragged = await headerWidth('Applicant');
check(dragged < fitted - 150, `Le glisser n'a pas réduit la colonne : ${fitted} puis ${dragged} px.`);
await evaluate(`document.querySelector('${grid} th[data-lyra-col="Applicant"] .lyra-data-grid__resize-handle').focus()`);
await send('Input.dispatchKeyEvent', { type: 'rawKeyDown', key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13 });
await send('Input.dispatchKeyEvent', { type: 'keyUp', key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13 });
await waitFor('l\'ajustement au clavier', `document.querySelector('${grid} th[data-lyra-col="Applicant"]').getBoundingClientRect().width >= ${needed}`);
results.push(`glisser ${Math.round(dragged)} px puis Entrée ${Math.round(await headerWidth('Applicant'))} px`);

// A second fit of a column already fitted keeps its width: the measurement reads the content, never
// the width the column has now.
const refitBefore = await headerWidth('Applicant');
await doubleClick(await handleCenter('Applicant'));
await pause(800);
const refitAfter = await headerWidth('Applicant');
check(Math.abs(refitAfter - refitBefore) < 1, `Un nouvel ajustement a changé la largeur : ${refitBefore} puis ${refitAfter} px.`);
results.push(`nouvel ajustement stable à ${Math.round(refitAfter)} px`);

// The default, with no gesture and no width from the host: #demo-grid-fit sits in a 22rem frame that
// gives each of its two columns less than the longest package name. Name sizes itself to its
// longest value, header included, and shows it whole; Description (Truncate) keeps its share, ends in
// an ellipsis and shows its whole value in the tooltip; a width declared by the host or chosen by
// dragging still wins over the content.
const fit = '#demo-grid-fit';
await evaluate(`document.querySelector('${fit}').scrollIntoView({ block: 'center' })`);
await waitFor('la grille à la largeur du contenu', `document.querySelectorAll('${fit} tbody td[data-lyra-col="Name"]').length === 3`);
await pause(600);
const fitCells = key => evaluate(`[...document.querySelectorAll('${fit} tbody td[data-lyra-col="${key}"]')].map(cell => ({ text: cell.textContent.trim(), scroll: cell.scrollWidth, client: cell.clientWidth, width: cell.getBoundingClientRect().width }))`);
const fitWidth = key => evaluate(`document.querySelector('${fit} th[data-lyra-col="${key}"]').getBoundingClientRect().width`);
const neededFor = async text => evaluate(`(() => {
  const cell = document.querySelector('${fit} tbody td[data-lyra-col="Name"]');
  const style = getComputedStyle(cell);
  const context = document.createElement('canvas').getContext('2d');
  context.font = [style.fontStyle, style.fontWeight, style.fontSize, style.fontFamily].join(" ");
  return context.measureText(${JSON.stringify(text)}).width + parseFloat(style.paddingInlineStart) + parseFloat(style.paddingInlineEnd);
})()`);
const names = await fitCells('Name');
const longestName = names.map(cell => cell.text).sort((left, right) => right.length - left.length)[0];
const neededName = await neededFor(longestName);
const frameShare = await evaluate(`document.querySelector('${fit} table').getBoundingClientRect().width / 2`);
check(frameShare + 10 < neededName, `Le cadre donne ${frameShare} px à chaque colonne pour un besoin de ${neededName} px : le test ne prouverait rien.`);
check(names.every(cell => cell.scroll <= cell.client + 1 && cell.width >= neededName - 1), `Une valeur de Paquet est coupée : ${JSON.stringify(names)} pour un besoin de ${neededName} px.`);
const descriptions = await fitCells('Description');
check(descriptions.every(cell => cell.scroll > cell.client + 20), `La colonne Truncate n'est pas coupée : ${JSON.stringify(descriptions)}.`);
results.push(`largeur au contenu : « ${longestName} » entier (${Math.round(names[0].width)} px pour un besoin de ${Math.round(neededName)} px, ${Math.round(frameShare)} px dans la part), Truncate coupée (${Math.round(descriptions[0].client)} px pour ${descriptions[0].scroll} px)`);

// The cut cell shows its whole value in the package tooltip.
const descriptionPoint = await evaluate(`(() => { const box = document.querySelector('${fit} tbody td[data-lyra-col="Description"]').getBoundingClientRect(); return { x: box.left + box.width / 2, y: box.top + box.height / 2 }; })()`);
await mouse('mouseMoved', { x: descriptionPoint.x - 40, y: descriptionPoint.y }, { button: 'none' });
await mouse('mouseMoved', descriptionPoint, { button: 'none' });
await waitFor('l\'infobulle de la cellule coupée', `document.querySelector('.lyra-title-tooltip')?.textContent.trim() === ${JSON.stringify(descriptions[0].text)}`);
results.push('infobulle de la cellule coupée');

// The frame shrinks below what the columns need: the table keeps their widths and scrolls sideways
// instead of squeezing the Truncate column to nothing.
const squeeze = await evaluate(`(async () => {
  const box = document.querySelector('${fit}').closest('#demo-grid-fit-box');
  const viewport = document.querySelector('${fit} .lyra-data-grid__viewport');
  box.style.maxInlineSize = '8rem';
  await new Promise(resolve => setTimeout(resolve, 500));
  const state = {
    name: document.querySelector('${fit} th[data-lyra-col="Name"]').getBoundingClientRect().width,
    description: document.querySelector('${fit} th[data-lyra-col="Description"]').getBoundingClientRect().width,
    client: viewport.clientWidth,
    scroll: viewport.scrollWidth
  };
  box.style.maxInlineSize = '';
  await new Promise(resolve => setTimeout(resolve, 500));
  return state;
})()`);
check(squeeze.name >= neededName - 1 && squeeze.description >= 120 && squeeze.scroll > squeeze.client, `Cadre trop étroit : ${JSON.stringify(squeeze)}.`);
results.push(`cadre trop étroit : défilement latéral (${Math.round(squeeze.scroll)} px pour ${Math.round(squeeze.client)} px), Truncate gardée à ${Math.round(squeeze.description)} px`);

// A grid that is hidden measures nothing: a change of its content while it is out of the layout (a
// hidden tab) must not shrink its columns to their padding, and they are intact once it is shown.
const nameFitted = await fitWidth('Name');
const hidden = await evaluate(`(async () => {
  const box = document.querySelector('${fit}').closest('#demo-grid-fit-box');
  const cell = document.querySelector('${fit} tbody td[data-lyra-col="Name"]');
  box.style.display = 'none';
  const marker = document.createTextNode('');
  cell.append(marker);
  await new Promise(resolve => setTimeout(resolve, 400));
  // Read while the grid is still hidden: the shown grid would grow back by itself when it is laid out again.
  const whileHidden = document.querySelector('${fit} col[data-lyra-col="Name"]').style.getPropertyValue('--lyra-col-width');
  marker.remove();
  box.style.display = '';
  await new Promise(resolve => setTimeout(resolve, 600));
  return { whileHidden, shown: document.querySelector('${fit} th[data-lyra-col="Name"]').getBoundingClientRect().width };
})()`);
const hiddenWidth = hidden.shown;
check(parseFloat(hidden.whileHidden) === nameFitted && Math.abs(hiddenWidth - nameFitted) < 1, `Une grille masquée a perdu sa largeur : ${nameFitted} px, puis ${hidden.whileHidden} masquée et ${hiddenWidth} px affichée.`);
results.push(`grille masquée pendant un changement de contenu : largeur gardée (${Math.round(hiddenWidth)} px)`);

// A width chosen by dragging wins over the content, and the fit does not give it back.
const nameHandle = await evaluate(`(() => { const box = document.querySelector('${fit} th[data-lyra-col="Name"] .lyra-data-grid__resize-handle').getBoundingClientRect(); return { x: box.left + box.width / 2, y: box.top + box.height / 2 }; })()`);
await mouse('mouseMoved', nameHandle, { button: 'none' });
await mouse('mousePressed', nameHandle);
for (let step = 1; step <= 6; step++) {
  await mouse('mouseMoved', { x: nameHandle.x - (step * 10), y: nameHandle.y }, { buttons: 1 });
  await pause(16);
}
await mouse('mouseReleased', { x: nameHandle.x - 60, y: nameHandle.y });
await pause(700);
const nameDragged = await fitWidth('Name');
const draggedCells = await fitCells('Name');
check(nameDragged < nameFitted - 40, `Le glisser n'a pas réduit Paquet : ${nameFitted} puis ${nameDragged} px.`);
check(draggedCells.filter(cell => cell.text === longestName).every(cell => cell.scroll > cell.client + 20), `Le contenu a repris la largeur choisie : ${JSON.stringify(draggedCells)}.`);
results.push(`largeur choisie au glisser gardée (${Math.round(nameFitted)} -> ${Math.round(nameDragged)} px, valeurs coupées)`);

// A width declared by the host wins as well: Demandeur of the narrow grid is 11rem and stays cut.
await evaluate(`document.querySelector('#demo-grid-narrow').scrollIntoView({ block: 'center' })`);
await pause(600);
const declared = await evaluate(`(() => { const cell = document.querySelector('#demo-grid-narrow tbody td[data-lyra-col="Applicant"]'); return { scroll: cell.scrollWidth, client: cell.clientWidth, width: cell.getBoundingClientRect().width, rem: parseFloat(getComputedStyle(document.documentElement).fontSize) }; })()`);
check(Math.abs(declared.width - 11 * declared.rem) < 2 && declared.scroll > declared.client, `La largeur déclarée n'est pas tenue : ${JSON.stringify(declared)}.`);
results.push(`largeur déclarée tenue (${Math.round(declared.width)} px, valeur coupée)`);

// The room a table wider than its columns leaves goes to a data column, never to the selection column
// (table-layout: fixed shares it over every column that has a width). The advanced grid selects rows
// and freezes Référence; in a 906 px window every column is fitted to its content, so none is left at
// auto to take that room. A host minimum far wider than the frame (as a grid of many declared columns
// gets) is set on its viewport, then put back.
const advanced = '#demo-grid-advanced';
await send('Emulation.setDeviceMetricsOverride', { width: 906, height: 900, deviceScaleFactor: 1, mobile: false });
await evaluate("Blazor.navigateTo('/components/data-grid-advanced')");
await waitFor('la grille avancée de la vitrine', `document.querySelectorAll('${advanced} tbody td[data-lyra-col]').length > 1`);
await evaluate(`document.querySelector('${advanced}').scrollIntoView({ block: 'center' })`);
await pause(600);
const advancedCols = await evaluate(`[...document.querySelectorAll('${advanced} colgroup > col')].map(col => ({ key: col.getAttribute('data-lyra-col'), fill: col.hasAttribute('data-lyra-fill'), declared: col.getAttribute('data-lyra-width'), width: col.style.getPropertyValue('--lyra-col-width'), measured: Math.round(col.getBoundingClientRect().width) }))`);
check(advancedCols.some(col => col.fill) && advancedCols.every(col => col.key === null || col.width !== '' || col.fill), `Aucune colonne ne prend la place laissée : ${JSON.stringify(advancedCols)}.`);
const spare = await evaluate(`(async () => {
  const table = document.querySelector('${advanced} table.lyra-data-grid__table');
  const viewport = table.parentElement;
  const select = table.querySelector('col.lyra-data-grid__col--select');
  const fill = table.querySelector('col[data-lyra-fill]');
  const control = parseFloat(getComputedStyle(select).inlineSize);
  const before = { select: select.getBoundingClientRect().width, fill: fill.getBoundingClientRect().width };
  const host = viewport.style.getPropertyValue('--lyra-grid-table-min');
  const minimum = viewport.clientWidth + 1000;
  viewport.style.setProperty('--lyra-grid-table-min', minimum + 'px');
  await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
  const after = { select: select.getBoundingClientRect().width, fill: fill.getBoundingClientRect().width, table: table.getBoundingClientRect().width };
  viewport.style.setProperty('--lyra-grid-table-min', host);
  return { control, minimum, key: fill.getAttribute('data-lyra-col'), before, after };
})()`);
check(spare.after.table >= spare.minimum - 1, `Le tableau n'a pas pris le minimum demandé : ${JSON.stringify(spare)}.`);
check(Math.abs(spare.before.select - spare.control) < 0.5 && Math.abs(spare.after.select - spare.control) < 0.5,
  `La colonne de sélection a pris la place laissée : ${JSON.stringify(spare)}.`);
check(spare.after.fill >= spare.before.fill + 900, `La place laissée n'est pas allée à la colonne ${spare.key} : ${JSON.stringify(spare)}.`);
await send('Emulation.clearDeviceMetricsOverride');
results.push(`place laissée à ${spare.key} (${Math.round(spare.before.fill)} -> ${Math.round(spare.after.fill)} px), sélection gardée à ${Math.round(spare.after.select)} px`);

await finish(async () => {
  const probes = await evaluate(`document.querySelectorAll('${grid} table:not(.lyra-data-grid__table), ${grid} div[aria-hidden="true"], ${fit} table:not(.lyra-data-grid__table), ${fit} div[aria-hidden="true"]').length`);
  return [[probes === 0, `${probes} sonde(s) de mesure restée(s) dans la grille.`]];
});
console.log(`Sonde ajustement de colonne validée : ${results.join(', ')} ; aucune violation CSP, aucune sonde restée, console sans erreur.`);
