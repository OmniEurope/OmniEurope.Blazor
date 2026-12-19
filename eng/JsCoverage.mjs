// PLAN-014, lot JavaScript: V8 precise coverage of the package's scripts, taken during a showcase probe.
// Inactive unless OMNI_JS_COVERAGE_DIR names a folder (eng/Test-ShowcaseHost.ps1 -JsCoverage sets it):
// the probe then runs exactly as before. Coverage is taken before each Page.navigate, since a new document
// drops the scripts of the previous one, and once more when the probe finishes; every take is written to
// <dir>/<probe>-<process id>-<time>.json for eng/Test-JsCoverage.mjs to merge: the process id keeps apart
// the takes of the shards and workers eng/Test-ShowcaseHost.ps1 runs at the same time.
//
// Workers: a script a service worker or a dedicated worker runs (omni-new-version-worker.js, imported by the
// application's worker) lives in the worker's own V8 isolate, which the page's Profiler does not see. Given the
// page target's debugging socket, the coverage opens a second connection of its own to that target and asks it to
// auto-attach the page's workers (Target.setAutoAttach, flatten), each one held before its first line runs
// (waitForDebuggerOnStart): Profiler.enable and Profiler.startPreciseCoverage are sent in the worker's session, then
// the worker is let go, so its whole run is counted. Every take (before a navigation, the probe's own takes and the
// last one) takes each attached worker too, and its scripts join the page's under their URL, the same report. A
// worker the browser stopped (idle, replaced by a newer one, unregistered) is detached: what it ran after the last
// take is lost, which shows in the gate as a function never called, never as one called. The probe's own connection,
// its commands and events, are untouched.
import fs from 'node:fs';
import path from 'node:path';

const PackagePath = '/_content/OmniEurope.Blazor/';
const WorkerTypes = new Set(['service_worker', 'worker']);

// The worker side: its own socket on the page target, the attached worker sessions, and their takes.
function createWorkerCoverage(pageSocketUrl) {
  const sessions = new Set();
  const pending = new Map();
  let commandId = 0;
  let socket = null;

  const send = (method, params, sessionId) => new Promise((resolve, reject) => {
    const id = ++commandId;
    pending.set(id, { resolve, reject, method });
    socket.send(JSON.stringify({ id, method, params, ...(sessionId ? { sessionId } : {}) }));
  });

  // A worker attached, held before its first line: coverage on, then let go. The three commands are sent at once:
  // a worker held at its start answers none of them before it is let go, and then answers them in order, so the
  // coverage is started before its script runs.
  function attached({ sessionId, targetInfo, waitingForDebugger }) {
    const run = waitingForDebugger ? [send('Runtime.runIfWaitingForDebugger', {}, sessionId)] : [];
    if (!WorkerTypes.has(targetInfo.type)) {
      return Promise.all(run);
    }

    return Promise.all([
      send('Profiler.enable', {}, sessionId),
      send('Profiler.startPreciseCoverage', { callCount: true, detailed: true }, sessionId),
      ...run
    ]).then(() => sessions.add(sessionId));
  }

  return {
    async start() {
      socket = new WebSocket(pageSocketUrl);
      await new Promise((resolve, reject) => {
        socket.addEventListener('open', resolve, { once: true });
        socket.addEventListener('error', () => reject(new Error('Connexion CDP de la couverture des workers impossible.')), { once: true });
      });
      socket.addEventListener('message', event => {
        const message = JSON.parse(event.data);
        if (message.id && pending.has(message.id)) {
          const { resolve, reject, method } = pending.get(message.id);
          pending.delete(message.id);
          if (message.error) reject(new Error(`${method} : ${message.error.message}`));
          else resolve(message.result);
        } else if (message.method === 'Target.attachedToTarget') {
          attached(message.params).catch(error => console.error(`Couverture d'un worker non démarrée (${message.params.targetInfo.url}) : ${error.message}`));
        } else if (message.method === 'Target.detachedFromTarget') {
          sessions.delete(message.params.sessionId);
        }
      });
      socket.addEventListener('close', () => {
        for (const [, entry] of pending) entry.reject(new Error(`${entry.method} : connexion de la couverture des workers fermée.`));
        pending.clear();
      });
      await send('Target.setAutoAttach', {
        autoAttach: true,
        waitForDebuggerOnStart: true,
        flatten: true,
        filter: [...WorkerTypes].map(type => ({ type }))
      });
    },

    // The scripts of every attached worker. A worker detached while its take was asked (stopped by the browser) has
    // nothing more to give: only that refusal is let through, any other fails the take.
    async take() {
      const scripts = [];
      for (const sessionId of [...sessions]) {
        try {
          const { result } = await send('Profiler.takePreciseCoverage', {}, sessionId);
          scripts.push(...result);
        } catch (error) {
          if (sessions.has(sessionId) && !/session/i.test(error.message)) throw error;
          sessions.delete(sessionId);
        }
      }
      return scripts;
    },

    close() {
      socket?.close();
    }
  };
}

// `pageSocketUrl`, the page target's debugging socket, adds the coverage of the page's workers; without it, the page
// alone is measured.
export function createJsCoverage(sendCdp, probeName, pageSocketUrl = null) {
  const directory = process.env.OMNI_JS_COVERAGE_DIR;
  const takes = [];
  const workers = directory && pageSocketUrl ? createWorkerCoverage(pageSocketUrl) : null;
  let started = false;

  async function take() {
    if (!started) {
      return;
    }

    const { result } = await sendCdp('Profiler.takePreciseCoverage');
    takes.push(...result.filter(script => script.url.includes(PackagePath)));
    if (workers) {
      takes.push(...(await workers.take()).filter(script => script.url.includes(PackagePath)));
    }
  }

  return {
    // A take now, for a navigation the page starts itself (a location.reload), caught by the probe before it commits:
    // the scripts of the page about to be left are still alive.
    take,

    // The probe's own send, which takes the coverage of the page about to be left before a navigation.
    async send(method, params = {}) {
      if (method === 'Page.navigate') {
        await take();
      }

      return sendCdp(method, params);
    },

    async start() {
      if (!directory) {
        return;
      }

      await sendCdp('Profiler.enable');
      await sendCdp('Profiler.startPreciseCoverage', { callCount: true, detailed: true });
      await workers?.start();
      started = true;
    },

    async finish() {
      if (!directory) {
        return;
      }

      await take();
      workers?.close();
      fs.mkdirSync(directory, { recursive: true });
      const file = path.join(directory, `${probeName}-${process.pid}-${Date.now()}.json`);
      fs.writeFileSync(file, JSON.stringify({ probe: probeName, scripts: takes }));
    }
  };
}
