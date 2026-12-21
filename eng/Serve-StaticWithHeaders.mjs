import { createReadStream } from 'node:fs';
import { readFile, stat } from 'node:fs/promises';
import { createServer } from 'node:http';
import { extname, resolve, sep } from 'node:path';
import { readOptions } from './ShowcaseCdp.mjs';

const options = readOptions();

const root = resolve(options.get('--root') ?? '');
const port = Number(options.get('--port') ?? '5190');
if (!root || !Number.isInteger(port) || port < 1 || port > 65535) {
  throw new Error('Usage: node Serve-StaticWithHeaders.mjs --root <directory> --port <port>');
}

const headerText = await readFile(resolve(root, '_headers'), 'utf8');
const headerRules = [];
let currentRule;
for (const rawLine of headerText.split(/\r?\n/)) {
  const line = rawLine.trim();
  if (!line) continue;

  if (!/^\s/.test(rawLine)) {
    currentRule = { pattern: line, headers: {} };
    headerRules.push(currentRule);
    continue;
  }

  if (!currentRule) throw new Error(`Header without deployment path: ${line}`);
  const separator = line.indexOf(':');
  if (separator < 1) throw new Error(`Invalid deployment header: ${line}`);
  currentRule.headers[line.slice(0, separator).trim()] = line.slice(separator + 1).trim();
}

function matchesPattern(pathname, pattern) {
  const expression = `^${pattern
    .replace(/[.+?^${}()|[\]\\]/g, '\\$&')
    .replaceAll('*', '.*')}$`;
  return new RegExp(expression).test(pathname);
}

function headersFor(pathname) {
  return Object.assign(
    {},
    ...headerRules.filter(rule => matchesPattern(pathname, rule.pattern)).map(rule => rule.headers));
}

const contentTypes = new Map([
  ['.css', 'text/css; charset=utf-8'],
  ['.dat', 'application/octet-stream'],
  ['.dll', 'application/octet-stream'],
  ['.html', 'text/html; charset=utf-8'],
  ['.js', 'text/javascript; charset=utf-8'],
  ['.json', 'application/json; charset=utf-8'],
  ['.pdb', 'application/octet-stream'],
  // An SVG served as octet-stream is not drawn: an image of the showcase stayed broken under the probes.
  ['.svg', 'image/svg+xml'],
  ['.txt', 'text/plain; charset=utf-8'],
  ['.wasm', 'application/wasm'],
  ['.woff2', 'font/woff2']
]);


// The probes' own service worker (eng/scripts-probe/probe-service-worker.js), served by this host under /__probe/ and
// never part of the published showcase. Service-Worker-Allowed lets it control the whole site. A `once` token serves it
// once, then answers 404: the update check of a worker registered with that token then fails, as it does for a worker
// whose script was removed from the server.
const PROBE_WORKER_PATH = '/__probe/service-worker.js';
// An address the host drops, with everything under it (the connection closed without an answer), as a network that fails:
// the probes' worker then gives its own answer for it (eng/scripts-probe/new-version-auto.mjs).
const PROBE_OFFLINE_PATH = '/__probe/offline';
// A page the host answers 404 with a document of its own (typed, or the browser shows its error page instead; with an
// icon, or it asks for /favicon.ico).
const PROBE_MISSING_PATH = '/__probe/missing';
// A small application of its own, deployed as build A then B: /__probe/build/page is its page, the same bytes in every
// build, /__probe/build/file.txt a file whose name carries no hash, /__probe/build/file.<build>.txt one whose name does
// (immutable, gone with its build), and /__probe/build/deploy?build=<build> deploys. The script of the probes' worker
// names the build deployed, as the published worker of a Blazor application names its assets manifest, served beside it
// (PROBE_MANIFEST_PATH): the index.html it lists is the same in A and B, another one in any other build.
const PROBE_MANIFEST_PATH = '/__probe/service-worker-assets.js';
const PROBE_BUILD_PATH = '/__probe/build/';
let probeBuild = 'A';
const probeWorkerSource = await readFile(new URL('./scripts-probe/probe-service-worker.js', import.meta.url), 'utf8');
const probeWorkerTokensServed = new Set();

function serveProbeWorker(request, response) {
  const parameters = new URL(request.url ?? '/', 'http://127.0.0.1').searchParams;
  // A worker that names its build reads its own script again on the host: it is always there.
  const token = parameters.has('build') ? null : parameters.get('once');
  if (token !== null && probeWorkerTokensServed.has(token)) {
    response.writeHead(404, { 'Cache-Control': 'no-store' }).end('Not found');
    return;
  }

  if (token !== null) probeWorkerTokensServed.add(token);
  response.writeHead(200, {
    'Content-Type': 'text/javascript; charset=utf-8',
    'Cache-Control': 'no-store',
    'Service-Worker-Allowed': '/'
  });
  response.end(`${probeWorkerSource}\n/* probe build ${probeBuild} */\n`);
}

function serveProbeBuild(name, url, response) {
  const answer = (status, type, cache, body) => response.writeHead(status, { 'Content-Type': `${type}; charset=utf-8`, 'Cache-Control': cache }).end(body);
  if (name === 'deploy') {
    probeBuild = url.searchParams.get('build') ?? 'A';
    answer(200, 'text/plain', 'no-store', probeBuild);
  } else if (name === 'page') {
    answer(200, 'text/html', 'no-store', '<!doctype html><html><head><link rel="icon" href="data:,"><title>probe build page</title></head><body>probe build page</body></html>');
  } else if (name === 'file.txt') {
    answer(200, 'text/plain', 'no-cache', `host ${probeBuild}`);
  } else if (name === `file.${probeBuild}.txt`) {
    answer(200, 'text/plain', 'public, max-age=31536000, immutable', `host hashed ${probeBuild}`);
  } else {
    answer(404, 'text/plain', 'no-store', 'Not found');
  }
}

const server = createServer(async (request, response) => {
  let pathname;
  try {
    pathname = decodeURIComponent(new URL(request.url ?? '/', 'http://127.0.0.1').pathname);
  } catch {
    // Malformed percent-encoding: answer once, never decode the same path again.
    response.writeHead(400).end('Bad request');
    return;
  }

  if (pathname === PROBE_OFFLINE_PATH || pathname.startsWith(`${PROBE_OFFLINE_PATH}/`)) {
    request.socket.destroy();
    return;
  }

  if (pathname === PROBE_MISSING_PATH) {
    response.writeHead(404, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' })
      .end('<!doctype html><html><head><link rel="icon" href="data:,"><title>probe host 404</title></head><body>probe host 404</body></html>');
    return;
  }

  if (pathname === PROBE_MANIFEST_PATH) {
    const manifest = { version: `probe build ${probeBuild}`, assets: [{ hash: ['A', 'B'].includes(probeBuild) ? 'sha256-probe' : `sha256-${probeBuild}`, url: 'index.html' }] };
    response.writeHead(200, { 'Content-Type': 'text/javascript; charset=utf-8', 'Cache-Control': 'no-cache' }).end(`self.assetsManifest = ${JSON.stringify(manifest, null, 2)};\n`);
    return;
  }

  if (pathname.startsWith(PROBE_BUILD_PATH)) {
    serveProbeBuild(pathname.slice(PROBE_BUILD_PATH.length), new URL(request.url, 'http://127.0.0.1'), response);
    return;
  }

  if (pathname === PROBE_WORKER_PATH) {
    serveProbeWorker(request, response);
    return;
  }

  try {
    const relative = pathname === '/' ? 'index.html' : pathname.replace(/^\/+/, '');
    const deploymentPath = `/${relative}`;
    const deploymentHeaders = headersFor(deploymentPath);
    const file = resolve(root, relative);
    if (file !== root && !file.startsWith(`${root}${sep}`)) {
      response.writeHead(403).end();
      return;
    }

    const details = await stat(file);
    if (!details.isFile()) throw new Error('Not a file');
    response.writeHead(200, {
      ...deploymentHeaders,
      'Content-Type': contentTypes.get(extname(file).toLowerCase()) ?? 'application/octet-stream',
      'Content-Length': details.size
    });
    const stream = createReadStream(file);
    // Headers are already sent, so a read failure can only abort the response.
    stream.on('error', () => response.destroy());
    stream.pipe(response);
  } catch {
    response.writeHead(404, headersFor(pathname)).end('Not found');
  }
});

server.listen(port, '127.0.0.1', () => {
  console.log(`Static deployment host ready on http://127.0.0.1:${port}`);
});

for (const signal of ['SIGINT', 'SIGTERM']) {
  process.on(signal, () => {
    server.closeAllConnections();
    server.close(() => process.exit(0));
  });
}
