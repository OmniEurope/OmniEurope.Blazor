// Part of lyra-html-editor.js: the key combination of a keyboard event, by which the shortcuts of the extensions are found.

// "ctrl+alt+shift+key", as LyraHtmlEditorShortcut normalises it. Letters and digits are read from the
// physical key, so a layout or Alt that changes the character still matches.
export function combination(event) {
    let key = event.key.toLowerCase();
    if (/^Key[A-Z]$/.test(event.code)) {
        key = event.code.slice(3).toLowerCase();
    }
    else if (/^Digit[0-9]$/.test(event.code)) {
        key = event.code.slice(5);
    }

    const parts = [];
    if (event.ctrlKey || event.metaKey) {
        parts.push('ctrl');
    }

    if (event.altKey) {
        parts.push('alt');
    }

    if (event.shiftKey) {
        parts.push('shift');
    }

    parts.push(key);
    return parts.join('+');
}
