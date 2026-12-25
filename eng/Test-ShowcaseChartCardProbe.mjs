// Drives the tooltip card of a chart (LyraChart.ShowTooltipCard) in the published showcase, in a real Chromium
// through CDP, at 375, 768, 1280 and 1920 px, light and dark: the card follows the mouse and leaves with it, opens
// on a tap and closes on a tap elsewhere, is reached and moved by the keyboard (arrows, Home, End, Escape), stays
// inside the window and its maximum width, takes the colours of the theme and fades in only without the
// reduced-motion preference. The colour mark of each row is as visible as those of the legend and its ring is whole.
// Reached with Tab from above the window, so that the page scrolls and closes the card, and after Escape, the chart that
// holds the focus still shows it: pixels of its drawing change when the focus leaves it.
// Then, once: a tap in a browser whose click does not say what pressed (Safari before 18.2), the value of the
// keyboard's slider once the range is made shorter, and the chart in a page read from right to left.
// Fails on any console error or Content Security Policy violation.
//
// Usage: node Test-ShowcaseChartCardProbe.mjs --endpoint http://127.0.0.1:<cdp port> --url http://127.0.0.1:<site port>/
// The browser (started with --remote-debugging-port) and the static server are the caller's.

import { check, openShowcaseSession, pause, probeOptions } from './ShowcaseCdp.mjs';

const { endpoint, siteUrl } = probeOptions('Test-ShowcaseChartCardProbe.mjs');
const { send, evaluate, waitFor, start, visitAtWidth, finish, mouse, key, tab } = await openShowcaseSession(endpoint, 'ChartCard');

const chart = '#chart-card';
const bands = `${chart} .lyra-chart__hover-band[data-lyra-card-index]`;
const group = `${chart} .lyra-chart__hover[role="slider"]`;

// The card shown, if any: where it stands in the window and what it says.
const shown = () => evaluate(`(() => {
  const open = [...document.querySelectorAll('.lyra-chart__card:popover-open')];
  if (open.length === 0) return null;
  const card = open[0], box = card.getBoundingClientRect(), style = getComputedStyle(card);
  return {
    open: open.length,
    title: card.querySelector('.lyra-chart__card-title').textContent,
    rows: card.querySelectorAll('tbody tr').length,
    shares: card.querySelectorAll('.lyra-chart__card-share').length,
    total: card.querySelector('tfoot th')?.textContent.trim() ?? null,
    arcs: card.querySelectorAll('.lyra-chart__card-ring circle').length,
    inside: box.left >= 0 && box.top >= 0 && box.right <= document.documentElement.clientWidth && box.bottom <= innerHeight,
    box: [box.left, box.top, box.right, box.bottom].map(Math.round).join(' '),
    background: style.backgroundColor,
    color: style.color,
    animation: style.animationName,
    marks: [...card.querySelectorAll('tbody .lyra-chart__swatch')].map(mark => {
      const size = mark.getBoundingClientRect();
      return { width: size.width, height: size.height, color: getComputedStyle(mark).backgroundColor };
    }),
    arcColors: [...card.querySelectorAll('.lyra-chart__card-ring circle')].map(arc => getComputedStyle(arc).stroke),
    // From the edge of the ring to the edge of its drawing, in units of the drawing: negative, the ring is cut.
    ringMargin: Math.min(...[...card.querySelectorAll('.lyra-chart__card-ring circle')].map(arc =>
      18 - arc.r.baseVal.value - parseFloat(getComputedStyle(arc).strokeWidth) / 2)),
    width: box.width,
    largest: parseFloat(getComputedStyle(document.documentElement).fontSize) * 22,
    gaps: [...card.querySelectorAll('tbody tr')].map(row => {
      const [name, value] = [row.querySelector('th'), row.querySelector('td')].map(cell => {
        const range = document.createRange();
        range.selectNodeContents(cell);
        return range.getBoundingClientRect();
      });
      return Math.max(value.left - name.right, name.left - value.right);
    }),
    smallest: Math.min(...[...card.querySelectorAll('th, td, p')].map(node => parseFloat(getComputedStyle(node).fontSize)))
  };
})()`);

const expectCard = async (where, title) => {
  await waitFor(`la carte ${where}`, `document.querySelector('.lyra-chart__card:popover-open') !== null`);
  const card = await shown();
  check(card.open === 1, `${where} : ${card.open} cartes ouvertes.`);
  check(card.inside, `${where} : la carte sort de la fenêtre (${card.box}).`);
  check(card.rows === 3 && card.shares >= 3 && card.arcs === 3 && card.total !== null, `${where} : carte incomplète (${JSON.stringify(card)}).`);
  check(card.smallest >= 12, `${where} : texte de ${card.smallest} px dans la carte.`);
  check(card.marks.length === 3 && card.marks.every(mark => mark.width >= 8 && mark.height >= 8), `${where} : pastille de couleur invisible (${card.marks.map(mark => `${mark.width} x ${mark.height}`).join(', ')} px).`);
  check(card.marks.every((mark, index) => mark.color === card.arcColors[index]), `${where} : les pastilles (${card.marks.map(mark => mark.color).join(', ')}) n'ont pas les couleurs de l'anneau (${card.arcColors.join(', ')}).`);
  check(card.ringMargin >= 0, `${where} : l'anneau dépasse son dessin de ${-card.ringMargin} unités.`);
  check(card.width <= card.largest + 0.5, `${where} : carte de ${card.width} px, plus large que son maximum de ${card.largest} px.`);
  check(card.gaps.every(gap => gap >= 8), `${where} : nom et montant à ${card.gaps.map(Math.round).join(', ')} px l'un de l'autre.`);
  if (title) check(card.title === title, `${where} : titre « ${card.title} » au lieu de « ${title} ».`);
  return card;
};

const expectNone = async where => {
  await waitFor(`la fermeture de la carte ${where}`, `document.querySelector('.lyra-chart__card:popover-open') === null`);
};

// The centre of a band, the chart brought to the middle of the window first (a scroll closes a card).
const bandPoint = async rank => {
  await evaluate(`document.querySelector('${chart}').scrollIntoView({ block: 'center' })`);
  await pause(400);
  return evaluate(`(() => {
    const all = [...document.querySelectorAll('${bands}')];
    const band = all[${rank} < 0 ? all.length + ${rank} : ${rank}];
    const box = band.getBoundingClientRect();
    return { x: Math.round(box.left + box.width / 2), y: Math.round(box.top + box.height / 2), count: all.length };
  })()`);
};

// A finger on the sentence above the chart: plain text, so the tap is not moved onto a nearby control; where the card
// does not cover it, on the title of the example otherwise.
const beside = () => evaluate(`(() => {
  const sentence = document.querySelector('${chart}').previousElementSibling;
  const title = sentence.closest('.gallery-preview').querySelector('.lyra-card__header');
  for (const text of [sentence, title]) {
    const box = text.getBoundingClientRect();
    for (let y = box.top + 4; y < box.bottom; y += 4) {
      for (const share of [0.5, 0.2, 0.05]) {
        const point = { x: Math.round(box.left + box.width * share), y: Math.round(y) };
        if (text.contains(document.elementFromPoint(point.x, point.y))) return point;
      }
    }
  }
  throw new Error('La carte couvre tout ce qui est au-dessus du graphique.');
})()`);

const touch = async point => {
  await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y }] });
  await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
};

// Tab from the control before the chart, the page at its top: the chart is under the window, the browser scrolls to it.
const tabToHiddenChart = async where => {
  const above = await evaluate(`(() => {
    const group = document.querySelector('${group}');
    const stops = [...document.querySelectorAll('main a[href], main button, main input, main select, main [tabindex="0"]')]
      .filter(stop => stop.tabIndex === 0 && !stop.disabled && stop.getClientRects().length > 0);
    for (let around = group.parentElement; around; around = around.parentElement) around.scrollTop = 0;
    stops[stops.indexOf(group) - 1].focus({ preventScroll: true });
    return group.getBoundingClientRect().top - innerHeight;
  })()`);
  check(above > 0, `${where} : le graphique est déjà à l'écran (${Math.round(above)} px), le défilement n'est pas joué.`);
  await tab();
  await waitFor(`le focus du clavier sur le graphique, ${where}`, `document.activeElement === document.querySelector('${group}') && document.activeElement.matches(':focus-visible')`);
  await pause(700);
};

// How many pixels of the drawing, on real screenshots, change when the focus leaves it: none, the focus was invisible.
const focusPixels = async () => {
  const box = await evaluate(`(() => {
    const box = document.querySelector('${chart} .lyra-chart__svg').getBoundingClientRect();
    return { left: Math.max(0, Math.floor(box.left)), top: Math.max(0, Math.floor(box.top)), right: Math.min(innerWidth, Math.ceil(box.right)), bottom: Math.min(innerHeight, Math.ceil(box.bottom)) };
  })()`);
  const focused = await send('Page.captureScreenshot', { format: 'png' });
  await evaluate('document.activeElement.blur()');
  await pause(300);
  const left = await send('Page.captureScreenshot', { format: 'png' });
  return evaluate(`(async () => {
    const [focused, left] = await Promise.all(${JSON.stringify([focused.data, left.data])}.map(async data => {
      const image = new Image();
      image.src = 'data:image/png;base64,' + data;
      await image.decode();
      const canvas = document.createElement('canvas');
      canvas.width = image.naturalWidth;
      canvas.height = image.naturalHeight;
      const context = canvas.getContext('2d');
      context.drawImage(image, 0, 0);
      return context.getImageData(${box.left}, ${box.top}, ${box.right - box.left}, ${box.bottom - box.top}).data;
    }));
    let changed = 0;
    for (let at = 0; at < focused.length; at += 4) {
      if (Math.max(...[0, 1, 2].map(channel => Math.abs(focused[at + channel] - left[at + channel]))) > 12) changed++;
    }
    return changed;
  })()`);
};

const media = (scheme, motion) => send('Emulation.setEmulatedMedia', {
  features: [{ name: 'prefers-color-scheme', value: scheme }, { name: 'prefers-reduced-motion', value: motion }]
});

await start(siteUrl);
const lines = [];
const backgrounds = new Map();
for (const width of [375, 768, 1280, 1920]) {
  for (const scheme of ['light', 'dark']) {
    await media(scheme, 'no-preference');
    await visitAtWidth(width, '/components/column-charts', bands);
    await pause(800);
    const where = `${width} px ${scheme}`;

    // Mouse: over the first and the last bands, then away.
    let point = await bandPoint(0);
    check(point.count === 12, `${where} : ${point.count} bandes au lieu des 12 mois choisis.`);
    await mouse('mouseMoved', point, { button: 'none' });
    const hovered = await expectCard(`${where}, souris`, '01/2026');
    check(hovered.animation === 'lyra-chart-card-in', `${where} : apparition « ${hovered.animation} » sans préférence de mouvement réduit.`);
    backgrounds.set(scheme, hovered.background);
    point = await bandPoint(-1);
    await mouse('mouseMoved', point, { button: 'none' });
    await expectCard(`${where}, souris sur le dernier mois`, '12/2026');
    await mouse('mouseMoved', { x: 2, y: 2 }, { button: 'none' });
    await expectNone(`${where}, souris partie`);

    // Keyboard: the plot takes the focus, arrows and Home and End move, Escape closes.
    await media(scheme, 'reduce');
    await bandPoint(0);
    await evaluate(`document.querySelector('${group}').focus({ preventScroll: true, focusVisible: true })`);
    const focused = await expectCard(`${where}, clavier`, '01/2026');
    check(focused.animation === 'none', `${where} : apparition « ${focused.animation} » malgré le mouvement réduit.`);
    await key('ArrowRight', 'ArrowRight', 39);
    await expectCard(`${where}, flèche droite`, '02/2026');
    await key('End', 'End', 35);
    await expectCard(`${where}, fin`, '12/2026');
    const value = await evaluate(`document.querySelector('${group}').getAttribute('aria-valuenow') + ' | ' + document.querySelector('${group}').getAttribute('aria-valuetext')`);
    check(value.startsWith('12 | 12/2026, '), `${where} : valeur du curseur « ${value} ».`);
    await key('Home', 'Home', 36);
    await expectCard(`${where}, début`, '01/2026');
    await key('Escape', 'Escape', 27);
    await expectNone(`${where}, Échap`);
    const afterEscape = await focusPixels();
    check(afterEscape >= 200, `${where} : après Échap, le graphique a le focus sans le montrer (${afterEscape} pixels de marque).`);
    await tabToHiddenChart(where);
    const afterScroll = await focusPixels();
    check(afterScroll >= 200, `${where} : atteint par Tab qui fait défiler la page, le graphique a le focus sans le montrer (${afterScroll} pixels de marque).`);

    // Touch: a tap opens the card of the month, which stays; a tap elsewhere closes it.
    await media(scheme, 'no-preference');
    await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
    point = await bandPoint(-1);
    await touch(point);
    await expectCard(`${where}, doigt`, '12/2026');
    await pause(400);
    await expectCard(`${where}, doigt, après 400 ms`, '12/2026');
    await touch(await beside());
    await expectNone(`${where}, doigt ailleurs`);
    point = await bandPoint(0);
    await touch(point);
    await expectCard(`${where}, doigt sur le premier mois`, '01/2026');
    await touch(point);
    await expectNone(`${where}, second appui`);
    await send('Emulation.setTouchEmulationEnabled', { enabled: false });
    lines.push(`${where} : souris, clavier et doigt validés, carte dans la fenêtre, fond ${backgrounds.get(scheme)}, marque de focus ${afterEscape} px après Échap, ${afterScroll} px après Tab`);
  }
}

// Safari before 18.2 sends a click without pointerType: the same tap, with the click such a browser sends.
await media('light', 'no-preference');
await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
await visitAtWidth(375, '/components/column-charts', bands);
await pause(800);
await bandPoint(-1);
await evaluate(`(() => {
  const band = [...document.querySelectorAll('${bands}')].at(-1);
  band.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, pointerType: 'touch' }));
  band.dispatchEvent(new MouseEvent('click', { bubbles: true }));
})()`);
await expectCard('clic sans pointerType après un doigt', '12/2026');
await touch(await beside());
await expectNone('clic sans pointerType, doigt ailleurs');
await send('Emulation.setTouchEmulationEnabled', { enabled: false });

// The slider at the last of twelve months, then a range of six: its value is among the months drawn, and says the
// month it stands on.
const slider = () => evaluate(`(() => {
  const group = document.querySelector('${group}'), all = [...group.querySelectorAll('.lyra-chart__hover-band')];
  const now = Number(group.getAttribute('aria-valuenow'));
  return { now, most: Number(group.getAttribute('aria-valuemax')), text: group.getAttribute('aria-valuetext'), band: all[now - 1]?.dataset.lyraSpoken ?? null };
})()`);
await bandPoint(0);
await evaluate(`document.querySelector('${group}').focus({ preventScroll: true, focusVisible: true })`);
await expectCard('clavier avant le changement de plage', '01/2026');
await key('End', 'End', 35);
await expectCard('clavier, fin, avant le changement de plage', '12/2026');
await evaluate(`(() => {
  const end = document.querySelector('${chart} .lyra-range-navigator__handle--end');
  end.focus({ preventScroll: true });
  end.value = String(Number(end.value) - 6);
  end.dispatchEvent(new Event('input', { bubbles: true }));
  end.dispatchEvent(new Event('change', { bubbles: true }));
})()`);
await waitFor('la plage de six mois', `document.querySelectorAll('${bands}').length === 6`);
await pause(300);
const settled = await slider();
check(settled.now === 6 && settled.most === 6 && settled.text === settled.band && settled.text.startsWith('06/2026, '), `Curseur clavier après la plage raccourcie : ${JSON.stringify(settled)}.`);
await evaluate(`document.querySelector('${group}').focus({ preventScroll: true, focusVisible: true })`);
await expectCard('clavier après la plage raccourcie', '06/2026');

// Read from right to left: the drawing keeps its own direction, its texts stay in the chart, the card keeps its gaps.
for (const width of [375, 1280]) {
  await visitAtWidth(width, '/components/column-charts', bands);
  await evaluate("document.documentElement.dir = 'rtl'");
  await pause(1000);
  const outside = await evaluate(`(() => {
    const figure = document.querySelector('${chart}'), frame = figure.getBoundingClientRect();
    return [...figure.querySelectorAll('svg text')].filter(text => text.getBoundingClientRect().bottom > frame.top).filter(text => {
      const box = text.getBoundingClientRect();
      return box.left < frame.left - 1 || box.right > frame.right + 1;
    }).map(text => text.textContent);
  })()`);
  check(outside.length === 0, `${width} px, de droite à gauche : textes hors du graphique : ${outside.join(' ; ')}.`);
  await mouse('mouseMoved', await bandPoint(1), { button: 'none' });
  await expectCard(`${width} px, de droite à gauche`, '02/2026');
  await mouse('mouseMoved', { x: 2, y: 2 }, { button: 'none' });
  await evaluate("document.documentElement.removeAttribute('dir')");
}

check(backgrounds.get('light') !== backgrounds.get('dark'), `La carte a le même fond en clair et en sombre : ${backgrounds.get('light')}.`);
console.log(lines.join('\n'));
await finish();
console.log('Sonde de la carte d’infobulle validée : 375, 768, 1280 et 1920 px, clair et sombre, focus du clavier toujours visible, clic sans pointerType, plage raccourcie, droite à gauche ; aucune violation CSP, console sans erreur.');
