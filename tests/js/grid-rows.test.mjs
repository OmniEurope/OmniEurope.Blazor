import assert from 'node:assert/strict';
import { beforeEach, test } from 'node:test';
import { installDom, installMutationObserver, packageScriptUrl } from './dom-stub.mjs';

// The logic of shared/grid-rows.js: where the focus goes when the row that had it leaves. The real focus, the real
// removal and the layout are proved in a browser (eng/scripts-probe/system-journal.mjs).
const dom = installDom();
const { fire, observers } = installMutationObserver();
const { focusNearRow } = await import(packageScriptUrl('shared/grid-rows.js'));
const focus = await import(packageScriptUrl('lyra-focus.js'));
globalThis.requestAnimationFrame = globalThis.window.requestAnimationFrame;

const place = (element, top, height = 40) => {
    element.rect = { left: 0, top, right: 100, bottom: top + height, width: 100, height };
    return element;
};
const take = element => {
    element.focus = () => {
        document.activeElement = element;
        dom.dispatch('focusin', { target: element });
    };
    return element;
};
const leave = element => {
    const parent = element.parentElement;
    parent.children = parent.children.filter(child => child !== element);
    const gone = node => {
        node.isConnected = false;
        node.children.forEach(gone);
    };
    gone(element);
    if (element.contains(document.activeElement)) {
        document.activeElement = document.body;
    }
};

// Five lines, the first under the headers and the last below the box: 1, 2 and 3 are in view.
const grid = ({ navigable = true } = {}) => {
    const lines = Array.from({ length: 5 }, (_, index) => take(place(
        dom.el('tr', { 'data-lyra-row-index': index, ...(navigable ? { tabindex: '-1', 'data-lyra-row-nav': 'true' } : {}) }, take(dom.el('button'))),
        index * 40)));
    const viewport = take(place(dom.el('div', { class: 'lyra-data-grid__viewport' },
        dom.el('table', {}, place(dom.el('thead'), 0), dom.el('tbody', {}, ...lines))), 0, 160));
    dom.body.append(viewport);
    return { viewport, lines, button: line => lines[line].children[0] };
};

beforeEach(() => {
    dom.body.children = [];
    document.activeElement = dom.body;
    dom.dispatch('focusin', { target: dom.body });
});

test('the focus of a line that leaves goes to the line in view nearest to it, not to a button of it', () => {
    for (const [gone, expected] of [[0, 1], [2, 1], [4, 3]]) {
        dom.body.children = [];
        const { lines, button } = grid();
        button(gone).focus();
        fire();
        assert.equal(document.activeElement, button(gone), 'nothing left');

        leave(lines[gone]);
        fire();

        assert.equal(document.activeElement, lines[expected]);
    }
});

test('a line that is no stop of the keyboard is lent the focus only', () => {
    const { lines, button } = grid({ navigable: false });
    button(2).focus();
    leave(lines[2]);
    fire();

    assert.equal(document.activeElement, lines[1]);
    assert.equal(lines[1].getAttribute('tabindex'), '-1');
    lines[1].fire('blur');
    assert.equal(lines[1].hasAttribute('tabindex'), false);
});

test('without a line left, the box of the lines takes the focus', () => {
    const { viewport, lines, button } = grid();
    button(1).focus();
    // A line not loaded yet is none.
    lines[2].classList.add('lyra-data-grid__row--placeholder');
    [0, 1, 3, 4].forEach(line => leave(lines[line]));
    fire();

    assert.equal(document.activeElement, viewport);
    // It waits for that line, until the focus leaves the box.
    viewport.fire('blur');
    assert.equal(observers.filter(observer => observer.target).length, 0);
});

test('lines still on their way after a long scroll take the focus from the box once they are in', () => {
    for (const moved of [false, true]) {
        dom.body.children = [];
        const { viewport, lines, button } = grid();
        const elsewhere = take(dom.el('input'));
        dom.body.append(elsewhere);
        button(0).focus();
        lines.forEach(line => line.classList.add('lyra-data-grid__row--placeholder'));
        leave(lines[0]);
        fire();
        assert.equal(document.activeElement, viewport);
        fire();
        assert.equal(document.activeElement, viewport, 'no line is in yet');

        if (moved) {
            viewport.fire('blur');
            elsewhere.focus();
        }

        lines.forEach(line => line.classList.remove('lyra-data-grid__row--placeholder'));
        fire();

        assert.equal(document.activeElement, moved ? elsewhere : lines[1]);
    }
});

test('a reader who is elsewhere when the line leaves stays there', () => {
    const { lines, button } = grid();
    const elsewhere = take(dom.el('input'));
    dom.body.append(elsewhere);
    button(1).focus();
    elsewhere.focus();
    assert.equal(observers.filter(observer => observer.target).length, 0);
    button(1).focus();
    // The browser gave the focus to something else in the very change that took the line.
    document.activeElement = elsewhere;
    leave(lines[1]);
    fire();

    assert.equal(document.activeElement, elsewhere);
});

test('a control that leaves a line still there, or that no grid holds, is not its business', () => {
    const { lines, button } = grid();
    button(1).focus();
    const control = button(1);
    leave(control);
    fire();
    focusNearRow(control);
    focusNearRow(dom.el('button'));

    assert.equal(document.activeElement, dom.body);
    assert.ok(lines[1].isConnected);
});

test('the lines of a grid that is gone or behind a dialog do not take the focus', () => {
    const behind = grid();
    behind.button(1).focus();
    behind.viewport.setAttribute('inert', '');
    leave(behind.lines[1]);
    fire();
    assert.equal(document.activeElement, dom.body);

    const gone = grid();
    gone.button(1).focus();
    leave(gone.viewport);
    fire();
    assert.equal(document.activeElement, dom.body);
});

test('the row of a grid inside the detail of another falls back on the grid around it', () => {
    const outer = grid();
    const inner = grid();
    const detail = dom.el('tr', { class: 'lyra-data-grid__detail' }, inner.viewport);
    outer.lines[0].parentElement.append(detail);
    inner.button(2).focus();
    leave(detail);
    fire();

    // The position is the one of the inner line: the nearest of the outer lines in view.
    assert.equal(document.activeElement, outer.lines[2]);
});

test('a dialog whose opener left with its line gives the focus to the nearest line', async () => {
    const { lines, button } = grid();
    const dialog = dom.el('div', { role: 'dialog' }, take(dom.el('button')));
    dom.body.append(dialog);
    button(2).focus();
    focus.activateDialog(dialog, 'dialog-of-a-line', false, null);
    leave(lines[2]);
    fire();
    leave(dialog);

    const restored = focus.restoreFocus('dialog-of-a-line');
    for (let frame = 0; frame < 6; frame++) {
        dom.runFrames();
    }
    await restored;

    assert.equal(document.activeElement, lines[1]);
});

test('the menu of a line that leaves gives the focus to the nearest line', () => {
    const { lines, button } = grid();
    const trigger = button(2);
    trigger.setAttribute('aria-haspopup', 'menu');
    const menu = dom.el('div', { id: 'menu-of-a-line', role: 'menu' }, take(dom.el('button', { role: 'menuitem' })));
    dom.body.append(menu);
    trigger.focus();
    focus.openMenu('menu-of-a-line', 'line', trigger, 'end', null, null, false, true, { invokeMethodAsync: () => Promise.resolve() });
    assert.equal(document.activeElement, menu.children[0]);
    leave(lines[2]);
    fire();

    focus.closeMenu('line', false);

    assert.equal(document.activeElement, lines[1]);
});
