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

// The page gives an editor a value that answers a text of the reader (answered, or the value itself for an older one). Whether
// what is on screen stays: the reader typed since, when the editor holds neither that text nor the last value it was given
// (drawn), which it may write its own way. An older text takes its place all the same once the reader left the editor: their
// letters reached the page before, and it may be showing a saved text again (Cancel).
export function typedSince(state, shown, value, answered, inside) {
    return shown !== answered && shown !== state.drawn && (inside || answered !== value);
}

// What to write to go from one text to the other, and where a caret goes: a correction, which changes white space and letter
// case only, leaves it between the same letters, wherever and however many they are.
export function changeBetween(shown, next) {
    const limit = Math.min(shown.length, next.length);
    let start = 0;
    while (start < limit && shown[start] === next[start]) {
        start++;
    }

    let kept = 0;
    while (kept < limit - start && shown[shown.length - 1 - kept] === next[next.length - 1 - kept]) {
        kept++;
    }

    // Neither a pair of code units nor the two characters of an end of line is cut in the middle.
    const cuts = (text, at) => at > 0 && at < text.length && (/[\uDC00-\uDFFF]/.test(text[at]) || (text[at - 1] === '\r' && text[at] === '\n'));
    while (cuts(shown, start) || cuts(next, start)) {
        start--;
    }

    while (kept > 0 && (cuts(shown, shown.length - kept) || cuts(next, next.length - kept))) {
        kept--;
    }

    const end = shown.length - kept;
    const corrected = lettersOf(shown).toLowerCase() === lettersOf(next).toLowerCase();
    const move = offset => corrected ? samePlace(shown.slice(0, offset), next) :
        offset <= start ? offset : offset >= end ? offset + next.length - shown.length : Math.min(offset, next.length - kept);
    return { start, end, text: next.slice(start, next.length - kept), move };
}

function lettersOf(text) {
    return text.replace(/\s/g, '');
}

// After as many letters as before, and after the same white space when it is still there.
function samePlace(before, next) {
    let at = 0;
    for (let left = lettersOf(before).length; left > 0; at++) {
        left -= /\s/.test(next[at]) ? 0 : 1;
    }

    for (const space of before.slice(before.trimEnd().length)) {
        if (next[at] !== space) {
            break;
        }

        at++;
    }

    return at;
}
