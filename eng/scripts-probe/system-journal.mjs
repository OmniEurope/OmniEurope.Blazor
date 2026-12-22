// LyraSystemJournalPage on its gallery page (lyra-system-journal.js), over the demonstration source that writes a line
// every three seconds: at the top the new line comes in, further down (real wheel) it waits behind a button and nothing
// moves, the button goes back to the top. The page is asked nothing while its tab is hidden.

export async function systemJournalSteps(session, results) {
  const { evaluate, waitFor, check, mouse, pause } = session;
  const step = session.stepRecorder(results);
  const viewport = "document.querySelector('.lyra-journal .lyra-data-grid__viewport')";
  const rows = `${viewport}.querySelectorAll('tbody tr[data-lyra-row-index]')`;
  const waiting = "document.querySelector('.lyra-journal__waiting button')";

  await session.visit('/components/system-journal', '.lyra-journal tbody tr[data-lyra-row-index]');
  const first = await evaluate(`${rows}[0].textContent`);
  await waitFor('une nouvelle ligne en haut du journal', `${rows}[0]?.textContent !== ${JSON.stringify(first)}`, 15_000);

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
  step('journal système : la nouvelle ligne arrive en haut, attend derrière un bouton plus bas sans rien déplacer, rien n\'est lu onglet caché');
}
