// The toolbar of the HTML editor held to a number of rows (LyraHtmlEditor.ToolbarRows, recette
// R-042). Every command is rendered in the bar; this script hides, from the end, the buttons that would
// open a row beyond the limit (data-lyra-overflow, an attribute .NET never renders, so a render never
// undoes it) and reports their names to .NET, which lists them in the "more" menu at the end of the bar.
// The lists (block, size, case) always stay in the bar. The bar is fitted again when its width changes,
// and after a render that changed what decides its rows (the commands, their texts, the font, the
// control height); a render that changed none of them (a keystroke) measures nothing.
import { circuitDown, invokeDotNet } from '../shared/notify.js';

const fits = new Map();

// A row is a distinct top edge: offsetTop would be measured from each group (positioned), not the bar.
const rowsOf = items => new Set(items.map(item => Math.round(item.getBoundingClientRect().top))).size;

// What decides how many rows the bar takes, besides its width (followed by the observer).
function layoutOf(state) {
    const { toolbar } = state;
    const computed = getComputedStyle(toolbar);
    const commands = [...toolbar.querySelectorAll('[data-command]')].map(control => control.getAttribute('data-command')).join(',');
    return [state.rows, toolbar.clientWidth, computed.font, computed.getPropertyValue('--lyra-control-height'), toolbar.textContent.length, commands, state.more?.getAttribute('data-lyra-fixed') ?? ''].join('|');
}

function fit(state) {
    const { toolbar, more } = state;
    if (!toolbar.isConnected) {
        unfit(toolbar);
        return;
    }

    state.layout = layoutOf(state);

    const buttons = [...toolbar.querySelectorAll('.lyra-html-editor__group > button[data-command]')];
    for (const button of buttons) {
        button.removeAttribute('data-lyra-overflow');
    }
    more?.removeAttribute('data-lyra-overflow');

    const shown = () => [...toolbar.querySelectorAll('.lyra-html-editor__group > [data-command]:not([data-lyra-overflow])'), ...(more && !more.hasAttribute('data-lyra-overflow') ? [more] : [])];
    const hidden = [];
    // Without commands placed in the menu by their author, the button of the menu shows only when
    // something has to go there: first try the bar without it.
    const fixed = Number.parseInt(more?.getAttribute('data-lyra-fixed') ?? '0', 10) > 0;
    if (more && !fixed) {
        more.setAttribute('data-lyra-overflow', '');
        if (rowsOf(shown()) <= state.rows) {
            report(state, hidden);
            return;
        }

        more.removeAttribute('data-lyra-overflow');
    }

    for (let index = buttons.length - 1; index >= 0 && rowsOf(shown()) > state.rows; index--) {
        buttons[index].setAttribute('data-lyra-overflow', '');
        hidden.unshift(buttons[index].getAttribute('data-command'));
    }

    report(state, hidden);
}

function report(state, hidden) {
    const key = hidden.join('\n');
    // Not while Blazor Server shows its connection as lost (the call could not arrive, and its failed send
    // would be an uncaught rejection): nothing is recorded as reported, so the next fit reports it.
    if (key !== state.reported && !circuitDown()) {
        state.reported = key;
        invokeDotNet(state.dotnet, 'OnToolbarOverflow', hidden);
    }
}

/**
 * Holds the toolbar to `rows` rows and reports the commands moved to the menu; called after each render
 * of the editor. A first call starts following the width of the toolbar.
 */
export function fitToolbar(toolbar, rows, dotnet) {
    if (!(toolbar instanceof HTMLElement) || !dotnet) {
        return;
    }

    let state = fits.get(toolbar);
    if (!state) {
        state = { toolbar, dotnet, rows, reported: null, more: null, observer: null, frame: 0, layout: null };
        const schedule = () => {
            if (state.frame === 0) {
                state.frame = window.requestAnimationFrame(() => {
                    state.frame = 0;
                    fit(state);
                });
            }
        };
        state.observer = typeof ResizeObserver === 'function' ? new ResizeObserver(schedule) : null;
        state.observer?.observe(toolbar);
        fits.set(toolbar, state);
    }

    state.rows = Math.max(1, rows);
    state.dotnet = dotnet;
    state.more = toolbar.querySelector('.lyra-html-editor__more');
    if (state.layout !== layoutOf(state)) {
        fit(state);
    }
}

/** Stops following the toolbar and shows every button again. */
export function unfit(toolbar) {
    const state = fits.get(toolbar);
    if (!state) {
        return;
    }

    state.observer?.disconnect();
    if (state.frame !== 0) {
        window.cancelAnimationFrame(state.frame);
    }
    for (const element of toolbar.querySelectorAll('[data-lyra-overflow]')) {
        element.removeAttribute('data-lyra-overflow');
    }
    fits.delete(toolbar);
}
