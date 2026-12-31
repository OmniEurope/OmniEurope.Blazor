import { circuitDown, invokeDotNet, whenCircuitBack, whenCircuitLost } from './notify.js';

// The editors send what is typed to .NET once the typing paused. Some acts cannot wait for that pause, because whatever
// they start must find the last words: a press anywhere (a host Save button), Escape (it closes a dialog), a shortcut
// (Ctrl+S) and a navigation. The callback runs in the capture phase of the window, the first one an event goes
// through: before the page and Blazor handle the act, a listener the host set earlier on the document included.
// AltGr types characters (it reads as Ctrl+Alt): it is not a shortcut. The navigate event of the browser comes before
// the address changes, whoever asked (back, a link, NavigateTo): .NET is told of the text first, then of the new
// address, while the page still shows the record it was typed in. A browser without that event leaves the text to the
// removal of the editor.
export function onReaderActs(callback) {
    const keydown = event => {
        const shortcut = (event.ctrlKey || event.metaKey || event.altKey) && !event.getModifierState?.('AltGraph');
        if (event.key === 'Escape' || shortcut) {
            callback(event);
        }
    };
    window.addEventListener('pointerdown', callback, true);
    window.addEventListener('keydown', keydown, true);
    window.navigation?.addEventListener('navigate', callback);
    return () => {
        window.removeEventListener('pointerdown', callback, true);
        window.removeEventListener('keydown', keydown, true);
        window.navigation?.removeEventListener('navigate', callback);
    };
}

// What is typed while Blazor Server shows its connection as lost cannot reach .NET, and no later key may come to send
// it. Asked before each send: true when the text has to wait. The caller then leaves it pending, and retry runs once,
// when the connection is back. The state keeps the wait, which stopWaiting ends (the editor goes away).
export function waitsForCircuit(state, retry) {
    if (!circuitDown()) {
        stopWaiting(state);
        return false;
    }

    state.stopWaiting ??= whenCircuitBack(() => {
        state.stopWaiting = null;
        retry();
    });
    return true;
}

// The timer of an editor whose text is pending without a pause to wait for: it is no timer of the browser.
export const heldBack = -1;

// Sends a text to .NET. A connection already dead that the page does not know of yet swallows it without a word, and
// Blazor never settles the call: when the connection shows as lost before the answer came, lost runs, for the caller to
// make the text pending again.
export function sendText(state, method, text, lost) {
    const stop = watchLoss(state, lost);
    invokeDotNet(state.dotnet, method, text).then(stop);
}

// Runs lost once if the connection shows as lost before the returned function is called, or stopWaiting. Only the last
// text sent matters: it holds what the ones before it held.
export function watchLoss(state, lost) {
    state.stopWatching?.();
    const stop = whenCircuitLost(() => {
        state.stopWatching = null;
        lost();
    });
    state.stopWatching = stop;
    return () => {
        stop();
        if (state.stopWatching === stop) {
            state.stopWatching = null;
        }
    };
}

// Ends the wait for the connection and the watch over the last text sent.
export function stopWaiting(state) {
    state.stopWaiting?.();
    state.stopWaiting = null;
    state.stopWatching?.();
    state.stopWatching = null;
}
