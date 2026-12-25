// The focus module's defects of the 2026-10-22 audit (lot 4), each driven in the browser: the focus given
// back to the button that opened a dialog from a dialog (L4-05), kept in a dialog the application refuses to close
// and in one that holds nothing to focus, the arrows of a tab strip that follow a
// right-to-left reading (L4-11), and the calls to .NET that a lost circuit rejects without leaving an
// unhandled promise rejection (L4-06), and the failure of a column auto-fit that is reported, not swallowed.

export async function focusSteps(session, results) {
  const { evaluate, waitFor, key, pause, check, clickOn } = session;
  const step = session.stepRecorder(results);
  const focusedId = () => evaluate('document.activeElement?.id ?? ""');

  // 1. A dialog opened from a dialog: when it closes, the focus goes back to the button of the lower dialog that
  // opened it, not to the page body; the lower dialog then gives it back to the button that opened that one.
  await session.visit('/components/dialogs', '#dialog-sticky');
  await clickOn('#dialog-sticky');
  await waitFor('la boîte collante ouverte', "document.getElementById('dialog-nested') !== null");
  await pause(300);
  await clickOn('#dialog-nested');
  await waitFor('la boîte bloquante ouverte par-dessus', "document.getElementById('dialog-blocking-done') !== null");
  await pause(300);
  await clickOn('#dialog-blocking-done');
  await waitFor('la boîte bloquante fermée', "document.getElementById('dialog-blocking-done') === null");
  await waitFor('le focus rendu au bouton qui a ouvert la seconde boîte', "document.activeElement?.id === 'dialog-nested'");
  await key('Escape', 'Escape', 27);
  await waitFor('la boîte collante fermée', "document.getElementById('dialog-nested') === null");
  await waitFor('le focus rendu au bouton qui a ouvert la première boîte', "document.activeElement?.id === 'dialog-sticky'");
  step('dialogue ouvert depuis un dialogue : le focus revient au bouton qui l\'a ouvert, puis au déclencheur');

  // 1b. A dialog whose application refuses to close over an unsaved text: a press on the backdrop takes the focus to
  // the main content of the page, and the dialog takes it back where it was, where typing and Escape still reach it.
  const note = "document.getElementById('dialog-note')";
  await clickOn('#dialog-note-open');
  await waitFor('le champ de la note au focus', "document.activeElement?.id === 'dialog-note-text'");
  await session.type('Rappeler lundi');
  await session.tab();
  await session.tab();
  await waitFor('le focus sur le bouton qui abandonne la note', "document.activeElement?.id === 'dialog-note-discard'");
  const outside = { x: 4, y: 4 };
  const pressBackdrop = async () => {
    check(await evaluate(`document.elementFromPoint(${outside.x}, ${outside.y}) === ${note}.parentElement`), 'Le point choisi n\'est pas sur le fond de la boîte.');
    // What the page did with the focus, in order: without a loss the return would prove nothing.
    await evaluate("window.__lyraFocusLost = false; document.addEventListener('focusout', event => { window.__lyraFocusLost = event.relatedTarget?.closest('#dialog-note') == null; }, { once: true })");
    await session.click(outside);
    check(await evaluate('window.__lyraFocusLost'), 'L\'appui sur le fond n\'a pas retiré le focus : le cas n\'est pas joué.');
  };
  await pressBackdrop();
  await waitFor('le focus revenu sur le bouton qui l\'avait', "document.activeElement?.id === 'dialog-note-discard'");
  await evaluate("document.getElementById('dialog-note-text').focus()");
  await pressBackdrop();
  await waitFor('le focus revenu dans le champ', "document.activeElement?.id === 'dialog-note-text'");
  await session.type(' matin');
  check(await evaluate("document.getElementById('dialog-note-text').value.includes(' matin')"), 'Le texte tapé après le refus n\'arrive pas dans le champ.');
  await key('Escape', 'Escape', 27);
  await pause(300);
  check(await evaluate(`${note} !== null && document.activeElement?.id === 'dialog-note-text'`), 'Échap a fermé une note non enregistrée ou en a retiré le focus.');
  await clickOn('#dialog-note-discard');
  await waitFor('la note abandonnée, le focus rendu', `${note} === null && document.activeElement?.id === 'dialog-note-open'`);
  step('boîte que l\'application refuse de fermer : le focus revient où il était, la frappe et Échap l\'atteignent toujours');

  // 1c. A strict dialog whose only button goes away (a step that waits): Tab and Shift+Tab keep the focus in the
  // dialog, on its panel, instead of on a sentinel or in the page; the button back, Tab reaches it again.
  const strictButton = "document.querySelector('section.lyra-dialog[role=alertdialog] footer button')";
  await evaluate("[...document.querySelectorAll('main button')].find(button => button.querySelector('span')?.textContent.trim() === 'Strict closing').click()");
  await waitFor('le bouton de la boîte stricte au focus', `${strictButton} !== null && document.activeElement === ${strictButton}`);
  await evaluate(`${strictButton}.hidden = true`);
  const resting = "document.activeElement?.matches('section.lyra-dialog[role=alertdialog]')";
  await session.tab();
  await waitFor('le focus sur le panneau de la boîte sans bouton', resting);
  for (const modifiers of [0, 8]) {
    await key('Tab', 'Tab', 9, modifiers);
    check(await evaluate(resting), `${modifiers ? 'Maj+Tab' : 'Tab'} a sorti le focus d\'une boîte sans élément focalisable.`);
  }
  await evaluate(`${strictButton}.hidden = false`);
  await session.tab();
  check(await evaluate(`document.activeElement === ${strictButton}`), 'Tab n\'atteint pas le bouton revenu.');
  await key('Enter', 'Enter', 13, 0, '\r');
  await waitFor('la boîte stricte fermée', "document.querySelector('section.lyra-dialog') === null");
  step('boîte sans élément focalisable : Tab et Maj+Tab gardent le focus sur son panneau');

  // 2. The arrows of a tab strip follow what the reader sees: right to left, the right arrow goes to the previous tab.
  await session.visit('/components/tabs', '#tabs-overflow .lyra-tabs__viewport[role="tablist"] [role="tab"]');
  const tabs = "[...document.querySelector('#tabs-overflow .lyra-tabs__viewport[role=\"tablist\"]').querySelectorAll('[role=\"tab\"]')]";
  const keys = await evaluate(`${tabs}.map(tab => tab.dataset.key)`);
  check(keys.length >= 3, `Il faut trois onglets pour distinguer les deux sens, la page en montre ${keys.length}.`);
  const focusedKey = () => evaluate('document.activeElement?.dataset?.key ?? ""');
  await evaluate(`${tabs}[1].focus()`);
  await key('ArrowRight', 'ArrowRight', 39);
  // The script alone handles the keyboard of the strip: the tab reached takes the focus and is selected.
  const selectedKey = `${tabs}.find(tab => tab.getAttribute('aria-selected') === 'true')?.dataset.key`;
  const last = keys.length - 1;
  await waitFor('l\'onglet suivant en lecture de gauche à droite', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[2])}`);
  await waitFor('l\'onglet suivant sélectionné', `${selectedKey} === ${JSON.stringify(keys[2])}`);
  await evaluate("document.documentElement.dir = 'rtl'");
  try {
    await evaluate(`${tabs}[1].focus()`);
    await key('ArrowRight', 'ArrowRight', 39);
    await waitFor('l\'onglet précédent en lecture de droite à gauche', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[0])}`);
    await waitFor('l\'onglet précédent sélectionné', `${selectedKey} === ${JSON.stringify(keys[0])}`);
    await evaluate(`${tabs}[1].focus()`);
    await key('ArrowLeft', 'ArrowLeft', 37);
    await waitFor('l\'onglet suivant avec la flèche gauche, de droite à gauche', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[2])}`);
    check(await focusedKey() === keys[2], 'La flèche gauche en lecture de droite à gauche n\'a pas atteint l\'onglet suivant.');
    await waitFor('l\'onglet suivant sélectionné, de droite à gauche', `${selectedKey} === ${JSON.stringify(keys[2])}`);
  } finally {
    await evaluate("document.documentElement.dir = 'ltr'");
  }
  step('onglets : les flèches suivent le sens de lecture, de gauche à droite et de droite à gauche');

  // Home and End, the wrap at either end, a disabled tab skipped, and no page scroll from an arrow.
  await key('End', 'End', 35);
  await waitFor('le dernier onglet, focalisé et sélectionné', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[last])} && ${selectedKey} === ${JSON.stringify(keys[last])}`);
  await key('ArrowRight', 'ArrowRight', 39);
  await waitFor('le premier onglet après le dernier, focalisé et sélectionné', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[0])} && ${selectedKey} === ${JSON.stringify(keys[0])}`);
  await key('Home', 'Home', 36);
  await waitFor('le premier onglet par Début, focalisé et sélectionné', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[0])} && ${selectedKey} === ${JSON.stringify(keys[0])}`);
  await evaluate(`${tabs}[1].setAttribute('disabled', '')`);
  try {
    await key('ArrowRight', 'ArrowRight', 39);
    await waitFor('l\'onglet désactivé sauté', `document.activeElement?.dataset?.key === ${JSON.stringify(keys[2])} && ${selectedKey} === ${JSON.stringify(keys[2])}`);
    check(await evaluate(`(() => { const event = new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true, cancelable: true }); document.activeElement.dispatchEvent(event); return event.defaultPrevented; })()`), 'Une flèche sur un onglet laisse le navigateur faire défiler la page.');
  } finally {
    await evaluate(`${tabs}[1].removeAttribute('disabled')`);
  }
  step('onglets : Début, Fin, retour au bout, onglet désactivé sauté, flèche sans défilement de la page');

  // 3. A call to .NET that a lost circuit rejects leaves no unhandled promise rejection: the keyboard of a tab
  // strip, the narrow-window watcher and the Escape listener of a sidebar, the viewport report of a log viewer, each given a reference that rejects.
  const rejections = await evaluate(`(async () => {
    const seen = [];
    const onRejection = event => { seen.push(String(event.reason?.message ?? event.reason)); event.preventDefault(); };
    window.addEventListener('unhandledrejection', onRejection);
    const focus = await import('/_content/LyraEuropa.Blazor/lyra-focus.js');
    const lost = { invokeMethodAsync: () => Promise.reject(new Error('circuit perdu')) };
    const strip = document.createElement('div');
    strip.setAttribute('role', 'tablist');
    strip.innerHTML = '<button role="tab" data-key="a">a</button><button role="tab" data-key="b">b</button>';
    document.body.append(strip);
    focus.configureTabs(strip, lost);
    strip.firstElementChild.focus();
    strip.firstElementChild.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    const owner = {};
    focus.watchNarrow(owner, lost);
    focus.attachEscape(owner, lost);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    // The log viewer reports its viewport on the next frame after a scroll: the report is rejected too.
    const logViewer = await import('/_content/LyraEuropa.Blazor/lyra-log-viewer.js');
    const viewport = document.createElement('div');
    // Sized through the CSSOM: an inline style attribute is refused by the strict CSP.
    viewport.style.height = '40px';
    viewport.style.overflow = 'auto';
    const content = document.createElement('div');
    content.style.height = '400px';
    viewport.append(content);
    document.body.append(viewport);
    logViewer.attach(viewport, lost, true);
    viewport.scrollTop = 100;
    viewport.dispatchEvent(new Event('scroll'));
    await new Promise(resolve => setTimeout(resolve, 400));
    focus.unwatchNarrow(owner);
    logViewer.detach(viewport);
    viewport.remove();
    focus.detachEscape(owner);
    focus.disposeTabs(strip);
    strip.remove();
    window.removeEventListener('unhandledrejection', onRejection);
    return seen;
  })()`);
  check(rejections.length === 0, `Rejets de promesse non gérés après un circuit perdu : ${JSON.stringify(rejections)}.`);
  step('appels vers .NET d\'un circuit perdu : aucun rejet de promesse non géré');

  // 4. The auto-fit of a column asks .NET for its texts: while the attachment is live, a rejection is reported
  // by one console line and nothing more (no unhandled rejection); a grid detached while .NET answers is silent.
  const autoFit = await evaluate(`(async () => {
    const seen = [];
    const lines = [];
    const onRejection = event => { seen.push(String(event.reason?.message ?? event.reason)); event.preventDefault(); };
    window.addEventListener('unhandledrejection', onRejection);
    const original = console.error;
    console.error = (...parts) => lines.push(parts.map(String).join(' '));
    const grid = await import('/_content/LyraEuropa.Blazor/lyra-grid.js');
    const viewport = document.createElement('div');
    document.body.append(viewport);
    grid.attachResize(viewport, { invokeMethodAsync: () => Promise.reject(new Error('echec net')) }, 48);
    await grid.autoFitColumn(viewport, 'a');
    const whileLive = lines.length;
    grid.detachResize(viewport);
    grid.attachResize(viewport, { invokeMethodAsync: () => new Promise((_, reject) => setTimeout(() => reject(new Error('apres detachement')), 50)) }, 48);
    const pending = grid.autoFitColumn(viewport, 'b');
    grid.detachResize(viewport);
    await pending;
    await new Promise(resolve => setTimeout(resolve, 100));
    console.error = original;
    viewport.remove();
    window.removeEventListener('unhandledrejection', onRejection);
    return { seen, whileLive, total: lines.length, line: lines[0] ?? '' };
  })()`);
  check(autoFit.seen.length === 0, `Rejets de promesse non gérés après un ajustement de colonne en échec : ${JSON.stringify(autoFit.seen)}.`);
  check(autoFit.whileLive === 1 && autoFit.line.includes('auto-fit') && autoFit.line.includes('echec net'), `Un échec .NET de l'ajustement d'une colonne doit laisser une ligne de console : ${JSON.stringify(autoFit)}.`);
  check(autoFit.total === 1, `Une grille détachée pendant l'ajustement doit se taire : ${JSON.stringify(autoFit)}.`);
  step('ajustement de colonne : un échec .NET est signalé en console sans rejet, une grille détachée se tait');
}
