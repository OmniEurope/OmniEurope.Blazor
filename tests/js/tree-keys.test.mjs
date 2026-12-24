import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, installMutationObserver, packageScriptUrl } from './dom-stub.mjs';

// The keyboard of LyraTree, the WAI-ARIA tree pattern: one tab stop for the whole tree, Up, Down, Home and
// End between the items on screen, Right into an open branch and Left out of it. .NET opens and closes the
// branches and selects; the module moves the focus.

// A tree as the component writes it:
//   a (open)
//     a1
//     a2 (closed)
//   b
const build = async ({ selected } = {}) => {
    const dom = installDom();
    const { observers, fire } = installMutationObserver();
    const items = {};
    const item = (name, expanded, ...children) => {
        const toggle = expanded === null ? [] : [dom.el('button', { class: 'lyra-tree__toggle' })];
        const select = dom.el('button', { class: 'lyra-tree__select', text: name });
        const attributes = { role: 'treeitem', tabindex: '0', 'aria-selected': String(selected === name) };
        if (expanded !== null) {
            attributes['aria-expanded'] = String(expanded);
        }

        const group = expanded ? [dom.el('div', { role: 'group' }, ...children)] : [];
        const element = dom.el('div', attributes, dom.el('div', { class: 'lyra-tree__row' }, ...toggle, select), ...group);
        items[name] = element;
        return element;
    };
    const root = dom.el('div', { role: 'tree' },
        item('a', true, item('a1', null), item('a2', false)),
        item('b', null));
    dom.body.append(root);
    const module = await import(packageScriptUrl('lyra-tree.js'));
    module.attachTreeKeys(root);

    const press = (target, key, modifiers = {}) => {
        for (const element of Object.values(items)) {
            element.focused = false;
        }

        const event = { key, target, prevented: false, preventDefault() { this.prevented = true; }, ...modifiers };
        root.listeners.filter(listener => listener.type === 'keydown').forEach(listener => listener.handler(event));
        return { event, focused: Object.keys(items).filter(name => items[name].focused) };
    };
    const stops = () => Object.keys(items)
        .filter(name => root.contains(items[name]) && items[name].getAttribute('tabindex') === '0');
    const buttons = () => root.querySelectorAll('button');
    return { dom, module, root, items, press, stops, buttons, observers, fire };
};

test('the tree is one tab stop: the first item, and no button of a row', async () => {
    const { stops, buttons, items } = await build();

    assert.deepEqual(stops(), ['a']);
    assert.equal(items.a1.getAttribute('tabindex'), '-1');
    assert.ok(buttons().every(button => button.getAttribute('tabindex') === '-1'));
});

test('the tab stop starts on the selected item and follows the selection until the reader enters the tree', async () => {
    const { stops, items, fire, root } = await build({ selected: 'a2' });
    assert.deepEqual(stops(), ['a2']);

    items.a2.setAttribute('aria-selected', 'false');
    items.b.setAttribute('aria-selected', 'true');
    fire();
    assert.deepEqual(stops(), ['b']);

    root.fire('focusin', { target: items.a1 });
    fire();
    assert.deepEqual(stops(), ['a1'], 'the item the reader last reached keeps it');
});

test('ArrowDown and ArrowUp go to the next and previous item on screen, without wrapping or scrolling the page', async () => {
    const { press, items, stops } = await build();

    const down = press(items.a, 'ArrowDown');
    assert.deepEqual(down.focused, ['a1']);
    assert.ok(down.event.prevented);
    assert.deepEqual(stops(), ['a1']);
    assert.deepEqual(press(items.a2, 'ArrowDown').focused, ['b']);
    assert.deepEqual(press(items.b, 'ArrowUp').focused, ['a2']);

    const past = press(items.b, 'ArrowDown');
    assert.deepEqual(past.focused, []);
    assert.ok(past.event.prevented);
    assert.deepEqual(press(items.a, 'ArrowUp').focused, []);
});

test('the item reached shows its row, not the whole branch below it', async () => {
    const { press, items } = await build();
    const calls = [];
    items.a.focus = options => calls.push(['focus', options]);
    items.a.querySelector('.lyra-tree__row').scrollIntoView = options => calls.push(['scroll', options]);

    press(items.b, 'Home');

    // The item holds its branch: the browser takes a partly visible box as shown and leaves the row off screen.
    assert.deepEqual(calls, [['focus', { preventScroll: true }], ['scroll', { block: 'nearest' }]]);
});

test('Home and End go to the first and last item on screen', async () => {
    const { press, items } = await build();

    assert.deepEqual(press(items.a1, 'End').focused, ['b']);
    assert.deepEqual(press(items.b, 'Home').focused, ['a']);
});

test('ArrowRight enters an open branch and leaves a closed one and a leaf to .NET', async () => {
    const { press, items } = await build();

    assert.deepEqual(press(items.a, 'ArrowRight').focused, ['a1']);
    assert.deepEqual(press(items.a2, 'ArrowRight').focused, []);
    assert.deepEqual(press(items.b, 'ArrowRight').focused, []);
});

test('ArrowLeft goes to the parent of a closed branch or a leaf, and stays on an open one', async () => {
    const { press, items } = await build();

    assert.deepEqual(press(items.a1, 'ArrowLeft').focused, ['a']);
    assert.deepEqual(press(items.a2, 'ArrowLeft').focused, ['a']);
    assert.deepEqual(press(items.a, 'ArrowLeft').focused, []);
    assert.deepEqual(press(items.b, 'ArrowLeft').focused, []);
});

test('a key pressed on a button of a row, as after a click, moves from its item and leaves Space its click', async () => {
    const { press, items } = await build();
    const select = items.a1.querySelector('.lyra-tree__select');

    assert.deepEqual(press(select, 'ArrowDown').focused, ['a2']);
    assert.equal(press(select, ' ').event.prevented, false);
    assert.equal(press(select, 'Enter').event.prevented, false);
    assert.ok(press(items.a1, ' ').event.prevented, 'Space on the item itself must not scroll the page');
});

test('a modified key, another key and a control of the host are left alone', async () => {
    const { press, items, dom } = await build();
    const field = dom.el('input', {});
    items.b.append(field);

    for (const outcome of [
        press(items.a, 'ArrowDown', { ctrlKey: true }),
        press(items.a, 'ArrowDown', { altKey: true }),
        press(items.a, 'End', { shiftKey: true }),
        press(items.a, 'Tab'),
        press(field, 'ArrowUp'),
        press(field, 'Home')
    ]) {
        assert.deepEqual(outcome.focused, []);
        assert.equal(outcome.event.prevented, false);
    }
});

test('a tree inside a tree answers its own keys only', async () => {
    const { press, items, dom, stops } = await build();
    const inner = dom.el('div', { role: 'treeitem', tabindex: '0' });
    items.b.append(dom.el('div', { role: 'tree' }, inner));

    assert.deepEqual(press(inner, 'ArrowUp').focused, []);
    assert.deepEqual(press(items.a, 'End').focused, ['b'], 'the last item of this tree, not the nested one');
    assert.deepEqual(press(items.b, 'ArrowDown').focused, []);
    assert.ok(!inner.focused);
    assert.deepEqual(stops(), ['b']);
    assert.equal(inner.getAttribute('tabindex'), '0', 'the nested tree keeps its own stop');
});

test('the tab stop moves to the branch that closed over it, and new items do not add stops', async () => {
    const { root, items, stops, fire } = await build();
    root.fire('focusin', { target: items.a1.querySelector('.lyra-tree__select') });
    assert.deepEqual(stops(), ['a1']);

    // The branch closes: .NET removes its group.
    const group = items.a.children[1];
    items.a.children.splice(1, 1);
    group.parentElement = null;
    items.a.setAttribute('aria-expanded', 'false');
    fire();
    assert.deepEqual(stops(), ['a']);

    items.a.append(group);
    fire();
    assert.deepEqual(stops(), ['a']);
    assert.equal(items.a1.getAttribute('tabindex'), '-1');
});

test('detaching stops the keys and the watch', async () => {
    const { module, root, items, press, observers } = await build();

    module.detachTreeKeys(root);
    module.detachTreeKeys(root);

    assert.deepEqual(press(items.a, 'ArrowDown').focused, []);
    assert.ok(observers.every(observer => observer.target === null));
    assert.equal(root.listeners.length, 0);
});
