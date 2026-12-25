// Measures, in the published showcase and in a real Chromium through CDP, the size on screen of every
// text of the charts (axes, axis titles, data labels, legends, slice labels, gauge values and range
// navigator graduations) at 320, 375, 768, 1280 and 1920 px. A chart draws in the units of its view box, so a
// size written in those units shrinks with its card: the text must never render under 12 px, no two
// texts of one drawing may overlap, none may leave its chart, and no chart may scroll sideways, in the
// window as in a card narrower than the window (the range navigator chart held in 40rem at 1280 px). From 768 px on,
// every pie asked to name its slices outside keeps each name joined to its slice, none listed under the drawing.
// Fails on any console error or Content
// Security Policy violation. It prints one line per page and width with the smallest size measured.
//
// Usage: node Test-ShowcaseChartTextProbe.mjs --endpoint http://127.0.0.1:<cdp port> --url http://127.0.0.1:<site port>/
// The browser (started with --remote-debugging-port) and the static server are the caller's.

import { check, openShowcaseSession, pause, probeOptions } from './ShowcaseCdp.mjs';

const { endpoint, siteUrl } = probeOptions('Test-ShowcaseChartTextProbe.mjs');
const { evaluate, start, visitAtWidth, finish } = await openShowcaseSession(endpoint, 'ChartText');

const minimum = 12;
const widths = [320, 375, 768, 1280, 1920];
const pages = [
  ['/components/column-charts', '.lyra-chart__svg rect'],
  ['/components/line-charts', '.lyra-range-navigator__ticks text'],
  ['/components/pie-charts', '.lyra-chart__svg path'],
  ['/components/gauges', '.lyra-arc-gauge__svg text']
];

// Every text of every chart of the page: its size on screen (the computed size, in view box units, times
// the scale of its drawing), the pairs that cover each other and the ones that leave their chart. The
// box of a text is narrowed to its glyphs (a line box holds room above and below them).
const measure = () => evaluate(`(() => {
  const small = [], overlaps = [], outside = [], scrolling = [];
  let count = 0, smallest = Infinity;
  const name = (figure, text) => (figure.id || figure.querySelector('svg')?.getAttribute('aria-label') || 'chart') + ' « ' + text + ' »';
  for (const figure of document.querySelectorAll('.lyra-chart, .lyra-arc-gauge')) {
    const frame = figure.getBoundingClientRect();
    if (frame.width === 0) continue;
    if (figure.scrollWidth > figure.clientWidth + 1) scrolling.push(name(figure, figure.scrollWidth + ' px dans ' + figure.clientWidth));
    for (const svg of figure.querySelectorAll('svg.lyra-chart__svg, svg.lyra-arc-gauge__svg, svg.lyra-range-navigator__ticks')) {
      const drawing = svg.getBoundingClientRect();
      const left = Math.min(frame.left - figure.scrollLeft, drawing.left) - 1;
      const right = Math.max(frame.left - figure.scrollLeft + figure.scrollWidth, drawing.right) + 1;
      const boxes = [];
      for (const text of svg.querySelectorAll('text')) {
        if (!text.textContent.trim() || getComputedStyle(text).visibility === 'hidden') continue;
        // While a range navigator shows a range, the labels of the points outside it are sent far above
        // the drawing and cut by its clip path: they are not on screen.
        if (text.closest('[clip-path]') && text.getBoundingClientRect().bottom < drawing.top - drawing.height) continue;
        const matrix = text.getScreenCTM();
        const size = parseFloat(getComputedStyle(text).fontSize) * Math.hypot(matrix.a, matrix.b);
        count++;
        smallest = Math.min(smallest, size);
        if (size < ${minimum} - 0.05) small.push(name(figure, text.textContent) + ' ' + size.toFixed(1) + ' px');
        const box = text.getBoundingClientRect();
        if (box.left < left || box.right > right || box.top < frame.top - 1 || box.bottom > frame.bottom + 1) {
          outside.push(name(figure, text.textContent));
        }
        const turned = Math.abs(matrix.b) > Math.abs(matrix.a);
        const trimX = turned ? box.width * 0.15 : 0.5, trimY = turned ? 0.5 : box.height * 0.15;
        boxes.push({ text: text.textContent, left: box.left + trimX, right: box.right - trimX, top: box.top + trimY, bottom: box.bottom - trimY });
      }
      for (let first = 0; first < boxes.length; first++) {
        for (let second = first + 1; second < boxes.length; second++) {
          const a = boxes[first], b = boxes[second];
          if (a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom) overlaps.push(name(figure, a.text + ' / ' + b.text));
        }
      }
    }
    for (const entry of figure.querySelectorAll('.lyra-chart__legend li, .lyra-range-navigator__values span')) {
      const size = parseFloat(getComputedStyle(entry).fontSize);
      count++;
      smallest = Math.min(smallest, size);
      if (size < ${minimum} - 0.05) small.push(name(figure, entry.textContent.trim()) + ' ' + size.toFixed(1) + ' px');
    }
  }
  return { count, smallest: Math.round(smallest * 10) / 10, small, overlaps, outside, scrolling };
})()`);

// The measure once two readings 400 ms apart agree: the charts lay out again when their size is known.
const settled = async () => {
  let previous = await measure();
  for (let tries = 0; tries < 25; tries++) {
    await pause(400);
    const next = await measure();
    if (JSON.stringify(next) === JSON.stringify(previous)) return next;
    previous = next;
  }
  throw new Error(`Les graphiques ne se stabilisent pas : ${JSON.stringify(previous).slice(0, 400)}.`);
};

await start(siteUrl);
const failures = [];
const lines = [];
const record = (label, found) => {
  lines.push(`${label.padEnd(40)} ${String(found.count).padStart(4)} textes, plus petit ${found.smallest} px, sous ${minimum} px : ${found.small.length}, chevauchements : ${found.overlaps.length}, hors du graphique : ${found.outside.length}, graphiques qui défilent : ${found.scrolling.length}`);
  check(found.count > 0, `Aucun texte de graphique mesuré : ${label}.`);
  for (const [kind, items] of [['sous 12 px', found.small], ['chevauchement', found.overlaps], ['hors du graphique', found.outside], ['défile de côté', found.scrolling]]) {
    if (items.length > 0) failures.push(`${label}, ${kind} (${items.length}) : ${items.slice(0, 6).join(' ; ')}`);
  }
};

for (const width of widths) {
  for (const [path, ready] of pages) {
    await visitAtWidth(width, path, ready);
    record(`${String(width).padStart(4)} px ${path}`, await settled());
    if (path === '/components/pie-charts') {
      const rings = await evaluate(`[...document.querySelectorAll('.lyra-chart')].map(figure => ({
        name: figure.querySelector('svg').getAttribute('aria-label'),
        slices: figure.querySelectorAll('.lyra-chart__pie path, .lyra-chart__donut path').length,
        joined: figure.querySelectorAll('.lyra-chart__pie-labels polyline').length,
        listed: figure.querySelectorAll('.lyra-chart__slice-labels li').length,
        disc: Math.round(figure.querySelector('.lyra-chart__pie, .lyra-chart__donut')?.getBoundingClientRect().height ?? 0)
      })).filter(ring => ring.joined > 0 || ring.listed > 0)`);
      check(rings.length >= 4, `${width} px : ${rings.length} camemberts nommés au lieu de 4 au moins.`);
      lines.push(...rings.map(ring => `        ${ring.name} : ${ring.joined} noms reliés sur ${ring.slices}, ${ring.listed} en liste, disque de ${ring.disc} px`));
      for (const ring of rings) {
        if (ring.joined + ring.listed !== ring.slices) failures.push(`${width} px, noms perdus : ${JSON.stringify(ring)}`);
        if (width >= 768 && ring.joined !== ring.slices) failures.push(`${width} px, noms détachés de leur part : ${JSON.stringify(ring)}`);
      }
    }
  }
}

// A card narrower than the window: the chart of the range navigator held in 40rem (set through the CSSOM).
await visitAtWidth(1280, '/components/line-charts', '.lyra-range-navigator__ticks text');
await evaluate("document.querySelector('#chart-range').parentElement.style.setProperty('max-inline-size', '40rem')");
record('1280 px /components/line-charts (40rem)', await settled());

console.log(lines.join('\n'));
check(failures.length === 0, `Textes de graphique illisibles :\n${failures.join('\n')}`);
await finish();
console.log(`Sonde texte des graphiques validée : aucun texte sous ${minimum} px, aucun chevauchement ni débordement à ${widths.join(', ')} px ; aucune violation CSP, console sans erreur.`);
