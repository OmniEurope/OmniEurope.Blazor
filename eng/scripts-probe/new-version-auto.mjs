// The automatic reload of OmniNewVersionBanner (AutoReload, omni-new-version.js) on its gallery page, next to a real
// OmniWizard and a real EditForm, driven by real key presses and clicks. The page runs version 2.0.0 and
// showcase-version.json answers 2.0.0; the probe plays the deployment itself: through CDP Fetch it answers that address
// with a newer version from the moment it chooses (one version per pass: a tab reloads on its own once per version), and
// it answers the reload's own document request (a deep link the static host does not serve), either with a small page
// that counts the reloads, or, for the loop pass, with the showcase itself, as a host with a fallback for deep links
// would. Checked, each pass on a fresh page:
// - wizard: a room typed in step 1, then Next, which takes that step out of the page while its value waits in the model;
//   the newer version is found and the banner shows, and neither that moment, nor the focus leaving, nor the
//   ten-second poll reload the page (a mark set in the window stays, the summary still shows the room); Finish stores
//   the request and marks the wizard's region saved (BeginSaveAsync, MarkSavedAsync), and the page reloads on its own,
//   once;
// - two forms: a name typed in the EditForm, then the wizard filled and finished: its save covers the wizard's region
//   only, so the name, not saved, still holds the page (no reload, the name kept); the booking added empties the field,
//   and the page then reloads on its own, once;
// - form: a name refused by the validation (too short) stays in its field after the submission; the newer version, a
//   submission refused again, the focus leaving the field and the ten-second poll do not reload the page; the name
//   completed and the booking added empties the field (its value back to the one before the first key), and the page
//   then reloads on its own, once;
// - loop: the reloaded page is the showcase again, still running 2.0.0 while the version file stays ahead (a stale
//   cache, a deployment not finished): it shows the banner and its button, and never reloads on its own again;
// - an occasion that cannot reach .NET (the bridge's call rejected, as by a circuit reconnecting) is logged at the debug
//   level and keeps the arming: played on that page with the real module and a bridge double whose call rejects.

import { probeOptions } from '../ShowcaseCdp.mjs';

const RELOADED_PAGE = Buffer.from('<!doctype html><html><head><link rel="icon" href="data:,"><title>reloaded</title></head><body>reloaded</body></html>').toString('base64');
const AUTO_RELOAD_KEY = 'omnieurope.release.autoReload';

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
  // The loop pass: the reload's document is the showcase itself, as a host serving its deep links would answer.
  let servesTheApplication = false;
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

  // The script coverage of the page, taken before an action that makes it reload itself: the page's document and its
  // scripts are gone once the reload commits, and a take asked while the reload's document request waits is not
  // answered until the request goes on (tried on 2026-12-19), by which time it reports the new page only.
  const measure = () => session.takeCoverage();

  // A fresh page of the gallery, the mark set, the version address answered by the showcase itself (2.0.0).
  const openPage = async () => {
    deployed = null;
    reloads = 0;
    await session.visit('/components/new-version', '#auto-reload-name');
    await evaluate("window.__omniAutoReloadMark = 'kept'");
  };

  // The deployment: the version address now answers that version. The watch reads again when the tab comes back online
  // (a read at least five seconds after the last one), so the probe does not wait for the minute of its timer.
  const deploy = async (version, shown = true) => {
    deployed = version;
    await pause(5_200);
    await evaluate("window.dispatchEvent(new Event('online'))");
    if (shown) {
      await waitFor('le bandeau de la nouvelle version', "document.querySelector('#auto-reload-demo.omni-new-version') !== null");
      await pause(500);
    }
  };

  // Safe moments: the focus leaving, then the ten-second poll.
  const safeMoments = async () => {
    await clickOn('.gallery-preview .omni-text');
    await pause(11_000);
  };

  const waitForReload = async what => {
    for (const until = Date.now() + 20_000; reloads === 0 && Date.now() < until;) await pause(100);
    check(reloads === 1, `La page ne s'est pas rechargée seule dans les 20 s suivant ${what} (${reloads} rechargement).`);
  };

  const reloadedOnce = async what => {
    await waitForReload(what);
    await waitFor('la page rechargée', "document.title === 'reloaded'");
  };

  const stop = on('Fetch.requestPaused', async params => {
    let command;
    if (params.resourceType === 'Document') {
      reloads++;
      command = servesTheApplication
        ? send('Fetch.continueRequest', { requestId: params.requestId, url: new URL('/', siteUrl).href })
        : send('Fetch.fulfillRequest', {
          requestId: params.requestId,
          responseCode: 200,
          responseHeaders: [{ name: 'Content-Type', value: 'text/html; charset=utf-8' }, { name: 'Cache-Control', value: 'no-store' }],
          body: RELOADED_PAGE
        });
    } else if (deployed) {
      command = send('Fetch.fulfillRequest', {
        requestId: params.requestId,
        responseCode: 200,
        responseHeaders: [{ name: 'Content-Type', value: 'application/json' }, { name: 'Cache-Control', value: 'no-store' }],
        body: Buffer.from(JSON.stringify({ version: deployed })).toString('base64')
      });
    } else {
      command = send('Fetch.continueRequest', { requestId: params.requestId });
    }

    await command.catch(error => console.warn(`Fetch refusé (${params.request.url}) : ${error.message}`));
  });

  try {
    await send('Fetch.enable', {
      patterns: [
        { urlPattern: '*showcase-version.json*', requestStage: 'Request' },
        { urlPattern: '*/components/new-version*', resourceType: 'Document', requestStage: 'Request' }
      ]
    });
    await evaluate(`sessionStorage.removeItem('${AUTO_RELOAD_KEY}')`);

    // The wizard: a room typed in step 1, then Next, which takes step 1 and its field out of the page.
    await openPage();
    await clickOn('#auto-reload-room');
    await typeText('Lilas');
    await clickOn('#auto-reload-wizard .omni-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Lilas'`);
    check(await evaluate("document.getElementById('auto-reload-room') === null"), "Le champ de l'étape 1 est encore dans la page : le cas visé (champ sorti du DOM) n'est pas reproduit.");
    await deploy('9.9.1');
    await stillHere('assistant, à la découverte de la nouvelle version', summary, 'Room: Lilas');
    await safeMoments();
    await stillHere('assistant, après une sortie de focus et le relevé de dix secondes', summary, 'Room: Lilas');
    step("rechargement automatique : une salle saisie à l'étape 1 d'un assistant, sortie de la page par Suivant, retient le rechargement malgré la nouvelle version trouvée, une sortie de focus et le relevé de dix secondes");

    // Finish stores the request and marks the wizard's region saved: nothing is unsaved any more, the page reloads.
    await measure();
    await clickOn('#auto-reload-wizard .omni-wizard__finish');
    await reloadedOnce("la fin de l'assistant");
    step("rechargement automatique : l'assistant terminé marque sa région enregistrée et la page se recharge seule, une fois");

    // Two forms on the page: a name typed in the EditForm, then the wizard filled and finished. Its save covers its own
    // region only: the name still holds the page.
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickOn('#auto-reload-name');
    await typeText('Bob');
    await clickOn('#auto-reload-room');
    await typeText('Lilas');
    await clickOn('#auto-reload-wizard .omni-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Lilas'`);
    await deploy('9.9.2');
    await stillHere('deux formulaires, à la découverte de la nouvelle version', `${field}.value`, 'Bob');
    await clickOn('#auto-reload-wizard .omni-wizard__finish');
    await waitFor("la demande de l'assistant enregistrée", "document.getElementById('auto-reload-wizard-state')?.textContent.includes('Request sent for room Lilas.')");
    await safeMoments();
    await stillHere("deux formulaires, après la fin de l'assistant, une sortie de focus et le relevé de dix secondes", `${field}.value`, 'Bob');
    step("rechargement automatique : l'assistant terminé n'oublie que sa région ; « Bob » saisi dans l'autre formulaire de la page reste dans son champ et retient le rechargement");

    // The booking added empties the field: nothing is unsaved any more, the page reloads.
    await measure();
    await clickOn('#auto-reload-add');
    await reloadedOnce("l'ajout de la réservation de Bob");
    step('rechargement automatique : la réservation de Bob ajoutée vide le champ et la page se recharge seule, une fois');

    // The form, on a fresh page: a name too short, submitted, is refused by the validation and stays in its field.
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickOn('#auto-reload-name');
    await typeText('Al');
    await clickOn('#auto-reload-add');
    await waitFor('le nom refusé par la validation', "document.body.textContent.includes('needs at least three characters')");
    await stillHere('formulaire, après la soumission refusée', `${field}.value`, 'Al');
    await deploy('9.9.3');
    await stillHere('formulaire, à la découverte de la nouvelle version', `${field}.value`, 'Al');
    // A submission while the automatic reload is armed is an occasion to try: the name, refused again, still holds it.
    await clickOn('#auto-reload-add');
    await pause(500);
    await stillHere('formulaire, après une nouvelle soumission refusée, la nouvelle version trouvée', `${field}.value`, 'Al');
    await clickOn('#auto-reload-name');
    await safeMoments();
    await stillHere('formulaire, après une sortie de champ et le relevé de dix secondes', `${field}.value`, 'Al');
    step('rechargement automatique : un nom refusé par la validation reste dans son champ, et ni la nouvelle version trouvée, ni une nouvelle soumission refusée, ni une sortie de champ, ni le relevé de dix secondes ne rechargent la page');

    // The name completed and the booking added: the field is emptied, nothing is unsaved, the page reloads on its own.
    await clickOn('#auto-reload-name');
    await key('End', 'End', 35);
    await typeText('ice');
    check(await evaluate(`${field}.value`) === 'Alice', `Le nom complété n'est pas « Alice » (${await evaluate(`${field}.value`)}).`);
    await measure();
    await clickOn('#auto-reload-add');
    await reloadedOnce("l'ajout de la réservation");
    step('rechargement automatique : la réservation ajoutée vide le champ et la page se recharge seule, une fois');

    // The loop: the reload brings the showcase back, still on 2.0.0, while the version file stays ahead. The reloaded
    // page finds the newer version again and shows the banner, but goes no further on its own.
    await session.reloadShowcase(siteUrl);
    await openPage();
    servesTheApplication = true;
    await measure();
    await deploy('9.9.4', false);
    await waitForReload('la nouvelle version trouvée sur une page sans saisie');
    await waitFor('la vitrine rechargée sur sa page, avec le bandeau', "location.pathname === '/components/new-version' && typeof Blazor !== 'undefined' && document.querySelector('#auto-reload-demo.omni-new-version .omni-new-version__reload') !== null", 30_000);
    // A page that loops reloads again as soon as it finds the version: within these seconds.
    await pause(3_000);
    check(reloads === 1, `La page rechargée encore sur 2.0.0 s'est rechargée seule de nouveau (${reloads} rechargements) : boucle.`);
    await evaluate("window.__omniAutoReloadMark = 'kept'");
    await safeMoments();
    await pause(10_000);
    check(reloads === 1, `La page rechargée encore sur 2.0.0 s'est rechargée seule de nouveau (${reloads} rechargements) : boucle.`);
    check(await evaluate("window.__omniAutoReloadMark === 'kept'"), 'La page rechargée a été remplacée de nouveau : boucle.');
    check(await evaluate(`sessionStorage.getItem('${AUTO_RELOAD_KEY}')`) === '9.9.4', "La version visée par le rechargement automatique n'est pas retenue dans la session de l'onglet.");
    step("rechargement automatique : une page rechargée qui tourne encore sur l'ancienne version, le fichier de version restant en avance, garde le bandeau et son bouton et ne se recharge plus seule (un seul rechargement automatique en plus de vingt secondes)");

    // An occasion that cannot reach .NET: the real module of the page, armed with a bridge double whose call rejects as
    // a reconnecting circuit's does. The rejection is logged at the debug level, no error reaches the console, and the
    // arming stays: the next occasion asks again.
    const asked = await evaluate(`(async () => {
      const module = await import(new URL('_content/OmniEurope.Blazor/omni-new-version.js', document.baseURI).href);
      let asked = 0;
      module.armAutoReload('probe-unreachable', { invokeMethodAsync: () => { asked++; return Promise.reject(new Error('bridge double: circuit reconnecting')); } });
      document.dispatchEvent(new FocusEvent('focusout'));
      await new Promise(resolve => setTimeout(resolve, 100));
      document.dispatchEvent(new FocusEvent('focusout'));
      await new Promise(resolve => setTimeout(resolve, 100));
      module.stop('probe-unreachable');
      return asked;
    })()`);
    check(asked === 2, `Une occasion après un appel rejeté n'a pas redemandé .NET (${asked} appel(s) au lieu de 2).`);
    check(reloads === 1, `Les occasions jouées ont rechargé la page (${reloads} rechargements).`);
    step("rechargement automatique : une occasion qui n'atteint pas .NET (pont double dont l'appel est rejeté) est journalisée au niveau debug et garde l'armement");
  } finally {
    deployed = null;
    servesTheApplication = false;
    await send('Fetch.disable').catch(error => console.warn(`Nettoyage : Fetch.disable refusé : ${error.message}`));
    stop();
    await evaluate(`sessionStorage.removeItem('${AUTO_RELOAD_KEY}')`).catch(error => console.warn(`Nettoyage : session non vidée : ${error.message}`));
    await session.reloadShowcase(siteUrl);
  }
}
