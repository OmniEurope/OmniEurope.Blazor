// Drag support of OmniScheduler.
//
// The scheduler belongs to .NET, which renders the appointments and decides every move. This module
// gives each drag of an appointment the data some browsers require before they start one, and marks the
// root with data-omni-scheduler-carrying once the drag runs, never during its dragstart: the stylesheet
// lets the pointer through the blocks only under that mark. Chromium abandons a drag whose source stops
// being hit-testable while the drag starts, and .NET renders its dragging class during that dragstart.
// It also marks the root with data-omni-scheduler-outside while the drag is outside it, so the stylesheet hides the line
// that .NET draws at the slot under the pointer (the last slot entered stays the drop target until the drag ends). It never
// writes a style.
const schedulers = new WeakMap();
const carrying = 'data-omni-scheduler-carrying';
const outside = 'data-omni-scheduler-outside';

export function attach(root) {
    if (!root || schedulers.has(root)) {
        return;
    }

    const state = { drag: 0 };

    const stopCarrying = () => {
        // A later tick of a drag already over must not mark the root.
        state.drag++;
        root.removeAttribute(carrying);
        root.removeAttribute(outside);
        document.removeEventListener('dragend', stopCarrying, true);
        document.removeEventListener('drop', stopCarrying, true);
    };

    const onDragStart = event => {
        const appointment = event.target instanceof Element ? event.target.closest('[data-omni-scheduler-appointment]') : null;
        if (!appointment || !root.contains(appointment) || !event.dataTransfer) {
            return;
        }

        event.dataTransfer.effectAllowed = 'move';
        try {
            event.dataTransfer.setData('text/plain', appointment.getAttribute('data-omni-scheduler-appointment') ?? '');
        } catch (error) {
            // Some browsers refuse data on a drag they did not start; the drag still works without it.
            console.debug('[OmniEurope] drag data refused, the drag goes on without it:', error);
        }

        stopCarrying();
        // The drag ends on the document whatever became of the block, even one .NET rendered away.
        document.addEventListener('dragend', stopCarrying, true);
        document.addEventListener('drop', stopCarrying, true);
        const drag = state.drag;
        setTimeout(() => {
            if (state.drag === drag) {
                root.setAttribute(carrying, '');
            }
        }, 0);
    };

    // A dragleave whose destination is not inside the root leaves the grid. Some browsers give no destination at all: the
    // mark then also covers a move between two cells, until the next dragover (a few tens of milliseconds) removes it.
    const onDragLeave = event => {
        if (root.hasAttribute(carrying) && !(event.relatedTarget instanceof Node && root.contains(event.relatedTarget))) {
            root.setAttribute(outside, '');
        }
    };

    const onDragOver = () => {
        if (root.hasAttribute(outside)) {
            root.removeAttribute(outside);
        }
    };

    state.onDragStart = onDragStart;
    state.onDragLeave = onDragLeave;
    state.onDragOver = onDragOver;
    state.stopCarrying = stopCarrying;
    root.addEventListener('dragstart', onDragStart);
    root.addEventListener('dragleave', onDragLeave);
    root.addEventListener('dragover', onDragOver);
    schedulers.set(root, state);
}

export function detach(root) {
    const state = root ? schedulers.get(root) : undefined;
    if (!state) {
        return;
    }

    state.stopCarrying();
    root.removeEventListener('dragstart', state.onDragStart);
    root.removeEventListener('dragleave', state.onDragLeave);
    root.removeEventListener('dragover', state.onDragOver);
    schedulers.delete(root);
}
