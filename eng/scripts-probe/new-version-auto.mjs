// The automatic reload of OmniNewVersionBanner (AutoReload, omni-new-version.js) on its gallery page, next to a real
// EditForm, driven by real key presses and clicks. The page runs version 2.0.0 and showcase-version.json answers 2.0.0;
// the probe plays the deployment itself: through CDP Fetch it answers that address with 9.9.9 from the moment it chooses,
// and it answers the reload's own document request (a deep link the static host does not serve) with a small page,
// which counts the reloads. Checked:
// - a name refused by the validation (too short) stays in its field after the submission;
// - the newer version is then found and the banner shows, and neither that moment, nor the focus leaving the field, nor
//   the ten-second poll reload the page: the window keeps a mark set before, and the field its value;
// - the name completed and the booking added empties the field (its value back to the one before the first key), and
//   the page then reloads on its own.

import { probeOptions } from '../ShowcaseCdp.mjs';

const RELOADED_PAGE = Buffer.from('<!doctype html><html><head><link rel="icon" href="data:,"><title>reloaded</title></head><body>reloaded</body></html>').toString('base64');

export async function autoReloadSteps(session, results) {
  const { send, on, evaluate, waitFor, check, clickOn, pause, key } = session;
  const step = session.stepRecorder(results);
  const { siteUrl } = probeOptions('Test-ShowcaseScriptsProbe.mjs');
  const press = character => key(character, `Key${character.toUpperCase()}`, character.toUpperCase().charCodeAt(0), 0, character);
  const typeText = async text => {
    for (const character of text) await press(character);
  };
  let deployed = null;
  let reloads = 0;
  const field = "document.getElementById('auto-reload-name')";
  const stillHere = async what => {
    check(reloads === 0, `${what} : la page s'est rechargée alors qu'un nom saisi n'était pas ajouté.`);
    check(await evaluate("window.__omniAutoReloadMark === 'kept'"), `${what} : la marque posée dans la fenêtre a disparu, la page a été remplacée.`);
    const value = await evaluate(`${field}.value`);
    check(value === 'Al', `${what} : le champ montre « ${value} » au lieu du nom saisi « Al ».`);
  };

  const stop = on('Fetch.requestPaused', async params => {
    const answer = params.resourceType === 'Document'
      ? (reloads++, { body: RELOADED_PAGE, type: 'text/html; charset=utf-8' })
      : deployed ? { body: Buffer.from(JSON.stringify({ version: deployed })).toString('base64'), type: 'application/json' } : null;
    const command = answer
      ? send('Fetch.fulfillRequest', {
        requestId: params.requestId,
        responseCode: 200,
        responseHeaders: [{ name: 'Content-Type', value: answer.type }, { name: 'Cache-Control', value: 'no-store' }],
        body: answer.body
      })
      : send('Fetch.continueRequest', { requestId: params.requestId });
    await command.catch(error => console.warn(`Fetch refusé (${params.request.url}) : ${error.message}`));
  });

  try {
    await session.visit('/components/new-version', '#auto-reload-name');
    await send('Fetch.enable', {
      patterns: [
        { urlPattern: '*showcase-version.json*', requestStage: 'Request' },
        { urlPattern: '*/components/new-version*', resourceType: 'Document', requestStage: 'Request' }
      ]
    });
    await evaluate("window.__omniAutoReloadMark = 'kept'");

    // A name too short, submitted: the validation refuses it and the typed value stays.
    await clickOn('#auto-reload-name');
    await typeText('Al');
    await clickOn('#auto-reload-add');
    await waitFor('le nom refusé par la validation', "document.body.textContent.includes('needs at least three characters')");
    await stillHere('après la soumission refusée');

    // The deployment: the version address now answers 9.9.9. The watch reads again when the tab comes back online
    // (a read at least five seconds after the last one), so the probe does not wait for the minute of its timer.
    deployed = '9.9.9';
    await pause(5_200);
    await evaluate("window.dispatchEvent(new Event('online'))");
    await waitFor('le bandeau de la nouvelle version', "document.querySelector('#auto-reload-demo.omni-new-version') !== null");
    await pause(500);
    await stillHere('à la découverte de la nouvelle version');

    // Safe moments: the focus leaving the field, then the ten-second poll.
    await clickOn('#auto-reload-name');
    await clickOn('.gallery-preview .omni-text');
    await pause(11_000);
    await stillHere('après une sortie de champ et le passage du relevé de dix secondes');
    step('rechargement automatique : un nom refusé par la validation reste dans son champ, et ni la nouvelle version trouvée, ni une sortie de champ, ni le relevé de dix secondes ne rechargent la page');

    // The name completed and the booking added: the field is emptied, nothing is unsaved, the page reloads on its own.
    await clickOn('#auto-reload-name');
    await key('End', 'End', 35);
    await typeText('ice');
    check(await evaluate(`${field}.value`) === 'Alice', `Le nom complété n'est pas « Alice » (${await evaluate(`${field}.value`)}).`);
    await clickOn('#auto-reload-add');
    for (const until = Date.now() + 20_000; reloads === 0 && Date.now() < until;) await pause(100);
    check(reloads === 1, `La page ne s'est pas rechargée seule dans les 20 s suivant l'ajout de la réservation (${reloads} rechargement).`);
    await waitFor('la page rechargée', "document.title === 'reloaded'");
    step("rechargement automatique : la réservation ajoutée vide le champ et la page se recharge seule, une fois");
  } finally {
    deployed = null;
    await send('Fetch.disable').catch(error => console.warn(`Nettoyage : Fetch.disable refusé : ${error.message}`));
    stop();
    await session.reloadShowcase(siteUrl);
  }
}
