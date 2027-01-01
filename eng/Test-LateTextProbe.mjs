// The text typed in an editor just before the page leaves it, removes it, locks it or saves, with real keys in a real
// browser, under Blazor Server and WebAssembly (LateTextPage of the Interactive Auto sample): which record it ends in and
// how many times the page is given it, by editor and by the way the page bound it. A navigation always keeps it. Once the
// editor is gone, a text the package cannot prove to belong to the record it was typed in is dropped with one warning, and
// never written in the record shown next. Under Server, a relay between the browser and the application also delays what
// passes, so that a text leaves the page before it learns of the next record, and cuts the connection for real: what is
// typed meanwhile reaches the record once the connection is back. A reader who types on while the page shows the same record
// in another object (the answer to a save, a copy of an immutable record, a structure) loses nothing, at a reader's pace over a
// slow connection too, nor when the server corrected the text: the letters stay, and the caret between the same ones.
import { readFile } from 'node:fs/promises';
import { connect, createServer } from 'node:net';
import { join, normalize, sep } from 'node:path';
import { check, openShowcaseSession, readOptions } from './ShowcaseCdp.mjs';

const options = readOptions();
const [endpoint, siteUrl, serverLog] = ['--endpoint', '--url', '--server-log'].map(name => options.get(name));
// Optional: the min/vs folder of a real Monaco, in place of the stand-in below.
const monacoFolder = options.get('--monaco');
if (!endpoint || !siteUrl || !serverLog) {
  throw new Error('Usage: node Test-LateTextProbe.mjs --endpoint <cdp url> --url <sample root url> --server-log <file> [--monaco <min/vs folder>]');
}

const editors = ['visual', 'source', 'code', 'diff', 'mail'];
const bindings = ['page', 'current', 'captured'];
// The keys still wait in the script of the editor only for 150 ms (250 ms in the visual face): a slower round trip proves
// nothing, and the scenario is played again.
const stillWaiting = 110;
const dropped = /The text typed just before the (?:editor was removed|page changed the value) was dropped/g;
const failed = /The host failed to take the text typed just before the editor was removed/g;

// What LyraCodeEditor and LyraDiffViewer use of Monaco, on a text area: the package does not ship Monaco, and it does
// not run under the strict policy of this host. As in Monaco, a text given to the model sends the caret back to its start.
const monacoStandIn = `(() => {
  const lineFeed = String.fromCharCode(10);
  const model = text => {
    const listeners = new Set();
    const self = {
      text, listeners, area: null,
      getValue: () => self.area?.value ?? self.text,
      setValue: value => {
        self.text = value;
        if (self.area) { self.area.value = value; self.area.setSelectionRange(0, 0); }
        listeners.forEach(listener => listener());
      },
      pushEditOperations: (before, [{ range, text }]) => {
        const at = (lineNumber, column) => self.getOffsetAt({ lineNumber, column });
        const written = self.getValue();
        self.setValue(written.slice(0, at(range.startLineNumber, range.startColumn)) + text + written.slice(at(range.endLineNumber, range.endColumn)));
      },
      getEOL: () => lineFeed,
      getOffsetAt: ({ lineNumber, column }) => self.getValue().split(lineFeed).slice(0, lineNumber - 1).reduce((offset, line) => offset + line.length + 1, column - 1),
      getPositionAt: offset => {
        const lines = self.getValue().slice(0, offset).split(lineFeed);
        return { lineNumber: lines.length, column: lines.at(-1).length + 1 };
      },
      getLanguageId: () => 'plaintext', dispose: () => listeners.clear()
    };
    return self;
  };
  const editors = [];
  const diffs = [];
  const editorOn = (host, own, readOnly) => {
    const area = document.createElement('textarea');
    area.setAttribute('aria-label', 'editor');
    area.value = own.getValue();
    area.readOnly = readOnly;
    own.area = area;
    host.append(area);
    area.addEventListener('input', () => own.listeners.forEach(listener => listener()));
    const listen = listeners => listener => { listeners.add(listener); return { dispose: () => listeners.delete(listener) }; };
    const self = {
      getModel: () => own, getValue: own.getValue, getPosition: () => null, pushUndoStop: () => {},
      getSelection: () => {
        const [start, end] = [own.getPositionAt(area.selectionStart), own.getPositionAt(area.selectionEnd)];
        return { selectionStartLineNumber: start.lineNumber, selectionStartColumn: start.column, positionLineNumber: end.lineNumber, positionColumn: end.column };
      },
      setSelection: next => area.setSelectionRange(
        own.getOffsetAt({ lineNumber: next.selectionStartLineNumber, column: next.selectionStartColumn }),
        own.getOffsetAt({ lineNumber: next.positionLineNumber, column: next.positionColumn })),
      onDidChangeModelContent: listen(own.listeners), onDidChangeCursorPosition: () => ({ dispose() {} }),
      onDidBlurEditorText: listener => { area.addEventListener('blur', listener); return { dispose: () => area.removeEventListener('blur', listener) }; },
      updateOptions: change => { if ('readOnly' in change) area.readOnly = change.readOnly; },
      focus: () => area.focus(), caretAtTheEnd: () => area.setSelectionRange(area.value.length, area.value.length),
      dispose: () => { editors.splice(editors.indexOf(self), 1); area.remove(); }
    };
    editors.push(self);
    return self;
  };
  window.monaco = {
    languages: { registerLinkProvider: () => {} },
    editor: {
      defineTheme: () => {}, setTheme: () => {}, setModelLanguage: () => {}, createModel: model,
      getEditors: () => editors, getDiffEditors: () => diffs,
      create: (host, options) => editorOn(host, model(options.value), options.readOnly),
      createDiffEditor: (host, options) => {
        let models = null;
        let modified = null;
        const self = {
          setModel: value => { models = value; modified = editorOn(host, value.modified, options.readOnly); },
          getModel: () => models, getModifiedEditor: () => modified, updateOptions: change => modified.updateOptions(change),
          dispose: () => { diffs.splice(diffs.indexOf(self), 1); modified.dispose(); }
        };
        diffs.push(self);
        return self;
      }
    }
  };
})();`;

const caret = {
  visual: `(() => { const surface = document.querySelector('.lyra-html-editor__surface'); surface.focus(); getSelection().selectAllChildren(surface.lastElementChild ?? surface); getSelection().collapseToEnd(); })()`,
  source: `(() => { const area = document.querySelector('.lyra-html-editor__source'); area.focus(); area.setSelectionRange(area.value.indexOf('</p>'), area.value.indexOf('</p>')); })()`
};
caret.mail = caret.visual;
const inMonaco = editor => `(() => { const editor = ${editor}; editor.focus(); editor.caretAtTheEnd ? editor.caretAtTheEnd() : editor.setPosition(editor.getModel().getFullModelRange().getEndPosition()); })()`;
const codeEditor = 'monaco.editor.getEditors()[0]';
// Monaco keeps the diff editors it disposed in its list, without a model.
const diffEditor = 'monaco.editor.getDiffEditors().map(diff => diff.getModifiedEditor()).find(editor => editor?.getModel())';
caret.code = inMonaco(codeEditor);
caret.diff = inMonaco(diffEditor);

const ready = {
  visual: `document.querySelector('.lyra-html-editor__surface[contenteditable="true"]') !== null`,
  source: `document.querySelector('.lyra-html-editor__source') !== null`,
  code: 'Boolean(window.monaco?.editor.getEditors?.().length === 1 && monaco.editor.getEditors()[0].getModel())',
  diff: `Boolean(window.monaco?.editor.getDiffEditors && ${diffEditor})`
};
ready.mail = ready.visual;

const content = {
  visual: `document.querySelector('.lyra-html-editor__surface').textContent`,
  source: `document.querySelector('.lyra-html-editor__source').value`,
  code: `${codeEditor}.getValue()`,
  diff: `${diffEditor}.getValue()`
};
content.mail = content.visual;

const session = await openShowcaseSession(endpoint, 'late-text');
const { send, on, enable, evaluate, pause, waitFor, key, finish } = session;
const browserLog = [];
on('Runtime.consoleAPICalled', ({ args }) => browserLog.push(args.map(argument => argument.value ?? '').join(' ')));
await enable();
await send('Page.addScriptToEvaluateOnNewDocument', {
  source: `document.addEventListener('input', event => { if (event.target.id !== 'act') window.__lastKey = performance.now(); }, true);
    window.__blazorDisplay = [];
    document.addEventListener('securitypolicyviolation', event => {
      if (/\\/_framework\\/blazor[^/]*\\.js/.test(event.sourceFile)) window.__blazorDisplay.push(\`\${event.violatedDirective} \${event.blockedURI}\`);
    });`
});
if (monacoFolder) {
  const types = { js: 'text/javascript', css: 'text/css', ttf: 'font/ttf' };
  await send('Page.setBypassCSP', { enabled: true });
  await send('Fetch.enable', { patterns: [{ urlPattern: '*/lib/monaco-editor/min/vs/*' }] });
  on('Fetch.requestPaused', async ({ requestId, request }) => {
    const path = normalize(join(monacoFolder, new URL(request.url).pathname.split('/min/vs/')[1]));
    try {
      check(path.startsWith(normalize(monacoFolder) + sep), `Hors du dossier Monaco : ${path}`);
      const body = (await readFile(path)).toString('base64');
      await send('Fetch.fulfillRequest', { requestId, responseCode: 200, body, responseHeaders: [{ name: 'Content-Type', value: types[path.split('.').pop()] ?? 'application/octet-stream' }] });
    } catch (error) {
      console.error(`Monaco : ${error.message}`);
      await send('Fetch.fulfillRequest', { requestId, responseCode: 404 });
    }
  });
} else {
  await send('Page.addScriptToEvaluateOnNewDocument', { source: monacoStandIn });
}

let run = 0;
const failures = [];
let scenarios = 0;

async function logged(host) {
  const text = host === 'server' ? await readFile(serverLog, 'utf8') : browserLog.join('\n');
  return { warnings: text.match(dropped)?.length ?? 0, errors: text.match(failed)?.length ?? 0 };
}

// Without the new line a corrected text ends with, which the visual face does not keep.
const words = text => text.replace(/<[^>]*>/g, '').trim();
const output = async id => words(await evaluate(`document.getElementById('${id}').textContent`));
const dispatch = value => `(() => { const field = document.getElementById('act'); field.value = '${value}'; field.dispatchEvent(new Event('input', { bubbles: true })); })()`;
const shown = (editor, binding, id) => `document.getElementById('shown')?.textContent === ${JSON.stringify(`${run}/${editor}/${binding}/${id}`)}`;

async function visit(editor, binding, id, path) {
  await evaluate(`Blazor.navigateTo(${JSON.stringify(path)})`);
  await waitFor(`la page ${path}`, shown(editor, binding, id));
}

async function open(host, editor, binding, { query = '', opensOnTheFirst = false } = {}) {
  run++;
  const address = id => `/late-text/${host}/${editor}/${binding}/${id}?run=${run}${query}`;
  if (opensOnTheFirst) await visit(editor, binding, 1, address(1));
  await visit(editor, binding, 2, address(2));
  await waitFor(`l'éditeur ${editor}`, ready[editor]);
  // The source face is ready once its script listens to it, which nothing shows.
  await pause(150);
  await evaluate(caret[editor]);
}

async function typeLastKeys() {
  for (const letter of 'abc') {
    await key(letter, `Key${letter.toUpperCase()}`, letter.toUpperCase().charCodeAt(0), 0, letter);
  }
}

// Waits for what is expected, then a little more: nothing may come after it.
async function verdictOf(label, before, host, { screen, ...expected }) {
  const read = async () => {
    const log = await logged(host);
    return {
      first: await output('text-1'), second: await output('text-2'), saved: await output('saved'), writes: await output('writes'),
      repeats: await output('repeats'), warnings: log.warnings - before.warnings, errors: log.errors - before.errors
    };
  };
  // Null for what a scenario does not tell in advance.
  const wanted = { first: 'one', second: 'twoabc', saved: '', writes: '1', repeats: '0', warnings: 0, errors: 0, ...expected };
  const right = found => Object.entries(wanted).every(([name, value]) => value === null || found[name] === value);
  let found = await read();
  for (const until = Date.now() + 3_000; Date.now() < until && !right(found); found = await read()) await pause(50);
  await pause(300);
  found = await read();
  // The page still answers, whatever its callback did.
  const beats = Number(await output('beats'));
  await evaluate(dispatch('beat'));
  const alive = await waitFor('la page répond', `document.getElementById('beats').textContent === '${beats + 1}'`, 5_000).then(() => true, () => false);
  // What an editor kept for the next record shows of it.
  const displayed = screen ? words(await evaluate(screen.from)) : null;
  const verdict = right(found) && alive && (!screen || displayed === screen.text) ? 'ok' : 'FAUX';
  scenarios++;
  console.log(`${verdict.padEnd(5)}${label} 1: ${found.first.padEnd(7)}2: ${found.second.padEnd(7)}reçu: ${found.writes}${found.repeats === '0' ? '' : `  répété: ${found.repeats}`}  enregistré: ${(found.saved || '-').padEnd(7)}avertissements: ${found.warnings}  erreurs: ${found.errors}${screen ? `  affiché: ${displayed}` : ''}${alive ? '' : '  PAGE MORTE'}`);
  if (verdict !== 'ok') failures.push(label.replace(/\s+/g, ' ').trim());
  return alive;
}

const labelOf = (host, editor, binding, name) => `${host.padEnd(12)}${editor.padEnd(8)}${binding.padEnd(10)}${name.padEnd(36)}`;

// Plays one scenario: `act` runs in the page at once after the keys, or `press` sends real keys.
async function play(host, editor, binding, name, { act = '', press = null, slow = false, expected = {}, ...page }) {
  for (let attempt = 1; ; attempt++) {
    await open(host, editor, binding, page);
    const before = await logged(host);
    relay.slow(slow ? 300 : 0);
    await typeLastKeys();
    if (press) await press();
    const { waited, typed } = JSON.parse(await evaluate(`(() => {
      const facts = { waited: performance.now() - window.__lastKey, typed: ${content[editor]} };
      ${act};
      return JSON.stringify(facts);
    })()`));
    check(typed.includes('twoabc'), `${host}/${editor} : les touches n'ont pas été reçues (« ${typed} »).`);
    if (waited > stillWaiting) {
      check(attempt < 8, `${host}/${editor}/${binding} ${name} : le navigateur répond trop lentement (${Math.round(waited)} ms).`);
      continue;
    }

    // Everything the slow network carries has arrived before the next message goes fast, and before the verdict.
    if (slow) await pause(1_500);
    relay.slow(0);
    if (await verdictOf(labelOf(host, editor, binding, name), before, host, expected)) return;
    // A page whose circuit ended answers nothing more: the next scenario needs a new one.
    await start(host, slow ? relay.origin : siteUrl);
    return;
  }
}

// Types on, without the pause that sends the text, while the page shows its record again: once after `answer` ms, as the
// server answers the Ctrl+S given after two letters, or at each letter by `act`. Everything typed is on the screen and in
// the record. Through a slow network, the pause comes after two letters: the next ones are typed before .NET answers them.
// `slow` and `pace` are the milliseconds each way and between two letters. The server `corrects` the text it saves: the letters
// typed since stay, without the correction; when the reader `rests` until it is shown, the next letters go on after it.
async function typeOn(host, editor, binding, name, { answer = 0, act = '', empty = false, slow = 0, pace = 50, corrects = false, rests = false }) {
  await open(host, editor, binding, { query: `&kept=true&empty=${empty}${answer ? `&answer=${answer}&corrects=${corrects}` : ''}` });
  const before = await logged(host);
  relay.slow(slow);
  let typed = empty ? '' : 'two';
  let saved = '';
  let until = 0;
  for (const letter of 'abcdefghijklmnopqrt') {
    if (typed.endsWith('b')) {
      if (answer) {
        await key('s', 'KeyS', 83, 2);
        saved = typed;
      } else if (slow) {
        await pause(300);
      }
      if (rests) {
        typed = typed.replace('two', 'Two');
        await waitFor('la correction affichée', `(${content[editor]}).includes('Twoab')`);
      }

      until = Date.now() + 2 * slow + answer + 150;
    }
    if (until && typed.length > 6 && Date.now() > until) break;
    await key(letter, `Key${letter.toUpperCase()}`, letter.toUpperCase().charCodeAt(0), 0, letter);
    typed += letter;
    if (act) await evaluate(act);
    await pause(typed.endsWith('b') ? 0 : pace);
  }

  if (slow) await pause(4 * slow + 300);
  relay.slow(0);
  const alive = await verdictOf(labelOf(host, editor, binding, name), before, host, { second: typed, saved, writes: null, screen: { from: content[editor], text: typed } });
  if (!alive) await start(host, slow ? relay.origin : siteUrl);
}

// Ctrl+Z in the record shown next by the same editor does not bring the text of the former one.
async function undoInTheNext(host, editor, binding) {
  await open(host, editor, binding, { query: '&kept=true' });
  const before = await logged(host);
  await typeLastKeys();
  await waitFor('le texte reçu', `document.getElementById('writes').textContent === '1'`);
  await evaluate(dispatch('next'));
  await waitFor('la fiche suivante', `(${content[editor]}).replace(/<[^>]*>/g, '') === 'one'`);
  await evaluate(caret[editor]);
  for (const type of ['rawKeyDown', 'keyUp']) {
    await send('Input.dispatchKeyEvent', { type, key: 'z', code: 'KeyZ', windowsVirtualKeyCode: 90, modifiers: 2, commands: type === 'keyUp' ? [] : ['undo'] });
  }
  await pause(400);
  await verdictOf(labelOf(host, editor, binding, 'autre fiche, même éditeur, Ctrl+Z'), before, host, { screen: { from: content[editor], text: 'one' } });
}

async function start(host, origin) {
  await send('Page.navigate', { url: `${origin}/late-text/${host}/visual/page/1?run=0` });
  await waitFor(`l'hôte ${host}`, "document.getElementById('shown')?.textContent === '0/visual/page/1' && typeof Blazor?.navigateTo === 'function'", 60_000);
}

const relay = await openRelay(siteUrl);
for (const host of ['server', 'webassembly']) {
  await start(host, siteUrl);
  for (const editor of editors) {
    const lost = { second: 'two', writes: '0', warnings: 1 };
    for (const binding of bindings) {
      await play(host, editor, binding, 'retour du navigateur', { opensOnTheFirst: true, act: 'history.back()' });
      await play(host, editor, binding, 'NavigateTo par le code', { act: dispatch('navigate') });
      await play(host, editor, binding, 'autre fiche par le code (@key)', { act: dispatch('next'), expected: binding === 'captured' ? {} : lost });
    }

    // Two records of the same text; the next one shown without an editor.
    await play(host, editor, 'page', 'autre fiche, même texte', { act: dispatch('next'), query: '&same=true', expected: { ...lost, first: 'two' } });
    await play(host, editor, 'page', 'autre fiche, sans éditeur', { act: dispatch('next'), query: '&same=true&reading=true', expected: { ...lost, first: 'two' } });
    // The same editor for the next record.
    for (const binding of bindings) {
      await play(host, editor, binding, 'autre fiche, même éditeur', { act: dispatch('next'), query: '&kept=true', expected: { ...lost, screen: { from: content[editor], text: 'one' } } });
    }

    // Without a key, the same text means the same record: what is typed goes on to it. The page tells two such records apart by @key.
    for (const binding of bindings) {
      await play(host, editor, binding, 'autre fiche, même éditeur et texte', { act: dispatch('next'), query: '&kept=true&same=true', expected: { first: 'twoabc', second: 'two', screen: { from: content[editor], text: 'twoabc' } } });
      for (const answer of [80, 200]) await typeOn(host, editor, binding, `Ctrl+S répondu en ${answer} ms, frappe`, { answer });
      await typeOn(host, editor, binding, 'Ctrl+S corrigé, frappe', { answer: 80, corrects: true });
      await typeOn(host, editor, binding, 'Ctrl+S corrigé, puis frappe', { answer: 80, corrects: true, rests: true });
    }

    for (const empty of [true, false]) {
      await typeOn(host, editor, 'struct', `page rendue pendant la frappe${empty ? ', vide' : ''}`, { act: dispatch('beat'), empty });
      await typeOn(host, editor, 'immutable', `fiche copiée pendant la frappe${empty ? ', vide' : ''}`, { act: dispatch('stamp'), empty });
    }

    for (const binding of ['current', 'captured']) await undoInTheNext(host, editor, binding);

    // The same record in a new editor: only the page knows that it is the same one, unless it asked for the text first.
    await play(host, editor, 'captured', '@key changée, même fiche', { act: dispatch('mount-again'), expected: lost });
    for (const binding of ['page', 'captured']) {
      await play(host, editor, binding, 'CommitDomAsync puis @key changée', { act: dispatch('commit-mount-again') });
      await play(host, editor, binding, 'lecture seule', { act: dispatch('read-only') });
      await play(host, editor, binding, 'désactivé', { act: dispatch('disable') });
      await play(host, editor, binding, 'Ctrl+S', { press: () => key('s', 'KeyS', 83, 2), expected: { saved: 'twoabc' } });
    }

    await play(host, editor, 'captured', 'retiré', { act: dispatch('remove') });
    await play(host, editor, 'captured', 'verrouillé puis retiré', { act: dispatch('lock-remove') });
    await play(host, editor, 'throws', 'retiré, la page lève une exception', { act: dispatch('remove'), expected: { second: 'two', writes: '0', errors: 1 } });
  }

  // What the page of this host violated, before the next one starts a new record.
  await session.cspClean(`sous ${host}`);
}

// A relay between the browser and the application. `silent` loses what passes without a word, as a network that went
// away; `cut` closes the connections and refuses new ones.
async function openRelay(target) {
  const { hostname, port } = new URL(target);
  const sockets = new Set();
  let state = 'open';
  let delay = 0;
  const server = createServer(client => {
    if (state !== 'open') {
      client.destroy();
      return;
    }

    const upstream = connect(Number(port), hostname);
    for (const [from, to] of [[client, upstream], [upstream, client]]) {
      sockets.add(from);
      // In order, whatever the delay becomes meanwhile.
      let last = Promise.resolve();
      from.on('data', data => {
        const due = Date.now() + delay;
        last = last.then(async () => {
          const wait = due - Date.now();
          if (wait > 0) await new Promise(resolve => setTimeout(resolve, wait));
          if (state === 'open') to.write(data);
        });
      });
      from.on('close', () => { sockets.delete(from); to.destroy(); });
      // A socket the relay or the browser closed under the other end: its close event follows, and ends both.
      from.on('error', error => { if (state === 'open' && error.code !== 'ECONNRESET') console.error(`Relais : ${error.message}`); });
    }
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  return {
    origin: `http://127.0.0.1:${server.address().port}`,
    slow: milliseconds => { delay = milliseconds; },
    silent: () => { state = 'silent'; },
    cut: () => { state = 'cut'; sockets.forEach(socket => socket.destroy()); },
    restore: () => { state = 'open'; },
    close: () => { sockets.forEach(socket => socket.destroy()); server.close(); }
  };
}

const connectionLost = "document.getElementById('components-reconnect-modal')?.shadowRoot?.querySelector('.components-reconnect-visible')";
await start('server', relay.origin);
// The text leaves the page after the page asked for the next record and before it shows it: only .NET can tell.
for (const editor of editors) {
  const lost = { second: 'two', writes: '0', warnings: 1 };
  for (const binding of bindings) {
    for (const kept of [true, false]) {
      await play('server', editor, binding, `réseau lent, ${kept ? 'même éditeur' : 'autre éditeur (@key)'}`, {
        act: `${dispatch('next')}`, slow: true, query: `&kept=${kept}`,
        expected: kept ? { ...lost, screen: { from: content[editor], text: 'one' } } : binding === 'captured' ? {} : lost
      });
    }
  }
}

for (const editor of editors) {
  for (const binding of ['page', 'current']) await typeOn('server', editor, binding, 'réseau lent, frappe continue', { slow: 300 });
  // At the pace of most readers, each letter goes up alone: several are on their way when the answer comes.
  for (const slow of [300, 1_000]) {
    for (const corrects of [false, true]) {
      await typeOn('server', editor, 'current', `${slow} ms, 200 ms par lettre, Ctrl+S${corrects ? ' corrigé' : ''}`, { slow, pace: 200, answer: 80, corrects });
    }
  }
}

const errorsBeforeTheCuts = session.consoleErrors.length;
for (const editor of editors) {
  for (const noticed of [true, false]) {
    await open('server', editor, 'page');
    const before = await logged('server');
    if (noticed) {
      relay.cut();
      await waitFor('la coupure affichée', `Boolean(${connectionLost})`);
      await typeLastKeys();
    } else {
      relay.silent();
      await typeLastKeys();
    }

    // The pause of the typing goes by: a text sent now is lost.
    await pause(600);
    check((await evaluate(content[editor])).includes('twoabc'), `${editor} : les touches n'ont pas été reçues pendant la coupure.`);
    relay.cut();
    await waitFor('la coupure affichée', `Boolean(${connectionLost})`);
    relay.restore();
    await waitFor('la reconnexion', `!${connectionLost}`, 30_000);
    await verdictOf(labelOf('server', editor, 'page', noticed ? 'tapé pendant la coupure affichée' : 'tapé avant que la coupure se voie'), before, 'server', {});
  }
}

// The browser reports the connections refused during the cuts, Blazor its attempts, and the style of its display (below).
await pause(500);
const errors = session.consoleErrors.splice(errorsBeforeTheCuts);
session.consoleErrors.push(...errors.filter(error => !/WebSocket|\/_blazor|Connection disconnected|Failed to (?:fetch|complete negotiation|start the connection)|Applying inline style.*\/_framework\/blazor[^/]*\.js/s.test(error)));

// The style the default reconnection display of Blazor writes in the page is refused by the strict policy of this host: it
// is the only violation admitted, and only from the script of Blazor.
const [violations, ofBlazor] = JSON.parse(await evaluate('JSON.stringify([window.__lyraCsp, window.__blazorDisplay])'));
check(violations.join() === ofBlazor.join() && ofBlazor.every(violation => violation === 'style-src-elem inline'),
  `Violations CSP pendant les coupures : ${violations.join(' | ')} (de Blazor : ${ofBlazor.join(' | ')})`);
await evaluate('window.__lyraCsp = []');

// Under WebAssembly, the failure the page provokes is logged in the console of the browser.
session.consoleErrors.splice(0, Infinity, ...session.consoleErrors.filter(error => !error.match(failed)));
await finish();
// Only now: the page left without its relay would report one more cut.
relay.close();
check(failures.length === 0, `Texte tardif : ${failures.length} scénarios faux sur ${scenarios} : ${failures.join(' ; ')}.`);
console.log(`Texte tardif validé : ${scenarios} scénarios au clavier réel sous Server et WebAssembly, réseau lent et coupures de connexion compris.`);
