// D16-23: the tooltips under a finger, driven with real CDP touch events (Input.dispatchTouchEvent) at 375 px.
// A finger has no hover: a tap on a chart band (OmniChart.SharedTooltip) opens its tip, which is still there a second
// later and goes with a tap elsewhere or a second tap on the same band; a tap on the trigger of an OmniTooltip shows its
// box and keeps it until a tap elsewhere. The mouse behaviour is the one the other parts drive.

export async function touchTooltipSteps(session, results) {
  const { send, evaluate, waitFor, pause, check, mouse } = session;
  const step = session.stepRecorder(results);
  const touch = (type, point) => send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x: point.x, y: point.y, id: 1 }] });
  const tap = async point => {
    await touch('touchStart', point);
    await pause(60);
    await touch('touchEnd', point);
  };
  const tip = "document.querySelector('.omni-title-tooltip.omni-title-tooltip--visible')?.textContent.trim() ?? null";

  await send('Emulation.setDeviceMetricsOverride', { width: 375, height: 812, deviceScaleFactor: 1, mobile: true });
  await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 1 });
  try {
    // 1. A chart with SharedTooltip: one band per day, its text in data-omni-tip.
    await session.visit('/components/line-charts', 'svg[aria-label="Daily audience over thirty days"] .omni-chart__hover-band');
    const bands = 'svg[aria-label="Daily audience over thirty days"] .omni-chart__hover-band';
    // The centre of the nth band, brought to the middle of the window (the chart scrolls sideways in its card) and read once still.
    const bandPoint = async index => {
      await evaluate(`document.querySelectorAll('${bands}')[${index}].scrollIntoView({ block: 'center', inline: 'center' })`);
      let last = null;
      for (let tries = 0; tries < 30; tries++) {
        await pause(100);
        const now = await evaluate(`(() => { const box = document.querySelectorAll('${bands}')[${index}].getBoundingClientRect(); return JSON.stringify({ x: Math.round(box.left + box.width / 2), y: Math.round(box.top + box.height / 2) }); })()`);
        if (now === last) break;
        last = now;
      }
      return JSON.parse(last);
    };
    const textOf = index => evaluate(`document.querySelectorAll('${bands}')[${index}].getAttribute('data-omni-tip')`);
    const first = await bandPoint(10);
    const onBand = await evaluate(`document.elementFromPoint(${first.x}, ${first.y}) === document.querySelectorAll('${bands}')[10]`);
    check(onBand, `la bande 10 n'est pas sous le doigt en ${JSON.stringify(first)}`);
    const firstText = await textOf(10);

    await tap(first);
    await waitFor('la bulle du jour touché', `${tip} === ${JSON.stringify(firstText)}`);
    await pause(1000);
    check(await evaluate(`${tip} === ${JSON.stringify(firstText)}`), 'la bulle touchée est fermée une seconde plus tard');
    const box = await evaluate("JSON.stringify(document.querySelector('.omni-title-tooltip--visible').getBoundingClientRect())").then(JSON.parse);
    check(box.left >= 0 && box.right <= 376 && box.top >= 0, `bulle hors de la fenêtre : ${JSON.stringify(box)}`);

    // Another day: the tip moves to it. The same day again: it closes.
    const second = await bandPoint(11);
    const secondText = await textOf(11);
    check(secondText !== firstText, 'deux jours voisins ont le même texte');
    await tap(second);
    await waitFor('la bulle du jour suivant', `${tip} === ${JSON.stringify(secondText)}`);
    await pause(400);
    await tap(second);
    await waitFor('la bulle fermée par un second toucher', `${tip} === null`);

    // A swipe that starts on a band scrolls the page and ends in pointercancel: no tip opens.
    await evaluate("window.__cancels = 0; document.addEventListener('pointercancel', () => { window.__cancels++; }, true)");
    const here = await bandPoint(11);
    await touch('touchStart', here);
    for (let moved = 1; moved <= 6; moved++) {
      await touch('touchMove', { x: here.x, y: here.y + (moved * 15) });
      await pause(30);
    }
    await touch('touchEnd', here);
    await pause(300);
    check(await evaluate('window.__cancels') >= 1, 'le balayage n\'a pas fini en pointercancel : le navigateur ne l\'a pas pris pour un défilement');
    check(await evaluate(`${tip} === null`), 'un balayage a ouvert une bulle');

    // Open again, then a tap elsewhere (the heading) closes it.
    await tap(await bandPoint(11));
    await waitFor('la bulle rouverte', `${tip} === ${JSON.stringify(secondText)}`);
    await evaluate("document.querySelector('main h1, h1').scrollIntoView({ block: 'center' })");
    await pause(300);
    await tap(await session.pointOf('main h1, h1'));
    await waitFor('la bulle fermée par un toucher ailleurs', `${tip} === null`);
    step('graphique à bulle commune au doigt (375 px) : un toucher ouvre la bulle du jour et elle y est encore une seconde plus tard, un autre jour la déplace, un second toucher ou un toucher ailleurs la ferme, un balayage (pointercancel) n\'en ouvre aucune');

    // 2. The tooltip of the package component: its trigger touched shows the box, which stays until a tap elsewhere.
    await session.visit('/components/tooltips', '.omni-tooltip__trigger');
    const trigger = '.omni-tooltip:not(.omni-tooltip--expandable) .omni-tooltip__trigger';
    const content = `${trigger.replace('.omni-tooltip__trigger', '.omni-tooltip__content')}`;
    const shown = `getComputedStyle(document.querySelector('${content}')).visibility === 'visible'`;
    await tap(await session.pointOf(trigger));
    await waitFor("l'infobulle du composant au toucher", shown);
    await pause(1000);
    check(await evaluate(shown), "l'infobulle du composant touchée est fermée une seconde plus tard");
    await tap(await session.pointOf('main h1, h1'));
    await waitFor("l'infobulle du composant fermée par un toucher ailleurs", `!(${shown})`);
    step("OmniTooltip au doigt : un toucher sur son déclencheur montre la boîte, encore là une seconde plus tard, fermée par un toucher ailleurs");
  } finally {
    await send('Emulation.setTouchEmulationEnabled', { enabled: false });
    await send('Emulation.setDeviceMetricsOverride', { width: 1280, height: 900, deviceScaleFactor: 1, mobile: false });
    await mouse('mouseMoved', { x: 5, y: 5 }, { button: 'none' });
  }
}
