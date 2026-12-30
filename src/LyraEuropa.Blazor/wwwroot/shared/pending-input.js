import { circuitDown, whenCircuitBack } from './notify.js';

// The editors send what is typed to .NET once the typing paused. Some acts of the reader cannot wait for that pause,
// because whatever they start must find the last words: a press anywhere (a host Save button), Escape (it closes a
// dialog) and a shortcut (Ctrl+S). The callback runs in the capture phase of the window, the first one an event goes
// through: before the page and Blazor handle the act, a listener the host set earlier on the document included.
// AltGr types characters (it reads as Ctrl+Alt): it is not a shortcut. The browser's back is not one of them: Blazor
// hears popstate first whatever the phase, and the text is then handed over by the removal of the editor.
export function onReaderActs(callback) {
    const keydown = event => {
        const shortcut = (event.ctrlKey || event.metaKey || event.altKey) && !event.getModifierState?.('AltGraph');
        if (event.key === 'Escape' || shortcut) {
            callback(event);
        }
    };
    window.addEventListener('pointerdown', callback, true);
    window.addEventListener('keydown', keydown, true);
    return () => {
        window.removeEventListener('pointerdown', callback, true);
        window.removeEventListener('keydown', keydown, true);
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

export function stopWaiting(state) {
    state.stopWaiting?.();
    state.stopWaiting = null;
}
