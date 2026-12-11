import assert from 'node:assert/strict';
import { test } from 'node:test';
import { dotnetRecorder, installDom, packageScriptUrl } from './dom-stub.mjs';

// The sortable list script (omni-sortable.js): where the carried items would land in a list and in a grid (both reading
// directions), the columns of a grid, the drop zones of a group; then the module on a stand-in list: a mouse drag past
// the slop, a click that selects, the finger's long press and its swipe, a pen, a zone under the pointer, Escape during
// a drag, the keys (focus moves, pick up, carry, Control and Space), and detach. What real input does in a browser stays
// with the showcase probe (eng/scripts-probe/sortable.mjs).
const sortable = await import(packageScriptUrl('omni-sortable.js'));
const { placeAt, columnsOf, zonesOf, markZone, listenerOptions } = sortable;

// A list of `count` items, 100 x 40 pixels, one under the other every 50 pixels, or `columns` to a row of a grid.
function makeList(dom, { count = 4, columns = 0, attributes = {} } = {}) {
    const items = Array.from({ length: count }, (_, index) => {
        const item = dom.el('li', { 'data-omni-sortable-item': String(index), text: String.fromCharCode(65 + index) });
        const column = columns ? index % columns : 0;
        const row = columns ? Math.floor(index / columns) : index;
        const left = column * 110;
        const top = row * 50;
        item.rect = { left, top, right: left + 100, bottom: top + 40, width: 100, height: 40 };
        return item;
    });
    const root = dom.el('div', {
        'data-omni-sortable-layout': columns ? 'grid' : 'list',
        'data-omni-sortable-movable': 'true',
        'data-omni-sortable-group': 'letters',
        ...attributes
    }, dom.el('ul', {}, ...items));
    root.captured = [];
    root.setPointerCapture = id => root.captured.push(id);
    dom.body.append(root);
    return { root, items };
}

function makeZone(dom, key, label, group = 'letters') {
    const zone = dom.el('div', { 'data-omni-drop-zone': key, 'data-omni-drop-group': group, 'data-omni-drop-label': label });
    dom.body.append(zone);
    return zone;
}

const pointer = (target, type, x, y, extra = {}) => {
    let prevented = false;
    const event = { target, pointerId: 1, pointerType: type, button: 0, clientX: x, clientY: y, preventDefault: () => { prevented = true; }, ...extra };
    return { event, prevented: () => prevented };
};

const fire = (root, type, target, x, y, kind = 'mouse', extra = {}) => {
    const { event, prevented } = pointer(target, kind, x, y, extra);
    root.fire(type, event);
    return prevented();
};

const key = (root, target, name, extra = {}) => {
    let prevented = false;
    root.fire('keydown', { target, key: name, preventDefault: () => { prevented = true; }, ...extra });
    return prevented;
};

const named = (dotnet, method) => dotnet.calls.filter(call => call[0] === method);

// ----- Where the items would land --------------------------------------------------------------------------------

test('in a list, the place counts the items whose middle the pointer has passed', () => {
    const dom = installDom();
    const { root } = makeList(dom);
    const none = () => false;
    assert.equal(placeAt(root, 50, -10, none), 0);
    assert.equal(placeAt(root, 50, 10, none), 0);
    assert.equal(placeAt(root, 50, 30, none), 1);
    assert.equal(placeAt(root, 50, 45, none), 1);
    assert.equal(placeAt(root, 50, 95, none), 2);
    assert.equal(placeAt(root, 50, 400, none), 4);
});

test('the carried items are not counted', () => {
    const dom = installDom();
    const { root } = makeList(dom);
    const carried = item => item.getAttribute('data-omni-sortable-item') === '0';
    assert.equal(placeAt(root, 50, 400, carried), 3);
    assert.equal(placeAt(root, 50, 80, carried), 1);
});

test('in a grid, a row above counts whole, and on the pointer row the tiles whose middle it passed', () => {
    const dom = installDom();
    const { root } = makeList(dom, { count: 6, columns: 3 });
    const none = () => false;
    assert.equal(placeAt(root, 10, 20, none), 0);
    assert.equal(placeAt(root, 60, 20, none), 1);
    assert.equal(placeAt(root, 280, 20, none), 3);
    assert.equal(placeAt(root, 10, 70, none), 3);
    assert.equal(placeAt(root, 170, 70, none), 5);
    assert.equal(columnsOf(root), 3);
});

test('in a grid that reads right to left, the tiles on the right of the pointer come before it', () => {
    const dom = installDom();
    globalThis.getComputedStyle = () => ({ direction: 'rtl' });
    const { root } = makeList(dom, { count: 3, columns: 3 });
    assert.equal(placeAt(root, 10, 20, () => false), 3);
    assert.equal(placeAt(root, 280, 20, () => false), 0);
});

test('a list has one column, and the zones are those of its group in the order of the page', () => {
    const dom = installDom();
    const { root } = makeList(dom);
    const album = makeZone(dom, 'album', 'Album');
    makeZone(dom, 'other', 'Other', 'pictures');
    const archive = makeZone(dom, 'archive', 'Archive');
    assert.equal(columnsOf(root), 1);
    assert.deepEqual(zonesOf(root), [album, archive]);

    markZone(root, 'archive');
    assert.equal(archive.getAttribute('data-omni-drop-over'), 'true');
    assert.equal(album.hasAttribute('data-omni-drop-over'), false);
    markZone(root, null);
    assert.equal(archive.hasAttribute('data-omni-drop-over'), false);
});

// ----- Pointer ------------------------------------------------------------------------------------------------------

test('a mouse carries an item once it moved past the slop, places it under the pointer, and drops it', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[1], 50, 70);
    fire(root, 'pointermove', root, 52, 71);
    assert.deepEqual(dotnet.calls, []);

    assert.equal(fire(root, 'pointermove', root, 50, 130), true);
    assert.deepEqual(named(dotnet, 'OnDragStart'), [['OnDragStart', 1]]);
    assert.deepEqual(root.captured, [1]);
    assert.deepEqual(named(dotnet, 'OnDragPlace'), [['OnDragPlace', 2]]);
    assert.equal(items[1].style.getPropertyValue('--omni-sortable-dx'), '0px');
    assert.equal(items[1].style.getPropertyValue('--omni-sortable-dy'), '60px');

    // The same place again tells nothing new.
    fire(root, 'pointermove', root, 50, 132);
    assert.equal(named(dotnet, 'OnDragPlace').length, 1);

    fire(root, 'pointerup', root, 50, 132);
    assert.deepEqual(named(dotnet, 'OnDragEnd'), [['OnDragEnd', true]]);
    assert.equal(items[1].style.getPropertyValue('--omni-sortable-dy'), '');

    let swallowed = false;
    root.fire('click', { target: items[1], preventDefault: () => { swallowed = true; }, stopPropagation: () => { } });
    assert.equal(swallowed, true);
});

test('a click without a drag selects: alone, toggled with Control, a range with Shift', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { attributes: { 'data-omni-sortable-selectable': 'true' } });
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[0], 10, 10);
    fire(root, 'pointerup', items[0], 10, 10);
    fire(root, 'pointerdown', items[2], 10, 110);
    fire(root, 'pointerup', items[2], 10, 110, 'mouse', { ctrlKey: true });
    fire(root, 'pointerdown', items[3], 10, 160);
    fire(root, 'pointerup', items[3], 10, 160, 'mouse', { shiftKey: true });

    assert.deepEqual(named(dotnet, 'OnItemPress'), [['OnItemPress', 0, false, false], ['OnItemPress', 2, true, false], ['OnItemPress', 3, false, true]]);
    assert.deepEqual(named(dotnet, 'OnDragStart'), []);
});

test('a finger carries an item only after holding it, and a swipe before that scrolls instead', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { attributes: { 'data-omni-sortable-selectable': 'true' } });
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[0], 10, 10, 'touch');
    assert.equal(fire(root, 'pointermove', root, 10, 40, 'touch'), false);
    dom.runTimers();
    assert.deepEqual(dotnet.calls, []);

    fire(root, 'pointerdown', items[0], 10, 10, 'touch');
    let menu = false;
    root.fire('contextmenu', { target: items[0], preventDefault: () => { menu = true; } });
    assert.equal(menu, true);
    dom.runTimers();
    assert.deepEqual(named(dotnet, 'OnDragStart'), [['OnDragStart', 0]]);

    let scrolled = true;
    root.fire('touchmove', { target: items[0], preventDefault: () => { scrolled = false; } });
    assert.equal(scrolled, false);
    fire(root, 'pointermove', root, 10, 160, 'touch');
    assert.deepEqual(named(dotnet, 'OnDragPlace'), [['OnDragPlace', 2]]);
    fire(root, 'pointercancel', root, 10, 160, 'touch');
    assert.deepEqual(named(dotnet, 'OnDragEnd'), [['OnDragEnd', false]]);
});

test('a tap of a finger or a pen toggles the selection', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { attributes: { 'data-omni-sortable-selectable': 'true' } });
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[1], 10, 60, 'touch');
    fire(root, 'pointerup', items[1], 10, 60, 'touch');
    fire(root, 'pointerdown', items[2], 10, 110, 'pen');
    fire(root, 'pointerup', items[2], 10, 110, 'pen');

    assert.deepEqual(named(dotnet, 'OnItemPress'), [['OnItemPress', 1, true, false], ['OnItemPress', 2, true, false]]);
});

test('a pen carries like a mouse, at once past the slop', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[3], 10, 160, 'pen');
    fire(root, 'pointermove', root, 10, 5, 'pen');
    assert.deepEqual(named(dotnet, 'OnDragStart'), [['OnDragStart', 3]]);
    assert.deepEqual(named(dotnet, 'OnDragPlace'), [['OnDragPlace', 0]]);
});

test('over a zone of the group the script names the zone and marks it, back over the list it tells the place', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    const album = makeZone(dom, 'album', 'Album');
    let under = [];
    globalThis.document.elementsFromPoint = () => under;
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[0], 10, 10);
    under = [items[0], album];
    fire(root, 'pointermove', root, 10, 400);
    assert.deepEqual(named(dotnet, 'OnDragZone'), [['OnDragZone', 'album', 'Album']]);
    assert.equal(album.getAttribute('data-omni-drop-over'), 'true');
    fire(root, 'pointermove', root, 12, 400);
    assert.equal(named(dotnet, 'OnDragZone').length, 1);

    under = [];
    fire(root, 'pointermove', root, 10, 10);
    assert.equal(album.hasAttribute('data-omni-drop-over'), false);
    assert.deepEqual(named(dotnet, 'OnDragPlace').at(-1), ['OnDragPlace', 0]);
});

test('Escape during a drag cancels it', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    fire(root, 'pointerdown', items[0], 10, 10);
    fire(root, 'pointermove', root, 10, 100);
    assert.equal(key(root, items[0], 'Escape'), true);
    assert.deepEqual(named(dotnet, 'OnDragEnd'), [['OnDragEnd', false]]);
    fire(root, 'pointerup', root, 10, 100);
    assert.equal(named(dotnet, 'OnDragEnd').length, 1);
});

test('a press on a control inside an item, or on a list nobody listens to, does nothing', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    const button = dom.el('button');
    items[0].append(button);
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);
    fire(root, 'pointerdown', button, 10, 10);
    fire(root, 'pointermove', root, 10, 100);
    assert.deepEqual(dotnet.calls, []);

    const still = makeList(dom);
    still.root.removeAttribute('data-omni-sortable-movable');
    const quiet = dotnetRecorder();
    sortable.attach(still.root, quiet);
    fire(still.root, 'pointerdown', still.items[0], 10, 10);
    fire(still.root, 'pointermove', still.root, 10, 100);
    fire(still.root, 'pointerup', still.root, 10, 100);
    assert.deepEqual(quiet.calls, []);
});

// ----- Keyboard -----------------------------------------------------------------------------------------------------

test('while nothing is carried the arrows move the focus, by a row in a grid', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { count: 6, columns: 3 });
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    assert.equal(key(root, items[0], 'ArrowDown'), true);
    assert.equal(items[3].focused, true);
    assert.equal(key(root, items[3], 'ArrowRight'), true);
    assert.equal(items[4].focused, true);
    assert.equal(key(root, items[5], 'ArrowRight'), false);
    assert.deepEqual(dotnet.calls, []);
});

test('Space picks up, the arrows carry, with the columns and the zones of the group', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { count: 6, columns: 3 });
    makeZone(dom, 'album', 'Album');
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    assert.equal(key(root, items[1], ' '), true);
    root.setAttribute('data-omni-sortable-carrying', 'true');
    assert.equal(key(root, items[1], 'ArrowDown'), true);
    assert.equal(key(root, items[1], 'Escape'), true);
    assert.deepEqual(named(dotnet, 'OnItemKey'), [
        ['OnItemKey', 1, ' ', 3, ['album'], ['Album']],
        ['OnItemKey', 1, 'ArrowDown', 3, ['album'], ['Album']],
        ['OnItemKey', 1, 'Escape', 3, ['album'], ['Album']]
    ]);
});

test('Control and Space toggle the selection; keys on a control inside an item stay with it', () => {
    const dom = installDom();
    const { root, items } = makeList(dom, { attributes: { 'data-omni-sortable-selectable': 'true' } });
    const input = dom.el('input');
    items[0].append(input);
    const dotnet = dotnetRecorder();
    sortable.attach(root, dotnet);

    assert.equal(key(root, items[2], ' ', { ctrlKey: true }), true);
    assert.equal(key(root, input, ' '), false);
    assert.equal(key(root, items[2], 'Tab'), false);
    assert.deepEqual(dotnet.calls, [['OnItemKey', 2, 'Toggle', 1, [], []]]);
});

test('the touch move listener is not passive, the click one captures, and detach removes them all', () => {
    const dom = installDom();
    const { root } = makeList(dom);
    sortable.attach(root, dotnetRecorder());
    assert.deepEqual(listenerOptions('touchmove'), { passive: false });
    assert.deepEqual(listenerOptions('click'), { capture: true });
    assert.equal(listenerOptions('keydown'), undefined);
    assert.equal(root.listeners.length, 9);

    sortable.detach(root);
    assert.equal(root.listeners.length, 0);
});

test('focusItem focuses the item of that index', () => {
    const dom = installDom();
    const { root, items } = makeList(dom);
    sortable.focusItem(root, 2);
    assert.equal(items[2].focused, true);
    sortable.focusItem(null, 2);
});
