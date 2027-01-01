// What the visual surface of LyraHtmlEditor tells .NET of the selection and of the elements around it.
import { elementOf } from './model.js';

// The element a range starts in; a range that selects exactly one element (a right-clicked note)
// starts in that element rather than in its parent.
export function startElement(range) {
    if (range.startContainer === range.endContainer && range.endOffset - range.startOffset === 1) {
        const selected = range.startContainer.childNodes[range.startOffset];
        if (selected?.nodeType === Node.ELEMENT_NODE) {
            return selected;
        }
    }

    return elementOf(range.startContainer);
}

// {"collapsed":bool,"ancestors":[{"tag","classes","data"}]}: the elements holding the start of the
// selection, innermost first, up to the surface, which is left out; null outside the surface.
export function describeSelection(surface) {
    const selection = document.getSelection();
    if (!selection || selection.rangeCount === 0) {
        return null;
    }

    const range = selection.getRangeAt(0);
    if (!surface.contains(range.commonAncestorContainer)) {
        return null;
    }

    const ancestors = [];
    for (let node = startElement(range); node && node !== surface && surface.contains(node); node = node.parentElement) {
        ancestors.push(describeNode(node));
    }

    return JSON.stringify({ collapsed: range.collapsed, ancestors });
}

// One element as .NET reads a selection node: tag, classes, data-* attributes, and a cell's spans.
export function describeNode(node) {
    const data = {};
    for (const attribute of node.attributes) {
        if (attribute.name.startsWith('data-')) {
            data[attribute.name] = attribute.value;
        }
    }

    const described = { tag: node.tagName.toLowerCase(), classes: [...node.classList], data };
    if (node.matches('td,th')) {
        described.colspan = node.colSpan || 1;
        described.rowspan = node.rowSpan || 1;
    }

    return described;
}

// The innermost element from the target up that matches the selector of an inline element.
export function inlineElementAt(state, target) {
    for (let node = target; node && node !== state.surface && state.surface.contains(node); node = node.parentElement) {
        if (state.inline.some(selector => matchesSafely(node, selector))) {
            return node;
        }
    }

    return null;
}

// A selector comes from an extension: one the browser refuses matches nothing.
export function matchesSafely(node, selector) {
    try {
        return node.matches(selector);
    }
    catch {
        return false;
    }
}
