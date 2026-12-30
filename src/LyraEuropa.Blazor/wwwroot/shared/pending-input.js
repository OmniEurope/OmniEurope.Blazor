// The editors send what is typed to .NET once the typing paused. Some acts of the reader cannot wait for that pause,
// because whatever they start must find the last words: a press anywhere (a host Save button), Escape (it closes a
// dialog) and a shortcut (Ctrl+S). The callback runs in the capture phase, so before the page and Blazor handle the act.
// AltGr types characters (it reads as Ctrl+Alt): it is not a shortcut. The browser's back is not one of them: Blazor
// hears popstate first whatever the phase, and the text is then handed over by the removal of the editor.
export function onReaderActs(callback) {
    const keydown = event => {
        const shortcut = (event.ctrlKey || event.metaKey || event.altKey) && !event.getModifierState?.('AltGraph');
        if (event.key === 'Escape' || shortcut) {
            callback(event);
        }
    };
    document.addEventListener('pointerdown', callback, true);
    document.addEventListener('keydown', keydown, true);
    return () => {
        document.removeEventListener('pointerdown', callback, true);
        document.removeEventListener('keydown', keydown, true);
    };
}
