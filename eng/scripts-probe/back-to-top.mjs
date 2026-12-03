// OmniBackToTop on its gallery page (omni-back-to-top.js), driven with real wheel and mouse input: the button
// stays hidden at the top, a wheel turn over the content scrolls the scrollable main area past the threshold and
// shows it, a real click brings that area back to its top and moves the focus to it.

export async function backToTopSteps(session, results) {
  const { evaluate, waitFor, check, mouse, clickOn, pause } = session;
  const step = session.stepRecorder(results);
  const frame = "document.getElementById('back-to-top-demo').closest('.omni-back-to-top')";
  const scroller = "document.querySelector('.omni-main--scrollable')";

  await session.visit('/components/back-to-top', '#back-to-top-demo');
  check(await evaluate(`${scroller} !== null && ${scroller}.scrollTop === 0`), 'La page du bouton de retour en haut ne s\'ouvre pas en haut de sa zone principale défilante.');
  check(await evaluate(`!${frame}.hasAttribute('data-shown')`), 'Le bouton de retour en haut est montré avant tout défilement.');

  const point = await session.pointOf('.omni-main--scrollable h3');
  for (let turn = 0; turn < 12 && !(await evaluate(`${frame}.hasAttribute('data-shown')`)); turn++) {
    await mouse('mouseWheel', point, { button: 'none', deltaX: 0, deltaY: 200 });
    await pause(150);
  }
  await waitFor('le bouton montré après le défilement', `${frame}.hasAttribute('data-shown')`);
  const scrolled = await evaluate(`${scroller}.scrollTop`);
  check(scrolled > 400, `Bouton montré avec la zone défilée de ${scrolled} px seulement (seuil 400 px).`);
  await pause(300);

  await clickOn('#back-to-top-demo');
  await waitFor('la zone principale revenue en haut', `${scroller}.scrollTop === 0`, 10_000);
  await waitFor('le focus au début du contenu', `document.activeElement === ${scroller}`);
  await waitFor('le bouton caché une fois revenu en haut', `!${frame}.hasAttribute('data-shown')`);
  step(`retour en haut : bouton caché en haut, montré après ${Math.round(scrolled)} px de défilement à la molette, un vrai clic ramène la zone principale en haut et y met le focus, bouton caché`);
}
