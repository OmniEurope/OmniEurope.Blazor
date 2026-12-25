// LyraSystemJournalPage on its gallery page (lyra-system-journal.js), over the demonstration source that writes a line
// every three seconds: at the top the new line comes in, further down (real wheel) it waits behind a button and nothing
// moves, the button goes back to the top. The page is asked nothing while its tab is hidden. A purge asked by the
// keyboard alone never loses the focus, a slow source included, nor does a rule that takes away the line it was asked
// from, and another source is shown from its top. A menu open on a line, or the focus on one of its buttons, stays with
// that line when new ones come in, and is given to the nearest line when it leaves the window.

export async function systemJournalSteps(session, results) {
  const { evaluate, waitFor, check, mouse, pause } = session;
  const step = session.stepRecorder(results);
  const viewport = "document.querySelector('.lyra-journal .lyra-data-grid__viewport')";
  const rows = `${viewport}.querySelectorAll('tbody tr[data-lyra-row-index]')`;
  const waiting = "document.querySelector('.lyra-journal__waiting button')";

  await session.visit('/components/system-journal', '.lyra-journal tbody tr[data-lyra-row-index]');
  const first = await evaluate(`${rows}[0].textContent`);
  await waitFor('une nouvelle ligne en haut du journal', `${rows}[0]?.textContent !== ${JSON.stringify(first)}`, 15_000);

  // A line comes in while the menu of the first one is open: the menu stays where it is and acts on its own line. The same
  // with the focus on the button that shows a line, then a scroll that takes the line and its menu away.
  const dialog = "document.querySelector('[role=dialog], [role=alertdialog]')";
  // A dialog takes the focus once it is drawn: a key pressed, or a button focused, before that would be lost to it.
  const focusInDialog = `${dialog}?.contains(document.activeElement)`;
  const menuBox = "document.querySelector('[role=menu]')";
  const message = row => `${row}.querySelector('td[data-lyra-col="Message"]').textContent.trim()`;
  const arrival = async () => {
    const top = await evaluate(`${rows}[0].textContent`);
    await waitFor('une nouvelle ligne pendant l\'action', `${rows}[0].textContent !== ${JSON.stringify(top)}`, 15_000);
  };
  const openFirstMenu = async () => {
    await evaluate(`${rows}[0].querySelector('.lyra-overflow-menu button').focus({ preventScroll: true })`);
    const line = await evaluate(message(`${rows}[0]`));
    await session.key('Enter', 'Enter', 13, 0, '\r');
    await waitFor('le menu de la première ligne', "document.activeElement.getAttribute('role') === 'menuitem'");
    return line;
  };
  await evaluate(`${viewport}.scrollIntoView({ block: 'center' })`);
  await arrival();
  const asked = await openFirstMenu();
  const where = await evaluate(`JSON.stringify(${menuBox}.getBoundingClientRect())`);
  await arrival();
  check(await evaluate(`JSON.stringify(${menuBox}?.getBoundingClientRect())`) === where, 'Le menu d\'une ligne bouge quand une nouvelle ligne arrive.');
  check(await evaluate(message("document.querySelector('.lyra-overflow-menu button[aria-expanded=true]').closest('tr')")) === asked, 'Le menu ouvert a changé de ligne.');
  await session.key('End', 'End', 35);
  await session.key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('les règles ouvertes depuis le menu', `${dialog}?.querySelector('input')?.value.length > 0 && ${focusInDialog}`);
  const proposed = await evaluate(`${dialog}.querySelector('input').value`);
  // The rule proposed is the message, or what stands before its colon (« The disk is almost full: 599 MB left »).
  check(proposed === asked || proposed === asked.split(':')[0].trim(), `L'exclusion vise « ${proposed} » au lieu de « ${asked} ».`);
  await session.key('Escape', 'Escape', 27);
  await waitFor('le focus rendu au menu de la ligne', `${dialog} === null && document.activeElement.closest('tr') !== null`);
  check(await evaluate(message("document.activeElement.closest('tr')")) === asked, 'Le focus est rendu à une autre ligne.');

  await arrival();
  await evaluate(`${rows}[0].querySelector('.lyra-journal__actions > button').focus({ preventScroll: true })`);
  const focused = await evaluate(message(`${rows}[0]`));
  await arrival();
  await session.key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('le détail de la ligne', focusInDialog);
  check(await evaluate(`${dialog}.textContent.includes(${JSON.stringify(focused)})`), `Le bouton de « ${focused} » montre une autre ligne.`);
  await session.key('Escape', 'Escape', 27);
  await waitFor('le détail fermé', `${dialog} === null`);

  await openFirstMenu();
  await mouse('mouseWheel', await session.pointOf('.lyra-journal .lyra-data-grid__viewport'), { button: 'none', deltaX: 0, deltaY: 6000 });
  await waitFor('le menu fermé avec sa ligne, le focus sur une ligne en vue', `${menuBox} === null && document.activeElement.matches('.lyra-journal tr[data-lyra-row-index]')`, 10_000);
  await evaluate(`${viewport}.scrollTop = 0`);
  await waitFor('le journal remonté', `${viewport}.scrollTop <= 1 && ${rows}[0].getAttribute('data-lyra-row-index') === '0' && ${waiting} === null`, 10_000);

  await evaluate(`${viewport}.scrollIntoView({ block: 'center' })`);
  const point = await session.pointOf('.lyra-journal .lyra-data-grid__viewport');
  await mouse('mouseWheel', point, { button: 'none', deltaX: 0, deltaY: 1200 });
  await waitFor('le journal descendu', `${viewport}.scrollTop > 400`);
  await pause(600);
  const before = await evaluate(`JSON.stringify([${viewport}.scrollTop, [...${rows}].map(row => row.textContent)])`);
  await waitFor('les nouvelles lignes annoncées', `${waiting} !== null`, 15_000);
  const after = await evaluate(`JSON.stringify([${viewport}.scrollTop, [...${rows}].map(row => row.textContent)])`);
  check(before === after, 'Une ligne arrivée a déplacé ou changé les lignes lues plus bas dans le journal.');

  await evaluate(`${waiting}.click()`);
  await waitFor('le retour en haut du journal', `${viewport}.scrollTop <= 1 && ${waiting} === null`, 10_000);

  // Escape in the filter of a column: the menu closes, the focus is back on its button and the lines stay where they are.
  const menu = "document.querySelector('.lyra-journal details[data-lyra-popover]')";
  await evaluate(`(${menu}.querySelector('summary').click(), ${menu}.querySelector('input, select, button').focus())`);
  await waitFor('le filtre de colonne ouvert', `${menu}.open && ${menu}.contains(document.activeElement)`);
  await session.key('Escape', 'Escape', 27);
  await waitFor('le filtre de colonne fermé par Échap', `!${menu}.open`);
  await pause(1_000);
  check(await evaluate(`document.activeElement === ${menu}.querySelector('summary')`), 'Échap dans un filtre de colonne ne rend pas le focus à son bouton.');
  check(await evaluate(`${viewport}.scrollTop <= 1 && ${viewport}.scrollLeft === 0`), 'Échap dans un filtre de colonne a déplacé les lignes.');

  // The tab said hidden, as the browser says it: no line comes in; shown again, the page catches up.
  await evaluate("Object.defineProperty(document, 'hidden', { configurable: true, get: () => true }); document.dispatchEvent(new Event('visibilitychange'))");
  await pause(500);
  const hidden = await evaluate(`${rows}[0].textContent`);
  await pause(4_000);
  check(await evaluate(`${rows}[0].textContent`) === hidden, 'Le journal lit de nouvelles lignes alors que son onglet est caché.');
  await evaluate("delete document.hidden; document.dispatchEvent(new Event('visibilitychange'))");
  await waitFor('le journal rattrapé une fois l\'onglet montré', `${rows}[0].textContent !== ${JSON.stringify(hidden)}`, 10_000);

  // The purge by the keyboard alone, over a source that takes two seconds: Tab leaves the days for an action that is not
  // available yet, and the focus must be on it all the same, where Escape still closes the dialog.
  const slow = `document.querySelector('[aria-label="Slow source"], [aria-label="Source lente"]')`;
  const offers = `document.querySelector('[aria-label="Rules, download, export and purge"], [aria-label="Règles, téléchargement, export et purge"]')`;
  const action = `${dialog}?.querySelector('.lyra-confirm__action')`;
  await evaluate(`(${slow}.click(), document.querySelector('.lyra-journal .lyra-page-header__menu button').focus())`);
  await session.key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('le menu du journal', "document.activeElement.getAttribute('role') === 'menuitem'");
  await session.key('End', 'End', 35);
  await session.key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('la purge prête', `${action} && !${action}.hasAttribute('aria-disabled')`, 10_000);
  await session.key('a', 'KeyA', 65, 2);
  await session.type('3');
  await session.tab();
  await waitFor('la purge refermée le temps de la réponse', `${action}.getAttribute('aria-disabled') === 'true'`);
  check(await evaluate(`document.activeElement === ${action}`), 'Le focus quitte la purge pendant que la source répond.');
  await session.key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('la purge de nouveau prête', `${action} && !${action}.hasAttribute('aria-disabled')`, 10_000);
  check(await evaluate(`document.activeElement === ${action}`), 'Le focus n\'est plus sur la purge une fois la réponse arrivée.');
  await session.key('Escape', 'Escape', 27);
  await waitFor('la purge fermée par Échap', `${dialog} === null`);
  await evaluate(`${slow}.click()`);

  // "Exclude lines like this one", the rule added, Escape: the line that opened the rules is gone. The focus goes to the
  // line left, to the box of the lines when none is, and never to the document. The second time the source is slow:
  // the line only goes once the rules are closed and the focus is back on it.
  const news = `document.querySelector('[aria-label="New lines"], [aria-label="Nouvelles lignes"]')`;
  const search = "document.querySelector('.lyra-journal input[type=search]')";
  const excludeLast = async () => {
    await evaluate(`[...${rows}].at(-1).querySelector('.lyra-overflow-menu button').focus({ preventScroll: true })`);
    await session.key('Enter', 'Enter', 13, 0, '\r');
    await waitFor('le menu de la ligne', "document.activeElement.getAttribute('role') === 'menuitem'");
    await session.key('End', 'End', 35);
    await session.key('Enter', 'Enter', 13, 0, '\r');
    await waitFor('les règles ouvertes sur le texte de la ligne', `${dialog}?.querySelector('input')?.value.length > 0 && ${focusInDialog}`);
    await evaluate(`[...${dialog}.querySelectorAll('button')].find(button => /^(Add the rule|Ajouter la règle)$/.test(button.textContent.trim())).focus()`);
    await session.key('Enter', 'Enter', 13, 0, '\r');
  };
  await evaluate(`(${news}.click(), ${search}.focus())`);
  await session.type('Heartbeat 57');
  await waitFor('les lignes cherchées', `${rows}.length === 2 && [...${rows}].every(row => row.textContent.includes('Heartbeat 57'))`, 10_000);
  await excludeLast();
  await waitFor('la dernière ligne écartée', `${rows}.length === 1`, 10_000);
  await session.key('Escape', 'Escape', 27);
  await waitFor('le focus sur la ligne restante', `${dialog} === null && document.activeElement === ${rows}[0]`, 10_000);

  await evaluate(`${search}.select()`);
  await evaluate(`${search}.focus()`);
  await session.type('Heartbeat 595');
  await waitFor('la seule ligne cherchée', `${rows}.length === 1 && ${rows}[0].textContent.includes('Heartbeat 595')`, 10_000);
  await evaluate(`${slow}.click()`);
  await excludeLast();
  await pause(300);
  await session.key('Escape', 'Escape', 27);
  await waitFor('le focus sur la zone des lignes, sans ligne restante', `${dialog} === null && ${rows}.length === 0 && document.activeElement === ${viewport}`, 15_000);
  await evaluate(`(${slow}.click(), ${news}.click(), ${search}.focus(), ${search}.select())`);
  await session.key('Delete', 'Delete', 46);
  await waitFor('toutes les lignes de retour', `${rows}.length > 6`, 15_000);

  // Another source while the reader is further down: its lines start at their top and the new ones come in; the first
  // scroll in them is heard, although the box scrolled before is gone without a word.
  await evaluate(`${viewport}.scrollIntoView({ block: 'center' })`);
  await mouse('mouseWheel', await session.pointOf('.lyra-journal .lyra-data-grid__viewport'), { button: 'none', deltaX: 0, deltaY: 1200 });
  await waitFor('les nouvelles lignes annoncées avant le changement de source', `${viewport}.scrollTop > 400 && ${waiting} !== null`, 15_000);
  await evaluate(`${offers}.click()`);
  await waitFor('les lignes de l\'autre source', "document.querySelector('.lyra-journal [role=tab]') === null && document.querySelector('.lyra-journal tbody tr[data-lyra-row-index]') !== null");
  const other = await evaluate(`${rows}[0].textContent`);
  await waitFor('une nouvelle ligne en haut de l\'autre source', `${rows}[0].textContent !== ${JSON.stringify(other)} && ${waiting} === null`, 15_000);
  await evaluate(`${viewport}.scrollIntoView({ block: 'center' })`);
  await mouse('mouseWheel', await session.pointOf('.lyra-journal .lyra-data-grid__viewport'), { button: 'none', deltaX: 0, deltaY: 1200 });
  await waitFor('les nouvelles lignes de l\'autre source annoncées', `${waiting} !== null`, 15_000);

  // A page whose circuit is gone rejects the call: the module stops listening instead of failing again at each scroll.
  const calls = await evaluate(`(async () => {
    const { attach } = await import(document.baseURI + '_content/LyraEuropa.Blazor/lyra-system-journal.js');
    const root = document.createElement('div');
    let calls = 0;
    attach(root, { invokeMethodAsync: () => { calls++; return Promise.reject(new Error('gone')); } });
    document.dispatchEvent(new Event('visibilitychange'));
    await new Promise(resolve => setTimeout(resolve, 50));
    document.dispatchEvent(new Event('visibilitychange'));
    return calls;
  })()`);
  check(calls === 1, `Une page qui ne répond plus est encore appelée (${calls} appels).`);

  await session.visit('/components/back-to-top', '#back-to-top-demo');
  step('journal système : la nouvelle ligne arrive en haut et laisse à leur ligne le menu ouvert et le bouton sous le focus, attend derrière un bouton plus bas sans rien déplacer, rien n\'est lu onglet caché, la purge au clavier garde le focus, une ligne écartée le laisse aux lignes, une autre source repart du haut');
}
