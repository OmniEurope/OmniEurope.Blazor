import assert from 'node:assert/strict';
import { test } from 'node:test';
import { installDom, packageScriptUrl } from './dom-stub.mjs';

let loads = 0;

// A fresh page and a fresh module (it keeps the tracked tooltip in its own state), with the
// markup of an OmniTooltip around a control that carries a native title.
const fixture = async (control = { title: 'Delete the row' }) => {
    const dom = installDom();
    const tooltip = await import(`${packageScriptUrl('omni-tooltip.js')}?tooltip${loads++}`);
    tooltip.install();
    const button = dom.el('button', control);
    const content = dom.el('span', { class: 'omni-tooltip__content', role: 'tooltip', text: 'Removes it for good' });
    content.rect = { left: 0, top: 0, right: 120, bottom: 24, width: 120, height: 24 };
    const root = dom.el('span', { class: 'omni-tooltip' }, dom.el('span', { class: 'omni-tooltip__trigger' }, button), content);
    const elsewhere = dom.el('p');
    dom.body.append(root);
    dom.body.append(elsewhere);
    const pointerOn = target => dom.dispatch('pointermove', { target, clientX: 200, clientY: 300 });
    return { dom, button, root, elsewhere, pointerOn };
};

test('a title inside the anchor is set aside while the package tooltip is shown, so the browser draws no second one', async () => {
    const { button, pointerOn } = await fixture();

    pointerOn(button);

    assert.equal(button.getAttribute('title'), null);
    assert.equal(button.getAttribute('data-omni-title'), 'Delete the row');
});

test('the title is given back when the pointer leaves the tooltip', async () => {
    const { button, elsewhere, pointerOn } = await fixture();
    pointerOn(button);

    pointerOn(elsewhere);

    assert.equal(button.getAttribute('title'), 'Delete the row');
    assert.equal(button.getAttribute('data-omni-title'), null);
});

test('a control named by its title alone keeps that name for assistive technology meanwhile, and not afterwards', async () => {
    const { button, elsewhere, pointerOn } = await fixture();

    pointerOn(button);
    assert.equal(button.getAttribute('aria-label'), 'Delete the row');

    pointerOn(elsewhere);
    assert.equal(button.getAttribute('aria-label'), null);
});

test('a control that has a name of its own gets no aria-label from its title', async () => {
    const { button, pointerOn } = await fixture({ title: 'Delete the row', 'aria-label': 'Delete' });

    pointerOn(button);

    assert.equal(button.getAttribute('aria-label'), 'Delete');
    assert.equal(button.getAttribute('title'), null);
});

test('the keyboard focus sets the title aside too, and leaving gives it back', async () => {
    const { button, dom } = await fixture();
    button.rect = { left: 10, top: 100, right: 40, bottom: 120, width: 30, height: 20 };

    dom.dispatch('focusin', { target: button });
    assert.equal(button.getAttribute('title'), null);

    dom.dispatch('focusout', { target: button, relatedTarget: null });
    assert.equal(button.getAttribute('title'), 'Delete the row');
});

test('a scroll of the page gives the title back', async () => {
    const { button, dom, pointerOn } = await fixture();
    pointerOn(button);

    dom.dispatch('scroll', { target: dom.body });

    assert.equal(button.getAttribute('title'), 'Delete the row');
});

// R-16: a tooltip is fixed to the window, so when its element moves under a still pointer (a dialog that
// grows and centres itself again) it must close rather than stay behind, far from the element.
test('a placed tooltip lets go when its trigger moves under a still pointer', async () => {
    const { root, button, dom, pointerOn } = await fixture();
    const trigger = root.querySelector('.omni-tooltip__trigger');
    trigger.rect = { left: 180, top: 290, right: 220, bottom: 310, width: 40, height: 20 };
    pointerOn(button);
    assert.ok(root.hasAttribute('data-omni-tooltip-placed'));

    dom.runFrames();
    assert.ok(root.hasAttribute('data-omni-tooltip-placed'), 'still in place, it stays');

    trigger.rect = { left: 180, top: 250, right: 220, bottom: 270, width: 40, height: 20 };
    dom.runFrames();
    assert.ok(!root.hasAttribute('data-omni-tooltip-placed'));
    assert.equal(button.getAttribute('title'), 'Delete the row');
});

// The component renders the class of its tooltip again when its state changes (a long tooltip unfolding adds
// its modifier), and a render replaces every class it does not write. The placement the script set must not
// go with it: a tooltip lifted into the top layer that lost it fell to the corner of the window, across the
// whole width, over the page's header.
test('a render that rewrites the class of a placed tooltip keeps it placed, flipped below its pointer included', async () => {
    const { root, button, dom } = await fixture();
    dom.dispatch('pointermove', { target: button, clientX: 200, clientY: 10 });
    assert.ok(root.hasAttribute('data-omni-tooltip-placed'));
    assert.ok(root.hasAttribute('data-omni-tooltip-below'), 'no room above the pointer: below it');

    root.setAttribute('class', 'omni-tooltip omni-tooltip--expandable omni-tooltip--expanded');

    assert.ok(root.hasAttribute('data-omni-tooltip-placed'), 'still placed after the render');
    assert.ok(root.hasAttribute('data-omni-tooltip-below'), 'still below after the render');

    dom.dispatch('pointermove', { target: dom.body, clientX: 5, clientY: 5 });
    assert.ok(!root.hasAttribute('data-omni-tooltip-placed'), 'let go once the pointer leaves');
    assert.ok(!root.hasAttribute('data-omni-tooltip-below'));
});

// A tooltip the pointer or the focus still holds open stays open by the stylesheet alone, centred over its
// trigger with no bound, so near an edge of the window its lines lost their start (client application
// request). Let go by a scroll or a moved trigger, such a tooltip is placed again on its trigger, inside the window.
const heldOpenFixture = async () => {
    const parts = await fixture();
    const trigger = parts.root.querySelector('.omni-tooltip__trigger');
    const content = parts.root.querySelector('.omni-tooltip__content');
    content.rect = { left: 0, top: 0, right: 468, bottom: 120, width: 468, height: 120 };
    trigger.rect = { left: 20, top: 400, right: 96, bottom: 420, width: 76, height: 20 };
    return { ...parts, trigger };
};

// The tooltip held open by a pointer that stays on its trigger.
const hoveredFixture = async () => {
    const parts = await heldOpenFixture();
    parts.dom.dispatch('pointermove', { target: parts.button, clientX: 58, clientY: 410 });
    globalThis.document.hovered = parts.button;
    return parts;
};

// A scroll places the tooltip again on its trigger at x 58, held 8 px inside the left edge of the window.
const scrollPlacesAtLeftEdge = (dom, root) => {
    dom.dispatch('scroll', { target: dom.body });
    assert.ok(root.hasAttribute('data-omni-tooltip-placed'));
    assert.equal(root.style.getPropertyValue('--omni-tooltip-x'), `${8 + 234}px`);
};

test('a scroll under a pointer still on the trigger places the tooltip again on it, inside the window', async () => {
    const { root, button, dom, trigger } = await hoveredFixture();

    // Centred on the trigger (x 58) it would start at -176: it is held 8 px inside the left edge.
    scrollPlacesAtLeftEdge(dom, root);
    assert.equal(root.style.getPropertyValue('--omni-tooltip-arrow'), `${58 - 8}px`);
    assert.equal(button.getAttribute('title'), null, 'still shown, its title stays aside');
});

test('a trigger that moves under a pointer still on it takes its tooltip along', async () => {
    const { root, button, dom, trigger } = await hoveredFixture();

    trigger.rect = { left: 900, top: 300, right: 976, bottom: 320, width: 76, height: 20 };
    dom.runFrames();

    assert.ok(root.hasAttribute('data-omni-tooltip-placed'));
    // Centred on the trigger (x 938), held 8 px inside the right edge of a 1024 px window.
    assert.equal(root.style.getPropertyValue('--omni-tooltip-x'), `${1024 - 8 - 234}px`);
});

test('a tooltip the focus holds open is placed again on its trigger after a scroll', async () => {
    const { root, button, dom } = await heldOpenFixture();
    dom.dispatch('focusin', { target: button });
    globalThis.document.activeElement = button;

    scrollPlacesAtLeftEdge(dom, root);
});

const titleFixture = async () => {
    const dom = installDom();
    const tooltip = await import(`${packageScriptUrl('omni-tooltip.js')}?tooltip${loads++}`);
    tooltip.installTitleTooltips();
    return { dom, tooltip };
};

// The stub has no className: the floating box is found by its role.
const shownTitle = dom => dom.body.querySelector('[role="tooltip"]');

test('a title tooltip closes when its element moves under a still pointer', async () => {
    const { dom } = await titleFixture();
    const button = dom.el('button', { title: 'Generate a password' });
    button.rect = { left: 100, top: 100, right: 140, bottom: 130, width: 40, height: 30 };
    dom.body.append(button);
    dom.dispatch('pointermove', { target: button, clientX: 120, clientY: 115 });
    dom.dispatch('pointerover', { target: button });
    dom.runTimers();
    assert.ok(shownTitle(dom).classList.contains('omni-title-tooltip--visible'));

    button.rect = { left: 100, top: 60, right: 140, bottom: 90, width: 40, height: 30 };
    dom.runFrames();

    assert.ok(!shownTitle(dom).classList.contains('omni-title-tooltip--visible'));
    assert.equal(button.getAttribute('title'), 'Generate a password');
});

test('a title tooltip is placed on its element when the last pointer seen is not over it', async () => {
    const { dom } = await titleFixture();
    const button = dom.el('button', { title: 'Generate a password' });
    button.rect = { left: 600, top: 400, right: 640, bottom: 430, width: 40, height: 30 };
    dom.body.append(button);
    // No pointer move since the listeners came: the pointer last seen is the corner of the window.
    dom.dispatch('pointerover', { target: button });
    dom.runTimers();

    assert.equal(shownTitle(dom).style.getPropertyValue('--omni-title-tooltip-x'), '620px');
});

// The stub reads no descendant selector: one element stands for the chart and its part.
const chartTipFixture = async () => {
    const dom = installDom();
    const tooltip = await import(`${packageScriptUrl('omni-tooltip.js')}?tooltip${loads++}`);
    tooltip.installPackageTooltips();
    const part = dom.el('rect', { class: 'omni-chart', 'data-omni-tip': 'Janvier : 12' });
    const empty = dom.el('p');
    dom.body.append(part);
    dom.body.append(empty);
    dom.dispatch('pointerover', { target: part });
    dom.runTimers();
    assert.ok(shownTitle(dom).classList.contains('omni-title-tooltip--visible'));
    return { dom, part, empty };
};

test('a chart tip closes once its hold is over when the pointer reaches a place without a title', async () => {
    const { dom, empty } = await chartTipFixture();

    dom.dispatch('pointerover', { target: empty });
    dom.runTimers();

    assert.ok(!shownTitle(dom).classList.contains('omni-title-tooltip--visible'));
});

test('a chart tip stays while its element keeps the focus, whatever the pointer reaches', async () => {
    const { dom, part, empty } = await chartTipFixture();
    document.activeElement = part;

    dom.dispatch('pointerover', { target: empty });
    dom.runTimers();

    assert.ok(shownTitle(dom).classList.contains('omni-title-tooltip--visible'));
});

test('a text cut by its ellipsis anywhere gets the title tooltip with its whole text', async () => {
    const { dom } = await titleFixture();
    const label = dom.el('span', { class: 'host-tile-title', text: 'Environnements' });
    label.rect = { left: 10, top: 10, right: 70, bottom: 30, width: 60, height: 20 };
    Object.defineProperty(label, 'scrollWidth', { value: 96 });
    dom.body.append(label);
    globalThis.getComputedStyle = element => ({ visibility: 'visible', direction: 'ltr', fontFamily: '', textOverflow: element === label ? 'ellipsis' : 'clip' });
    dom.dispatch('pointermove', { target: label, clientX: 40, clientY: 20 });
    dom.dispatch('pointerover', { target: label });
    dom.runTimers();

    assert.equal(shownTitle(dom).textContent, 'Environnements');
    assert.ok(shownTitle(dom).classList.contains('omni-title-tooltip--visible'));
});

// A browser with popovers: the content records whether it is in the top layer.
const withPopover = content => {
    let open = false;
    const matches = content.matches.bind(content);
    content.showPopover = () => {
        if (!content.hasAttribute('popover') || open) {
            throw new Error('showPopover on an element that is not a closed popover');
        }
        open = true;
    };
    content.hidePopover = () => {
        open = false;
    };
    content.matches = selector => selector === ':popover-open' ? open : matches(selector);
    content.isConnected = true;
    return () => open;
};

test('a placed tooltip goes to the top layer, out of a box that would move and clip it, and comes back when let go', async () => {
    const { root, button, elsewhere, pointerOn } = await fixture();
    const content = root.querySelector('.omni-tooltip__content');
    const isOpen = withPopover(content);

    pointerOn(button);
    assert.equal(content.getAttribute('popover'), 'manual');
    assert.equal(isOpen(), true);

    pointerOn(elsewhere);
    assert.equal(isOpen(), false);
    assert.equal(content.getAttribute('popover'), null);
});

test('a tooltip placed again while it shows stays in the top layer once', async () => {
    const { root, button, pointerOn } = await fixture();
    const content = root.querySelector('.omni-tooltip__content');
    const isOpen = withPopover(content);

    pointerOn(button);
    pointerOn(button);

    assert.equal(isOpen(), true);
});
