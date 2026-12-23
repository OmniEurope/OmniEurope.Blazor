// The keyboard paths of PLAN-017 (audit of 2026-10-07), each driven with real keys on its showcase page:
// a tree item selected once by Enter or Space on its button, the select bar and the scheduler's views
// as radio groups (one tab stop, arrows, Home, End), and a chart legend drawn in the SVG reached by Tab
// and pressed by Enter or Space without scrolling the page; a grid row in edit mode saved by Enter and
// cancelled by Escape, at its read height (PLAN-001 lot 5); an accordion whose headers answer the arrows,
// Home and End, whose help mark and own controls never toggle a row, and whose whole header is clickable; the
// rows of a grid the host listens to, one tab stop moved by the arrows, Home and End.

export async function keySteps(session, results) {
  const { evaluate, waitFor, key, type, check, clickOn } = session;
  const step = session.stepRecorder(results);
  const enter = () => key('Enter', 'Enter', 13, 0, '\r');
  const space = () => key(' ', 'Space', 32, 0, ' ');
  const { tab } = session;
  const focused = () => evaluate("document.activeElement?.textContent.trim() ?? ''");

  // 1. Tree: Enter, then Space, on the button of Antwerp each toggle its selection once.
  await session.visit('/components/tree', '.lyra-tree');
  const anvers = "[...document.querySelectorAll('.lyra-tree__select')].find(button => button.textContent.trim() === 'Antwerp')";
  const anversSelected = `${anvers}.closest('[role=treeitem]').getAttribute('aria-selected') === 'true'`;
  const before = await evaluate(anversSelected);
  await evaluate(`${anvers}.focus()`);
  await enter();
  await waitFor('Antwerp basculé une fois par Entrée', `(${anversSelected}) === ${!before}`);
  await space();
  await waitFor('Antwerp rebasculé une fois par Espace', `(${anversSelected}) === ${before}`);
  step('arborescence : Entrée puis Espace basculent une seule fois');

  // 1b. The same tree is one tab stop: the arrows go to the item above and back, Home and End to the ends,
  // Right into the open first branch and Left back to it.
  await evaluate(`window.lyraProbeTree = ${anvers}.closest('[role=tree]')`);
  const items = "[...window.lyraProbeTree.querySelectorAll('[role=treeitem]')]";
  const anversItem = `${anvers}.closest('[role=treeitem]')`;
  const stops = "window.lyraProbeTree.querySelectorAll('[role=treeitem][tabindex=\"0\"]').length";
  await waitFor('un seul arrêt de tabulation dans l\'arbre', `${stops} === 1`);
  await key('ArrowUp', 'ArrowUp', 38);
  await waitFor('la flèche haute monte à l\'entrée précédente', `document.activeElement === ${items}[${items}.indexOf(${anversItem}) - 1]`);
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('la flèche basse redescend', `document.activeElement === ${anversItem}`);
  await key('End', 'End', 35);
  await waitFor('Fin atteint la dernière entrée', `document.activeElement === ${items}.at(-1)`);
  await key('Home', 'Home', 36);
  await waitFor('Début atteint la première entrée', `document.activeElement === ${items}[0]`);
  await key('ArrowRight', 'ArrowRight', 39);
  await waitFor('la flèche droite entre dans la branche ouverte', `document.activeElement === ${items}[1]`);
  // An open branch closes first and keeps the focus; a leaf or a closed one goes straight up.
  if (await evaluate(`${items}[1].getAttribute('aria-expanded') === 'true'`)) {
    await key('ArrowLeft', 'ArrowLeft', 37);
    await waitFor('la flèche gauche referme la branche', `${items}[1].getAttribute('aria-expanded') === 'false' && document.activeElement === ${items}[1]`);
  }
  await key('ArrowLeft', 'ArrowLeft', 37);
  await waitFor('la flèche gauche revient au parent', `document.activeElement === ${items}[0]`);
  check(await evaluate(`${stops} === 1`), 'L\'arbre a plus d\'un arrêt de tabulation après les flèches.');
  step('arborescence : un arrêt de tabulation, flèches, Début et Fin');

  // 2. Select bar: one tab stop; the arrows pick the next and the previous option, End the last, Home the first.
  await session.visit('/components/select-bar', '#selectbar-period');
  const bar = "document.querySelector('#selectbar-period[data-lyra-roving]')";
  const radios = `[...${bar}.querySelectorAll('[role=radio]:not([disabled])')]`;
  check(await evaluate(`${bar}.querySelectorAll('[role=radio][tabindex="0"]').length === 1`), 'La barre de choix n\'a pas un seul arrêt de tabulation.');
  await evaluate(`${bar}.querySelector('[role=radio][tabindex="0"]').focus()`);
  const start = await evaluate(`${radios}.indexOf(document.activeElement)`);
  const count = await evaluate(`${radios}.length`);
  const checkedAt = index => `${radios}[${index}].getAttribute('aria-checked') === 'true' && document.activeElement === ${radios}[${index}] && ${radios}[${index}].tabIndex === 0`;
  await key('ArrowRight', 'ArrowRight', 39);
  await waitFor('l\'option suivante choisie par la flèche', checkedAt((start + 1) % count));
  await key('ArrowLeft', 'ArrowLeft', 37);
  await waitFor('l\'option précédente choisie par la flèche', checkedAt(start));
  await key('End', 'End', 35);
  await waitFor('la dernière option choisie par Fin', checkedAt(count - 1));
  await key('Home', 'Home', 36);
  await waitFor('la première option choisie par Début', checkedAt(0));
  await key('Home', 'Home', 36);
  await key('ArrowDown', 'ArrowDown', 40, 2);
  check(await evaluate(checkedAt(0)), 'Une flèche avec Ctrl a changé l\'option choisie.');
  await key('a', 'KeyA', 65, 0, 'a');
  check(await evaluate(checkedAt(0)), 'Une lettre a changé l\'option choisie.');
  step('barre de choix : un arrêt de tabulation, flèches, Début et Fin');

  // 3. Scheduler: its views are a radio group of the same keys.
  await session.visit('/components/scheduler', '.lyra-scheduler');
  const views = "document.querySelector('.lyra-scheduler [role=radiogroup][data-lyra-roving]')";
  await evaluate(`${views}.querySelector('[role=radio][tabindex="0"]').focus()`);
  const view = await focused();
  await key('ArrowRight', 'ArrowRight', 39);
  await waitFor('la vue suivante choisie par la flèche', `document.activeElement.getAttribute('aria-checked') === 'true' && document.activeElement.textContent.trim() !== ${JSON.stringify(view)}`);
  await key('ArrowLeft', 'ArrowLeft', 37);
  await waitFor('la vue de départ reprise', `document.activeElement.getAttribute('aria-checked') === 'true' && document.activeElement.textContent.trim() === ${JSON.stringify(view)}`);
  step('agenda : les vues suivent les flèches');

  // 4. Chart legend on the right: Tab reaches an entry, Enter hides its series, Space shows it again, the
  // page does not scroll; a key that is neither leaves it alone.
  await session.visit('/components/line-charts', '#chart-legend-right.lyra-chart');
  const entry = "document.querySelector('#chart-legend-right g.lyra-chart__legend-entry--toggle')";
  await evaluate(`${entry}.closest('.lyra-chart').scrollIntoView({ block: 'center' })`);
  // The element just before it in the Tab order, whatever it is (a range handle of the chart above).
  await evaluate(`(() => { const all = [...document.querySelectorAll('*')].filter(element => element.tabIndex >= 0 && !element.disabled && element.getClientRects().length > 0); all[all.indexOf(${entry}) - 1].focus(); })()`);
  await tab();
  await waitFor('l\'entrée de légende atteinte par Tab', `document.activeElement === ${entry}`);
  const scroll = await evaluate('window.scrollY');
  await enter();
  await waitFor('la série masquée par Entrée', `${entry}.getAttribute('aria-pressed') === 'false' && ${entry}.classList.contains('lyra-chart__legend-entry--hidden')`);
  await space();
  await waitFor('la série rendue par Espace', `${entry}.getAttribute('aria-pressed') === 'true'`);
  check(await evaluate(`window.scrollY === ${scroll}`), 'Espace sur l\'entrée de légende a fait défiler la page.');
  await key('x', 'KeyX', 88, 0, 'x');
  check(await evaluate(`${entry}.getAttribute('aria-pressed') === 'true'`), 'Une autre touche a basculé l\'entrée de légende.');
  await clickOn('#chart-legend-right g.lyra-chart__legend-entry--toggle');
  await waitFor('la série masquée au clic', `${entry}.getAttribute('aria-pressed') === 'false'`);
  await clickOn('#chart-legend-right g.lyra-chart__legend-entry--toggle');
  await waitFor('la série rendue au clic', `${entry}.getAttribute('aria-pressed') === 'true'`);
  step('légende à droite : Tab, Entrée, Espace sans défilement, clic');

  // 5. Grid row in edit mode (G-D29-03, G-D26-04): the row keeps its read height; the value typed in its
  // field is saved by Enter, the focus coming back to the row; Escape cancels the next edit.
  await session.visit('/components/data-grid-variants', '#demo-grid-edit');
  const editRow = "document.querySelector('#demo-grid-edit tbody tr[data-lyra-row-index=\"0\"]')";
  const editing = `${editRow}.classList.contains('lyra-data-grid__row--editing')`;
  const fieldFocused = `${editRow}.contains(document.activeElement) && document.activeElement.matches('input')`;
  await evaluate(`${editRow}.scrollIntoView({ block: 'center' })`);
  const readHeight = await evaluate(`${editRow}.getBoundingClientRect().height`);
  await evaluate(`${editRow}.querySelector('td.lyra-data-grid__actions button').click()`);
  await waitFor('la ligne en édition, son champ focalisé', `${editing} && ${fieldFocused}`);
  const editHeight = await evaluate(`${editRow}.getBoundingClientRect().height`);
  check(Math.abs(editHeight - readHeight) < 0.5, `La ligne en édition fait ${editHeight} px au lieu de ${readHeight} px en lecture.`);
  await type('Sonde');
  await enter();
  await waitFor('la ligne enregistrée par Entrée avec la valeur tapée', `!(${editing}) && ${editRow}.querySelector('td[data-lyra-col="Applicant"]').textContent.trim() === 'Sonde'`);
  check(await evaluate(`${editRow}.contains(document.activeElement) || document.activeElement === ${editRow}`), 'Le focus n\'est pas revenu à la ligne enregistrée.');
  await evaluate(`${editRow}.querySelector('td.lyra-data-grid__actions button').click()`);
  await waitFor('la ligne de nouveau en édition', `${editing} && ${fieldFocused}`);
  await key('Escape', 'Escape', 27);
  await waitFor('la ligne annulée par Échap', `!(${editing})`);
  step('grille : hauteur de lecture gardée en édition, Entrée enregistre, Échap annule');

  // 6. Accordion: Down, Up, Home and End move between the headers (wrapping, the page not scrolling,
  // nothing opened by the move), Enter and Space toggle, a click on the value toggles its row and closes
  // its neighbour, a click or a key on the help mark and a click on an own control toggle nothing.
  await session.visit('/components/accordion', '#demo-accordion-gates');
  const gates = '#demo-accordion-gates';
  const toggles = `[...document.querySelectorAll('${gates} .lyra-accordion__toggle')]`;
  const states = () => evaluate(`${toggles}.map(button => button.getAttribute('aria-expanded')).join()`);
  const activeIs = id => `document.activeElement.id === '${id}'`;
  await evaluate(`document.querySelector('${gates}').scrollIntoView({ block: 'center' })`);
  await evaluate("document.querySelector('#demo-accordion-reliability').focus()");
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('Bas atteint l\'en-tête suivant', activeIs('demo-accordion-security'));
  check(await states() === 'true,false,false,false', 'Bas a ouvert ou fermé une ligne.');
  await key('End', 'End', 35);
  await waitFor('Fin atteint le dernier en-tête', activeIs('demo-accordion-coverage'));
  const accordionScroll = await evaluate('window.scrollY');
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('Bas sur le dernier revient au premier', activeIs('demo-accordion-reliability'));
  await key('ArrowUp', 'ArrowUp', 38);
  await waitFor('Haut sur le premier va au dernier', activeIs('demo-accordion-coverage'));
  await key('Home', 'Home', 36);
  await waitFor('Début atteint le premier en-tête', activeIs('demo-accordion-reliability'));
  check(await evaluate(`window.scrollY === ${accordionScroll}`), 'Une flèche, Début ou Fin a fait défiler la page.');
  await space();
  await waitFor('Espace ferme la ligne ouverte', `${toggles}[0].getAttribute('aria-expanded') === 'false'`);
  await enter();
  await waitFor('Entrée ouvre la ligne', `${toggles}[0].getAttribute('aria-expanded') === 'true'`);
  await clickOn(`${gates} .lyra-accordion__item:nth-child(3) .lyra-accordion__summary`);
  await waitFor('un clic sur la valeur ouvre la ligne et ferme sa voisine', `${toggles}.map(button => button.getAttribute('aria-expanded')).join() === 'false,false,true,false'`);
  await clickOn(`${gates} .lyra-accordion__help .lyra-tooltip__trigger`);
  await waitFor('le focus sur la marque d\'aide', "document.activeElement.classList.contains('lyra-tooltip__trigger')");
  await enter();
  await space();
  check(await states() === 'false,false,true,false', 'La marque d\'aide a basculé une ligne.');
  await clickOn('#demo-accordion-details');
  await waitFor('le contrôle propre compte son clic', "document.querySelector('#demo-accordion-clicks').textContent.includes('1')");
  check(await evaluate("document.querySelector('#demo-accordion-run').getAttribute('aria-expanded') === 'false'"), 'Un contrôle propre a basculé sa ligne.');
  step('accordéon : flèches, Début, Fin, Entrée, Espace, clic sur la valeur, aide et contrôle propre sans bascule');

  // 7. Grid rows the host listens to (OnRowDoubleClick): one tab stop, the row that last took the focus; Down,
  // Up, Home and End move between the rows without wrapping and without scrolling the page; a key pressed in a
  // control of a row (its edit button) is left to that control.
  await session.visit('/components/data-grid-variants', '#demo-grid-edit');
  const navRows = "[...document.querySelectorAll('#demo-grid-edit tbody tr[data-lyra-row-nav]')]";
  const stopAt = index => `${navRows}.filter(row => row.tabIndex === 0).length === 1 && ${navRows}[${index}].tabIndex === 0 && document.activeElement === ${navRows}[${index}]`;
  const rowCount = await evaluate(`${navRows}.length`);
  check(rowCount >= 3, `La grille d'édition n'a que ${rowCount} lignes qui prennent le focus.`);
  check(await evaluate(`${navRows}.filter(row => row.tabIndex === 0).length === 1 && ${navRows}[0].tabIndex === 0`), 'Les lignes n\'ont pas un seul arrêt de tabulation, sur la première.');
  await evaluate(`${navRows}[0].scrollIntoView({ block: 'center' }); ${navRows}[0].focus()`);
  const gridScroll = await evaluate('window.scrollY');
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('Bas atteint la ligne suivante, qui devient l\'arrêt de tabulation', stopAt(1));
  await key('ArrowDown', 'ArrowDown', 40);
  await waitFor('Bas atteint la troisième ligne', stopAt(2));
  await key('ArrowUp', 'ArrowUp', 38);
  await waitFor('Haut revient à la deuxième ligne', stopAt(1));
  await key('End', 'End', 35);
  await waitFor('Fin atteint la dernière ligne', stopAt(rowCount - 1));
  await key('ArrowDown', 'ArrowDown', 40);
  await key('ArrowDown', 'ArrowDown', 40);
  check(await evaluate(stopAt(rowCount - 1)), 'Bas sur la dernière ligne l\'a quittée ou a fait un tour.');
  await key('Home', 'Home', 36);
  await waitFor('Début atteint la première ligne', stopAt(0));
  await key('ArrowUp', 'ArrowUp', 38);
  check(await evaluate(stopAt(0)), 'Haut sur la première ligne l\'a quittée ou a fait un tour.');
  check(await evaluate(`window.scrollY === ${gridScroll}`), 'Une flèche, Début ou Fin a fait défiler la page.');
  const rowButton = `${navRows}[0].querySelector('td.lyra-data-grid__actions button')`;
  await evaluate(`${rowButton}.focus()`);
  await key('ArrowDown', 'ArrowDown', 40);
  check(await evaluate(`document.activeElement === ${rowButton}`), 'Bas dans le bouton d\'une ligne a déplacé le focus vers une autre ligne.');
  step('grille : un arrêt de tabulation, Bas, Haut, Début et Fin entre les lignes, touche d\'un contrôle laissée à ce contrôle');
}
