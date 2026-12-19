// The automatic reload of OmniNewVersionBanner (AutoReload, omni-new-version.js) on its gallery page, next to a real
// OmniWizard and a real EditForm, driven by real key presses and clicks. The page runs version 2.0.0 and
// showcase-version.json answers 2.0.0; the probe plays the deployment itself: through CDP Fetch it answers that address
// with 9.9.9 from the moment it chooses, and it answers the reload's own document request (a deep link the static host
// does not serve) with a small page, which counts the reloads. Checked, in two passes on a fresh page each:
// - wizard: a room typed in step 1, then Next, which takes that step out of the page while its value waits in the model;
//   the newer version is found and the banner shows, and neither that moment, nor the focus leaving, nor the
//   ten-second poll reload the page (a mark set in the window stays, the summary still shows the room); Finish stores
//   the request and calls MarkSavedAsync, and the page then reloads on its own, once;
// - form: a name refused by the validation (too short) stays in its field after the submission; the newer version, the
//   focus leaving the field and the ten-second poll do not reload the page; the name completed and the booking added
//   empties the field (its value back to the one before the first key), and the page then reloads on its own, once.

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
  const summary = "document.getElementById('auto-reload-room-summary')?.textContent.trim()";

  // The page was not replaced: no reload counted, the mark set in the window is still there, and what the reader typed
  // is still shown (`shown` reads it).
  const stillHere = async (what, shown, expected) => {
    check(reloads === 0, `${what} : la page s'est rechargée alors qu'une saisie n'était pas enregistrée.`);
    check(await evaluate("window.__omniAutoReloadMark === 'kept'"), `${what} : la marque posée dans la fenêtre a disparu, la page a été remplacée.`);
    const value = await evaluate(shown);
    check(value === expected, `${what} : la page montre « ${value} » au lieu de « ${expected} ».`);
  };

  // A fresh page of the gallery, the mark set, the version address answered by the showcase itself (2.0.0).
  const openPage = async () => {
    deployed = null;
    reloads = 0;
    await session.visit('/components/new-version', '#auto-reload-name');
    await evaluate("window.__omniAutoReloadMark = 'kept'");
  };

  // The deployment: the version address now answers 9.9.9. The watch reads again when the tab comes back online (a
  // read at least five seconds after the last one), so the probe does not wait for the minute of its timer.
  const deploy = async () => {
    deployed = '9.9.9';
    await pause(5_200);
    await evaluate("window.dispatchEvent(new Event('online'))");
    await waitFor('le bandeau de la nouvelle version', "document.querySelector('#auto-reload-demo.omni-new-version') !== null");
    await pause(500);
  };

  // Safe moments: the focus leaving, then the ten-second poll.
  const safeMoments = async () => {
    await clickOn('.gallery-preview .omni-text');
    await pause(11_000);
  };

  const reloadedOnce = async what => {
    for (const until = Date.now() + 20_000; reloads === 0 && Date.now() < until;) await pause(100);
    check(reloads === 1, `La page ne s'est pas rechargée seule dans les 20 s suivant ${what} (${reloads} rechargement).`);
    await waitFor('la page rechargée', "document.title === 'reloaded'");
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
    await send('Fetch.enable', {
      patterns: [
        { urlPattern: '*showcase-version.json*', requestStage: 'Request' },
        { urlPattern: '*/components/new-version*', resourceType: 'Document', requestStage: 'Request' }
      ]
    });

    // The wizard: a room typed in step 1, then Next, which takes step 1 and its field out of the page.
    await openPage();
    await clickOn('#auto-reload-room');
    await typeText('Lilas');
    await clickOn('#auto-reload-wizard .omni-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Lilas'`);
    check(await evaluate("document.getElementById('auto-reload-room') === null"), "Le champ de l'étape 1 est encore dans la page : le cas visé (champ sorti du DOM) n'est pas reproduit.");
    await deploy();
    await stillHere('assistant, à la découverte de la nouvelle version', summary, 'Room: Lilas');
    await safeMoments();
    await stillHere('assistant, après une sortie de focus et le relevé de dix secondes', summary, 'Room: Lilas');
    step("rechargement automatique : une salle saisie à l'étape 1 d'un assistant, sortie de la page par Suivant, retient le rechargement malgré la nouvelle version trouvée, une sortie de focus et le relevé de dix secondes");

    // Finish stores the request and tells the banner (MarkSavedAsync): nothing is unsaved any more, the page reloads.
    await clickOn('#auto-reload-wizard .omni-wizard__finish');
    await reloadedOnce("la fin de l'assistant");
    step("rechargement automatique : l'assistant terminé appelle MarkSavedAsync et la page se recharge seule, une fois");

    // The form, on a fresh page: a name too short, submitted, is refused by the validation and stays in its field.
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickOn('#auto-reload-name');
    await typeText('Al');
    await clickOn('#auto-reload-add');
    await waitFor('le nom refusé par la validation', "document.body.textContent.includes('needs at least three characters')");
    await stillHere('formulaire, après la soumission refusée', `${field}.value`, 'Al');
    await deploy();
    await stillHere('formulaire, à la découverte de la nouvelle version', `${field}.value`, 'Al');
    await clickOn('#auto-reload-name');
    await safeMoments();
    await stillHere('formulaire, après une sortie de champ et le relevé de dix secondes', `${field}.value`, 'Al');
    step('rechargement automatique : un nom refusé par la validation reste dans son champ, et ni la nouvelle version trouvée, ni une sortie de champ, ni le relevé de dix secondes ne rechargent la page');

    // The name completed and the booking added: the field is emptied, nothing is unsaved, the page reloads on its own.
    await clickOn('#auto-reload-name');
    await key('End', 'End', 35);
    await typeText('ice');
    check(await evaluate(`${field}.value`) === 'Alice', `Le nom complété n'est pas « Alice » (${await evaluate(`${field}.value`)}).`);
    await clickOn('#auto-reload-add');
    await reloadedOnce("l'ajout de la réservation");
    step('rechargement automatique : la réservation ajoutée vide le champ et la page se recharge seule, une fois');
  } finally {
    deployed = null;
    await send('Fetch.disable').catch(error => console.warn(`Nettoyage : Fetch.disable refusé : ${error.message}`));
    stop();
    await session.reloadShowcase(siteUrl);
  }
}
