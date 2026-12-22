// The tooltip of the version in LyraAppMenu (DeployedAt), driven in a real Chromium under the strict CSP, at a 1024 px window
// with the menu open against its right edge, in light then in dark mode. The showcase shows that tooltip only when its runtime
// settings carry a deployment moment: the probe answers appsettings.json itself (CDP Fetch) with one, and reloads.
// Checked with a real mouse over the version, then with the keyboard focus on it:
// - the tooltip is shown, in the top layer (:popover-open), so no scrolling ancestor can clip it: the panel of the menu
//   has overflow: auto and is narrower than the text, which cut its start off when the tooltip stayed in it;
// - its box reaches past the start of the panel and stays inside the window;
// - a real screenshot shows the tooltip's own background at a point left of the panel, inside its box (the part that was cut);
// - its text is the whole localized sentence.
// Then a real click on the version: the menu closes and the release notes published with the showcase
// (release-notes.json, read from the host) open in their dialog, their newest entry being the version shown.

import { probeOptions, screenPixels } from '../ShowcaseCdp.mjs';

const DEPLOYED_AT = '2026-11-29T16:12:00Z';

export async function appMenuVersionSteps(session, results) {
  const { send, on, evaluate, waitFor, check, clickOn, hover, pause, key, pickMode } = session;
  const step = session.stepRecorder(results);
  const { siteUrl } = probeOptions('Test-ShowcaseScriptsProbe.mjs');

  const settings = Buffer.from(JSON.stringify({ ApiBaseUrl: '', DeployedAt: DEPLOYED_AT })).toString('base64');
  const stop = on('Fetch.requestPaused', async params => {
    await send('Fetch.fulfillRequest', {
      requestId: params.requestId,
      responseCode: 200,
      responseHeaders: [{ name: 'Content-Type', value: 'application/json' }, { name: 'Cache-Control', value: 'no-store' }],
      body: settings
    }).catch(error => console.warn(`Fetch.fulfillRequest refusé (${params.request.url}) : ${error.message}`));
  });

  const rgb = text => text.match(/\d+/g).slice(0, 3).map(Number);
  const near = (a, b) => a.every((value, index) => Math.abs(value - b[index]) <= 6);

  // What the page shows of the tooltip once its fade has run.
  const tooltip = async () => {
    await pause(500);
    return evaluate(`(() => {
      const content = document.querySelector('.lyra-app-menu .lyra-tooltip__content');
      const panel = content.closest('.lyra-popover__panel');
      const style = getComputedStyle(content);
      const box = content.getBoundingClientRect();
      const frame = panel.getBoundingClientRect();
      return JSON.stringify({
        text: content.textContent.trim(),
        visible: style.visibility === 'visible' && Number(style.opacity) > 0.9,
        topLayer: content.matches(':popover-open'),
        background: style.backgroundColor,
        box: { left: box.left, top: box.top, right: box.right, bottom: box.bottom, width: box.width, height: box.height },
        panel: { left: frame.left, right: frame.right, overflow: getComputedStyle(panel).overflowX },
        window: innerWidth
      });
    })()`).then(JSON.parse);
  };

  const whole = async (mode, how) => {
    const shown = await tooltip();
    check(shown.visible, `${mode}, ${how} : l'infobulle de la version n'est pas affichée (${JSON.stringify(shown)}).`);
    check(shown.topLayer, `${mode}, ${how} : l'infobulle reste dans le panneau du menu (pas dans la couche supérieure), où elle est rognée (${JSON.stringify(shown)}).`);
    check(/2026/.test(shown.text) && shown.text.length > 12, `${mode}, ${how} : texte de l'infobulle inattendu « ${shown.text} ».`);
    check(shown.box.left >= 0 && shown.box.right <= shown.window, `${mode}, ${how} : l'infobulle sort de la fenêtre (${JSON.stringify(shown.box)}).`);
    check(shown.box.left < shown.panel.left - 4, `${mode}, ${how} : le cas visé n'est pas reproduit, l'infobulle ne dépasse pas le début du panneau (${JSON.stringify(shown)}).`);
    // Left of the panel, inside the tooltip's padding at mid-height: its own background, not the page under the menu.
    const [pixel] = await screenPixels(send, evaluate, [[shown.box.left + 2, shown.box.top + (shown.box.height / 2)]]);
    check(near(pixel, rgb(shown.background)), `${mode}, ${how} : à gauche du panneau, l'écran montre ${pixel} et non le fond de l'infobulle ${shown.background} : elle est rognée.`);
    return shown;
  };

  await send('Fetch.enable', { patterns: [{ urlPattern: '*appsettings.json*', requestStage: 'Request' }] });
  try {
    await send('Emulation.setDeviceMetricsOverride', { width: 1024, height: 768, deviceScaleFactor: 1, mobile: false });
    await session.reloadShowcase(siteUrl);
    for (const [position, mode] of [[1, 'clair'], [2, 'sombre']]) {
      await pickMode(position);
      await clickOn('.lyra-header .lyra-app-menu__trigger');
      await waitFor("la version et son infobulle dans le menu d'application", "document.querySelector('.lyra-app-menu .lyra-tooltip .lyra-app-menu__version') !== null");
      await pause(400);

      await hover('.lyra-app-menu .lyra-app-menu__version');
      const pointer = await whole(mode, 'au survol');

      // The keyboard reaches the same tooltip: the pointer is taken away first, the focus then shows it alone.
      await session.mouse('mouseMoved', { x: 200, y: 700 }, { button: 'none' });
      await pause(200);
      await evaluate("document.querySelector('.lyra-app-menu button.lyra-app-menu__release-notes').focus()");
      await whole(mode, 'au focus');

      await key('Escape', 'Escape', 27);
      await waitFor("le menu d'application refermé", "document.querySelector('.lyra-app-menu .lyra-app-menu__version') === null");
      step(`menu d'application à 1024 px en ${mode} : infobulle de la version entière dans la couche supérieure, au survol et au focus (« ${pointer.text} », de ${Math.round(pointer.box.left)} à ${Math.round(pointer.box.right)} px, panneau à partir de ${Math.round(pointer.panel.left)} px), son fond relevé à gauche du panneau`);
    }

    await clickOn('.lyra-header .lyra-app-menu__trigger');
    await waitFor('la version cliquable', "document.querySelector('.lyra-app-menu button.lyra-app-menu__release-notes') !== null");
    await pause(400);
    const version = await evaluate("document.querySelector('.lyra-app-menu button.lyra-app-menu__release-notes').textContent.trim()");
    await clickOn('.lyra-app-menu button.lyra-app-menu__release-notes');
    await waitFor("l'historique des versions", "document.querySelectorAll('.lyra-release-notes-dialog .lyra-release-notes__entry').length > 0");
    const published = await evaluate("fetch('/release-notes.json').then(response => response.json()).then(notes => JSON.stringify(notes.entries.map(entry => `${entry.version} : ${entry.title}`)))");
    const shown = await evaluate("JSON.stringify([...document.querySelectorAll('.lyra-release-notes-dialog .lyra-timeline__title')].map(title => title.textContent.trim()))");
    check(shown === published, `L'historique ouvert depuis la version n'est pas celui que la vitrine publie (${shown} au lieu de ${published}).`);
    check(version.endsWith(` ${JSON.parse(shown)[0].split(' ')[0]}`), `La plus récente entrée de l'historique n'est pas la version affichée (« ${version} », ${shown}).`);
    check(await evaluate("document.querySelector('.lyra-app-menu .lyra-app-menu__version') === null"), "Le menu est resté ouvert derrière l'historique.");
    step(`menu d'application : un clic sur la version (« ${version} ») ouvre l'historique publié avec la vitrine, ${JSON.parse(shown).length} versions, la plus récente étant celle affichée`);
  } finally {
    stop();
    await send('Fetch.disable').catch(error => console.warn(`Nettoyage : Fetch.disable refusé : ${error.message}`));
    // The release notes are left open, and a failed check leaves the menu open: Escape closes either (and does nothing
    // to a closed one), so the restoring
    // of the mode below does not end in an error of its own that would hide the check's message.
    await key('Escape', 'Escape', 27);
    await waitFor("le menu d'application refermé", "document.querySelector('.lyra-app-menu .lyra-app-menu__version') === null");
    await pickMode(1);
    await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
    await session.reloadShowcase(siteUrl);
  }
}
