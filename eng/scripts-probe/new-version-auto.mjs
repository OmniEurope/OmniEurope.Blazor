// The automatic reload of LyraNewVersionBanner (AutoReload, lyra-new-version.js) on its gallery page, next to a real
// LyraWizard and a real EditForm, driven by real key presses and clicks. The page runs version 2.0.0 and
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
// - save in flight: a note typed while the wizard's request is sent (the example's 1.5 s pause), after the mark of
//   BeginSaveAsync, is not forgotten by MarkSavedAsync and holds the page; the same page opened at another address keeps
//   its banner, forgets the note now out of the page, and reloads once;
// - service worker: the probes' own worker (eng/scripts-probe/probe-service-worker.js, served by the probe host only)
//   controls the page; a version read the network drops shows nothing; the page shown again (pageshow, dispatched by the
//   probe) reads at once when it comes from the back-forward cache (persisted) and keeps the five-second spacing
//   otherwise; the window getting the focus back (focus, dispatched too) reads; the one-minute timer reads again, in real
//   time;
//   a new worker script makes the banner read at once; with a drawing in progress (HoldReload) the newer version does
//   not reload the page, while the worker's update check fails (its script is gone from the host); the banner's button
//   asks the worker in control, then the page leaves (held off once by a beforeunload handler of the probe to measure the
//   page); the navigation that follows, and the requests of the page it creates, are answered by the worker from the
//   network (the page's read of the version never reaches the probe's interception); when the network fails (an
//   address the probe host drops, a real closed connection, not a double), the worker's own answer comes instead (the
//   probes' worker gives a page of its own for it, standing for an application's cache); with
//   eng/Test-ShowcaseHost.ps1 -JsCoverage, eng/JsCoverage.mjs measures the worker's own run of
//   lyra-new-version-worker.js; under a worker that never answers, the page leaves after the one-second bound; under a worker that cannot be
//   asked (test double: the controller's postMessage replaced by one that throws), the failure is logged at the debug
//   level and the page leaves at once;
// - every navigation from the network (everyNavigation, the probes' worker with every=1): without any press, a navigation
//   and its page's requests are answered from the network, before and after the browser stopped the worker (a real stop,
//   ServiceWorker.stopAllWorkers); a page the host answers 404 is shown as sent; a page started from the worker's own
//   answer because the host drops its address keeps that answer for its requests, although the host is there and after
//   the worker stopped too; a dropped address the worker's own rules find nothing for gets the cached index.html; a page
//   of build A keeps the worker's files, its fixed name and its hashed one, once the host deployed build B, whose page is
//   the same bytes and is known by the worker's script only, while a page opened then gets the files of B from the host,
//   after the worker stopped too; a page of A given while the host's manifest already names another index.html (build C)
//   keeps the worker's files; under a worker that names no build, a page equal to its shell gets the worker's files;
// - loop: the reloaded page is the showcase again, still running 2.0.0 while the version file stays ahead (a stale
//   cache, a deployment not finished): it shows the banner and its button, and never reloads on its own again;
// - an occasion that cannot reach .NET (the bridge's call rejected, as by a circuit reconnecting) is logged at the debug
//   level and keeps the arming, and a newer version that can no longer be told stops the watch: played on that page with
//   the real module and bridge doubles whose call rejects; a refused worker registration (test double: getRegistration
//   replaced by one that rejects, then put back) is logged and the watch goes on without a worker; the release
//   history's reads (readText, rememberVersion) are called directly on that module.

import { probeOptions } from '../ShowcaseCdp.mjs';

const RELOADED_PAGE = Buffer.from('<!doctype html><html><head><link rel="icon" href="data:,"><title>reloaded</title></head><body>reloaded</body></html>').toString('base64');
const AUTO_RELOAD_KEY = 'lyraeuropa.release.autoReload';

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
  // Reads of the version address, and whether the next ones fail as a network that drops them would.
  let versionReads = 0;
  let failingRead = false;
  // The next reload's document is held off (its request aborted, the page staying): what ran in the page until it asked
  // to leave is then measured before the probe lets a reload through. JsCoverage loses a page's scripts with the page.
  let holdDocument = false;
  let heldDocument = null;
  const field = "document.getElementById('auto-reload-name')";
  const summary = "document.getElementById('auto-reload-room-summary')?.textContent.trim()";

  // The page was not replaced: no reload counted, the mark set in the window is still there, and what the reader typed
  // is still shown (`shown` reads it).
  const stillHere = async (what, shown, expected) => {
    check(reloads === 0, `${what} : la page s'est rechargée alors qu'une saisie n'était pas enregistrée.`);
    check(await evaluate("window.__lyraAutoReloadMark === 'kept'"), `${what} : la marque posée dans la fenêtre a disparu, la page a été remplacée.`);
    const value = await evaluate(shown);
    check(value === expected, `${what} : la page montre « ${value} » au lieu de « ${expected} ».`);
  };

  // The script coverage of the page, taken before an action that makes it reload itself: the page's document and its
  // scripts are gone once the reload commits, and a take asked while the reload's document request waits is not
  // answered until the request goes on (tried on 2026-12-19), by which time it reports the new page only.
  const measure = () => session.takeCoverage();

  // Runs an action whose browser errors are expected (a read the probe makes fail, a worker script it removed): the
  // errors it adds that match `expected` are taken out of the console record, any other stays and fails the next step;
  // `required` asks for at least one.
  const withExpectedErrors = async (expected, what, required, action) => {
    const errors = session.consoleErrors;
    const start = errors.length;
    await action();
    const added = errors.splice(start);
    errors.push(...added.filter(text => !expected.test(text)));
    check(!required || added.some(text => expected.test(text)), `${what} : l'erreur attendue n'est pas apparue dans la console.`);
  };

  // The probes' service worker (eng/scripts-probe/probe-service-worker.js), served by the probe host, registered for the
  // whole site; `once` names the token after which the host stops serving it.
  const registerWorker = once => evaluate(`navigator.serviceWorker.register('/__probe/service-worker.js?once=${once}', { scope: '/' }).then(() => true)`);
  const unregisterWorkers = () => evaluate('navigator.serviceWorker.getRegistrations().then(registrations => Promise.all(registrations.map(registration => registration.unregister()))).then(() => true)');

  // The caches the steps under everyNavigation fill: the shell put by the probe, the helper's record of the pages.
  const clearProbeCaches = () => evaluate("Promise.all(['probe-shell', 'probe-files', 'lyra-new-version-other-pages'].map(name => caches.delete(name))).then(() => true)");

  // A field of the wizard, brought to the middle of its scrolling area first: at the bottom of the preview card, the
  // wizard's sticky foot covers it while its box is still inside the window, where clickOn does not scroll.
  const clickField = async selector => {
    await evaluate(`document.querySelector(${JSON.stringify(selector)})?.scrollIntoView({ block: 'center' }); true`);
    await clickOn(selector);
  };

  // The page's console.debug lines whose text starts with `prefix`, counted while `action` runs: the module logs at that
  // level what it handles quietly (a worker not asked, a registration not read).
  const debugLinesDuring = async (prefix, action) => {
    let count = 0;
    const stopDebug = on('Runtime.consoleAPICalled', params => {
      if (params.type === 'debug' && String(params.args?.[0]?.value ?? '').startsWith(prefix)) count++;
    });
    try {
      await action();
    } finally {
      stopDebug();
    }
    return count;
  };

  // A fresh page under the worker in control, ready for a press of the banner's button: a drawing holds the automatic
  // reload, the version is deployed, and the address is put back to the root, which the probe host serves (the reload's
  // request goes through the worker, out of reach of the probe's Fetch interception, and the host serves no deep link).
  const pressablePage = async version => {
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickOn('#auto-reload-hold');
    await waitFor('le dessin en cours', "document.getElementById('auto-reload-drawing')?.textContent.includes('drawing is in progress')");
    await withExpectedErrors(/service-worker\.js/, 'contrôle de mise à jour du worker', false, () => deploy(version));
    await evaluate("history.replaceState(history.state, '', '/')");
  };

  // A press of the banner's button whose leaving is held off by a beforeunload handler of the probe: the dialog it
  // opens is dismissed and the page stays, so the coverage of what the press ran is taken on the page itself.
  const heldPress = async (what, within = 10_000) => {
    let leaving = 0;
    const stopDialogs = on('Page.javascriptDialogOpening', params => {
      if (params.type !== 'beforeunload') return;
      leaving++;
      send('Page.handleJavaScriptDialog', { accept: false }).catch(error => console.warn(`Boîte beforeunload : ${error.message}`));
    });
    try {
      await evaluate("window.__probeHoldLeave = event => { event.preventDefault(); event.returnValue = ''; }; window.addEventListener('beforeunload', window.__probeHoldLeave); true");
      await clickOn('#auto-reload-demo .lyra-new-version__reload');
      for (const until = Date.now() + within; leaving === 0 && Date.now() < until;) await pause(100);
      check(leaving === 1, `${what} : la page n'a pas demandé à partir (${leaving} demande(s)).`);
      await pause(300);
      check(await evaluate("window.__lyraAutoReloadMark === 'kept'"), `${what} : la page retenue a été remplacée.`);
      await measure();
      await evaluate("window.removeEventListener('beforeunload', window.__probeHoldLeave); true");
    } finally {
      stopDialogs();
    }
  };

  // A fresh page of the gallery, the mark set, the version address answered by the showcase itself (2.0.0).
  const openPage = async () => {
    deployed = null;
    reloads = 0;
    await session.visit('/components/new-version', '#auto-reload-name');
    await evaluate("window.__lyraAutoReloadMark = 'kept'");
  };

  // The deployment: the version address now answers that version. The watch reads again when the tab comes back online
  // (a read at least five seconds after the last one), so the probe does not wait for the minute of its timer.
  const deploy = async (version, shown = true) => {
    deployed = version;
    await pause(5_200);
    await evaluate("window.dispatchEvent(new Event('online'))");
    if (shown) {
      await waitFor('le bandeau de la nouvelle version', "document.querySelector('#auto-reload-demo.lyra-new-version') !== null");
      await pause(500);
    }
  };

  // Safe moments: the focus leaving, then the ten-second poll.
  const safeMoments = async () => {
    await clickOn('.gallery-preview .lyra-text');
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
      if (holdDocument) heldDocument = params.request.url;
      command = holdDocument
        ? send('Fetch.failRequest', { requestId: params.requestId, errorReason: 'Aborted' })
        : servesTheApplication
        ? send('Fetch.continueRequest', { requestId: params.requestId, url: new URL('/', siteUrl).href })
        : send('Fetch.fulfillRequest', {
          requestId: params.requestId,
          responseCode: 200,
          responseHeaders: [{ name: 'Content-Type', value: 'text/html; charset=utf-8' }, { name: 'Cache-Control', value: 'no-store' }],
          body: RELOADED_PAGE
        });
    } else if (failingRead) {
      versionReads++;
      command = send('Fetch.failRequest', { requestId: params.requestId, errorReason: 'ConnectionRefused' });
    } else if (deployed) {
      versionReads++;
      command = send('Fetch.fulfillRequest', {
        requestId: params.requestId,
        responseCode: 200,
        responseHeaders: [{ name: 'Content-Type', value: 'application/json' }, { name: 'Cache-Control', value: 'no-store' }],
        body: Buffer.from(JSON.stringify({ version: deployed })).toString('base64')
      });
    } else {
      versionReads++;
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
    await clickField('#auto-reload-room');
    await typeText('Lilas');
    await clickOn('#auto-reload-wizard .lyra-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Lilas'`);
    check(await evaluate("document.getElementById('auto-reload-room') === null"), "Le champ de l'étape 1 est encore dans la page : le cas visé (champ sorti du DOM) n'est pas reproduit.");
    await deploy('9.9.1');
    await stillHere('assistant, à la découverte de la nouvelle version', summary, 'Room: Lilas');
    await safeMoments();
    await stillHere('assistant, après une sortie de focus et le relevé de dix secondes', summary, 'Room: Lilas');
    step("rechargement automatique : une salle saisie à l'étape 1 d'un assistant, sortie de la page par Suivant, retient le rechargement malgré la nouvelle version trouvée, une sortie de focus et le relevé de dix secondes");

    // Finish stores the request and marks the wizard's region saved: nothing is unsaved any more, the page reloads.
    await measure();
    await clickOn('#auto-reload-wizard .lyra-wizard__finish');
    await reloadedOnce("la fin de l'assistant");
    step("rechargement automatique : l'assistant terminé marque sa région enregistrée et la page se recharge seule, une fois");

    // Two forms on the page: a name typed in the EditForm, then the wizard filled and finished. Its save covers its own
    // region only: the name still holds the page.
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickOn('#auto-reload-name');
    await typeText('Bob');
    await clickField('#auto-reload-room');
    await typeText('Lilas');
    await clickOn('#auto-reload-wizard .lyra-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Lilas'`);
    await deploy('9.9.2');
    await stillHere('deux formulaires, à la découverte de la nouvelle version', `${field}.value`, 'Bob');
    await clickOn('#auto-reload-wizard .lyra-wizard__finish');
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

    // A key pressed during the save: the wizard's request takes 1.5 s to send (the example's pause, as a server's
    // answer); a note typed meanwhile, after the mark BeginSaveAsync took, is not covered by that save and holds the page.
    await session.reloadShowcase(siteUrl);
    await openPage();
    await clickField('#auto-reload-room');
    await typeText('Iris');
    await clickOn('#auto-reload-wizard .lyra-wizard__next');
    await waitFor("l'étape de confirmation de l'assistant", `${summary} === 'Room: Iris'`);
    await deploy('9.9.5');
    await clickOn('#auto-reload-wizard .lyra-wizard__finish');
    await waitFor("l'envoi de la demande de l'assistant", "document.getElementById('auto-reload-wizard-state')?.textContent.includes('Sending the request for room Iris')");
    await clickField('#auto-reload-note');
    await typeText('late');
    check(await evaluate("document.getElementById('auto-reload-wizard-state')?.textContent.includes('Sending the request')"), "La note a été saisie après la fin de l'envoi : le cas visé (frappe pendant l'enregistrement) n'est pas reproduit.");
    const wizardState = "document.getElementById('auto-reload-wizard-state')?.textContent.trim()";
    await waitFor("la demande de l'assistant enregistrée", `${wizardState} === 'Request sent for room Iris.'`);
    await safeMoments();
    await stillHere("frappe pendant l'enregistrement, après la fin de l'assistant, une sortie de focus et le relevé de dix secondes", wizardState, 'Request sent for room Iris.');
    step("rechargement automatique : une note saisie pendant l'envoi de la demande de l'assistant (après la marque de BeginSaveAsync) n'est pas oubliée par MarkSavedAsync et retient le rechargement");

    // The same page at another address: the banner stays, the navigation to another path forgets the note, out of the
    // page since the wizard started again, and the page reloads on its own.
    // The reload it asks for is first held off, so the coverage of what ran (the forgetting of the fields left, the
    // reload asked) is taken on the page itself; the request held is the reload of that address.
    holdDocument = true;
    await withExpectedErrors(/ERR_ABORTED/, 'rechargement retenu par la sonde', false, async () => {
      await clickOn('#auto-reload-elsewhere');
      await waitForReload("l'ouverture de la page à une autre adresse (retenue)");
      await pause(300);
    });
    check(await evaluate("location.pathname === '/components/new-version/elsewhere' && window.__lyraAutoReloadMark === 'kept'"), "La page retenue n'est plus celle de l'autre adresse.");
    await measure();
    holdDocument = false;
    check(heldDocument === new URL('/components/new-version/elsewhere', siteUrl).href, `Le document demandé n'est pas le rechargement de la page (${heldDocument}).`);
    check(await evaluate(`sessionStorage.getItem('${AUTO_RELOAD_KEY}') === '9.9.5'`), "La version visée par le rechargement n'est pas retenue dans la session.");
    step("rechargement automatique : la page ouverte à une autre adresse garde son bandeau, oublie la note sortie de la page et se recharge seule, une fois (rechargement retenu par la sonde pour la mesure)");

    // Under a service worker: the probes' own worker takes control of the page, and a fresh page then runs under it, so
    // the banner's watch finds its registration.
    await session.reloadShowcase(siteUrl);
    const token = `probe-${Date.now()}`;
    check(await registerWorker(`${token}-1`), "Le worker de la sonde n'a pas été inscrit.");
    await waitFor('la page contrôlée par le worker de la sonde', 'navigator.serviceWorker.controller !== null');
    await session.reloadShowcase(siteUrl);
    await openPage();
    check(await evaluate('navigator.serviceWorker.controller !== null'), "La page n'est pas contrôlée par le worker de la sonde.");

    // A read of the version that the network drops is not a new version, and the banner keeps watching.
    await pause(5_200);
    await withExpectedErrors(/ERR_CONNECTION_REFUSED/, 'lecture de la version coupée', true, async () => {
      failingRead = true;
      const before = versionReads;
      await evaluate("window.dispatchEvent(new Event('online'))");
      for (const until = Date.now() + 5_000; versionReads === before && Date.now() < until;) await pause(100);
      check(versionReads > before, "Le retour en ligne n'a pas relu la version.");
      await pause(500);
      failingRead = false;
    });
    check(await evaluate("document.querySelector('#auto-reload-demo.lyra-new-version') === null"), 'Une lecture de la version coupée par le réseau a montré le bandeau.');
    step('rechargement automatique : une lecture de la version coupée par le réseau ne montre rien et la surveillance continue');

    // The reader comes back to the page. Shown normally, a moment after a read, it does not read; shown again from the
    // back-forward cache, it does, whatever the spacing; and so does the window getting the focus back, once the spacing
    // is over. The three events are dispatched by the probe (a headless window keeps its focus).
    const readsAfter = async (event, wait) => {
      const before = versionReads;
      await evaluate(`window.dispatchEvent(${event}); true`);
      for (const until = Date.now() + wait; versionReads === before && Date.now() < until;) await pause(50);
      return versionReads - before;
    };
    check(await readsAfter("new PageTransitionEvent('pageshow', { persisted: false })", 1_000) === 0, "Une page affichée normalement juste après une lecture a relu la version.");
    check(await readsAfter("new PageTransitionEvent('pageshow', { persisted: true })", 5_000) === 1, "Une page réaffichée depuis le cache de navigation arrière n'a pas relu la version aussitôt.");
    await pause(5_200);
    check(await readsAfter("new FocusEvent('focus')", 5_000) === 1, "La fenêtre qui reprend le focus n'a pas relu la version.");
    check(await evaluate("document.querySelector('#auto-reload-demo.lyra-new-version') === null"), 'La même version relue au retour du lecteur a montré le bandeau.');
    step('rechargement automatique : la page réaffichée depuis le cache de navigation arrière (pageshow persisted) relit la version aussitôt, affichée normalement elle attend cinq secondes, et la fenêtre qui reprend le focus relit la version');

    // The minute of the watch's timer, in real time: the version is read again without any event.
    const beforeMinute = versionReads;
    await pause(61_000);
    check(versionReads > beforeMinute, "Le relevé d'une minute n'a pas relu la version.");
    step("rechargement automatique : le relevé d'une minute relit la version, en temps réel, sans autre événement");

    // A new worker found (a new script registered for the same scope): the banner reads the version at once.
    const beforeWorker = versionReads;
    check(await registerWorker(`${token}-2`), "Le second script du worker n'a pas été inscrit.");
    for (const until = Date.now() + 10_000; versionReads === beforeWorker && Date.now() < until;) await pause(100);
    check(versionReads > beforeWorker, "L'installation d'un nouveau worker n'a pas relu la version.");
    step("rechargement automatique : un nouveau worker trouvé par le navigateur fait relire la version aussitôt");

    // A drawing in progress (HoldReload): the newer version is found, the worker is asked to check for its update (its
    // script is gone from the host: the check fails, logged at the debug level), and nothing reloads.
    await clickOn('#auto-reload-hold');
    await waitFor('le dessin en cours', "document.getElementById('auto-reload-drawing')?.textContent.includes('drawing is in progress')");
    await withExpectedErrors(/service-worker\.js/, 'contrôle de mise à jour du worker', false, async () => {
      await deploy('9.9.6');
      await safeMoments();
    });
    await stillHere('dessin en cours, après la nouvelle version trouvée, une sortie de focus et le relevé de dix secondes', "document.getElementById('auto-reload-drawing')?.textContent.trim()", 'A drawing is in progress: nothing reloads until it is saved.');
    step("rechargement automatique : un dessin en cours (HoldReload) retient le rechargement malgré la nouvelle version trouvée, une sortie de focus et le relevé de dix secondes");

    // The reader's button: the worker in control is asked first, then the page leaves. Under the worker the reload's
    // request goes through it, out of reach of the probe's Fetch interception, and the probe host serves no deep link:
    // the address is put back to the root, which the host serves, before the click (the page is about to leave).
    await evaluate("history.replaceState(history.state, '', '/')");
    // A first press is held off by a beforeunload handler of the probe (the dialog it opens is dismissed, the page
    // stays), so the coverage of the press (the question to the worker and its answer, the reload asked) is taken on the
    // page itself.
    await heldPress('le bouton, worker qui répond');
    step("rechargement automatique : le bouton du bandeau, sous un service worker qui répond, demande au worker en contrôle puis demande à quitter la page (retenue par la sonde pour la mesure)");

    // The navigation that follows the press, within the worker's ten seconds: the worker answers it from the network
    // and keeps the page it creates, whose requests it then answers from the network too. Those requests leave from the
    // worker, out of reach of the probe's Fetch interception, which sees every request of a page the worker does not
    // keep: the banner of the new page reads the version (the page's own record of its requests shows the read), and
    // the probe intercepts none.
    const readsBeforeKept = versionReads;
    await session.reloadShowcase(siteUrl);
    await openPage();
    await waitFor('la lecture de la version par la page servie depuis le réseau', "performance.getEntriesByType('resource').some(entry => entry.name.includes('showcase-version.json'))");
    await pause(500);
    check(await evaluate("navigator.serviceWorker.controller?.scriptURL.includes('silent=1') === false"), "La page servie depuis le réseau n'est plus contrôlée par le worker qui a répondu.");
    check(versionReads === readsBeforeKept, `La lecture de la version de la page gardée par le worker est passée par la page, pas par le worker (${versionReads - readsBeforeKept} lecture(s) interceptée(s)).`);
    await measure();
    step("rechargement automatique : après la question au worker, la navigation suivante et les requêtes de la page qu'elle crée sont servies depuis le réseau par le worker (aucune lecture de la version vue par la page)");

    // The same answer when the network fails: a fresh page under the answering worker, its address set to one the probe
    // host drops (/__probe/offline, connection closed without an answer), and the button pressed for real. The worker's
    // request to the network fails, is logged in the worker at the debug level, and the worker's own answer comes
    // instead: the probes' worker gives a page of its own for that address, as an application's worker gives its cache.
    await pressablePage('9.9.10');
    await evaluate("history.replaceState(history.state, '', '/__probe/offline')");
    await clickOn('#auto-reload-demo .lyra-new-version__reload');
    await waitFor("la page de repli du worker après l'échec du réseau", "document.title === 'probe worker fallback'", 20_000);
    check(await evaluate("location.pathname === '/__probe/offline' && window.__lyraAutoReloadMark === undefined"), "La page de repli n'est pas celle de l'adresse coupée par l'hôte.");
    await measure();
    step("rechargement automatique : le bouton du bandeau, sous un worker qui répond, quand le réseau échoue : la page reçoit la réponse du worker lui-même (repli), pas une erreur");

    // Every navigation from the network (everyNavigation): the probes' worker with every=1, and no press of the button.
    // The page's read of the version goes through the worker, out of reach of the probe's interception.
    await session.reloadShowcase(siteUrl);
    check(await registerWorker(`${token}-4&every=1`), "Le worker de la sonde qui lit tout sur le réseau n'a pas été inscrit.");
    await waitFor('la page contrôlée par le worker qui lit tout sur le réseau', "navigator.serviceWorker.controller?.scriptURL.includes('every=1') === true");
    const stopWorkers = async () => {
      await measure();
      await send('ServiceWorker.enable');
      await send('ServiceWorker.stopAllWorkers');
      await pause(500);
      await send('ServiceWorker.disable');
    };
    // What a request of the page gets for the probe's address: the worker's own copy, or the host, which has none (404).
    const probeCopy = () => evaluate("fetch('/__probe/copy').then(response => response.ok ? response.text() : `host ${response.status}`)");
    const goTo = async (path, title) => {
      await evaluate(`location.href = ${JSON.stringify(path)}; true`);
      await waitFor(`la page ${path}`, `location.pathname === ${JSON.stringify(path)} && document.readyState === 'complete' && ${title}`, 20_000);
    };
    const readsBeforeEvery = versionReads;
    await session.reloadShowcase(siteUrl);
    await openPage();
    await waitFor('la lecture de la version par la page servie depuis le réseau', "performance.getEntriesByType('resource').some(entry => entry.name.includes('showcase-version.json'))");
    await pause(500);
    check(versionReads === readsBeforeEvery, `Sans le bouton, la lecture de la version est passée par la page, pas par le worker (${versionReads - readsBeforeEvery} lecture(s) interceptée(s)).`);
    await withExpectedErrors(/404/, 'copie absente de l\'hôte', true, async () => {
      check(await probeCopy() === 'host 404', "Une requête d'une page servie depuis le réseau n'est pas allée sur le réseau.");
      await stopWorkers();
      check(await probeCopy() === 'host 404', "Après l'arrêt du worker, une requête d'une page servie depuis le réseau n'est pas allée sur le réseau.");
      await goTo('/__probe/missing', "document.title === 'probe host 404'");
    });
    step("rechargement automatique : avec everyNavigation, sans le bouton, la navigation et les requêtes de sa page viennent du réseau, après l'arrêt du worker aussi, et une page 404 est montrée telle que l'hôte l'envoie");

    // The host drops the address: the page starts from the worker's own answer and keeps it for its requests, although
    // the host is there for them, and after the worker stopped too.
    await goTo('/__probe/offline', "document.title === 'probe worker fallback'");
    check(await probeCopy() === 'worker copy', "Une page partie de la réponse du worker n'a pas gardé celle-ci pour ses requêtes.");
    await stopWorkers();
    check(await probeCopy() === 'worker copy', "Après l'arrêt du worker, une page partie de la réponse du worker n'a pas gardé celle-ci pour ses requêtes.");
    // An address the worker's own rules find nothing for: the cached index.html of the scope.
    await evaluate("caches.open('probe-shell').then(cache => cache.put('/index.html', new Response('<!doctype html><html><head><link rel=\"icon\" href=\"data:,\"><title>probe cached shell</title></head><body>probe cached shell</body></html>', { headers: { 'Content-Type': 'text/html; charset=utf-8' } }))).then(() => true)");
    await goTo('/__probe/offline/deep-link', "document.title === 'probe cached shell'");
    await measure();
    step("rechargement automatique : avec everyNavigation, quand le réseau échoue, la page part de la réponse du worker et la garde pour ses requêtes, après l'arrêt du worker aussi ; sans réponse du worker, elle reçoit l'index.html du cache");

    // The build a page belongs to. The probe host's application is deployed as build A: the worker holds its page (the
    // shell) and answers its two files itself. The page's bytes are the same in both builds, as those of an index.html
    // whose scripts keep their names: the build deployed is read in the worker's script on the host.
    const BUILD_PAGE = '/__probe/build/page';
    const buildPage = "document.title === 'probe build page'";
    const deployBuild = build => evaluate(`fetch('/__probe/build/deploy?build=${build}', { cache: 'no-store' }).then(response => response.text())`);
    const buildFile = name => evaluate(`fetch('/__probe/build/${name}').then(response => response.ok ? response.text() : \`host \${response.status}\`)`);
    const buildFiles = async () => `${await buildFile('file.txt')}, ${await buildFile('file.A.txt')}, ${await buildFile('file.B.txt')}`;
    const openBuildPage = async () => {
      await goTo('/__probe/missing', "document.title === 'probe host 404'");
      await goTo(BUILD_PAGE, buildPage);
    };
    const underWorker = async query => {
      await session.reloadShowcase(siteUrl);
      check(await registerWorker(`${token}-${query}`), `Le worker de la sonde (${query}) n'a pas été inscrit.`);
      await waitFor(`la page contrôlée par le worker (${query})`, `navigator.serviceWorker.controller?.scriptURL.endsWith(${JSON.stringify(query)}) === true`);
    };
    check(await deployBuild('A') === 'A', "L'hôte de la sonde n'a pas déployé sa version A.");
    await clearProbeCaches();
    await evaluate(`fetch('${BUILD_PAGE}').then(page => caches.open('probe-shell').then(cache => cache.put('/index.html', page))).then(() => true)`);
    await withExpectedErrors(/404/, "pages et fichiers absents de l'hôte", true, async () => {
      // Without a name for its build, the shell alone tells: the page equals it, and no newer worker was found.
      await stopWorkers();
      await openBuildPage();
      check(await buildFile('file.txt') === 'worker copy', "Une page égale à celle que garde un worker sans nom de version n'a pas ses fichiers.");

      await underWorker('5&every=1&build=probe%20build%20A');
      await openBuildPage();
      check(await deployBuild('B') === 'B', "L'hôte de la sonde n'a pas déployé sa version B.");
      let files = await buildFiles();
      check(files === 'worker copy, worker copy, host hashed B', `Une page de la version A ouverte pendant le déploiement de B n'a pas gardé ses fichiers (${files}).`);
      await stopWorkers();
      files = await buildFiles();
      check(files === 'worker copy, worker copy, host hashed B', `Après l'arrêt du worker, une page de la version A n'a pas gardé ses fichiers (${files}).`);
    });
    step("rechargement automatique : avec everyNavigation, une page ouverte garde les fichiers de sa version (nom fixe et nom haché) après le déploiement d'une autre et l'arrêt du worker");
    await withExpectedErrors(/404/, "pages et fichiers absents de l'hôte", true, async () => {
      // A page opened now is of build B: the host's files, one of them from the HTTP cache the second time. The hashed
      // file of A, gone from the host, is found in a cache that holds it as immutable.
      await evaluate("caches.open('probe-files').then(cache => cache.put('/__probe/build/file.A.txt', new Response('kept hashed A', { headers: { 'Cache-Control': 'public, max-age=31536000, immutable' } }))).then(() => true)");
      await openBuildPage();
      let files = await buildFiles();
      check(files === 'host B, kept hashed A, host hashed B', `Une page ouverte après le déploiement de B n'a pas les fichiers de B (${files}).`);
      await stopWorkers();
      files = await buildFiles();
      check(files === 'host B, kept hashed A, host hashed B', `Après l'arrêt du worker, une page de la version B n'a pas gardé ses fichiers (${files}).`);
      // Build C has another index.html, by its manifest, while the host still gives the page of A: a deployment under way.
      check(await deployBuild('C') === 'C', "L'hôte de la sonde n'a pas déployé sa version C.");
      await openBuildPage();
      files = await buildFile('file.txt');
      check(files === 'worker copy', `Une page encore de la version A, donnée pendant un déploiement, n'a pas les fichiers de A (${files}).`);
      await measure();
    });
    await deployBuild('A');
    await clearProbeCaches();
    step("rechargement automatique : avec everyNavigation, une page ouverte après un déploiement, aux mêmes octets que la précédente, prend les fichiers de la nouvelle version, après l'arrêt du worker aussi, et une page de l'ancienne donnée pendant un déploiement garde les anciens");

    // A worker that does not import the helper never answers: the probe's worker in its silent form (served as such
    // by the probe host) takes control. The answering worker's ten seconds were spent by the navigation above.
    await session.reloadShowcase(siteUrl);
    check(await registerWorker(`${token}-3&silent=1`), "Le worker muet de la sonde n'a pas été inscrit.");
    await waitFor('la page contrôlée par le worker muet', "navigator.serviceWorker.controller?.scriptURL.includes('silent=1') === true");
    await pressablePage('9.9.7');
    await heldPress('le bouton, worker muet', 3_000);
    step("rechargement automatique : le bouton du bandeau, sous un service worker qui ne répond pas, attend la borne d'une seconde puis demande à quitter la page (retenue par la sonde pour la mesure)");

    // A worker that cannot be asked (test double: the controller's postMessage replaced on the page by one that throws, as
    // a message the browser cannot send would): the question fails at once, is logged at the debug level, and the page
    // still asks to leave, without waiting for the bound (held off and measured as before). The double goes with the page.
    await pressablePage('9.9.8');
    check(await evaluate("Object.defineProperty(navigator.serviceWorker.controller, 'postMessage', { configurable: true, value: () => { throw new DOMException('test double: message not sent', 'DataCloneError'); } }); true"), "Le double de postMessage n'a pas été posé.");
    const pressedAt = Date.now();
    const notAsked = await debugLinesDuring('[lyra-new-version] worker not asked:', () => heldPress('le bouton, worker qui ne peut être interrogé', 3_000));
    check(notAsked === 1, `L'échec de la question au worker n'a pas été journalisé au niveau debug (${notAsked} ligne(s)).`);
    check(Date.now() - pressedAt < 5_000, 'La page a attendu avant de partir malgré la question échouée.');
    step("rechargement automatique : le bouton du bandeau, sous un worker qui ne peut être interrogé (double de postMessage qui lève), journalise l'échec au niveau debug et demande quand même à quitter la page (retenue par la sonde pour la mesure)");

    // The press for real, on a fresh page under the silent worker (the held page's button stays busy until it goes):
    // the drawing holds the automatic reload, and the page reloads after the bound.
    await pressablePage('9.9.9');
    await clickOn('#auto-reload-demo .lyra-new-version__reload');
    await waitFor('la page quittée par le bouton', "window.__lyraAutoReloadMark !== 'kept'", 20_000);
    await waitFor('la vitrine rechargée par le bouton', "typeof Blazor === 'object' && performance.getEntriesByType('navigation')[0]?.type === 'reload' && navigator.serviceWorker.controller !== null", 20_000);
    step("rechargement automatique : le bouton du bandeau, sous un service worker qui ne répond pas, recharge la page après la borne d'une seconde");
    check(await unregisterWorkers(), "Le worker de la sonde n'a pas été désinscrit.");

    // The loop: the reload brings the showcase back, still on 2.0.0, while the version file stays ahead. The reloaded
    // page finds the newer version again and shows the banner, but goes no further on its own.
    await session.reloadShowcase(siteUrl);
    await openPage();
    servesTheApplication = true;
    await measure();
    await deploy('9.9.4', false);
    await waitForReload('la nouvelle version trouvée sur une page sans saisie');
    await waitFor('la vitrine rechargée sur sa page, avec le bandeau', "location.pathname === '/components/new-version' && typeof Blazor !== 'undefined' && document.querySelector('#auto-reload-demo.lyra-new-version .lyra-new-version__reload') !== null", 30_000);
    // A page that loops reloads again as soon as it finds the version: within these seconds.
    await pause(3_000);
    check(reloads === 1, `La page rechargée encore sur 2.0.0 s'est rechargée seule de nouveau (${reloads} rechargements) : boucle.`);
    await evaluate("window.__lyraAutoReloadMark = 'kept'");
    await safeMoments();
    await pause(10_000);
    check(reloads === 1, `La page rechargée encore sur 2.0.0 s'est rechargée seule de nouveau (${reloads} rechargements) : boucle.`);
    check(await evaluate("window.__lyraAutoReloadMark === 'kept'"), 'La page rechargée a été remplacée de nouveau : boucle.');
    check(await evaluate(`sessionStorage.getItem('${AUTO_RELOAD_KEY}')`) === '9.9.4', "La version visée par le rechargement automatique n'est pas retenue dans la session de l'onglet.");
    step("rechargement automatique : une page rechargée qui tourne encore sur l'ancienne version, le fichier de version restant en avance, garde le bandeau et son bouton et ne se recharge plus seule (un seul rechargement automatique en plus de vingt secondes)");

    // An occasion that cannot reach .NET: the real module of the page, armed with a bridge double whose call rejects as
    // a reconnecting circuit's does. The rejection is logged at the debug level, no error reaches the console, and the
    // arming stays: the next occasion asks again.
    const asked = await evaluate(`(async () => {
      const module = await import(new URL('_content/LyraEuropa.Blazor/lyra-new-version.js', document.baseURI).href);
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

    // A browser that refuses the service worker registration to the page (test double: getRegistration replaced on the
    // page by one that rejects with a SecurityError, as when the site's data is blocked, then put back): the refusal is
    // logged at the debug level, the watch goes on without a worker, and the newer version is still told.
    let blockedTold = 0;
    const blocked = await debugLinesDuring('[lyra-new-version] no service worker registration:', async () => {
      blockedTold = await evaluate(`(async () => {
        const module = await import(new URL('_content/LyraEuropa.Blazor/lyra-new-version.js', document.baseURI).href);
        const container = navigator.serviceWorker;
        container.getRegistration = () => Promise.reject(new DOMException('test double: site data blocked', 'SecurityError'));
        let told = 0;
        try {
          await module.watch('probe-blocked', { invokeMethodAsync: () => { told++; return Promise.resolve(); } }, 'showcase-version.json', 'version', '0.0.1', 60000);
          await new Promise(resolve => setTimeout(resolve, 300));
        } finally {
          module.stop('probe-blocked');
          delete container.getRegistration;
        }
        return told;
      })()`);
    });
    check(blocked === 1, `Le refus de l'inscription du worker n'a pas été journalisé au niveau debug (${blocked} ligne(s)).`);
    check(blockedTold === 1, `La surveillance sans inscription n'a pas annoncé la nouvelle version (${blockedTold} appel(s)).`);
    check(await evaluate("typeof navigator.serviceWorker.getRegistration === 'function' && !Object.hasOwn(navigator.serviceWorker, 'getRegistration')"), "getRegistration n'a pas été rendu.");
    step("rechargement automatique : un navigateur qui refuse l'inscription du worker (double de getRegistration qui rejette) : refus journalisé au niveau debug, surveillance sans worker, nouvelle version annoncée");

    // A page that can no longer be told: the real module watches the version address with a bridge double whose call
    // rejects, as a page going away does. The newer version is read, the call rejected, and the watch stops reading.
    const gone = await evaluate(`(async () => {
      const module = await import(new URL('_content/LyraEuropa.Blazor/lyra-new-version.js', document.baseURI).href);
      let told = 0;
      await module.watch('probe-gone', { invokeMethodAsync: () => { told++; return Promise.reject(new Error('bridge double: page gone')); } }, 'showcase-version.json', 'version', '0.0.1', 60000);
      await new Promise(resolve => setTimeout(resolve, 100));
      module.stop('probe-gone');
      return told;
    })()`);
    check(gone === 1, `La surveillance avec un pont qui rejette n'a pas lu une fois la nouvelle version (${gone} appel(s)).`);
    step("rechargement automatique : une nouvelle version qui ne peut plus être annoncée à .NET (pont double dont l'appel est rejeté) arrête la surveillance sans erreur");

    // The release history's reads, called directly on the real module of the page (the showcase registers no release
    // notes, so no banner of it reads them): the text of an address from the network, and the version this browser ran
    // last, kept in localStorage and put back as it was afterwards.
    const history = await evaluate(`(async () => {
      const module = await import(new URL('_content/LyraEuropa.Blazor/lyra-new-version.js', document.baseURI).href);
      const kept = localStorage.getItem(module.SEEN_VERSION_KEY);
      localStorage.removeItem(module.SEEN_VERSION_KEY);
      try {
        const text = await module.readText('showcase-version.json');
        return { text, first: module.rememberVersion('2.0.0'), second: module.rememberVersion('2.1.0'), stored: localStorage.getItem(module.SEEN_VERSION_KEY) };
      } finally {
        if (kept === null) localStorage.removeItem(module.SEEN_VERSION_KEY); else localStorage.setItem(module.SEEN_VERSION_KEY, kept);
      }
    })()`);
    check(typeof history.text === 'string' && history.text.includes('version'), `Le texte lu sur le réseau n'est pas celui de l'adresse (${history.text}).`);
    check(history.first === null && history.second === '2.0.0' && history.stored === '2.1.0', `La version retenue n'est pas la bonne (${JSON.stringify(history)}).`);
    step("rechargement automatique : la lecture d'un texte sur le réseau et la version retenue par le navigateur (appels directs du module réel)");
  } finally {
    deployed = null;
    servesTheApplication = false;
    failingRead = false;
    holdDocument = false;
    await clearProbeCaches().catch(error => console.warn(`Nettoyage : caches de la sonde non vidés : ${error.message}`));
    await unregisterWorkers().catch(error => console.warn(`Nettoyage : worker non désinscrit : ${error.message}`));
    await send('Fetch.disable').catch(error => console.warn(`Nettoyage : Fetch.disable refusé : ${error.message}`));
    stop();
    await evaluate(`sessionStorage.removeItem('${AUTO_RELOAD_KEY}')`).catch(error => console.warn(`Nettoyage : session non vidée : ${error.message}`));
    await session.reloadShowcase(siteUrl);
  }
}
