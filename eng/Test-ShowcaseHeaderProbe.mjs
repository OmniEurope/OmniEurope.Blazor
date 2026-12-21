// Measures, in the published showcase and in a real Chromium through CDP, that the app bar (LyraHeader)
// keeps one line on a narrow window (consumer report of 2026-12-17: at 420 px the bar wrapped to two
// lines, 83 px high, and pushed the user menu to a second line). The header of the application shell
// example of /components/page-shell is copied, with its real markup and the library's own style sheet,
// into a bar as wide as the window (the demonstration sits in a card narrower than the window), with a
// long brand name and one action. At 1280 px the bar is the reference line; at 420 px it must keep its
// height, its name must leave the screen yet stay in the page (the accessible name of the brand), and
// its window controls must end inside the window. Control: with wrapping allowed again (through the CSS
// object model, which the strict style-src allows) the same bar at 420 px must be taller, or the
// measure proves nothing. Fails on any console error or Content Security Policy violation.
//
// Usage: node Test-ShowcaseHeaderProbe.mjs --endpoint http://127.0.0.1:<cdp port> --url http://127.0.0.1:<site port>/
// The browser (started with --remote-debugging-port) and the static server are the caller's.

import { check, openShowcaseSession, pause, probeOptions } from './ShowcaseCdp.mjs';

const { endpoint, siteUrl } = probeOptions('Test-ShowcaseHeaderProbe.mjs');
const { evaluate, waitFor, start, visit, finish, send } = await openShowcaseSession(endpoint, 'Header');
const results = [];

const shell = 'header.lyra-header--brand-collapsible:has(.lyra-window-controls)';
await start(siteUrl);
await visit('/components/page-shell', shell);

// The bar under test: a copy of the shell example's header in a window-wide host, reduced to the brand, one
// action, the application menu and the window controls (what a desktop application holds) with a long name.
await evaluate(`(() => {
  const source = document.querySelector(${JSON.stringify(shell)});
  const host = document.createElement('div');
  host.id = 'header-probe';
  host.style.position = 'fixed';
  host.style.insetBlockStart = '0';
  host.style.insetInlineStart = '0';
  host.style.inlineSize = '100vw';
  host.style.zIndex = '9999';
  const bar = source.cloneNode(true);
  for (const child of [...bar.children]) {
    if (child.tagName === 'FORM' || child.classList.contains('lyra-badge')) child.remove();
  }
  const buttons = [...bar.querySelectorAll(':scope > .lyra-button')];
  buttons.slice(1).forEach(button => button.remove());
  bar.querySelector('.lyra-header__brand-name').textContent = 'Contoso Studio Edition';
  host.append(bar);
  document.body.append(host);
})()`);

const measure = () => evaluate(`(() => {
  const bar = document.querySelector('#header-probe > header');
  const rect = element => element.getBoundingClientRect();
  const name = bar.querySelector('.lyra-header__brand-name');
  const controls = bar.querySelector('.lyra-window-controls');
  const menu = bar.querySelector('.lyra-app-menu__trigger');
  return {
    width: innerWidth, height: rect(bar).height, scrollWidth: bar.scrollWidth, clientWidth: bar.clientWidth,
    nameText: name.textContent, nameBox: rect(name).width, namePosition: getComputedStyle(name).position,
    controlsRight: rect(controls).right, menuRight: menu ? rect(menu).right : null, menuLeft: menu ? rect(menu).left : null,
    tops: [...bar.children].map(child => Math.round(rect(child).top))
  };
})()`);
const settled = async () => {
  let previous = await measure();
  for (let tries = 0; tries < 20; tries++) {
    await pause(200);
    const next = await measure();
    if (JSON.stringify(next) === JSON.stringify(previous)) return next;
    previous = next;
  }
  throw new Error(`L'en-tête ne se stabilise pas : ${JSON.stringify(previous)}.`);
};
const setWidth = async width => {
  await send('Emulation.setDeviceMetricsOverride', { width, height: 900, deviceScaleFactor: 1, mobile: false });
  await waitFor(`la fenêtre à ${width} px`, `innerWidth === ${width}`);
};

await setWidth(1280);
const wide = await settled();
check(wide.namePosition === 'static' && wide.nameBox > 40, `À 1280 px le nom de la marque n'est pas affiché (position ${wide.namePosition}, largeur ${wide.nameBox} px).`);
check(Math.max(...wide.tops) - Math.min(...wide.tops) <= 12, `À 1280 px l'en-tête n'est pas sur une ligne : ${wide.tops.join(', ')}.`);

await setWidth(420);
const narrow = await settled();
check(Math.abs(narrow.height - wide.height) < 1, `À 420 px l'en-tête mesure ${narrow.height} px, à 1280 px ${wide.height} px : il n'est pas resté sur une ligne.`);
check(narrow.namePosition === 'absolute' && narrow.nameBox <= 1.5 && narrow.nameText === 'Contoso Studio Edition', `À 420 px le nom devait quitter l'écran en restant dans la page (position ${narrow.namePosition}, largeur ${narrow.nameBox} px, texte « ${narrow.nameText} »).`);
check(narrow.scrollWidth <= narrow.clientWidth + 0.5, `À 420 px l'en-tête déborde : ${narrow.scrollWidth} px de contenu pour ${narrow.clientWidth} px.`);
check(narrow.controlsRight <= narrow.width + 0.5 && narrow.menuRight !== null && narrow.menuRight <= narrow.controlsRight && narrow.menuLeft >= 0, `À 420 px le menu (${narrow.menuLeft} à ${narrow.menuRight} px) ou les boutons de fenêtre (fin à ${narrow.controlsRight} px) sortent de la fenêtre de ${narrow.width} px.`);
results.push(`à 1280 px ${Math.round(wide.height)} px de haut, à 420 px ${Math.round(narrow.height)} px, nom hors écran mais présent, menu de ${Math.round(narrow.menuLeft)} à ${Math.round(narrow.menuRight)} px, boutons de fenêtre finissant à ${Math.round(narrow.controlsRight)} px`);

// The control: the old behaviour (a wrapping row, the name shown) on the same bar at the same width is taller.
await evaluate(`(() => {
  const bar = document.querySelector('#header-probe > header');
  bar.style.flexWrap = 'wrap';
  const name = bar.querySelector('.lyra-header__brand-name');
  for (const property of ['position', 'clip', 'clip-path', 'block-size', 'inline-size', 'margin']) name.style.setProperty(property, property === 'position' ? 'static' : property === 'clip' || property === 'clip-path' ? 'none' : property === 'margin' ? '0' : 'auto', 'important');
})()`);
const wrapped = await settled();
check(wrapped.height > wide.height + 8, `Contrôle : l'ancien comportement à 420 px mesure ${wrapped.height} px pour ${wide.height} px de référence, il ne montre pas le défaut ; la mesure ne prouverait rien.`);
results.push(`contrôle : en autorisant de nouveau le retour à la ligne, la même barre mesure ${Math.round(wrapped.height)} px à 420 px`);

await evaluate("document.getElementById('header-probe').remove()");
await setWidth(1280);
await finish();
console.log(`Sonde en-tête validée : ${results.join(' ; ')} ; aucune violation CSP, console sans erreur.`);
