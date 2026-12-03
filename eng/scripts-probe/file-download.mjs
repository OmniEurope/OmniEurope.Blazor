// OmniFileDownloader handing over a streamed file (omni-document-editor.js downloadStream), driven by a real click
// on the streamed download of the Data grid variants page: the browser is asked to download the file under its
// name (Browser.downloadWillBegin, the download itself denied so nothing is written to disk) and the example reports
// the hand-over.

export async function fileDownloadSteps(session, results) {
  const { evaluate, waitFor, check, send, clickOn, pause } = session;
  const step = session.stepRecorder(results);

  await session.visit('/components/data-grid-variants', '#demo-download-stream');
  const downloads = [];
  const stopPage = session.on('Page.downloadWillBegin', params => downloads.push(params.suggestedFilename));
  const stopBrowser = session.on('Browser.downloadWillBegin', params => downloads.push(params.suggestedFilename));
  await send('Browser.setDownloadBehavior', { behavior: 'deny', eventsEnabled: true });
  try {
    await clickOn('#demo-download-stream');
    const until = Date.now() + 10_000;
    while (downloads.length === 0 && Date.now() < until) await pause(100);
    await waitFor('le compte rendu du téléchargement par flux', "document.getElementById('demo-download-status').textContent.includes('omni-report-stream.txt handed over from a stream')");
  }
  finally {
    stopPage();
    stopBrowser();
    await send('Browser.setDownloadBehavior', { behavior: 'default' });
  }
  check(downloads.includes('omni-report-stream.txt'), `Téléchargement par flux sans fichier proposé par le navigateur : ${JSON.stringify(downloads)}.`);
  const status = await evaluate("document.getElementById('demo-download-status').textContent.trim()");
  step(`téléchargement par flux : le navigateur reçoit ${downloads[0]}, l'exemple indique « ${status} »`);
}
