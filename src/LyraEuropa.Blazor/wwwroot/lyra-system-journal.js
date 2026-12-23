// The two things LyraSystemJournalPage has to know of the browser: whether the page is shown (no live update
// while its tab is hidden) and whether the lines are at their top (new lines then come in; further down they
// are only announced, so nothing moves under the reader). And one it asks of it: to keep the focus in the page
// when the line that had it goes away.
const watches = new WeakMap();
// A dialog looks for what opened it during five frames (focus/dialog.js): past that, nothing gives the focus back.
const FRAMES_WITHOUT_FOCUS = 8;
const FRAMES_AT_MOST = 300;

export function attach(root, page) {
    let visible = !document.hidden;
    let atTop = true;
    // A page that no longer answers (its circuit is gone) has nothing left to be told: stop listening.
    const report = () => page.invokeMethodAsync('OnBrowserChangedAsync', visible, atTop).catch(() => detach(root));

    const onVisibility = () => {
        visible = !document.hidden;
        report();
    };
    // A scroll event does not bubble but is captured: the listener outlives the box the grid draws again.
    const onScroll = event => {
        const top = event.target.scrollTop <= 1;
        if (top !== atTop && event.target.matches('.lyra-data-grid__viewport')) {
            atTop = top;
            report();
        }
    };

    // The lines were replaced by others: the box that was scrolled is gone, without a scroll event of its own.
    const look = () => {
        atTop = !(root.querySelector('.lyra-data-grid__viewport')?.scrollTop > 1);
        report();
    };

    document.addEventListener('visibilitychange', onVisibility);
    root.addEventListener('scroll', onScroll, { capture: true, passive: true });
    watches.set(root, {
        look,
        stop: () => {
            document.removeEventListener('visibilitychange', onVisibility);
            root.removeEventListener('scroll', onScroll, { capture: true });
        }
    });
    if (!visible) {
        report();
    }
}

/** Reads again where the lines stand, and tells it: called when they were replaced by those of another source. */
export function look(root) {
    watches.get(root)?.look();
}

// The first line in full view under the headers, or the menu of the page when no line is left.
function focusLines(root) {
    const headers = root.querySelector('.lyra-data-grid__viewport thead')?.getBoundingClientRect().bottom;
    const line = [...root.querySelectorAll('.lyra-data-grid__viewport tr[data-lyra-row-nav]')]
        .find(row => row.getBoundingClientRect().top >= headers - 1);
    (line ?? root.querySelector('.lyra-page-header__menu button'))?.focus({ preventScroll: true });
}

// The focus is back in the page, but the lines may be read again only now, and the one that has it be filtered out.
function holdFocus(root, element) {
    const release = () => {
        observer.disconnect();
        element.removeEventListener('blur', onBlur);
    };
    const observer = new MutationObserver(() => {
        if (!element.isConnected) {
            release();
            if (document.activeElement === document.body) {
                focusLines(root);
            }
        }
    });
    // The reader went elsewhere. An element that is removed may lose the focus first: it is looked at once it is gone.
    const onBlur = () => requestAnimationFrame(() => {
        if (element.isConnected && document.activeElement !== element) {
            release();
        }
    });
    observer.observe(root, { childList: true, subtree: true });
    element.addEventListener('blur', onBlur);
}

/**
 * A dialog opened from the page is closed: called once, it waits for the focus to be back on what opened the dialog, and
 * gives it to the lines when that is gone, now or as soon as the lines are read again.
 */
export function keepFocus(root) {
    let frames = 0;
    let without = 0;
    const look = () => {
        const active = document.activeElement;
        if (root.contains(active)) {
            holdFocus(root, active);
            return;
        }

        without = active === document.body ? without + 1 : 0;
        if (without > FRAMES_WITHOUT_FOCUS) {
            focusLines(root);
        } else if (++frames < FRAMES_AT_MOST) {
            requestAnimationFrame(look);
        }
    };
    requestAnimationFrame(look);
}

export function detach(root) {
    watches.get(root)?.stop();
    watches.delete(root);
}
