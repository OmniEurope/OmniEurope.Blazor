// The event a package component sends from its host element when the reader changed something that no ordinary field
// shows (Monaco types into a hidden text area whose content it resets itself after each key), or when a script wrote
// their change without an input event (the commands of the HTML editor). It bubbles and is
// composed, so the update banner's automatic reload (lyra-new-version.js), listening on the document, counts that host
// as unsaved input, by the same rules as a field: until a navigation to another path finds it out of the page, or the
// host marks it saved.
export const UNSAVED_INPUT_EVENT = 'lyra-unsaved-input';

// Sends that event from host. What a script writes raises no input event of its own: without this, the automatic
// reload would go over the change.
export function announceEdit(host) {
    host?.dispatchEvent(new CustomEvent(UNSAVED_INPUT_EVENT, { bubbles: true, composed: true }));
}
