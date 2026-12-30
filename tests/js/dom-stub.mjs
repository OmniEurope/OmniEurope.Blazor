// A minimal DOM for the unit tests of the package scripts, run by node without any dependency. It
// implements only what the scripts under test read: elements with attributes, classes, style
// variables, simple selectors (tag, .class, [attribute], [attribute="value"], :not(...), :disabled,
// :hover from document.hovered, :focus-within from document.activeElement, commas),
// listeners dispatched by hand and a fake timer queue. It proves the logic of a script; the layout,
// the focus and the real events stay the business of the browser probes.

import path from 'node:path';
import { pathToFileURL } from 'node:url';

// The file URL of a package script (a path under src/LyraEuropa.Blazor/wwwroot), for a test to import it.
export const packageScriptUrl = file => pathToFileURL(path.join(path.resolve(import.meta.dirname, '../../src/LyraEuropa.Blazor/wwwroot'), file)).href;

const splitTop = (text, separator) => {
    const parts = [];
    let depth = 0;
    let current = '';
    for (const character of text) {
        if (character === '(') depth++;
        if (character === ')') depth--;
        if (character === separator && depth === 0) {
            parts.push(current);
            current = '';
        } else {
            current += character;
        }
    }

    parts.push(current);
    return parts.map(part => part.trim()).filter(Boolean);
};

const matchesCompound = (element, compound) => {
    let rest = compound;
    for (const [whole, inner] of compound.matchAll(/:not\(([^)]*)\)/g)) {
        if (matchesCompound(element, inner)) {
            return false;
        }

        rest = rest.replace(whole, '');
    }

    // :disabled, as the browser computes it: a form control with its own disabled attribute or inside
    // a disabled fieldset (the legend exception is not modelled).
    if (rest.includes(':disabled')) {
        const control = ['button', 'input', 'select', 'textarea'].includes(element.localName);
        if (!control || !(element.hasAttribute('disabled') || element.closest('fieldset[disabled]'))) {
            return false;
        }

        rest = rest.replace(':disabled', '');
    }

    // :hover, from the element a test puts under the pointer (document.hovered, its ancestors included, as
    // the browser computes it), and :focus-within, the active element inside the element or on it.
    if (rest.includes(':hover')) {
        let hovered = false;
        for (let node = globalThis.document?.hovered; node && !hovered; node = node.parentElement) {
            hovered = node === element;
        }

        if (!hovered) {
            return false;
        }

        rest = rest.replace(':hover', '');
    }

    // :focus-visible is true unless a test says the focus came from a pointer (document.focusVisible = false).
    if (rest.includes(':focus-visible')) {
        if (globalThis.document?.focusVisible === false) {
            return false;
        }

        rest = rest.replace(':focus-visible', '');
    }

    if (rest.includes(':focus-within')) {
        const active = globalThis.document?.activeElement;
        if (!active || !element.contains(active)) {
            return false;
        }

        rest = rest.replace(':focus-within', '');
    }

    const tag = /^[a-zA-Z][\w-]*/.exec(rest)?.[0];
    if (tag && element.localName !== tag.toLowerCase()) {
        return false;
    }

    for (const [, name] of rest.matchAll(/\.([\w-]+)/g)) {
        if (!element.classList.contains(name)) {
            return false;
        }
    }

    for (const [, name, value] of rest.matchAll(/\[([\w-]+)(?:="([^"]*)")?\]/g)) {
        if (!element.hasAttribute(name) || (value !== undefined && element.getAttribute(name) !== value)) {
            return false;
        }
    }

    return true;
};

const matchesSelector = (element, selector) => splitTop(selector, ',').some(compound => matchesCompound(element, compound));

// The attribute methods of an element, over the attributes Map its constructor sets: shared with the
// stand-ins of the tests that build their own few objects.
export class Attributed {
    getAttribute(name) { return this.attributes.get(name) ?? null; }
    setAttribute(name, value) { this.attributes.set(name, String(value)); }
    removeAttribute(name) { this.attributes.delete(name); }
    hasAttribute(name) { return this.attributes.has(name); }
    toggleAttribute(name, force) {
        const on = force ?? !this.hasAttribute(name);
        if (on) {
            this.setAttribute(name, '');
        } else {
            this.removeAttribute(name);
        }

        return on;
    }
}

class Node extends Attributed {}

class Element extends Node {
    isConnected = true;

    setAttribute(name, value) {
        if (name === 'class') {
            this.replaceClasses(value);
            return;
        }

        super.setAttribute(name, value);
    }

    constructor(localName, attributes = {}, ...children) {
        super();
        this.localName = localName;
        this.tagName = localName.toUpperCase();
        this.parentElement = null;
        this.children = [];
        this.attributes = new Map();
        this.rect = { left: 0, top: 0, right: 0, bottom: 0, width: 0, height: 0 };
        this.focused = false;
        this.listeners = [];
        this.ownText = '';
        const classes = new Set();
        this.classList = {
            add: (...names) => names.forEach(name => classes.add(name)),
            remove: (...names) => names.forEach(name => classes.delete(name)),
            contains: name => classes.has(name),
            toggle: (name, force) => {
                const on = force ?? !classes.has(name);
                if (on) {
                    classes.add(name);
                } else {
                    classes.delete(name);
                }

                return on;
            }
        };
        // Writing the class attribute replaces every class, as a render of the element does: what a script
        // added and the render does not write is gone.
        this.replaceClasses = value => {
            classes.clear();
            String(value).split(' ').filter(Boolean).forEach(name => classes.add(name));
        };
        const variables = new Map();
        this.style = {
            setProperty: (name, value) => variables.set(name, String(value)),
            getPropertyValue: name => variables.get(name) ?? '',
            removeProperty: name => variables.delete(name),
            fontFamily: ''
        };
        this.dataset = {};
        for (const [name, value] of Object.entries(attributes)) {
            if (name === 'class') {
                value.split(' ').filter(Boolean).forEach(item => classes.add(item));
            } else if (name === 'text') {
                this.ownText = value;
            } else {
                this.setAttribute(name, value);
            }
        }

        children.forEach(child => this.append(child));
    }

    get textContent() { return this.ownText + this.children.map(child => child.textContent).join(''); }
    set textContent(value) { this.ownText = String(value); this.children = []; }
    get scrollWidth() { return this.rect.width; }
    get clientWidth() { return this.rect.width; }
    append(child) { child.parentElement = this; this.children.push(child); }
    appendChild(child) { this.append(child); return child; }
    prepend(child) { child.parentElement = this; this.children.unshift(child); }
    // Listeners are kept per type so a test can fire the event by hand with fire(type, event).
    addEventListener(type, handler, options) { this.listeners.push({ type, handler, options }); }
    removeEventListener(type, handler) { this.listeners = this.listeners.filter(item => item.type !== type || item.handler !== handler); }
    fire(type, event) { this.listeners.filter(item => item.type === type).forEach(item => item.handler({ target: this, ...event })); }
    getBoundingClientRect() { return this.rect; }
    getClientRects() { return [this.rect]; }
    focus() { this.focused = true; }
    scrollIntoView() { }
    matches(selector) { return matchesSelector(this, selector); }
    contains(other) {
        for (let node = other; node; node = node.parentElement) {
            if (node === this) {
                return true;
            }
        }

        return false;
    }

    closest(selector) {
        for (let node = this; node; node = node.parentElement) {
            if (node.matches(selector)) {
                return node;
            }
        }

        return null;
    }

    querySelectorAll(selector) {
        return this.children.flatMap(child => [...(child.matches(selector) ? [child] : []), ...child.querySelectorAll(selector)]);
    }

    querySelector(selector) { return this.querySelectorAll(selector)[0] ?? null; }
}

class HTMLElement extends Element {}
class SVGElement extends Element {}

// Installs a fresh document, window and timer queue as globals and returns what a test drives.
export function installDom() {
    const body = new HTMLElement('body');
    const listeners = new Map();
    const timers = [];
    const frames = new Map();
    let nextFrame = 0;
    // The window and the document of the page, in the order an event of an element goes through them: the capture of the
    // window, that of the document, then the document and the window on the way back.
    const eventsOf = (capturing, bubbling) => ({
        addEventListener: (type, handler, options) => {
            const step = options === true || options?.capture === true ? capturing : bubbling;
            listeners.set(type, [...(listeners.get(type) ?? []), { handler, step }]);
        },
        removeEventListener: (type, handler, options) => {
            const step = options === true || options?.capture === true ? capturing : bubbling;
            listeners.set(type, (listeners.get(type) ?? []).filter(item => item.handler !== handler || item.step !== step));
        }
    });
    const documentStub = {
        ...eventsOf(1, 2),
        body,
        activeElement: body,
        documentElement: { clientWidth: 1024, clientHeight: 768 },
        createElement: name => new HTMLElement(name),
        getElementById: id => body.querySelectorAll(`[id="${id}"]`)[0] ?? null,
        querySelectorAll: selector => body.querySelectorAll(selector)
    };
    const fakeSetTimeout = callback => {
        timers.push(callback);
        return timers.length;
    };
    Object.assign(globalThis, {
        Node,
        Element,
        HTMLElement,
        SVGElement,
        document: documentStub,
        window: {
            ...eventsOf(0, 3),
            setTimeout: fakeSetTimeout,
            clearTimeout: () => { },
            requestAnimationFrame: callback => {
                frames.set(++nextFrame, callback);
                return nextFrame;
            },
            cancelAnimationFrame: id => frames.delete(id)
        },
        setTimeout: fakeSetTimeout,
        getComputedStyle: () => ({ visibility: 'visible', direction: 'ltr', fontFamily: '' })
    });

    return {
        body,
        listenerCount: type => (listeners.get(type) ?? []).length,
        dispatch: (type, event) => (listeners.get(type) ?? []).toSorted((first, second) => first.step - second.step).forEach(item => item.handler(event)),
        // Runs the timers queued so far, once each; the ones they queue wait for the next call.
        runTimers: () => timers.splice(0).forEach(callback => callback()),
        pendingTimers: () => timers.length,
        // Runs the animation frames requested so far, once each; the ones they request wait for the next call.
        runFrames: () => {
            const due = [...frames.values()];
            frames.clear();
            due.forEach(callback => callback());
        },
        el: (name, attributes, ...children) => new HTMLElement(name, attributes, ...children)
    };
}

// A reference to a .NET object, recording what the script reports to it.
export function dotnetRecorder() {
    const calls = [];
    return {
        calls,
        invokeMethodAsync: (method, ...args) => {
            calls.push([method, ...args]);
            return Promise.resolve();
        }
    };
}

// A MutationObserver double that a test fires by hand: every observer created is kept in `observers` with its
// target (null once disconnected), and `fire` calls back each one still watching, with no record.
export function installMutationObserver() {
    const observers = [];
    globalThis.MutationObserver = class {
        constructor(callback) { this.callback = callback; this.target = null; observers.push(this); }
        observe(target) { this.target = target; }
        disconnect() { this.target = null; }
    };
    const fire = () => observers.filter(observer => observer.target).forEach(observer => observer.callback([]));
    return { observers, fire };
}
