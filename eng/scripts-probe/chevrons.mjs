// The scroll chevrons of a tab strip and of the sidebar menu (focus/tabs.js, configureOverflow), recette
// R1-22: they lie over the edge of the scrolling box and take no room, so the content never moves when one
// comes or goes, and the end of the list is told with a margin of a few pixels, lit later than it goes out,
// so a position at the stop cannot make a chevron flicker. Driven in a real Chromium, a position at a time,
// with the geometry read back after each: the size of the box and the place of the content must not
// depend on a chevron, whatever the offset.

export async function chevronSteps(session, results) {
  const { evaluate, waitFor, check, send, clickOn, pause } = session;
  const step = session.stepRecorder(results);

  // Drives one scrolling box. `selectors` names the strip (that holds the chevrons), the viewport that
  // scrolls and the two chevrons; `upright` is a vertical box. Returns what it measured.
  const drive = async (label, selectors, upright) => {
    const probe = `(async () => {
      const { strip, viewport, start, end } = ${JSON.stringify(selectors)};
      const box = document.querySelector(strip);
      const view = box.querySelector(viewport);
      const first = box.querySelector(start);
      const last = box.querySelector(end);
      const frames = async count => { for (let index = 0; index < count; index++) await new Promise(resolve => requestAnimationFrame(resolve)); };
      const size = () => ${upright ? 'view.clientHeight' : 'view.clientWidth'};
      const maximum = () => ${upright ? 'view.scrollHeight - view.clientHeight' : 'view.scrollWidth - view.clientWidth'};
      const place = () => { const content = [...view.querySelectorAll('*')].find(element => element.getClientRects().length > 0).getBoundingClientRect(); const frame = view.getBoundingClientRect(); return Math.round((${upright ? 'content.top - frame.top' : 'content.left - frame.left'}) + (${upright ? 'view.scrollTop' : 'view.scrollLeft'})); };
      const scrollTo = async offset => { view.scrollTo({ ${upright ? 'top' : 'left'}: offset, behavior: 'instant' }); await frames(3); };
      const lit = () => ({ start: !first.hidden, end: !last.hidden });
      const length = maximum();
      // The chevrons have no say in the geometry: the size of the viewport and the place of the content
      // at rest are the same at every offset, chevron or not. Recorded while walking the whole box.
      const sizes = new Set();
      const places = new Set();
      const flips = [];
      let previous = null;
      for (let offset = 0; offset <= length; offset += 1) {
        await scrollTo(offset);
        sizes.add(size());
        places.add(place());
        const now = JSON.stringify(lit());
        if (now !== previous) { flips.push({ offset, lit: now }); previous = now; }
      }
      // Settled at the stop, the chevrons stop changing: no toggle during 20 frames.
      await scrollTo(length);
      let toggles = 0;
      const watcher = new MutationObserver(() => { toggles++; });
      watcher.observe(first, { attributes: true, attributeFilter: ['hidden'] });
      watcher.observe(last, { attributes: true, attributeFilter: ['hidden'] });
      await frames(20);
      const settled = toggles;
      // Hysteresis: the end chevron is lit when more than 4 px remain hidden after it and goes out when
      // at most 2 do; from the stop it stays out 3 px short of the end, comes at 8, and stays at 3.
      await scrollTo(length);
      const atStop = lit().end;
      await scrollTo(length - 3);
      const nearStop = lit().end;
      await scrollTo(length - 8);
      const wellShort = lit().end;
      await scrollTo(length - 3);
      const backNear = lit().end;
      await scrollTo(length - 1);
      const backAtStop = lit().end;
      watcher.disconnect();
      const over = (chevron, edge) => { const a = chevron.getBoundingClientRect(); const b = view.getBoundingClientRect(); return ${upright} ? (edge === 'start' ? a.top >= b.top - 1 && a.bottom <= b.bottom + 1 : a.top >= b.top - 1 && a.bottom <= b.bottom + 1) : a.left >= b.left - 6 && a.right <= b.right + 6; };
      await scrollTo(Math.floor(length / 2));
      const position = [getComputedStyle(first).position, getComputedStyle(last).position];
      const inside = [over(first, 'start'), over(last, 'end')];
      return { length, sizes: [...sizes], places: [...places], flips, settled, atStop, nearStop, wellShort, backNear, backAtStop, position, inside, middle: lit() };
    })()`;
    const seen = await evaluate(probe);
    check(seen.length > 20, `${label} : la boîte ne défile que de ${seen.length} px, la sonde ne prouverait rien.`);
    check(seen.sizes.length === 1, `${label} : la taille de la fenêtre de défilement change avec un chevron (${seen.sizes.join(', ')} px).`);
    check(seen.places.length === 1, `${label} : le contenu bouge quand un chevron vient ou part (${seen.places.join(', ')}).`);
    check(seen.position.every(value => value === 'absolute'), `${label} : un chevron est dans le flux (${seen.position.join(', ')}).`);
    check(seen.inside.every(Boolean), `${label} : un chevron sort de la boîte qu'il recouvre.`);
    check(seen.flips.length === 3 && JSON.parse(seen.flips[0].lit).start === false && JSON.parse(seen.flips[0].lit).end === true
      && JSON.parse(seen.flips[1].lit).start === true && JSON.parse(seen.flips[1].lit).end === true
      && JSON.parse(seen.flips[2].lit).start === true && JSON.parse(seen.flips[2].lit).end === false,
      `${label} : les chevrons ne suivent pas début seul, deux, fin seule : ${JSON.stringify(seen.flips)}.`);
    check(seen.settled === 0, `${label} : un chevron change encore après l'arrêt (${seen.settled} bascule(s)).`);
    check(seen.atStop === false && seen.nearStop === false && seen.wellShort === true && seen.backNear === true && seen.backAtStop === false,
      `${label} : l'hystérésis de la butée n'est pas respectée : ${JSON.stringify({ atStop: seen.atStop, nearStop: seen.nearStop, wellShort: seen.wellShort, backNear: seen.backNear, backAtStop: seen.backAtStop })}.`);
    return seen;
  };

  // 1. A tab strip too narrow for its tabs, on the tabs page.
  await send('Emulation.setDeviceMetricsOverride', { width: 250, height: 800, deviceScaleFactor: 1, mobile: false });
  await session.visit('/components/tabs', '#tabs-overflow .lyra-tabs__strip [role="tab"]');
  await waitFor('une bande d\'onglets qui déborde', "(() => { const view = document.querySelector('#tabs-overflow .lyra-tabs__viewport'); return view.scrollWidth - view.clientWidth > 20; })()");
  await drive('onglets', { strip: '#tabs-overflow .lyra-tabs__strip', viewport: '.lyra-tabs__viewport', start: '.lyra-tabs__scroll--start', end: '.lyra-tabs__scroll--end' }, false);
  step('onglets : chevrons posés sur la bande, ni taille ni contenu qui bougent, butée à marge');

  // 2. The keyboard brings a focused tab clear of the chevron that now covers the edge.
  await evaluate("document.querySelector('#tabs-overflow .lyra-tabs__viewport').scrollTo({ left: 0, behavior: 'instant' })");
  await pause(150);
  const lastTab = "[...document.querySelectorAll('#tabs-overflow .lyra-tabs__strip [role=\"tab\"]')].at(-1)";
  await evaluate(`${lastTab}.focus()`);
  await send('Input.dispatchKeyEvent', { type: 'rawKeyDown', key: 'Shift', code: 'ShiftLeft', windowsVirtualKeyCode: 16 });
  await send('Input.dispatchKeyEvent', { type: 'keyUp', key: 'Shift', code: 'ShiftLeft', windowsVirtualKeyCode: 16 });
  await send('Input.dispatchKeyEvent', { type: 'rawKeyDown', key: 'Tab', code: 'Tab', windowsVirtualKeyCode: 9 });
  await send('Input.dispatchKeyEvent', { type: 'keyUp', key: 'Tab', code: 'Tab', windowsVirtualKeyCode: 9 });
  await evaluate(`${lastTab}.focus()`);
  await pause(300);
  const covered = await evaluate(`(() => {
    const tab = ${lastTab}.getBoundingClientRect();
    const hit = [...document.querySelectorAll('#tabs-overflow .lyra-tabs__strip .lyra-tabs__scroll')].filter(chevron => !chevron.hidden).map(chevron => chevron.getBoundingClientRect()).filter(box => box.left < tab.right && box.right > tab.left && box.top < tab.bottom && box.bottom > tab.top);
    return hit.length;
  })()`);
  check(covered === 0, 'Le dernier onglet, focalisé, reste sous un chevron.');
  step('onglet focalisé amené hors de la zone d\'un chevron');

  // 3. The sidebar menu, shortened until it scrolls, on the shell page.
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 800, deviceScaleFactor: 1, mobile: false });
  await session.visit('/components/page-shell', '#shell-sidebar');
  await evaluate(`(() => { const toggle = document.querySelector('[aria-controls="shell-sidebar"]'); if (!document.querySelector('#shell-sidebar').classList.contains('lyra-sidebar--open')) toggle.click(); })()`);
  await waitFor('le menu de la coquille ouvert', "document.querySelector('#shell-sidebar').classList.contains('lyra-sidebar--open')");
  await evaluate("(() => { const aside = document.querySelector('#shell-sidebar'); aside.style.height = '110px'; aside.style.maxHeight = '110px'; })()");
  await waitFor('un menu qui déborde', "(() => { const view = document.querySelector('#shell-sidebar .lyra-sidebar__viewport'); return view.scrollHeight - view.clientHeight > 20; })()");
  await drive('menu latéral', { strip: '#shell-sidebar .lyra-sidebar__scroller', viewport: '.lyra-sidebar__viewport', start: '.lyra-sidebar__scroll--start', end: '.lyra-sidebar__scroll--end' }, true);
  await evaluate("(() => { const aside = document.querySelector('#shell-sidebar'); aside.style.height = ''; aside.style.maxHeight = ''; })()");
  step('menu latéral : chevrons posés sur le menu, ni taille ni contenu qui bougent, butée à marge');

  // 4. A click on a chevron still scrolls by about a page, and the strip stays whole.
  await send('Emulation.setDeviceMetricsOverride', { width: 250, height: 800, deviceScaleFactor: 1, mobile: false });
  await session.visit('/components/tabs', '#tabs-overflow .lyra-tabs__strip [role="tab"]');
  await waitFor('une bande d\'onglets qui déborde', "(() => { const view = document.querySelector('#tabs-overflow .lyra-tabs__viewport'); return view.scrollWidth - view.clientWidth > 20; })()");
  await waitFor('le chevron de fin', "document.querySelector('#tabs-overflow .lyra-tabs__scroll--end') && !document.querySelector('#tabs-overflow .lyra-tabs__scroll--end').hidden");
  await clickOn('#tabs-overflow .lyra-tabs__scroll--end');
  await waitFor('la bande défilée par son chevron', "document.querySelector('#tabs-overflow .lyra-tabs__viewport').scrollLeft > 10");
  step('chevron des onglets cliqué : la bande défile');

  // 5. A select bar on a phone, its last option chosen by the page: in view and clear of the chevrons as soon as
  // it is shown, the page at its top and the focus where it was.
  await send('Emulation.setDeviceMetricsOverride', { width: 375, height: 800, deviceScaleFactor: 1, mobile: false });
  await session.visit('/components/cron-editor', '#cron-custom .lyra-select-bar [role="radio"][aria-checked="true"]');
  await waitFor('une barre de choix qui déborde et a défilé', "(() => { const view = document.querySelector('#cron-custom .lyra-select-bar__viewport'); return view.scrollWidth - view.clientWidth > 20 && view.scrollLeft > 0; })()");
  await pause(300);
  const chosen = await evaluate(`(() => {
    const bar = document.querySelector('#cron-custom .lyra-select-bar');
    const view = bar.querySelector('.lyra-select-bar__viewport').getBoundingClientRect();
    const item = bar.querySelector('[role="radio"][aria-checked="true"]').getBoundingClientRect();
    const covered = [...bar.querySelectorAll('.lyra-select-bar__scroll')].filter(chevron => !chevron.hidden).map(chevron => chevron.getBoundingClientRect()).filter(box => box.left < item.right - 0.5 && box.right > item.left + 0.5).length;
    return { inside: item.left >= view.left - 0.5 && item.right <= view.right + 0.5, covered, page: [scrollX, scrollY], focused: bar.contains(document.activeElement) };
  })()`);
  check(chosen.inside && chosen.covered === 0, `Le choix retenu d'une barre étroite n'est pas en vue : ${JSON.stringify(chosen)}.`);
  check(chosen.page.every(offset => offset === 0) && !chosen.focused, `Amener le choix en vue a bougé la page ou le focus : ${JSON.stringify(chosen)}.`);
  step('barre de choix étroite : choix retenu en vue au chargement, page et focus inchangés');

  // 6. A page opened directly on a far tab, on a phone, then a tab selected by the page's own code: the tab
  // is in view and clear of the chevrons, the page has not moved up or down, the focus was not taken. Once in
  // each writing direction.
  const selectedTab = strip => `(() => {
    const view = ${strip}.querySelector('.lyra-tabs__viewport');
    const box = view.getBoundingClientRect();
    const tab = view.querySelector('[role="tab"][aria-selected="true"]');
    const item = tab.getBoundingClientRect();
    const covered = [...${strip}.querySelectorAll('.lyra-tabs__strip .lyra-tabs__scroll')].filter(chevron => !chevron.hidden).map(chevron => chevron.getBoundingClientRect()).filter(edge => edge.left < item.right - 0.5 && edge.right > item.left + 0.5).length;
    return { tab: tab.textContent.trim(), overflow: view.scrollWidth - view.clientWidth, inView: item.left >= box.left - 0.5 && item.right <= box.right + 0.5, covered, page: [scrollX, scrollY], focused: view.contains(document.activeElement), direction: getComputedStyle(view).direction };
  })()`;
  const far = "document.getElementById('tabs-overflow')";
  // The innermost tabs around that strip: the gallery page's own tabs hold the demonstration too.
  const driven = "document.querySelector('[aria-label=\"Sections of the file\"]').closest('.lyra-tabs')";
  const inView = seen => seen.overflow > 20 && seen.inView && seen.covered === 0 && !seen.focused;
  for (const direction of ['ltr', 'rtl']) {
    await session.visit('/components/badges', '.lyra-badge');
    await evaluate(`document.documentElement.setAttribute('dir', '${direction}')`);
    await send('Emulation.setDeviceMetricsOverride', { width: 375, height: 800, deviceScaleFactor: 1, mobile: false });
    await evaluate("Blazor.navigateTo('/components/tabs?tab=document-12')");
    await waitFor('les onglets ouverts sur le douzième', `${far}?.querySelector('[role="tab"][aria-selected="true"]')?.textContent.trim() === 'Document 12'`);
    await pause(400);
    const first = await evaluate(selectedTab(far));
    check(first.direction === direction && inView(first), `L'onglet lointain d'une page ouverte dessus n'est pas en vue (${direction}) : ${JSON.stringify(first)}.`);
    check(first.page.every(offset => offset === 0), `Amener l'onglet en vue a fait défiler la page (${direction}) : ${JSON.stringify(first)}.`);
    // The settings' bar drives the first strip from outside; a narrower window makes its four tabs overflow.
    await send('Emulation.setDeviceMetricsOverride', { width: 250, height: 800, deviceScaleFactor: 1, mobile: false });
    await pause(300);
    for (const [position, name] of [[3, 'Archive'], [0, 'Summary']]) {
      const before = await evaluate('[scrollX, scrollY]');
      await evaluate(`document.querySelector('.lyra-settings-section [role="radiogroup"]').querySelectorAll('[role="radio"]')[${position}].click()`);
      await waitFor(`l'onglet ${name} choisi par la page`, `${driven}.querySelector('[role="tab"][aria-selected="true"]').textContent.trim().startsWith('${name}')`);
      await pause(400);
      const later = await evaluate(selectedTab(driven));
      check(inView(later), `L'onglet ${name}, choisi par la page, n'est pas en vue (${direction}) : ${JSON.stringify(later)}.`);
      check(later.page[0] === before[0] && later.page[1] === before[1], `Amener l'onglet ${name} en vue a fait défiler la page (${direction}) : ${JSON.stringify({ before, later })}.`);
    }
  }
  await evaluate("document.documentElement.removeAttribute('dir')");
  step('onglet choisi en vue à l\'ouverture d\'une page sur un onglet lointain et après un choix par le code, à 375 px, dans les deux sens d\'écriture, page et focus inchangés');
  await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
  await pause(200);
}
