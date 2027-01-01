// What LyraCodeEditor and LyraDiffViewer use of a Monaco editor and its model, with the two habits of the real one that
// matter here: a text given to the model sends the caret back to its start, and every end of line is written as the model
// writes its own. The real editor is driven in a browser by eng/Test-LateTextProbe.mjs (--monaco).
export function monacoEditor(value = '', eol = '\n') {
    const listeners = new Set();
    const lines = offset => editor.text.slice(0, offset).split(eol);
    const as = text => text.replace(/\r\n|\r|\n/g, eol);
    const write = (kind, text) => {
        editor.written.push([kind, text]);
        editor.changed();
    };
    const model = {
        getValue: () => editor.text,
        getEOL: () => eol,
        getLanguageId: () => 'plaintext',
        getOffsetAt: ({ lineNumber, column }) => editor.text.split(eol).slice(0, lineNumber - 1).reduce((offset, line) => offset + line.length + eol.length, column - 1),
        getPositionAt: offset => ({ lineNumber: lines(offset).length, column: lines(offset).at(-1).length + 1 }),
        setValue: text => {
            editor.text = as(text);
            editor.select(0);
            write('set', text);
        },
        pushEditOperations: (before, [{ range, text }]) => {
            const at = (lineNumber, column) => model.getOffsetAt({ lineNumber, column });
            const [start, end] = [at(range.startLineNumber, range.startColumn), at(range.endLineNumber, range.endColumn)];
            editor.text = editor.text.slice(0, start) + as(text) + editor.text.slice(end);
            editor.select(0);
            write('edit', text);
        },
        dispose: () => { }
    };
    const editor = {
        text: as(value),
        // What .NET wrote: ['set' | 'edit', text]. Monaco keeps its undo steps with an edit, and forgets them with a set.
        written: [],
        selection: null,
        changed: () => listeners.forEach(listener => listener()),
        // The reader types, or takes the caret somewhere (offsets in the text).
        type: text => {
            const caret = editor.caret();
            editor.text = editor.text.slice(0, caret) + text + editor.text.slice(caret);
            editor.select(caret + text.length);
            editor.changed();
        },
        select: (caret, anchor = caret) => {
            const [start, end] = [model.getPositionAt(anchor), model.getPositionAt(caret)];
            editor.selection = { selectionStartLineNumber: start.lineNumber, selectionStartColumn: start.column, positionLineNumber: end.lineNumber, positionColumn: end.column };
        },
        caret: () => model.getOffsetAt({ lineNumber: editor.selection.positionLineNumber, column: editor.selection.positionColumn }),
        anchor: () => model.getOffsetAt({ lineNumber: editor.selection.selectionStartLineNumber, column: editor.selection.selectionStartColumn }),
        getModel: () => model,
        getValue: () => editor.text,
        getSelection: () => editor.selection,
        setSelection: selection => { editor.selection = selection; },
        getPosition: () => null,
        pushUndoStop: () => { },
        updateOptions: () => { },
        onDidChangeModelContent: listener => { listeners.add(listener); return { dispose: () => listeners.delete(listener) }; },
        onDidBlurEditorText: () => ({ dispose: () => { } }),
        onDidChangeCursorPosition: () => ({ dispose: () => { } }),
        dispose: () => { editor.text = null; }
    };
    editor.select(editor.text.length);
    return editor;
}
