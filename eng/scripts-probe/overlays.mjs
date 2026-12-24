// The boot splash, menus, dialogs, popovers, tooltips, disclosures, tabs (their wheel scope included),
// scroll strips, the shell's theme snapshot and self-hiding scrollbar, the page header's history back,
// the appearance window and the form helpers of lyraInterop.js, each driven on its showcase page as a
// reader would, with the state the page shows after it asserted.

import { subMenuSteps } from './submenus.mjs';

export async function overlaySteps(session, results) {
  const { evaluate, waitFor, key, pause, check, send, clickOn, hover, mouse } = session;
  const step = session.stepRecorder(results);
  const focusedText = () => evaluate('document.activeElement?.textContent.trim() ?? ""');

  // 0. The boot splash the served page carries is faded out and removed once the application rendered.
  const servedPage = await evaluate("fetch('/', { cache: 'no-store' }).then(response => response.text())");
  check(servedPage.includes('id="lyra-boot-splash"'), 'La page servie n\'a pas d\'écran de démarrage : son retrait ne prouverait rien.');
  await waitFor('l\'écran de démarrage retiré', "document.getElementById('lyra-boot-splash') === null");
  step('écran de démarrage de la page retiré après le premier rendu');

  // 1. Menus: the overflow menu by the keyboard, the context menu closed by a press outside. The open
  // overflow menu is the one its trigger names in aria-controls: under the shell's LyraComponentsHost it
  // is drawn in the host layer, not inside the .lyra-overflow-menu wrapper.
  await session.visit('/components/overflow-menu', '#overflow-menu-0');
  await clickOn('#overflow-menu-0');
  await waitFor('le menu ouvert', `[document.getElementById(document.getElementById('overflow-menu-0')?.getAttribute('aria-controls') ?? '')].filter(Boolean).some(menu => menu.getClientRects().length > 0)`);
  await waitFor('le focus dans le menu', "document.activeElement?.getAttribute('role') === 'menuitem'");
  // The window narrows while the menu is open: the menu is placed again, still on screen.
  await send('Emulation.setDeviceMetricsOverride', { width: 1000, height: 800, deviceScaleFactor: 1, mobile: false });
  await pause(200);
  const menuBox = await evaluate(`(() => { const menu = [document.getElementById(document.getElementById('overflow-menu-0')?.getAttribute('aria-controls') ?? '')].filter(Boolean).find(candidate => candidate.getClientRects().length > 0); const box = menu.getBoundingClientRect(); return { left: box.left, right: box.right, width: innerWidth }; })()`);
  check(menuBox.left >= 0 && menuBox.right <= menuBox.width, `Menu hors de la fenêtre après redimensionnement : ${JSON.stringify(menuBox)}.`);
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await pause(200);
  const first = await focusedText();
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('le focus sur l\'entrée suivante', `document.activeElement?.getAttribute('role') === 'menuitem' && document.activeElement.textContent.trim() !== ${JSON.stringify(first)}`);
  await key('Escape', 'Escape', 27);
  await waitFor('le menu fermé, le focus rendu', "document.activeElement?.classList.contains('lyra-overflow-menu__trigger')");
  await clickOn('#overflow-menu-0');
  await waitFor('le menu rouvert', "document.activeElement?.getAttribute('role') === 'menuitem'");
  await key('Tab', 'Tab', 9);
  await waitFor('Tab qui ferme le menu', `document.getElementById('overflow-menu-0').getAttribute('aria-expanded') === 'false' && [...document.querySelectorAll('[role="menu"]')].every(menu => menu.getClientRects().length === 0)`);
  step('menu au clavier : flèche, Échap, Tab');

  await session.visit('/components/context-menus', '#context-menu-zone');
  await clickOn('#context-menu-zone', { button: 'right' });
  await waitFor('le menu contextuel', `[...document.querySelectorAll('[role="menu"]')].some(menu => menu.getClientRects().length > 0)`);
  await clickOn('main h1, h1');
  await waitFor('le menu contextuel fermé par un appui dehors', `[...document.querySelectorAll('[role="menu"]')].every(menu => menu.getClientRects().length === 0)`);
  step('menu contextuel fermé par un appui dehors');

  // Submenus of the overflow and context menus, by keyboard and mouse, at 1280 and 375 px.
  await subMenuSteps(session, step);

  // 2. Modal dialogs: Tab kept inside, a press on the veil of a sticky dialog that keeps it open, a
  // focus sentinel that sends the focus back in, and a free width written through the CSSOM.
  await session.visit('/components/dialogs', '#dialog-sticky');
  const infoTrigger = "[...document.querySelectorAll('button:not([role])')].find(button => button.textContent.trim() === 'Information' && !button.closest('.lyra-dialog'))";
  const dismiss = '[role=switch][aria-label="Dismissible"], [role=switch][aria-label="Fermable"]';
  for (const dismissible of [true, false]) {
    if (!dismissible) await clickOn(dismiss);
    const triggerId = await evaluate(`(() => { const button = ${infoTrigger}; button.id ||= 'probe-information-trigger'; return button.id; })()`);
    await clickOn(`#${triggerId}`);
    await waitFor('le dialogue Information ouvert', "document.querySelector('section.lyra-dialog') !== null");
    if (!dismissible) {
      await key('Escape', 'Escape', 27);
      await mouse('mousePressed', { x: 4, y: 4 });
      await mouse('mouseReleased', { x: 4, y: 4 });
      await pause(100);
      check(await evaluate("document.querySelector('section.lyra-dialog[role=alertdialog]') !== null"), 'Le dialogue non révocable a accepté une fermeture implicite.');
    }
    await clickOn('section.lyra-dialog footer button');
    await waitFor('Information fermé avec focus rendu', `document.querySelector('section.lyra-dialog') === null && document.activeElement?.id === '${triggerId}'`);
  }
  await clickOn(dismiss);
  step('Information : fermeture explicite et focus rendu dans les deux réglages, Échap et fond refusés sans révocation');
  await clickOn('#dialog-sticky');
  await waitFor('la boîte collante ouverte', "document.querySelector('.lyra-overlay section.lyra-dialog') !== null");
  await pause(200);
  for (let index = 0; index < 4; index++) await key('Tab', 'Tab', 9);
  check(await evaluate("document.querySelector('.lyra-overlay section.lyra-dialog').contains(document.activeElement)"), 'Tab est sorti de la boîte modale.');
  const veil = await evaluate(`(() => { const dialog = document.querySelector('.lyra-overlay section.lyra-dialog').getBoundingClientRect(); return { x: Math.max(4, Math.round(dialog.left / 2)), y: Math.round(dialog.top + dialog.height / 2) }; })()`);
  await mouse('mouseMoved', veil, { button: 'none' });
  await mouse('mousePressed', veil);
  await mouse('mouseReleased', veil);
  await pause(300);
  check(await evaluate("document.querySelector('.lyra-overlay section.lyra-dialog') !== null"), 'Un appui sur le voile a fermé la boîte collante.');
  await evaluate("document.querySelector('.lyra-overlay [data-focus-sentinel]').focus()");
  await waitFor('la sentinelle qui renvoie le focus', "document.activeElement && !document.activeElement.hasAttribute('data-focus-sentinel') && document.querySelector('.lyra-overlay section.lyra-dialog').contains(document.activeElement)");
  await key('Escape', 'Escape', 27);
  await pause(300);
  if (await evaluate("document.querySelector('.lyra-overlay section.lyra-dialog') !== null")) await clickOn('.lyra-overlay .lyra-dialog__close');
  await waitFor('la boîte collante fermée', "document.querySelector('.lyra-overlay section.lyra-dialog') === null");
  step('boîte modale : Tab gardé, voile sans effet, sentinelle, fermeture');

  await clickOn('#dialog-size-free');
  await waitFor('la largeur libre posée', "document.querySelector('section.lyra-dialog[data-lyra-dialog-width-ready]')?.style.getPropertyValue('--lyra-dialog-width') === '30rem'");
  check(await evaluate("!/(^|;)\\s*(?!--)[a-z-]+\\s*:/i.test(document.querySelector('section.lyra-dialog').getAttribute('style') ?? '')"), 'La largeur libre a écrit une propriété ordinaire.');
  // The free width removed while the dialog is open: the custom property and its ready mark leave, the
  // dialog stays open and takes the medium size, wider than 30rem.
  const freeWidth = await evaluate("document.querySelector('section.lyra-dialog').getBoundingClientRect().width");
  await clickOn('#dialog-size-back');
  await waitFor('la largeur libre retirée, le dialogue ouvert', "(() => { const dialog = document.querySelector('section.lyra-dialog'); return dialog !== null && document.getElementById('dialog-size-back') === null && dialog.style.getPropertyValue('--lyra-dialog-width') === '' && !dialog.hasAttribute('data-lyra-dialog-width-ready'); })()");
  await waitFor('la taille moyenne reprise', `document.querySelector('section.lyra-dialog').getBoundingClientRect().width > ${freeWidth} + 100`);
  await clickOn('.lyra-overlay .lyra-dialog__close');
  await waitFor('la boîte à largeur libre fermée', "document.querySelector('section.lyra-dialog') === null");
  step('largeur libre de la boîte, retirée pendant l\'ouverture');

  // 2b. One notification stack, one card width: a short and a long message sent to the same stack are
  // drawn as wide as each other (the stack widens to its longest message), at 1280 and 390 px.
  await session.visit('/components/notifications', '#demo-notify-short');
  await clickOn('#demo-notify-short');
  await clickOn('#demo-notify-long');
  await waitFor('les deux notifications de la pile', "document.querySelectorAll('.lyra-notification-region .lyra-notification').length === 2");
  // The stack of the showcase keeps the default corner: the bottom one on the side text ends on.
  const corner = await evaluate(`(() => { const box = [...document.querySelectorAll('.lyra-notification-region .lyra-notification')].map(card => card.getBoundingClientRect()); return JSON.stringify({ right: innerWidth - Math.max(...box.map(item => item.right)), bottom: innerHeight - Math.max(...box.map(item => item.bottom)) }); })()`).then(JSON.parse);
  check(corner.right >= 0 && corner.right < 48 && corner.bottom >= 0 && corner.bottom < 48, `La pile n'est pas dans le coin bas, fin de ligne : ${JSON.stringify(corner)}.`);
  const stackWidths = await evaluate(`[...document.querySelectorAll('.lyra-notification-region .lyra-notification')].map(card => ({ long: card.classList.contains('lyra-notification--long'), width: Math.round(card.getBoundingClientRect().width * 100) / 100 }))`);
  check(stackWidths.some(card => card.long) && stackWidths.some(card => !card.long), `La pile ne montre pas une carte courte et une longue : ${JSON.stringify(stackWidths)}.`);
  check(Math.abs(stackWidths[0].width - stackWidths[1].width) <= 0.5, `Les cartes d'une même pile n'ont pas la même largeur : ${JSON.stringify(stackWidths)}.`);
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: false });
  await pause(200);
  const narrowWidths = await evaluate(`[...document.querySelectorAll('.lyra-notification-region .lyra-notification')].map(card => Math.round(card.getBoundingClientRect().width * 100) / 100)`);
  check(narrowWidths.length === 2 && Math.abs(narrowWidths[0] - narrowWidths[1]) <= 0.5, `Les cartes d'une même pile n'ont pas la même largeur à 390 px : ${JSON.stringify(narrowWidths)}.`);
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  for (let remaining = 2; remaining > 0; remaining--) {
    await clickOn('.lyra-notification-region .lyra-notification__dismiss');
    await waitFor('une notification fermée', `document.querySelectorAll('.lyra-notification-region .lyra-notification').length === ${remaining - 1}`);
  }
  step('notifications courte et longue d\'une même pile : même largeur à 1280 et 390 px');

  // 3. Popovers: placed inside the window when opened, released when closed.
  await session.visit('/components/popover', 'main .lyra-popover > button[aria-haspopup="dialog"]');
  await clickOn('main .lyra-popover > button[aria-haspopup="dialog"]');
  await waitFor('la bulle ouverte', "document.querySelector('main .lyra-popover > button[aria-haspopup=\"dialog\"]').getAttribute('aria-expanded') === 'true'");
  const placed = await evaluate(`(() => { const panel = [...document.querySelectorAll('.lyra-popover [role="dialog"], .lyra-popover__panel')].find(element => element.getClientRects().length > 0); const box = panel.getBoundingClientRect(); return { left: box.left, right: box.right, top: box.top, bottom: box.bottom, width: innerWidth, height: innerHeight }; })()`);
  check(placed.left >= 0 && placed.right <= placed.width && placed.top >= 0 && placed.bottom <= placed.height, `Bulle hors de la fenêtre : ${JSON.stringify(placed)}.`);
  await waitFor('le focus dans la bulle', "document.activeElement?.closest('.lyra-popover__panel') !== null");
  await key('Escape', 'Escape', 27);
  await waitFor('la bulle fermée', "document.querySelector('main .lyra-popover > button[aria-haspopup=\"dialog\"]').getAttribute('aria-expanded') === 'false'");
  await clickOn('main .lyra-popover > button[aria-haspopup="dialog"]');
  await waitFor('la bulle rouverte', "document.querySelector('main .lyra-popover > button[aria-haspopup=\"dialog\"]').getAttribute('aria-expanded') === 'true'");
  await send('Emulation.setDeviceMetricsOverride', { width: 1100, height: 850, deviceScaleFactor: 1, mobile: false });
  await pause(200);
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await clickOn('main h1, h1');
  await waitFor('la bulle fermée par un appui dehors', "document.querySelector('main .lyra-popover > button[aria-haspopup=\"dialog\"]').getAttribute('aria-expanded') === 'false'");
  step('bulle placée dans la fenêtre, fermée par Échap puis par un appui dehors');

  // 4. Tooltips: placed under the pointer, kept inside the window when « Show more » grows them.
  await session.visit('/components/tooltips', '.lyra-tooltip--expandable');
  await hover('.lyra-tooltip[data-lyra-tooltip-track="pointer"] .lyra-tooltip__trigger');
  await waitFor('la bulle d\'aide placée sous le pointeur', "document.querySelector('.lyra-tooltip[data-lyra-tooltip-placed]')?.style.getPropertyValue('--lyra-tooltip-x').endsWith('px') === true");
  await hover('.lyra-tooltip--expandable .lyra-tooltip__trigger');
  await pause(300);
  await clickOn('.lyra-tooltip--expandable .lyra-tooltip__more');
  await waitFor('l\'aide dépliée', "document.querySelector('.lyra-tooltip--expandable .lyra-tooltip__more')?.getAttribute('aria-expanded') === 'true'");
  const tip = await evaluate(`(() => { const box = document.querySelector('.lyra-tooltip--expandable .lyra-tooltip__content').getBoundingClientRect(); return { left: box.left, right: box.right, top: box.top, bottom: box.bottom, width: innerWidth, height: innerHeight }; })()`);
  check(tip.left >= 0 && tip.right <= tip.width + 1 && tip.top >= 0 && tip.bottom <= tip.height + 1, `Aide dépliée hors de la fenêtre : ${JSON.stringify(tip)}.`);
  await mouse('mouseMoved', { x: 5, y: 5 }, { button: 'none' });
  await hover('button[title], [data-lyra-title]');
  await waitFor('l\'aide de l\'attribut title', "document.querySelector('.lyra-title-tooltip.lyra-title-tooltip--visible')?.textContent.trim().length > 0");
  await mouse('mouseMoved', { x: 5, y: 5 }, { button: 'none' });

  // A wide tooltip whose trigger sits 20 px from an edge stays inside the window, its arrow on the trigger, at
  // 1280 and 375 px; and still so once a scroll made the script let it go while the pointer holds it open
  // (the stylesheet alone centred it with no bound: the start of each line was cut off, client application request).
  for (const width of [1280, 375]) {
    await send('Emulation.setDeviceMetricsOverride', { width, height: 900, deviceScaleFactor: 1, mobile: false });
    for (const edge of ['left', 'right']) {
      await evaluate(`(() => {
        const host = document.getElementById('tooltip-expandable');
        host.style.position = 'fixed'; host.style.top = '400px'; host.style.zIndex = '1000';
        host.style.left = ${JSON.stringify(edge === 'left' ? '20px' : 'auto')}; host.style.right = ${JSON.stringify(edge === 'right' ? '20px' : 'auto')};
      })()`);
      await pause(100);
      await hover('#tooltip-expandable .lyra-tooltip__trigger');
      await waitFor(`l'aide large ouverte à ${edge === 'left' ? 'gauche' : 'droite'} en ${width} px`, "getComputedStyle(document.querySelector('#tooltip-expandable .lyra-tooltip__content')).visibility === 'visible'");
      for (const moment of ['ouverte', 'après un défilement']) {
        if (moment !== 'ouverte') {
          await evaluate("document.body.dispatchEvent(new Event('scroll'))");
          await pause(100);
        }
        const box = await evaluate(`(() => {
          const content = document.querySelector('#tooltip-expandable .lyra-tooltip__content');
          const box = content.getBoundingClientRect();
          const trigger = document.querySelector('#tooltip-expandable .lyra-tooltip__trigger').getBoundingClientRect();
          return { left: box.left, right: box.right, width: innerWidth, arrow: box.left + parseFloat(getComputedStyle(content, '::after').left), centre: trigger.left + trigger.width / 2 };
        })()`);
        check(box.left >= 0 && box.right <= box.width && Math.abs(box.arrow - box.centre) <= 2,
          `Aide large hors de la fenêtre ou flèche loin du déclencheur (${edge}, ${width} px, ${moment}) : ${JSON.stringify(box)}.`);
      }
      await mouse('mouseMoved', { x: 5, y: 5 }, { button: 'none' });
    }
  }
  await evaluate("(() => { const host = document.getElementById('tooltip-expandable'); ['position', 'top', 'left', 'right', 'z-index'].forEach(name => host.style.removeProperty(name)); })()");
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  step('bulle d\'aide placée, dépliée dans la fenêtre ; aide large au bord gauche et droit, 1280 et 375 px, défilement compris ; aide d\'un attribut title');

  // 5. A compact multiple choice: a click inside keeps it open, Escape and a press outside close it.
  await session.visit('/components/multi-select', '#multiselect-compact');
  await clickOn('#multiselect-compact > summary');
  await waitFor('le choix compact ouvert', "document.getElementById('multiselect-compact').open");
  await clickOn('#multiselect-compact input[type="checkbox"], #multiselect-compact [role="option"], #multiselect-compact label');
  await pause(200);
  check(await evaluate("document.getElementById('multiselect-compact').open"), 'Un clic dans le panneau l\'a fermé.');
  await key('Escape', 'Escape', 27);
  await waitFor('Échap qui ferme le choix compact', "!document.getElementById('multiselect-compact').open");
  await clickOn('#multiselect-compact > summary');
  await waitFor('le choix compact rouvert', "document.getElementById('multiselect-compact').open");
  await clickOn('main h1, h1');
  await waitFor('l\'appui dehors qui ferme le choix compact', "!document.getElementById('multiselect-compact').open");
  step('choix compact : clic dedans, Échap, appui dehors');

  // 6. Tabs by the keyboard.
  await session.visit('/components/tabs', '[role="tab"]');
  await evaluate("document.querySelector('[role=\"tab\"][aria-selected=\"true\"]').focus()");
  const tabBefore = await focusedText();
  await key('ArrowRight', 'ArrowRight', 39);
  await waitFor('l\'onglet suivant', `document.activeElement?.getAttribute('role') === 'tab' && document.activeElement.textContent.trim() !== ${JSON.stringify(tabBefore)}`);
  await key('Home', 'Home', 36);
  await waitFor('le premier onglet', `document.activeElement === document.activeElement?.closest('[role="tablist"]').querySelector('[role="tab"]')`);
  step('onglets au clavier');

  // The shell demo's sidebar watches its overflow; leaving the page releases it. Its first theme scope
  // keeps the snapshot of its look (SnapshotKey), rewritten when the appearance changes.
  const snapshotKey = 'lyraeuropa.example.shell-theme';
  await evaluate(`localStorage.removeItem(${JSON.stringify(snapshotKey)})`);
  await session.visit('/components/page-shell', '#shell-sidebar');
  const snapshot = `JSON.parse(localStorage.getItem(${JSON.stringify(snapshotKey)}) ?? 'null')`;
  await waitFor('l\'instantané du thème écrit', `${snapshot}?.appearance === 'light' && ${snapshot}.density === 'compact' && ${snapshot}.version === 1`);
  await clickOn('#shell-sidebar-appearance');
  await waitFor('l\'instantané réécrit en sombre', `${snapshot}?.appearance === 'dark'`);
  await clickOn('#shell-sidebar-appearance');
  await waitFor('l\'instantané revenu en clair', `${snapshot}?.appearance === 'light'`);
  step('instantané du thème écrit puis réécrit à chaque apparence');

  // The main element that scrolls on its own shows its scrollbar while it moves, then hides it again.
  const scrollMain = '#page-shell-main';
  // The miniature sits on a wide canvas that scrolls sideways: bring the column into the frame before the wheel turns.
  await evaluate(`document.querySelector(${JSON.stringify(`${scrollMain} p`)}).scrollIntoView({ block: 'nearest', inline: 'center' })`);
  await mouse('mouseWheel', await session.pointOf(`${scrollMain} p`), { button: 'none', deltaX: 0, deltaY: 60 });
  await waitFor('la barre montrée pendant le défilement', `document.querySelector(${JSON.stringify(scrollMain)}).scrollTop > 0 && document.querySelector(${JSON.stringify(scrollMain)}).classList.contains('lyra-main--scrolling')`);
  await waitFor('la barre cachée après le défilement', `!document.querySelector(${JSON.stringify(scrollMain)}).classList.contains('lyra-main--scrolling')`, 5_000);
  step('barre de défilement montrée le temps du défilement');

  // Tabs whose selected panel scrolls on its own: a wheel turn over the tab strip, outside the
  // panel but inside the named frame, scrolls the panel.
  const tabsPanel = "[...document.querySelectorAll('#page-shell-tabs-scope .lyra-tabs__panel')].find(panel => !panel.hidden)";
  check(await evaluate(`${tabsPanel}.scrollHeight > ${tabsPanel}.clientHeight + 10`), 'Le panneau des onglets ne déborde pas : la molette ne prouverait rien.');
  await mouse('mouseWheel', await session.pointOf('#page-shell-tabs-scope [role="tab"]'), { button: 'none', deltaX: 0, deltaY: 80 });
  await waitFor('le panneau défilé par la molette sur la barre d\'onglets', `${tabsPanel}.scrollTop > 20`);
  step('molette sur la barre d\'onglets qui fait défiler le panneau');

  // 7. A bound fieldset that reports its toggle, and a scroll strip driven by its chevrons on a phone.
  await session.visit('/components/fieldsets', '#demo-fieldset-bound');
  const stateBefore = await evaluate("document.getElementById('demo-fieldset-state').textContent");
  await clickOn('#demo-fieldset-bound summary');
  await waitFor('l\'état du groupe rapporté', `document.getElementById('demo-fieldset-state').textContent !== ${JSON.stringify(stateBefore)}`);
  step('groupe repliable lié');

  // The scroll strip lives in the overflow specimens of the stacks page.
  await session.visit('/components/stacks', '.lyra-stack-scroll');

  await send('Emulation.setDeviceMetricsOverride', { width: 375, height: 812, deviceScaleFactor: 1, mobile: true });
  await pause(500);
  const strip = '.lyra-stack--scroll, [class*="lyra-stack-scroll"]';
  const end = await evaluate(`(() => { const button = [...document.querySelectorAll('.lyra-stack-scroll__button--end')].find(candidate => candidate.getClientRects().length > 0 && !candidate.disabled); if (!button) return null; button.id ||= 'probe-scroll-end'; return button.id; })()`);
  check(end !== null, `Aucun chevron de défilement visible à 375 px (${strip}).`);
  const scroller = await evaluate(`(() => { const button = document.getElementById(${JSON.stringify(end)}); const host = button.parentElement; const viewport = [...host.querySelectorAll('*')].find(element => element.scrollWidth > element.clientWidth + 1); viewport.id ||= 'probe-scroll-viewport'; return viewport.id; })()`);
  const before = await evaluate(`document.getElementById(${JSON.stringify(scroller)}).scrollLeft`);
  await clickOn(`#${end}`);
  await waitFor('la bande défilée vers la fin', `Math.abs(document.getElementById(${JSON.stringify(scroller)}).scrollLeft) > ${Math.abs(before) + 10}`);
  const start = await evaluate(`(() => { const button = document.getElementById(${JSON.stringify(end)}).parentElement.querySelector('.lyra-stack-scroll__button--start'); button.id ||= 'probe-scroll-start'; return button.id; })()`);
  await waitFor('le chevron de début actif', `!document.getElementById(${JSON.stringify(start)}).disabled && document.getElementById(${JSON.stringify(start)}).getClientRects().length > 0`);
  const middle = await evaluate(`document.getElementById(${JSON.stringify(scroller)}).scrollLeft`);
  await clickOn(`#${start}`);
  await waitFor('la bande revenue vers le début', `Math.abs(document.getElementById(${JSON.stringify(scroller)}).scrollLeft) < ${Math.abs(middle)}`);
  step('bande défilante menée par ses chevrons à 375 px');

  // 8. A long title of the page header. On a phone it wraps and is read whole, with no chevron, a very long
  // single word breaking rather than widening the page, the "Show more" toggle still in reach; on a wider
  // screen it keeps its line and the chevron scrolls it, the module watching that scroll. The demo title is
  // short, so the probe lengthens it the way a late value would.
  await session.visit('/components/details', '#details-shell .lyra-page-header__title');
  const title = '#details-shell .lyra-page-header__title';
  const shortTitle = await evaluate(`document.querySelector(${JSON.stringify(title)}).textContent`);
  const setTitle = async text => {
    await evaluate(`document.querySelector(${JSON.stringify(title)}).firstChild.data = ${JSON.stringify(text)}`);
    await pause(300);
  };
  const titleState = () => evaluate(`(() => {
    const element = document.querySelector(${JSON.stringify(title)});
    const header = element.closest('.lyra-page-header');
    const box = element.getBoundingClientRect();
    const range = document.createRange();
    range.selectNodeContents(element);
    const lines = [...range.getClientRects()];
    const shown = candidate => !!candidate && candidate.getClientRects().length > 0;
    const inWindow = candidate => shown(candidate) && candidate.getBoundingClientRect().left >= -0.5 && candidate.getBoundingClientRect().right <= innerWidth + 0.5;
    const frame = header.querySelector('.lyra-page-header__frame').getBoundingClientRect();
    return {
      lines: new Set(lines.map(line => Math.round(line.top))).size,
      cut: element.scrollWidth > element.clientWidth + 1 || lines.some(line => line.left < box.left - 1 || line.right > box.right + 1),
      under: box.bottom > frame.bottom + 0.5,
      arrows: [...header.querySelectorAll('.lyra-page-header__scroll')].filter(shown).length,
      wider: document.documentElement.scrollWidth - innerWidth,
      toggle: inWindow(header.querySelector('.lyra-page-header__toggle'))
    };
  })()`);
  for (const text of ['srv-paris-01 production Europe ouest, grappe principale, noeud de calcul numero quarante-deux', 'Anticonstitutionnellement'.repeat(3)]) {
    await setTitle(text);
    const read = await titleState();
    check(read.lines > 1 && !read.cut && !read.under && read.arrows === 0, `À 375 px le titre long n'est pas lu en entier sur plusieurs lignes : ${JSON.stringify(read)}.`);
    check(read.wider <= 0 && read.toggle, `À 375 px le titre long élargit la page ou chasse « Voir plus » : ${JSON.stringify(read)}.`);
  }
  step('titre d\'en-tête long, mot unique compris, entier sur plusieurs lignes à 375 px, sans chevron');

  await send('Emulation.setDeviceMetricsOverride', { width: 768, height: 900, deviceScaleFactor: 1, mobile: false });
  await setTitle('srv-paris-01-production-europe-ouest-grappe-principale-noeud-de-calcul-numero-quarante-deux');
  await waitFor('le chevron de fin du titre', `document.querySelector('#details-shell .lyra-page-header__scroll--end')?.getClientRects().length > 0`);
  await clickOn('#details-shell .lyra-page-header__scroll--end');
  await waitFor('le titre défilé', `Math.abs(document.querySelector(${JSON.stringify(title)}).scrollLeft) > 10`);
  await waitFor('le chevron de début du titre', `document.querySelector('#details-shell .lyra-page-header__scroll--start')?.getClientRects().length > 0`);
  await setTitle(shortTitle);
  step('titre d\'en-tête long défilé par son chevron à 768 px');
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await pause(300);

  // The header's back button names no destination: it steps back in the history, to the page the
  // reader came from.
  await session.visit('/components/badges', '.lyra-badge');
  await session.visit('/components/details', '#details-shell .lyra-page-header__back');
  await clickOn('#details-shell .lyra-page-header__back');
  await waitFor('le retour à la page précédente', "location.pathname === '/components/badges'");
  step('retour sans destination : un pas en arrière dans l\'historique');

  // The pinned actions of the page header, with the markup of a pipeline run page (icon, back button,
  // two badges, a split button in the actions, a "⋮" menu of four entries, a pinned "Run again"): on a
  // phone the pinned button is in sight without any click, on a row of its own under line 2 (the subtitle, R-26) and flush
  // with the inline end of the header, and the "⋮" trigger stays on line 1 at the end of the title row,
  // whether "Show more" is closed or open (recette R-30, R-31, R-40).
  const pinnedBox = `(() => {
    const header = document.getElementById('details-pinned');
    const rect = element => { const box = element.getBoundingClientRect(); return { top: box.top, bottom: box.bottom, left: box.left, right: box.right, width: box.width, height: box.height }; };
    const row = header.querySelector('.lyra-page-header__row');
    // On a phone the title row lends its items to the frame (display: contents, R-26) and has no box of its
    // own: the end it aligns to is then the inner end of the frame.
    const frame = header.querySelector('.lyra-page-header__frame');
    const frameStyle = getComputedStyle(frame);
    const frameEnd = frame.getBoundingClientRect().right - parseFloat(frameStyle.borderRightWidth) - parseFloat(frameStyle.paddingRight);
    const rowBox = row.getClientRects().length > 0 ? rect(row) : { ...rect(row), right: frameEnd };
    const back = header.querySelector('.lyra-page-header__back');
    const title = header.querySelector('.lyra-page-header__title');
    const pinned = document.getElementById('details-pinned-relaunch');
    const trigger = header.querySelector('.lyra-page-header__menu .lyra-overflow-menu__trigger');
    const toggle = header.querySelector('.lyra-page-header__toggle');
    const trail = header.querySelector('.lyra-page-header__trail');
    return { viewport: innerWidth, row: rowBox, back: rect(back), title: rect(title), trail: rect(trail), trailText: trail.innerText.trim(), pinned: rect(pinned), pinnedShown: pinned.getClientRects().length > 0, trigger: rect(trigger), toggleShown: toggle.getClientRects().length > 0, expanded: toggle.getAttribute('aria-expanded') };
  })()`;
  for (const width of [375, 320]) {
    await send('Emulation.setDeviceMetricsOverride', { width, height: 812, deviceScaleFactor: 1, mobile: true });
    await session.visit('/components/details', '#details-pinned-relaunch');
    await evaluate("document.getElementById('details-pinned').scrollIntoView({ block: 'center' })");
    await pause(400);
    for (const state of ['closed', 'open']) {
      if (state === 'open') {
        await clickOn('#details-pinned .lyra-page-header__toggle');
        await waitFor('« Voir plus » ouvert', "document.querySelector('#details-pinned .lyra-page-header__toggle')?.getAttribute('aria-expanded') === 'true'");
        await pause(300);
      }

      const box = await evaluate(pinnedBox);
      const where = `à ${width} px, « Voir plus » ${state}`;
      check(box.toggleShown, `Le bouton « Voir plus » est absent ${where} : ${JSON.stringify(box)}.`);
      check(box.expanded === (state === 'open' ? 'true' : 'false'), `État de « Voir plus » inattendu ${where} : ${box.expanded}.`);
      check(box.pinnedShown && box.pinned.width > 0 && box.pinned.left >= 0 && box.pinned.right <= box.viewport, `Le bouton épinglé n'est pas visible sans clic ${where} : ${JSON.stringify(box.pinned)}.`);
      check(Math.abs(box.pinned.right - box.row.right) <= 1, `Le bouton épinglé n'est pas aligné à la fin de l'en-tête ${where} : ${box.pinned.right} contre ${box.row.right}.`);
      check(box.pinned.top >= box.trigger.bottom - 1, `Le bouton épinglé n'est pas sous la ligne 1 ${where} : ${box.pinned.top} contre ${box.trigger.bottom}.`);
      check(box.trailText.length > 0 && box.trail.top >= box.trigger.bottom - 1 && box.pinned.top >= box.trail.bottom - 1, `La ligne 2 ne passe pas entre le titre et le bouton épinglé ${where} : ${JSON.stringify({ trigger: box.trigger, trail: box.trail, trailText: box.trailText, pinned: box.pinned })}.`);
      check(Math.abs(box.trigger.top - box.back.top) <= 2 && box.trigger.top < box.pinned.top, `Le menu ⋮ n'est pas sur la ligne du titre ${where} : ${box.trigger.top} contre ${box.back.top}.`);
      check(box.trigger.left >= box.title.right - 1 && Math.abs(box.trigger.right - box.row.right) <= 1, `Le menu ⋮ n'est pas à l'extrémité de la ligne du titre ${where} : ${JSON.stringify({ trigger: box.trigger, title: box.title, row: box.row })}.`);
    }

    await clickOn('#details-pinned .lyra-page-header__toggle');
    await waitFor('« Voir plus » refermé', "document.querySelector('#details-pinned .lyra-page-header__toggle')?.getAttribute('aria-expanded') === 'false'");

    // A title of one line leaves line 1 as tall as its buttons: the back button starts at the top of the
    // block, line 2 right under it. A longer one is read whole there too, the block growing with it.
    const lineOne = text => evaluate(`(() => {
      const header = document.getElementById('details-pinned');
      const title = header.querySelector('.lyra-page-header__title');
      title.firstChild.data = ${JSON.stringify(text)};
      const frame = header.querySelector('.lyra-page-header__frame');
      const style = getComputedStyle(frame);
      const back = header.querySelector('.lyra-page-header__back').getBoundingClientRect();
      const range = document.createRange();
      range.selectNodeContents(title);
      return {
        lines: new Set([...range.getClientRects()].map(line => Math.round(line.top))).size,
        above: back.top - frame.getBoundingClientRect().top - parseFloat(style.borderTopWidth) - parseFloat(style.paddingTop),
        below: header.querySelector('.lyra-page-header__trail').getBoundingClientRect().top - back.bottom - parseFloat(style.rowGap),
        cut: title.scrollWidth > title.clientWidth + 1,
        wider: document.documentElement.scrollWidth - innerWidth
      };
    })()`);
    const short = await lineOne('Run');
    check(short.lines === 1 && Math.abs(short.above) <= 0.5 && Math.abs(short.below) <= 0.5, `Un titre d'une ligne agrandit la ligne 1 d'un en-tête à actions épinglées à ${width} px : ${JSON.stringify(short)}.`);
    const long = await lineOne('srv-paris-01 production Europe ouest, grappe principale');
    check(long.lines > 1 && !long.cut && long.wider <= 0 && long.above > 0, `Le titre long d'un en-tête à actions épinglées n'est pas lu en entier à ${width} px : ${JSON.stringify(long)}.`);
  }

  step('titre d\'une ligne sans effet sur la hauteur de la ligne 1 d\'un en-tête à actions épinglées, titre long entier, à 375 et 320 px');
  step('actions épinglées de l\'en-tête visibles sans clic sous la ligne 2 et menu ⋮ au bout de la ligne du titre à 375 et 320 px, « Voir plus » fermé et ouvert');
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await pause(300);

  // 9. The appearance window: the control size and the Black hole theme, whose canvas the scope draws.
  await session.visit('/components/theme', '#demo-appearance-window');
  await clickOn('#demo-appearance-window');
  await waitFor('la fenêtre d\'apparence', "document.querySelectorAll('.lyra-appearance-window .lyra-appearance-window__scale').length === 2");
  // The size of the controls is the second scale row: enlarge with its button until its slider reads level 7.
  await evaluate(`(async () => { const group = () => document.querySelectorAll('.lyra-appearance-window .lyra-appearance-window__scale')[1]; for (let guard = 0; guard < 12 && document.documentElement.dataset.oeControlSize !== '7'; guard++) { const level = Math.round(parseFloat(group().querySelector('input[type="range"]').value)); group().querySelectorAll('button')[level < 7 ? 1 : 0].click(); await new Promise(resolve => setTimeout(resolve, 150)); } })()`);
  await waitFor('la taille des contrôles posée', "document.documentElement.dataset.oeControlSize === '7'").catch(async error => {
    // What the window held when the size did not land: which scale rows, their percentages and names, and the size set.
    const state = await evaluate(`JSON.stringify({ size: document.documentElement.dataset.oeControlSize ?? null, rows: [...document.querySelectorAll('.lyra-appearance-window .lyra-appearance-window__scale')].map(group => ({ label: document.getElementById(group.closest('[aria-labelledby]').getAttribute('aria-labelledby'))?.textContent.trim(), percent: group.querySelector('.lyra-slider__value')?.textContent.trim(), connected: group.isConnected })) })`);
    throw new Error(`${error.message} État : ${state}`);
  });
  // The probe browser draws WebGL in software, which lyra-black-hole.js refuses
  // (failIfMajorPerformanceCaveat) for the CSS field: the request loses that flag here so the drawing
  // path runs, and its slow frames bring the guard that holds the field still.
  await evaluate(`(() => { const original = HTMLCanvasElement.prototype.getContext; window.__lyraGetContext = original; HTMLCanvasElement.prototype.getContext = function (type, options) { return original.call(this, type, type === 'webgl' && options ? { ...options, failIfMajorPerformanceCaveat: false } : options); }; })()`);
  await evaluate(`(() => { const select = document.querySelector('.lyra-appearance-window select'); select.value = [...select.options].at(-1).value; select.dispatchEvent(new Event('change', { bubbles: true })); })()`);
  // The canvas is drawn before the scope starts the script on it: the request keeps its relaxed flag
  // until the first frame sizes the canvas to the window, else start() can still meet the plain one.
  // The page also previews themes in its own scopes: the scope that follows the appearance is #theme-following.
  await waitFor('le fond de Trou noir', "(() => { const canvas = document.querySelector('#theme-following .lyra-theme-scope__canvas'); return canvas !== null && canvas.width === Math.round(innerWidth * Math.min(Math.max(devicePixelRatio || 1, 1), 2)); })()", 10_000);
  await evaluate('HTMLCanvasElement.prototype.getContext = window.__lyraGetContext');
  // The field follows the system's wish for less motion as it changes.
  await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await pause(200);
  await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: '' }] });
  // The drawing follows the window size, the page visibility and the palette, and stops with the theme.
  await send('Emulation.setDeviceMetricsOverride', { width: 1200, height: 860, deviceScaleFactor: 1, mobile: false });
  await pause(200);
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await evaluate("document.dispatchEvent(new Event('visibilitychange'))");
  await evaluate(`(() => { const select = [...document.querySelectorAll('.lyra-appearance-window select')][1]; select.value = [...select.options][1].value; select.dispatchEvent(new Event('change', { bubbles: true })); })()`);
  await pause(300);
  await evaluate(`(() => { const select = document.querySelector('.lyra-appearance-window select'); select.value = [...select.options][0].value; select.dispatchEvent(new Event('change', { bubbles: true })); })()`);
  await waitFor('le fond de Trou noir retiré', "document.querySelector('#theme-following .lyra-theme-scope__canvas') === null", 10_000);

  // The window never overflows, whatever the theme (the Retro theme widens its buttons: uppercase,
  // weight 800, offset shadows). Every theme of the list, in light and dark, at text size 1, 5 and 10, in
  // compact and comfortable density, at 1280 and 375 px: the window does not scroll sideways and no
  // button clips its own text. The sweep runs inside the page through the window's own controls and
  // waits two frames after each change; a dark-only theme keeps its fixed mode. One call sweeps the theme at
  // `index` alone, so no single CDP command holds the page for the whole list.
  const sweepWindow = async index => {
    const settle = () => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve, 40))));
    const windowOf = () => document.querySelector('.lyra-appearance-window');
    const themeSelect = () => windowOf().querySelector('select');
    const modeButtons = () => [...windowOf().querySelectorAll('.lyra-appearance-window__modes button[role="radio"]')];
    const densityItems = () => [...windowOf().querySelector('[role="radiogroup"]:not(.lyra-appearance-window__modes)').querySelectorAll('.lyra-select-bar__item')];
    // The text size is the first scale row (reduce button, slider, enlarge button, then default): step with its buttons until the slider reads the level asked.
    const setTextSize = async level => {
      for (let guard = 0; guard < 12; guard++) {
        const group = windowOf().querySelectorAll('.lyra-appearance-window__scale')[0];
        const shown = Math.round(parseFloat(group.querySelector('input[type="range"]').value));
        if (shown === level) return;
        group.querySelectorAll('button')[shown < level ? 1 : 0].click();
        await settle();
      }
    };
    const change = (element, value) => { element.value = value; element.dispatchEvent(new Event('input', { bubbles: true })); element.dispatchEvent(new Event('change', { bubbles: true })); };
    const nameOf = button => button.getAttribute('aria-label') || button.textContent.trim() || button.className;
    const measure = () => {
      const dialog = windowOf();
      const problems = [];
      if (dialog.scrollWidth > dialog.clientWidth) {
        // Named by its widest culprit: the element whose right edge passes the dialog's visible width.
        const limit = dialog.getBoundingClientRect().left + dialog.clientLeft + dialog.clientWidth;
        const culprit = [...dialog.querySelectorAll('*')].filter(element => element.getBoundingClientRect().right > limit + 1).at(-1);
        const named = culprit ? `${culprit.tagName.toLowerCase()}.${String(culprit.className.baseVal ?? culprit.className).trim().split(/\s+/).slice(0, 2).join('.')}` : 'aucun élément';
        problems.push(`fenêtre ${dialog.scrollWidth}>${dialog.clientWidth} (${named})`);
      }
      const footer = dialog.querySelector('.lyra-appearance-window__footer');
      if (footer && footer.scrollWidth > footer.clientWidth) problems.push(`pied ${footer.scrollWidth}>${footer.clientWidth}`);
      // A button is cut when its content does not fit it: an element of it reaching past its box, or a
      // label wider than its line. The button's own scrollWidth is not read: the close button widens its
      // hit area with an absolute ::before beyond its box on purpose, and that counts in scrollWidth.
      for (const button of dialog.querySelectorAll('button')) {
        if (button.getClientRects().length === 0) continue;
        const box = button.getBoundingClientRect();
        const outside = [...button.querySelectorAll('*')].find(element => { const own = element.getBoundingClientRect(); return own.width > 0 && (own.left < box.left - 1 || own.right > box.right + 1); });
        const label = [...button.querySelectorAll('.lyra-button__content')].find(element => element.scrollWidth > element.clientWidth + 1);
        if (outside || label) problems.push(`bouton « ${nameOf(button)} » ${outside ? 'déborde' : `libellé ${label.scrollWidth}>${label.clientWidth}`}`);
      }

      return problems;
    };

    const themes = [...themeSelect().options].map(option => ({ value: option.value, text: option.text }));
    const swept = [themes[index]];
    const initialMode = modeButtons().findIndex(button => button.getAttribute('aria-checked') === 'true');
    const failures = [];
    let combinations = 0;
    for (const theme of swept) {
      change(themeSelect(), theme.value);
      await settle();
      for (const mode of [0, 1]) {
        const button = modeButtons()[mode];
        if (!button.disabled) {
          button.click();
          await settle();
        }

        const shown = modeButtons().findIndex(candidate => candidate.getAttribute('aria-checked') === 'true');
        for (const level of [1, 5, 10]) {
          await setTextSize(level);
          for (const density of [0, 1]) {
            densityItems()[density].click();
            await settle();
            combinations++;
            const problems = measure();
            // An overflow seen once in fifty runs (Octet, 1 to 3 px, no element named) and never reproduced:
            // the failure says whether it lasts, which fonts were still loading, what was animating and
            // which elements reached the edge.
            if (problems.length > 0) {
              const dialog = windowOf();
              const limit = dialog.getBoundingClientRect().left + dialog.clientLeft + dialog.clientWidth;
              const diag = {
                fonts: document.fonts.status, pending: [...document.fonts].filter(face => face.status !== 'loaded' && face.status !== 'unloaded').map(face => `${face.family}:${face.status}`),
                anims: document.getAnimations().filter(animation => animation.playState === 'running').map(animation => `${String(animation.effect?.target?.className?.baseVal ?? animation.effect?.target?.className ?? '').slice(0, 40)}:${animation.transitionProperty ?? animation.animationName}`).slice(0, 6),
                edges: [...dialog.querySelectorAll('*')].map(element => ({ element, right: element.getBoundingClientRect().right })).filter(item => item.right > limit - 0.5).sort((a, b) => b.right - a.right).slice(0, 4).map(item => `${item.element.tagName.toLowerCase()}.${String(item.element.className.baseVal ?? item.element.className).trim().split(/\s+/).slice(0, 2).join('.')}@${item.right.toFixed(2)}`),
                limit: limit.toFixed(2), width: dialog.getBoundingClientRect().width.toFixed(2)
              };
              await new Promise(resolve => setTimeout(resolve, 500));
              diag.after = measure();
              problems.push(`DIAG ${JSON.stringify(diag)}`);
            }
            if (problems.length > 0) failures.push(`${theme.text} / mode ${shown} / texte ${level} / densité ${density} / ${innerWidth} px : ${problems.slice(0, 4).join(', ')}`);
          }
        }
      }
    }

    change(themeSelect(), themes[0].value);
    await setTextSize(5);
    densityItems()[1].click();
    if (initialMode >= 0 && !modeButtons()[initialMode].disabled) modeButtons()[initialMode].click();
    await settle();
    return { themes: themes.length, combinations, failures };
  };
  for (const width of [1280, 375]) {
    await send('Emulation.setDeviceMetricsOverride', { width, height: width < 600 ? 812 : 900, deviceScaleFactor: 1, mobile: width < 600 });
    await pause(300);
    const themeCount = await evaluate("document.querySelector('.lyra-appearance-window select').options.length");
    const swept = { themes: themeCount, combinations: 0, failures: [] };
    for (let index = 0; index < themeCount; index++) {
      const part = await evaluate(`(${sweepWindow})(${index})`);
      swept.combinations += part.combinations;
      swept.failures.push(...part.failures);
    }
    check(swept.themes >= 15, `La liste des thèmes de la fenêtre n'en compte que ${swept.themes} : le balayage ne prouverait pas les 15 thèmes.`);
    check(swept.combinations === swept.themes * 12, `Balayage incomplet à ${width} px : ${swept.combinations} combinaisons mesurées sur ${swept.themes * 12}.`);
    check(swept.failures.length === 0, `La fenêtre d'apparence déborde (${swept.failures.length} cas sur ${swept.combinations}) : ${swept.failures.slice(0, 6).join(' | ')}`);
  }

  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await pause(300);
  step('fenêtre d\'apparence sans débordement : chaque thème, clair et sombre, texte 1, 5 et 10, densité compacte et aérée, à 1280 et 375 px');

  // The window is moved by its header.
  const header =await session.pointOf('section.lyra-dialog [data-lyra-dialog-drag-handle]');
  const grip = { x: header.x - 60, y: header.y };
  const left = await evaluate("document.querySelector('section.lyra-dialog').getBoundingClientRect().left");
  await mouse('mouseMoved', grip, { button: 'none' });
  await mouse('mousePressed', grip);
  for (let index = 1; index <= 5; index++) await mouse('mouseMoved', { x: grip.x - index * 20, y: grip.y + index * 10 }, { buttons: 1 });
  await mouse('mouseReleased', { x: grip.x - 100, y: grip.y + 50 });
  await waitFor('la fenêtre déplacée', `Math.abs(document.querySelector('section.lyra-dialog').getBoundingClientRect().left - ${left}) > 40`);
  await clickOn('.lyra-appearance-window .lyra-dialog__close');
  await waitFor('la fenêtre fermée', "document.querySelector('.lyra-appearance-window') === null || document.querySelector('.lyra-appearance-window').getClientRects().length === 0");
  step('fenêtre d\'apparence : taille des contrôles, Trou noir et retour, déplacée, fermée');

  // 10. Form helpers: the first invalid field focused on submit, a text copied by its button.
  await session.visit('/components/validation', '#signup-name');
  await evaluate("document.getElementById('signup-name').closest('form').querySelector('button[type=\"submit\"]').scrollIntoView({ block: 'center' })");
  await clickOn('form:has(#signup-name) button[type="submit"]');
  await waitFor('le premier champ invalide focalisé', "document.activeElement?.id === 'signup-name' || document.activeElement?.closest('[aria-invalid=\"true\"]') !== null");
  step('premier champ invalide focalisé');

  const origin = new URL(await evaluate('location.href')).origin;
  await send('Browser.grantPermissions', { origin, permissions: ['clipboardReadWrite', 'clipboardSanitizedWrite'] });
  await send('Emulation.setFocusEmulationEnabled', { enabled: true });
  await session.visit('/components/code-reading', '.lyra-code-block__copy');
  await clickOn('.lyra-code-block__copy');
  await waitFor('le texte copié', "navigator.clipboard.readText().then(text => text.includes('dotnet test'))");
  await send('Emulation.setFocusEmulationEnabled', { enabled: false });
  step('bloc de code copié dans le presse-papiers');

  // The list of a filterable dropdown in a dialog: fixed under its field, on top, and the dialog's own
  // scrolling does not grow for it.
  await session.visit('/components/dialogs', '#dialog-sticky');
  await evaluate("[...document.querySelectorAll('button')].find(button => button.textContent.trim() === 'Edit the file').click()");
  await waitFor('le formulaire ouvert', "document.querySelector('#dialogs-example-owner') !== null");
  const dialogBody = "document.querySelector('.lyra-dialog__content')";
  const room = await evaluate(`${dialogBody}.scrollHeight`);
  await evaluate("document.querySelector('#dialogs-example-owner').scrollIntoView({ block: 'end' })");
  await clickOn('#dialogs-example-owner');
  await waitFor('la liste ouverte', "document.querySelector('.lyra-autocomplete__results--floating [role=option]') !== null");
  await pause(100);
  const list = await evaluate(`(() => {
    const list = document.querySelector('.lyra-autocomplete__results--floating');
    const box = list.getBoundingClientRect();
    const input = document.querySelector('#dialogs-example-owner').getBoundingClientRect();
    const bottom = document.elementFromPoint(box.left + box.width / 2, box.bottom - 4);
    return JSON.stringify({
      position: getComputedStyle(list).position,
      widths: [box.width, input.width],
      apart: box.top >= input.bottom - 1 || box.bottom <= input.top + 1,
      onTop: bottom?.closest('.lyra-autocomplete__results') === list,
      inWindow: box.bottom <= innerHeight && box.top >= 0,
      scroll: ${dialogBody}.scrollHeight
    });
  })()`).then(JSON.parse);
  check(list.position === 'fixed' && Math.abs(list.widths[0] - list.widths[1]) <= 2 && list.apart && list.onTop && list.inWindow, `liste mal placée : ${JSON.stringify(list)}`);
  check(list.scroll <= room, `la liste agrandit le défilement du dialogue : ${room} -> ${list.scroll}`);
  step('liste filtrable au-dessus de son dialogue, sans défilement ajouté');

  // A cell holding controls is never read as cut text: only the cell of plain text shows its tooltip.
  await session.visit('/components/progress', '#page-veil-card');
  await evaluate(`(() => {
    const table = document.createElement('table');
    table.id = 'probe-cut-cells';
    table.className = 'lyra-data-grid';
    table.innerHTML = '<tbody><tr><td><button type="button">Une action au nom bien trop long pour la cellule</button></td><td>Un texte bien trop long pour tenir dans sa cellule</td></tr></tbody>';
    document.querySelector('main').prepend(table);
    for (const cell of table.querySelectorAll('td')) cell.style.cssText = 'max-width: 60px; overflow: hidden; white-space: nowrap; text-overflow: ellipsis;';
  })()`);
  const anyTip = "document.querySelector('.lyra-title-tooltip--visible') !== null";
  await hover('#probe-cut-cells td:nth-child(1)');
  await pause(900);
  check(!(await evaluate(anyTip)), 'une cellule de commandes montre une bulle de texte coupé');
  await hover('#probe-cut-cells td:nth-child(2)');
  await waitFor('la bulle du texte coupé', anyTip);
  await evaluate("document.getElementById('probe-cut-cells').remove()");
  step('cellule de commandes sans bulle de texte coupé, cellule de texte avec');
}
