// The sortable list (LyraSortableList, LyraDropZone), driven in a real Chromium under the strict CSP on the Collections
// page of the showcase, nine pictures in a grid and two drop zones. Checked, each time with real input:
// - a mouse drag carries a tile: while it is held the tile follows the pointer (a transform is computed) and the others
//   make room, and the release puts it where it was dropped;
// - the keyboard: Space picks the focused tile up, the arrows carry it, Space drops it, every step announced; Escape
//   puts a carried tile back;
// - a finger held on a tile carries it after the long press and drops it where it is lifted, while a quick swipe carries
//   nothing;
// - Control + click selects three tiles, and dragging one of them onto the Album zone takes the three out of the list;
// - no CSP violation and a clean console (checked by the session at the end).

const LIST = '#sortable-pictures';

export async function sortableSteps(session, results) {
  const { evaluate, waitFor, key, pause, check, send, on, mouse, pointOf, clickOn } = session;
  const step = session.stepRecorder(results);
  const order = () => evaluate(`[...document.querySelectorAll('${LIST} li')].map(item => item.textContent.trim())`);
  const tile = name => `${LIST} li[data-lyra-sortable-item="${name}"]`;
  const reset = async () => {
    await clickOn('#sortable-order ~ button');
    await waitFor('la liste remise', `document.querySelectorAll('${LIST} li').length === 9 && document.querySelector('${LIST} li').textContent.trim() === 'Sunrise'`);
  };

  await session.visit('/components/collections', `${LIST} li`);
  check((await order()).join(',') === 'Sunrise,Lake,Forest,Snow,Storm,Night,Rain,Wind,Fog', 'Ordre initial inattendu.');

  // 1. Mouse: Sunrise (0) dropped just past the middle of Forest (2).
  const from = await pointOf(tile(0));
  const target = await pointOf(tile(2));
  await mouse('mouseMoved', from, { button: 'none' });
  await mouse('mousePressed', from);
  for (let index = 1; index <= 8; index++) {
    await mouse('mouseMoved', { x: from.x + ((target.x + 20 - from.x) * index) / 8, y: from.y + ((target.y - from.y) * index) / 8 });
    await pause(40);
  }

  await waitFor('la tuile portée', `document.querySelector('${tile(0)}').classList.contains('lyra-sortable__item--lifted')`);
  check(await evaluate(`getComputedStyle(document.querySelector('${tile(0)}')).transform !== 'none'`), 'La tuile portée ne suit pas le pointeur.');
  await mouse('mouseReleased', { x: target.x + 20, y: target.y });
  await waitFor('Sunrise après Forest', `[...document.querySelectorAll('${LIST} li')].map(item => item.textContent.trim()).slice(0, 3).join(',') === 'Lake,Forest,Sunrise'`);
  step('souris : une tuile glissée tombe où elle est lâchée');

  // 2. Keyboard: focus Lake (1), Space, ArrowRight twice, Space; then Escape cancels a second carry.
  await reset();
  await evaluate(`document.querySelector('${tile(1)}').focus()`);
  await key(' ', 'Space', 32, 0, ' ');
  await waitFor("l'annonce de la saisie", `document.querySelector('${LIST} [role=status]').textContent.includes('Lake')`);
  await key('ArrowRight', 'ArrowRight', 39);
  await key('ArrowRight', 'ArrowRight', 39);
  await key(' ', 'Space', 32, 0, ' ');
  await waitFor('Lake en troisième place', `[...document.querySelectorAll('${LIST} li')].map(item => item.textContent.trim()).slice(0, 4).join(',') === 'Sunrise,Forest,Snow,Lake'`);
  check(await evaluate(`document.activeElement === document.querySelector('${tile(1)}')`), 'Le focus a quitté la tuile déposée.');
  await key(' ', 'Space', 32, 0, ' ');
  await key('ArrowLeft', 'ArrowLeft', 37);
  await key('Escape', 'Escape', 27);
  await waitFor("l'annulation annoncée", `document.querySelector('${LIST} [role=status]').textContent.trim().length > 0 && !document.querySelector('${LIST} .lyra-sortable__item--grabbed')`);
  check((await order()).slice(0, 4).join(',') === 'Sunrise,Forest,Snow,Lake', 'Échap n\'a pas remis la tuile en place.');
  step('clavier : saisie, flèches, dépôt et annulation');

  // 3. Finger: a quick swipe carries nothing; a long press on Fog (8) then a move drops it first.
  await reset();
  const swipe = await pointOf(tile(8));
  await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: swipe.x, y: swipe.y, id: 1 }] });
  await send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: swipe.x, y: swipe.y - 40, id: 1 }] });
  await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await pause(600);
  check((await order()).join(',') === 'Sunrise,Lake,Forest,Snow,Storm,Night,Rain,Wind,Fog', 'Un balayage a déplacé une tuile.');
  check(!(await evaluate(`document.querySelector('${LIST} .lyra-sortable__item--lifted') !== null`)), 'Un balayage a saisi une tuile.');
  // The swipe scrolls the page, with inertia, and may leave the tiles under the sticky header: once the page stands still,
  // the list is brought back to the middle of the view and the places are read again.
  await waitFor('la page immobile', "new Promise(resolve => { const first = scrollY; setTimeout(() => resolve(scrollY === first), 300); })");
  await evaluate(`document.querySelector('${LIST}').scrollIntoView({ block: 'center' })`);
  const fog = await pointOf(tile(8));
  const first = await pointOf(tile(0));
  await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: fog.x, y: fog.y, id: 2 }] });
  await pause(650);
  await waitFor('la tuile saisie au doigt', `document.querySelector('${tile(8)}').classList.contains('lyra-sortable__item--lifted')`);
  for (let index = 1; index <= 8; index++) {
    await send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: fog.x + ((first.x - 30 - fog.x) * index) / 8, y: fog.y + ((first.y - fog.y) * index) / 8, id: 2 }] });
    await pause(40);
  }

  await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await waitFor('Fog en tête', `document.querySelector('${LIST} li').textContent.trim() === 'Fog'`);
  step('doigt : un balayage défile, un appui long emporte la tuile');

  // 4. Selection: Control + click on Lake, Snow and Night, then drag Snow onto the Album zone.
  await reset();
  for (const index of [1, 3, 5]) {
    await clickOn(tile(index), { modifiers: 2 });
  }

  await waitFor('trois tuiles sélectionnées', `document.querySelectorAll('${LIST} li[aria-selected=true]').length === 3`);
  const snow = await pointOf(tile(3));
  const album = await pointOf('#sortable-album');
  await mouse('mouseMoved', snow, { button: 'none' });
  await mouse('mousePressed', snow);
  for (let index = 1; index <= 10; index++) {
    await mouse('mouseMoved', { x: snow.x + ((album.x - snow.x) * index) / 10, y: snow.y + ((album.y - snow.y) * index) / 10 });
    await pause(40);
  }

  await waitFor('la zone survolée', `document.querySelector('#sortable-album').hasAttribute('data-lyra-drop-over')`);
  check(await evaluate(`document.querySelector('${LIST} .lyra-sortable__count')?.textContent.trim() === '3'`), 'Le compteur du bloc ne dit pas 3.');
  await mouse('mouseReleased', album);
  await waitFor('trois images dans l\'album', `document.querySelector('#sortable-album').textContent.includes('3') && document.querySelectorAll('${LIST} li').length === 6`);
  check(!(await evaluate(`document.querySelector('#sortable-album').hasAttribute('data-lyra-drop-over')`)), 'La zone reste marquée après le dépôt.');
  step('sélection de trois tuiles déposées sur une zone');
  await reset();

  // 5. Arrows without a carried tile move the focus only: to the next tile, a row down in the grid, and nowhere past the
  // first tile (the arrow is then left to the page).
  const focusedIndex = () => evaluate(`document.activeElement?.getAttribute('data-lyra-sortable-item') ?? null`);
  await evaluate(`document.querySelector('${tile(0)}').focus()`);
  await key('ArrowRight', 'ArrowRight', 39);
  check((await focusedIndex()) === '1', `Flèche droite : le focus est sur ${await focusedIndex()}, pas sur la deuxième tuile.`);
  const below = await evaluate(`(() => {
    const items = [...document.querySelectorAll('${LIST} li')];
    const box = items[1].getBoundingClientRect();
    const under = items.find(item => { const other = item.getBoundingClientRect(); return Math.abs(other.left - box.left) < 2 && other.top > box.bottom - 1; });
    return under?.getAttribute('data-lyra-sortable-item') ?? null;
  })()`);
  check(below !== null, 'Aucune tuile sous la deuxième : la grille n\'a qu\'une ligne.');
  await key('ArrowDown', 'ArrowDown', 40);
  check((await focusedIndex()) === below, `Flèche bas : le focus est sur ${await focusedIndex()}, pas sur la tuile ${below} juste dessous.`);
  await key('ArrowUp', 'ArrowUp', 38);
  await key('ArrowLeft', 'ArrowLeft', 37);
  check((await focusedIndex()) === '0', `Flèches haut puis gauche : le focus est sur ${await focusedIndex()}, pas sur la première tuile.`);
  await key('ArrowLeft', 'ArrowLeft', 37);
  check((await focusedIndex()) === '0', 'Flèche gauche sur la première tuile : le focus est parti.');
  check((await order()).join(',') === 'Sunrise,Lake,Forest,Snow,Storm,Night,Rain,Wind,Fog', 'Les flèches sans tuile portée ont déplacé une tuile.');
  check(!(await evaluate(`document.querySelector('${LIST}').hasAttribute('data-lyra-sortable-carrying')`)), 'Les flèches sans tuile portée ont saisi une tuile.');
  step('clavier : sans tuile portée, les flèches déplacent le focus (suivante, ligne dessous, rien avant la première) sans rien bouger');

  // 6. While a tile is pressed, the right button opens no context menu over it; without a press it does. The window hears
  // the event after the list, so it reads whether the list refused it.
  await evaluate(`window.__lyraContextMenus = []; window.addEventListener('contextmenu', event => window.__lyraContextMenus.push(event.defaultPrevented))`);
  const storm = await pointOf(tile(4));
  await mouse('mouseMoved', storm, { button: 'none' });
  await mouse('mousePressed', storm, { button: 'right', buttons: 2 });
  await mouse('mouseReleased', storm, { button: 'right', buttons: 0 });
  await waitFor('le menu contextuel sans appui', 'window.__lyraContextMenus.length === 1');
  check((await evaluate('window.__lyraContextMenus[0]')) === false, 'Sans appui sur une tuile, le menu contextuel est refusé.');
  await mouse('mousePressed', storm);
  await mouse('mousePressed', storm, { button: 'right', buttons: 3 });
  await mouse('mouseReleased', storm, { button: 'right', buttons: 1 });
  await waitFor('le menu contextuel pendant l\'appui', 'window.__lyraContextMenus.length === 2');
  await mouse('mouseReleased', storm);
  check((await evaluate('window.__lyraContextMenus[1]')) === true, 'Pendant l\'appui sur une tuile, le menu contextuel n\'est pas refusé.');
  check((await order()).join(',') === 'Sunrise,Lake,Forest,Snow,Storm,Night,Rain,Wind,Fog', 'Le clic droit pendant l\'appui a déplacé une tuile.');
  step('menu contextuel : refusé pendant l\'appui sur une tuile, laissé au navigateur sans appui');
  await reset();

  // 7. Nothing inside a tile starts the browser's own drag. A control in a tile (here a link) is left to the browser by
  // the list, which neither presses nor carries the tile from it, so the browser starts dragging the link after its own
  // threshold, and the list refuses that drag. The gallery tiles hold no link, so one is put in the tile Rain for this
  // step and taken out after it; the drag itself is real mouse input, the browser's drags intercepted through CDP. (A
  // picture in a movable tile never gets that far in Chromium: the list carries the tile, and holds the pointer, a pixel
  // before the browser's threshold for an image.)
  await evaluate(`(() => {
    const link = document.createElement('a');
    link.id = 'sortable-probe-link';
    link.href = '#sortable-pictures';
    link.textContent = 'Open';
    document.querySelector('${tile(6)}').append(link);
    window.__lyraDragStarts = [];
    window.addEventListener('dragstart', event => window.__lyraDragStarts.push(event.defaultPrevented));
  })()`);
  const link = await pointOf('#sortable-probe-link');
  const dragged = await session.interceptedDrag({
    from: link,
    moveTo: index => ({ x: link.x + 8 * index, y: link.y + 4 * index }),
    moves: 10,
    movePause: 40,
    waitPause: 50
  }, async intercepted => {
    const lifted = await evaluate(`document.querySelector('${LIST} .lyra-sortable__item--lifted') !== null`);
    await mouse('mouseReleased', { x: link.x + 80, y: link.y + 40 });
    return { intercepted, lifted };
  });
  const starts = await evaluate('window.__lyraDragStarts');
  await evaluate("document.getElementById('sortable-probe-link')?.remove()");
  check(starts.length > 0, 'Le navigateur n\'a lancé aucun glisser depuis le lien : l\'étape ne prouve rien.');
  check(starts.every(prevented => prevented === true), `Un glisser du navigateur parti du lien n'est pas refusé : ${JSON.stringify(starts)}.`);
  check(dragged.intercepted === null, 'Le navigateur a emporté le lien malgré la liste.');
  check(!dragged.lifted, 'La liste a porté une tuile depuis un lien.');
  check((await order()).join(',') === 'Sunrise,Lake,Forest,Snow,Storm,Night,Rain,Wind,Fog', 'Le glisser parti du lien a déplacé une tuile.');
  step(`lien dans une tuile : le glisser du navigateur est refusé (${starts.length} dragstart, aucun glisser intercepté), aucune tuile portée`);
  await reset();
}
