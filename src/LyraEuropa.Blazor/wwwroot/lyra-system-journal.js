// The two things LyraSystemJournalPage has to know of the browser: whether the page is shown (no live update
// while its tab is hidden) and whether the lines are at their top (new lines then come in; further down they
// are only announced, so nothing moves under the reader).
const watches = new WeakMap();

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

    document.addEventListener('visibilitychange', onVisibility);
    root.addEventListener('scroll', onScroll, { capture: true, passive: true });
    watches.set(root, () => {
        document.removeEventListener('visibilitychange', onVisibility);
        root.removeEventListener('scroll', onScroll, { capture: true });
    });
    if (!visible) {
        report();
    }
}

export function detach(root) {
    watches.get(root)?.();
    watches.delete(root);
}
