// The video tile (OmniMediaTile, PLAN-002 lot 2), driven in a real Chromium under the strict CSP on its showcase page, at
// 1440 and at 375 px. Two tiles show the same demonstration stream (an animated canvas of 640 x 480 captured by
// captureStream, framed in yellow so the edges of the picture can be seen), the first in a 16:9 tile, the second in a square one.
// Checked, each time with the real video and real pointer input:
// - the video plays (currentTime advances, videoWidth is 640) in both tiles;
// - the drawing overlay lies exactly on the picture the video shows, within 1 px: in Contain the picture without its bands, in
//   Cover the whole picture, overflowing the tile (the expected rectangle is computed here from the video element's own box and
//   the video size, independently of the script), and the pixels agree: on a screenshot the yellow frame of the picture is
//   just inside the edge of the overlay and the dark band just outside it;
// - a stroke drawn with the mouse on the first tile appears on the second (pixels on its canvas, at the same relative
//   place), in Contain and in Cover; an eraser path on the first removes it from the second; a stroke drawn on the second
//   appears on the first; the page is the transport, as the component transports nothing;
// - the PNG export has the native size of the video, contains video pixels and stroke pixels at the right place;
// - full screen (the tile follows the browser: button label, overlay replaced on the new box) when the browser grants it;
// - the no-stream state (initials on a disc, no overlay size) and its return;
// - at 1440 px, the pop-out window: the same MediaStream object, muted, titled, playing; closed with the stream and by the
//   button; closed by the user and followed by the tile; closed by a Blazor navigation that removes the tile, and by
//   leaving the page.

import { probeOptions, screenPixels } from '../ShowcaseCdp.mjs';

export async function mediaTileSteps(session, results) {
  const { evaluate, waitFor, check, clickOn, pause, mouse, send } = session;
  const step = session.stepRecorder(results);
  const { endpoint, siteUrl } = probeOptions('Test-ShowcaseScriptsProbe.mjs');

  const tiles = ['media-tile-a', 'media-tile-b'];
  const surface = tile => `#${tile} canvas.omni-ink-canvas__surface`;
  const viewport = width => send('Emulation.setDeviceMetricsOverride', { width, height: 900, deviceScaleFactor: 1, mobile: false });
  const toggle = label => clickOn(`[role=switch][aria-label="${label}"]`);
  const bringIntoView = tile => evaluate(`document.getElementById(${JSON.stringify(tile)}).scrollIntoView({ block: 'center' })`);

  const geometry = tile => evaluate(`(() => {
    const root = document.getElementById(${JSON.stringify(tile)});
    const video = root.querySelector('video');
    const picture = root.querySelector('[data-omni-media-picture]');
    const rect = element => { const box = element.getBoundingClientRect(); return { left: box.left, top: box.top, width: box.width, height: box.height }; };
    return JSON.stringify({ video: rect(video), picture: picture ? rect(picture) : null, mediaWidth: video.videoWidth, mediaHeight: video.videoHeight, time: video.currentTime, ready: video.readyState, paused: video.paused, fit: root.dataset.omniMediaFit, hasStream: video.srcObject !== null });
  })()`).then(JSON.parse);

  // What the picture is, from the video element's box and the size of the video: the object-fit arithmetic, written again here.
  const expected = geo => {
    const horizontal = geo.video.width / geo.mediaWidth;
    const vertical = geo.video.height / geo.mediaHeight;
    const scale = geo.fit === 'cover' ? Math.max(horizontal, vertical) : Math.min(horizontal, vertical);
    const width = geo.mediaWidth * scale;
    const height = geo.mediaHeight * scale;
    return { left: geo.video.left + (geo.video.width - width) / 2, top: geo.video.top + (geo.video.height - height) / 2, width, height };
  };
  const within = (actual, wanted, tolerance) => ['left', 'top', 'width', 'height'].every(name => Math.abs(actual[name] - wanted[name]) <= tolerance);
  const describe = rect => JSON.stringify(Object.fromEntries(Object.entries(rect).map(([name, value]) => [name, Math.round(value * 100) / 100])));

  // The overlay must be the picture: the same rectangle, to the pixel.
  const checkOverlay = async (tile, fit) => {
    await waitFor(`l'incrustation de ${tile} placée`, `(() => { const picture = document.querySelector('#${tile} [data-omni-media-picture]'); return picture !== null && picture.getBoundingClientRect().width > 0; })()`);
    await pause(200);
    const geo = await geometry(tile);
    check(geo.fit === fit, `${tile} est en ${geo.fit}, pas en ${fit}.`);
    const wanted = expected(geo);
    check(within(geo.picture, wanted, 1), `${tile} : l'incrustation ${describe(geo.picture)} n'est pas l'image ${describe(wanted)} (${fit}).`);
    return { geo, wanted };
  };

  const isYellow = ([r, g, b]) => r > 200 && g > 170 && b < 90;
  const isBand = ([r, g, b]) => r < 40 && g < 40 && b < 50;

  // The frame of the picture is yellow and the bands beside it are dark: two pixels, 2 px inside and 4 px outside an edge.
  const checkEdge = async (tile, edge) => {
    await bringIntoView(tile);
    await pause(200);
    const geo = await geometry(tile);
    const box = geo.picture;
    const middleX = box.left + box.width / 2;
    const middleY = box.top + box.height / 2;
    const points = edge === 'left'
      ? [[box.left + 2, middleY], [box.left - 4, middleY]]
      : [[middleX, box.top + 2], [middleX, box.top - 4]];
    const [inside, outside] = await screenPixels(send, evaluate, points);
    check(isYellow(inside), `${tile} : le cadre jaune de l'image n'est pas 2 px à l'intérieur du bord ${edge} de l'incrustation (pixel ${inside}).`);
    // In Cover the picture overflows the tile on one axis only; the edge on the other axis is the tile's own, so only the bands of Contain are tested outside.
    if (geo.fit === 'contain') check(isBand(outside), `${tile} : le bord ${edge} de l'incrustation n'est pas collé à la bande sombre (pixel ${outside} 4 px dehors ; image ${describe(box)}, vidéo ${describe(geo.video)}).`);
  };

  const opaque = tile => evaluate(`(() => {
    const canvas = document.querySelector(${JSON.stringify(surface(tile))});
    const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
    let count = 0; let left = canvas.width; let right = -1; let top = canvas.height; let bottom = -1;
    for (let index = 3; index < data.length; index += 4) {
      if (data[index] > 0) {
        const pixel = (index - 3) / 4;
        const x = pixel % canvas.width; const y = Math.floor(pixel / canvas.width);
        count++; left = Math.min(left, x); right = Math.max(right, x); top = Math.min(top, y); bottom = Math.max(bottom, y);
      }
    }
    return JSON.stringify({ count, width: canvas.width, height: canvas.height, left: left / canvas.width, right: (right + 1) / canvas.width, top: top / canvas.height, bottom: (bottom + 1) / canvas.height });
  })()`).then(JSON.parse);
  const counts = tile => evaluate(`Number.parseInt(document.getElementById('media-tile-count-${tile}').textContent.replace(/^\\D+/, ''), 10)`);

  // A path across the overlay of a tile, in fractions of the picture, with the real mouse.
  const drag = async (tile, fractions) => {
    await bringIntoView(tile);
    await pause(150);
    const { picture } = await geometry(tile);
    const points = fractions.map(([x, y]) => ({ x: picture.left + picture.width * x, y: picture.top + picture.height * y }));
    // The actions bar (zoom, pop-out, full screen) lies over the top of the picture and takes the pointer there, as it
    // should: a path that starts under it presses a button instead of drawing. Every point must reach the drawing surface.
    const covered = JSON.parse(await evaluate(`JSON.stringify(${JSON.stringify(points)}.map(point => document.elementFromPoint(point.x, point.y)).map(element => element?.matches(${JSON.stringify(surface(tile))}) ? null : (element?.className?.baseVal ?? element?.className ?? 'rien')))`));
    check(covered.every(name => name === null), `${tile} : le tracé ${JSON.stringify(fractions)} passe sur un autre élément que la surface de dessin (${JSON.stringify(covered)}).`);
    await mouse('mouseMoved', points[0], { button: 'none' });
    await mouse('mousePressed', points[0]);
    for (const point of points.slice(1)) {
      await mouse('mouseMoved', point, { button: 'left', buttons: 1 });
      await pause(25);
    }
    await mouse('mouseReleased', points.at(-1));
  };
  const near = (actual, wanted, tolerance) => Math.abs(actual - wanted) <= tolerance;
  const sameShape = (first, second) => ['left', 'right', 'top', 'bottom'].every(name => near(first[name], second[name], 0.03));
  const toolbarButton = (tile, label) => `#${tile} .omni-media-tile__toolbar button[aria-label="${label}"]`;

  for (const width of [1440, 375]) {
    const at = `${width} px`;
    await viewport(width);
    await session.visit('/components/media-stage', '#media-stage-demo');
    await session.visit('/components/media-tile', '#media-tile-a video');

    // 1. The demo stream plays in both tiles, through a real srcObject.
    for (const tile of tiles) {
      await waitFor(`la vidéo de ${tile}`, `(() => { const video = document.querySelector('#${tile} video'); return video && video.videoWidth === 640 && video.readyState >= 2 && video.currentTime > 0; })()`);
    }
    const before = await geometry(tiles[0]);
    await pause(700);
    const after = await geometry(tiles[0]);
    const other = await geometry(tiles[1]);
    check(after.time > before.time + 0.3 && !after.paused, `La vidéo de la première tuile ne joue pas : ${before.time} puis ${after.time}.`);
    check(after.mediaWidth === 640 && after.mediaHeight === 480 && other.mediaWidth === 640 && other.time > 0.3, `Tailles ou temps de la vidéo inattendus : ${JSON.stringify({ after, other })}.`);
    check(await evaluate("document.querySelector('#media-tile-a video').muted === true"), 'La vidéo n\'est pas muette par défaut.');
    step(`${at} : la vidéo joue dans les deux tuiles (currentTime ${before.time.toFixed(2)} puis ${after.time.toFixed(2)}, ${after.mediaWidth} par ${after.mediaHeight})`);

    // 2. Contain: the overlay is the picture without its bands, and the pixels agree.
    const contained = await checkOverlay('media-tile-a', 'contain');
    const containedSquare = await checkOverlay('media-tile-b', 'contain');
    check(contained.geo.picture.width < contained.geo.video.width - 10 && contained.geo.picture.height <= contained.geo.video.height + 1, `Tuile 16:9 : l'image 4:3 n'est pas plus étroite que la tuile (${describe(contained.geo.picture)} dans ${describe(contained.geo.video)}).`);
    check(containedSquare.geo.picture.height < containedSquare.geo.video.height - 10, 'Tuile carrée : l\'image 4:3 n\'a pas de bandes en haut et en bas.');
    await checkEdge('media-tile-a', 'left');
    await checkEdge('media-tile-b', 'top');
    step(`${at} : Contain, incrustation ${describe(contained.geo.picture)} pour l'image ${describe(contained.wanted)} (16:9), ${describe(containedSquare.geo.picture)} (carrée), bandes exclues, pixels du cadre jaune collés aux bords`);

    // 3. A stroke drawn on the first tile appears on the second, at the same relative place.
    check((await opaque('media-tile-a')).count === 0 && (await opaque('media-tile-b')).count === 0, 'Un canevas commence non vide.');
    await drag('media-tile-a', [[0.2, 0.3], [0.35, 0.45], [0.5, 0.6], [0.65, 0.45], [0.8, 0.3]]);
    await waitFor('le trait sur la seconde tuile', `(() => { const canvas = document.querySelector(${JSON.stringify(surface('media-tile-b'))}); const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data; let count = 0; for (let index = 3; index < data.length; index += 4) if (data[index] > 0) count++; return count > 50; })()`);
    const drawn = await opaque('media-tile-a');
    const copied = await opaque('media-tile-b');
    check(drawn.count > 50 && sameShape(drawn, copied), `Le trait de la première tuile n'est pas au même endroit relatif sur la seconde : ${JSON.stringify({ drawn, copied })}.`);
    check((await counts('a')) === 1 && (await counts('b')) === 1, 'Les compteurs de traits ne valent pas un partout.');
    step(`${at} : un trait à la souris sur la première tuile apparaît sur la seconde (${copied.count} pixels), même boîte relative à 3 % près`);

    // 4. Cover: the overlay is the whole picture, overflowing; the stroke stays where it was; the pixels agree.
    await toggle('Fill the tile');
    await waitFor('les tuiles en Cover', "document.getElementById('media-tile-a').dataset.omniMediaFit === 'cover'");
    const covered = await checkOverlay('media-tile-a', 'cover');
    const coveredSquare = await checkOverlay('media-tile-b', 'cover');
    check(covered.geo.picture.height > covered.geo.video.height + 10 && Math.abs(covered.geo.picture.width - covered.geo.video.width) <= 1, `Cover 16:9 : l'image ne remplit pas la largeur en débordant en hauteur (${describe(covered.geo.picture)} dans ${describe(covered.geo.video)}).`);
    check(coveredSquare.geo.picture.width > coveredSquare.geo.video.width + 10 && Math.abs(coveredSquare.geo.picture.height - coveredSquare.geo.video.height) <= 1, 'Cover carré : l\'image ne remplit pas la hauteur en débordant en largeur.');
    await checkEdge('media-tile-a', 'left');
    check(sameShape(await opaque('media-tile-a'), drawn) && sameShape(await opaque('media-tile-b'), copied), 'Le trait a bougé quand l\'ajustement est passé en Cover.');
    // A stroke in the visible middle of both tiles in Cover, propagated as well.
    await drag('media-tile-a', [[0.3, 0.45], [0.5, 0.5], [0.7, 0.55]]);
    await waitFor('le second trait en Cover', "Number.parseInt(document.getElementById('media-tile-count-b').textContent.replace(/^\\D+/, ''), 10) === 2");
    check((await counts('a')) === 2, 'Le second trait en Cover n\'est pas compté sur la première tuile.');
    step(`${at} : Cover, incrustation ${describe(covered.geo.picture)} pour l'image entière débordant de la tuile ${describe(covered.geo.video)}, trait gardé et nouveau trait propagé`);

    // 5. The eraser on the first tile removes the strokes from the second.
    await toggle('Fill the tile');
    await waitFor('les tuiles en Contain', "document.getElementById('media-tile-a').dataset.omniMediaFit === 'contain'");
    await checkOverlay('media-tile-a', 'contain');
    await bringIntoView('media-tile-a');
    await clickOn(toolbarButton('media-tile-a', 'Eraser'));
    await waitFor('la gomme pressée', `document.querySelector('${toolbarButton('media-tile-a', 'Eraser')}').getAttribute('aria-pressed') === 'true'`);
    // The V of the first stroke is crossed at its lowest point; the second stroke (a nearly flat line at mid-height) at 0.5.
    // The path starts at 0.35, below the actions bar that covers the top middle of the picture since the zoom buttons.
    await drag('media-tile-a', [[0.5, 0.35], [0.5, 0.45], [0.5, 0.75]]);
    await waitFor('les traits effacés des deux tuiles', "document.getElementById('media-tile-count-a').textContent.includes(' 0 ') && document.getElementById('media-tile-count-b').textContent.includes(' 0 ')");
    check((await opaque('media-tile-a')).count === 0 && (await opaque('media-tile-b')).count === 0, 'Un canevas garde des pixels après la gomme.');
    await clickOn(toolbarButton('media-tile-a', 'Pen'));
    await waitFor('le crayon rendu', `document.querySelector('${toolbarButton('media-tile-a', 'Pen')}').getAttribute('aria-pressed') === 'true'`);
    step(`${at} : la gomme passée sur la première tuile retire les traits de la seconde (aucun pixel, compteurs à zéro)`);

    // 6. And the other way: a stroke drawn on the second appears on the first.
    await drag('media-tile-b', [[0.15, 0.7], [0.5, 0.8], [0.85, 0.7]]);
    await waitFor('le trait de la seconde sur la première', "document.getElementById('media-tile-count-a').textContent.includes(' 1 ')");
    const fromSecond = await opaque('media-tile-b');
    const onFirst = await opaque('media-tile-a');
    check(onFirst.count > 50 && sameShape(fromSecond, onFirst), `Le trait de la seconde tuile n'est pas au même endroit relatif sur la première : ${JSON.stringify({ fromSecond, onFirst })}.`);
    await clickOn(toolbarButton('media-tile-b', 'Clear drawing'));
    await waitFor('le dessin effacé par la barre', "document.getElementById('media-tile-count-a').textContent.includes(' 0 ')");
    step(`${at} : un trait de la seconde tuile apparaît sur la première, Effacer de la barre le retire des deux`);

    // 7. The export: the frame at its native size with the strokes over it, at the right place.
    await drag('media-tile-a', [[0.1, 0.5], [0.5, 0.5], [0.9, 0.5]]);
    await waitFor('le trait à exporter', "document.getElementById('media-tile-count-a').textContent.includes(' 1 ')");
    await clickOn('#media-tile-export');
    await waitFor("l'image exportée", "document.querySelector('#media-tile-export-image')?.src?.startsWith('data:image/png;base64,') === true");
    const exported = await evaluate(`(async () => {
      const image = document.getElementById('media-tile-export-image');
      await image.decode();
      const canvas = document.createElement('canvas');
      canvas.width = image.naturalWidth;
      canvas.height = image.naturalHeight;
      const context = canvas.getContext('2d');
      context.drawImage(image, 0, 0);
      const data = context.getImageData(0, 0, canvas.width, canvas.height).data;
      let stroke = 0; let video = 0; let transparent = 0; let top = canvas.height; let bottom = -1; let left = canvas.width; let right = -1;
      for (let index = 0; index < data.length; index += 4) {
        const pixel = index / 4; const x = pixel % canvas.width; const y = Math.floor(pixel / canvas.width);
        if (data[index + 3] < 255) transparent++;
        if (data[index] > 240 && data[index + 1] > 40 && data[index + 1] < 80 && data[index + 2] > 30 && data[index + 2] < 70) { stroke++; top = Math.min(top, y); bottom = Math.max(bottom, y); left = Math.min(left, x); right = Math.max(right, x); } else video++;
      }
      const frame = [...context.getImageData(2, canvas.height / 2, 1, 1).data];
      return JSON.stringify({ width: canvas.width, height: canvas.height, stroke, video, transparent, top, bottom, left, right, frame });
    })()`).then(JSON.parse);
    check(exported.width === 640 && exported.height === 480, `Image exportée de ${exported.width} par ${exported.height}, pas la taille native 640 par 480.`);
    check(exported.transparent === 0 && exported.video > exported.width * exported.height * 0.9, `L'image exportée n'est pas l'image vidéo : ${JSON.stringify(exported)}.`);
    check(isYellow(exported.frame), `Le cadre jaune de la vidéo manque dans l'image exportée : ${exported.frame}.`);
    check(exported.stroke > 300 && near(exported.top, 240, 4) && near(exported.bottom, 240, 4) && near(exported.left, 64, 5) && near(exported.right, 576, 5), `Le trait n'est pas à sa place dans l'image exportée : ${JSON.stringify(exported)}.`);
    step(`${at} : export PNG de ${exported.width} par ${exported.height} (taille native), ${exported.video} pixels de vidéo et ${exported.stroke} de trait, le trait à mi-hauteur entre x ${exported.left} et ${exported.right}`);
    await bringIntoView('media-tile-a');
    await pause(300);
    await clickOn(toolbarButton('media-tile-a', 'Clear drawing'));
    await waitFor('le dessin vidé', "document.getElementById('media-tile-count-a').textContent.includes(' 0 ')");

    // 8. Full screen, when the browser grants it: the tile follows it, the overlay is placed on the new box.
    await clickOn('#media-tile-a .omni-media-tile__fullscreen');
    await waitFor('la tuile en plein écran', "document.fullscreenElement?.id === 'media-tile-a'", 5_000);
    await waitFor('le bouton qui propose de quitter', "document.querySelector('#media-tile-a .omni-media-tile__fullscreen').getAttribute('aria-label') === 'Exit full screen'");
    await pause(300);
    const full = await checkOverlay('media-tile-a', 'contain');
    check(full.geo.video.width >= width - 1 && full.geo.video.height > full.geo.video.width * 0.4, `La vidéo n'occupe pas l'écran en plein écran : ${describe(full.geo.video)}.`);
    await evaluate('document.exitFullscreen()');
    await waitFor('la sortie du plein écran suivie', "document.fullscreenElement === null && document.querySelector('#media-tile-a .omni-media-tile__fullscreen').getAttribute('aria-label') === 'Full screen'");
    await checkOverlay('media-tile-a', 'contain');
    step(`${at} : plein écran suivi (bouton « Exit full screen », vidéo ${describe(full.geo.video)}, incrustation replacée sur l'image), sortie suivie`);

    // 9. No stream: initials on a disc, no overlay, then the stream comes back.
    await toggle('Stream');
    await waitFor('les tuiles sans flux', "document.querySelectorAll('.omni-media-tile__avatar').length === 2");
    const initials = await evaluate("JSON.stringify([...document.querySelectorAll('.omni-media-tile__avatar')].map(element => element.textContent.trim()))").then(JSON.parse);
    check(initials[0] === 'AL' && initials[1] === 'GH', `Initiales ${initials} au lieu de AL (déduites du nom) et GH (données).`);
    check(await evaluate("(() => { const picture = document.querySelector('#media-tile-a [data-omni-media-picture]'); return picture.getBoundingClientRect().width === 0 && document.querySelector('#media-tile-a video').srcObject === null; })()"), 'Sans flux, l\'incrustation garde une taille ou la vidéo son flux.');
    await clickOn('#media-tile-export');
    await waitFor('le refus de l\'export', "document.getElementById('media-tile-message').textContent.includes('no Stream')");
    await toggle('Stream');
    await waitFor('la vidéo revenue', "(() => { const video = document.querySelector('#media-tile-a video'); return video.srcObject !== null && video.videoWidth === 640 && video.currentTime > 0; })()");
    await checkOverlay('media-tile-a', 'contain');
    step(`${at} : sans flux, les initiales AL et GH sur un disque, incrustation sans taille, export refusé, puis le flux revient et l'incrustation avec`);

    // 10. The pop-out window (once, at the desktop width): the button of the first tile opens a window of its own showing
    // the same MediaStream object, muted, titled with the name; the stream turned off closes it, and the button reopens and
    // closes it. The handle the module receives from window.open is kept by a wrapper the probe puts around window.open
    // (it only records the returned window), so the window is read from the page, same origin.
    if (width === 1440) {
      const popOut = '#media-tile-a .omni-media-tile__popout';
      const state = () => evaluate("document.getElementById('media-tile-popout-state').textContent.trim()");
      await evaluate(`(() => {
        if (!window.__probeOpen) {
          window.__probeOpen = window.open;
          window.open = (...values) => { const opened = window.__probeOpen.call(window, ...values); window.__probePopup = opened; return opened; };
        }
        window.__probePopup = null;
      })()`);
      const popupRead = () => evaluate(`(() => {
        const popup = window.__probePopup;
        if (!popup || popup.closed) return JSON.stringify({ open: false });
        const video = popup.document.querySelector('video');
        const tileVideo = document.querySelector('#media-tile-a video');
        return JSON.stringify({ open: true, title: popup.document.title, lang: popup.document.documentElement.lang, same: video !== null && video.srcObject !== null && video.srcObject === tileVideo.srcObject, muted: video?.muted, width: video?.videoWidth, time: video?.currentTime, label: video?.getAttribute('aria-label'), fit: video?.style.getPropertyValue('object-fit'), size: [popup.innerWidth, popup.innerHeight] });
      })()`).then(JSON.parse);

      check(await evaluate(`document.querySelector('${popOut}').getAttribute('aria-label') === 'Open in a new window'`), 'Le bouton de fenêtre séparée n\'a pas le libellé « Open in a new window ».');
      await clickOn(popOut);
      await waitFor('la fenêtre séparée ouverte', "window.__probePopup !== null && window.__probePopup.closed === false && document.getElementById('media-tile-popout-state').textContent.includes('open')");
      await waitFor('la vidéo de la fenêtre séparée', "(() => { const video = window.__probePopup.document.querySelector('video'); return video !== null && video.videoWidth === 640 && video.currentTime > 0; })()");
      const first = await popupRead();
      await pause(700);
      const second = await popupRead();
      check(first.open && first.same, `La fenêtre séparée ne montre pas le même MediaStream que la tuile : ${JSON.stringify(first)}.`);
      check(first.title === 'Ada Lovelace' && first.label === 'Ada Lovelace', `Titre de la fenêtre séparée inattendu : ${JSON.stringify(first)}.`);
      check(first.muted === true && first.width === 640 && first.fit === 'contain', `La vidéo de la fenêtre séparée n'est pas muette, à 640 px de large et en contain : ${JSON.stringify(first)}.`);
      check(second.time > first.time + 0.3, `La vidéo de la fenêtre séparée n'avance pas : ${first.time} puis ${second.time}.`);
      check(await evaluate(`document.querySelector('${popOut}').getAttribute('aria-label') === 'Close the window'`), 'Le bouton ne propose pas « Close the window » quand la fenêtre est ouverte.');
      step(`${at} : fenêtre séparée ouverte par le bouton (titre « ${first.title} », même MediaStream que la tuile, muette, ${first.width} px, currentTime ${first.time.toFixed(2)} puis ${second.time.toFixed(2)}, intérieur ${first.size.join(' par ')}), état « ${await state()} »`);

      await toggle('Stream');
      await waitFor('la fenêtre fermée avec le flux', "window.__probePopup.closed === true && document.getElementById('media-tile-popout-state').textContent.includes('closed')");
      check(await evaluate(`document.querySelector('${popOut}').disabled === true`), 'Sans flux, le bouton de fenêtre séparée reste actif.');
      await toggle('Stream');
      await waitFor('la vidéo revenue après la fenêtre', "(() => { const video = document.querySelector('#media-tile-a video'); return video.srcObject !== null && video.videoWidth === 640 && video.currentTime > 0; })()");
      step(`${at} : le flux coupé ferme la fenêtre séparée (état « ${await state()} »), le bouton est désactivé sans flux`);

      await evaluate('window.__probePopup = null');
      await clickOn(popOut);
      await waitFor('la fenêtre séparée rouverte', "window.__probePopup !== null && window.__probePopup.closed === false && document.getElementById('media-tile-popout-state').textContent.includes('open')");
      check((await popupRead()).same, 'La fenêtre rouverte ne montre pas le même MediaStream.');
      await clickOn(popOut);
      await waitFor('la fenêtre fermée par le bouton', "window.__probePopup.closed === true && document.getElementById('media-tile-popout-state').textContent.includes('closed')");
      step(`${at} : la fenêtre séparée rouverte puis fermée par le bouton (état « ${await state()} »)`);

      // The page targets of the browser that are blank windows (the pop-out window is one), read from the CDP endpoint:
      // the one handle that outlives the page which opened the window.
      const blankWindows = () => fetch(`${endpoint}/json/list`).then(response => response.json()).then(targets => targets.filter(target => target.type === 'page' && target.url === 'about:blank').length);
      const reopen = async label => {
        await evaluate('window.__probePopup = null');
        await clickOn(popOut);
        await waitFor(label, "window.__probePopup !== null && window.__probePopup.closed === false && document.getElementById('media-tile-popout-state').textContent.includes('open')");
      };

      // The user closes the window (the window itself goes, not the tile): the tile reports it closed and offers to open again.
      await reopen('la fenêtre séparée rouverte avant sa fermeture par l\'utilisateur');
      await evaluate('window.__probePopup.close()');
      await waitFor('la fenêtre fermée par l\'utilisateur, suivie par la tuile', "window.__probePopup.closed === true && document.getElementById('media-tile-popout-state').textContent.includes('closed')");
      check(await evaluate(`document.querySelector('${popOut}').getAttribute('aria-label') === 'Open in a new window'`), 'Après la fermeture par l\'utilisateur, le bouton ne propose pas de rouvrir la fenêtre.');
      step(`${at} : la fenêtre fermée par l'utilisateur est suivie par la tuile (état « ${await state()} », bouton « Open in a new window »)`);

      // A Blazor navigation removes the tile from the page: its window closes with it. The page itself stays (the wrapper too).
      const baseline = await blankWindows();
      await reopen('la fenêtre séparée ouverte avant la navigation');
      check(await blankWindows() === baseline + 1, `La fenêtre séparée ouverte n'est pas une page vierge de plus pour le navigateur (${baseline} avant).`);
      await session.visit('/components/media-stage', '#media-stage-demo');
      await waitFor('la fenêtre fermée par la navigation', 'window.__probePopup.closed === true');
      check(await blankWindows() === baseline, 'Une fenêtre vierge reste ouverte après la navigation qui retire la tuile.');
      await evaluate('window.open = window.__probeOpen; delete window.__probeOpen; delete window.__probePopup');
      step(`${at} : une navigation Blazor qui retire la tuile ferme sa fenêtre séparée`);

      // Leaving the page (a new document at the root): the window closes; the page that held its handle is gone, so the
      // browser's own list of windows is what is read.
      await session.visit('/components/media-tile', '#media-tile-a video');
      await waitFor('la vidéo revenue avant de quitter la page', "(() => { const video = document.querySelector('#media-tile-a video'); return video.srcObject !== null && video.videoWidth === 640 && video.currentTime > 0; })()");
      await clickOn(popOut);
      await waitFor('la fenêtre séparée ouverte avant de quitter la page', "document.getElementById('media-tile-popout-state').textContent.includes('open')");
      check(await blankWindows() === baseline + 1, 'La fenêtre séparée ouverte avant de quitter la page ne compte pas parmi les pages du navigateur.');
      await session.reloadShowcase(siteUrl);
      let left = await blankWindows();
      for (const deadline = Date.now() + 5_000; left !== baseline && Date.now() < deadline; left = await blankWindows()) {
        await pause(100);
      }
      check(left === baseline, `La fenêtre séparée reste ouverte après avoir quitté la page (${left} pages vierges, ${baseline} attendues).`);
      step(`${at} : quitter la page ferme la fenêtre séparée (${left} page vierge restante, comme avant son ouverture)`);
    }
  }
  // The next parts of the scripts probe expect the session's window, not the phone width of the last pass.
  await viewport(1280);
}
