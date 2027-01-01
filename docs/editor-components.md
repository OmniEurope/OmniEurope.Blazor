# Editors: WYSIWYG, word processing and code

The Editor family covers eleven components:

| Component | Role |
| --- | --- |
| `LyraHtmlEditor` | WYSIWYG editor with an HTML source face, extensible command bar, sanitised output; also serves as a light word processor. |
| `LyraCodeEditor` | Monaco code editor served by the host, with a fallback to a plain text area. |
| `LyraDiffViewer` | Comparison of two versions of a text with Monaco, two-pane fallback. |
| `LyraCodeViewer` | Read-only code, numbered, highlighted lines and links, copy button. |
| `LyraCodeBlock` | Command, snippet or token to copy; a secret stays masked until it is revealed. |
| `LyraUnifiedDiff` | Unified diff (`git diff`) drawn without Monaco, one collapsible block per file. |
| `LyraDocumentViewer` | Document converted by the host, read page by page: image pages or sanitised HTML, `data-oe-field` fields highlighted on the HTML pages, zoom and fit to width. |
| `LyraCharacterPalette` | Row of characters provided by the host (letters of the language being typed); a click returns the character without taking the focus away from an editor. |
| `LyraMailTemplateEditor` | Mail template: subject, `LyraHtmlEditor` body, variables inserted at the cursor, preview of the rendered mail; `LyraMailRenderer` renders the template on the server side for mail clients. |
| `LyraInkCanvas` | Freehand drawing area (mouse, stylus with pressure, finger): strokes in relative coordinates, pencil and eraser, colour, thickness, Undo, Clear, export as transparent PNG; shared drawing layer (stroke identifiers, `StrokeAdded`, `StrokesRemoved`) that the host transports itself between browsers. |
| `LyraDocumentEditor` | Minimal structured editor of a document converted by the host (neutral `LyraDocument` model): text modified in place, fields filled with the input of their type (text, date, list, number), drawing under a paragraph, change set reported to the host. |

`LyraHtmlEditor` produces sanitised HTML; `LyraMailTemplateEditor` makes a mail template of it; `LyraCodeEditor` edits plain text; `LyraCharacterPalette` provides characters to insert; `LyraInkCanvas` collects a drawing; `LyraDocumentEditor` modifies a document converted by the host; the other five display without editing.

## LyraHtmlEditor

### Two faces

`Mode` chooses the face displayed, two-way bound through `ModeChanged`:

- `LyraHtmlEditorMode.Visual` (default): the formatted document, edited in place in a
  `contenteditable` surface (`role="textbox"`, `aria-multiline="true"`) driven by `lyra-html-editor.js`. The surface
  is editable only once mounted by this script: rendered by Blazor before the script loads, it stays
  `contenteditable="false"` and `aria-busy="true"` until the end of the mounting, which opens it (except for a
  read-only or disabled editor) and sets `data-lyra-ready="true"`. This public signal is the one an
  application or its end-to-end tests wait for before typing (`.lyra-html-editor__surface[data-lyra-ready="true"]`),
  rather than an internal property of the surface.
- `LyraHtmlEditorMode.Source`: the HTML in a text area, with the sanitised preview of `ShowPreview`.
  There the commands surround the selected text with the corresponding tags.

The "HTML source" button of the bar switches from one face to the other; what had just been typed is
taken over before the change. A parent that does not bind `Mode` does not bring the face back when it
redraws: the parameter is followed only when it changes.

`Label` (`string?`) names the surface; without it, inside a `LyraFormField`, the surface (an editable element
that a `label for` cannot name) sets `aria-labelledby` on the label of the field (`{For}-label`).
`ReadOnly` lets the user read, select and copy without modifying: nothing can be typed, the bar is disabled,
the surface is announced `aria-readonly` and the source area is `readonly`, without dimming the editor; the
inline elements still react to clicks. `Disabled` takes precedence: nothing happens and the editor is
dimmed.

### Extensible command bar

The bar is the `Commands` list, rendered in order. Without a value, it is
`LyraHtmlEditorCommands.Default`: paragraph style (paragraph, headings 1 to 4), bold, italic,
underline, strikethrough, subscript, superscript, inline code, bulleted and numbered lists, indents, quote, code
block, link and link removal, four alignments, clearing of the formatting, undo, redo
and source toggle. `LyraHtmlEditorCommands.Document` is the word processor bar.

An application adds, removes or reorders commands by building its own list:

```csharp
private static readonly IReadOnlyList<LyraHtmlEditorCommand> Commands =
[
    .. LyraHtmlEditorCommands.Default,
    LyraHtmlEditorCommands.Separator,
    LyraHtmlEditorCommand.Create("signature", "Insert the signature",
        context => context.InsertHtmlAsync("<p>The case department</p>"), LyraIconName.Edit)
];
```

Each control of the bar carries the tooltip of the package (its name), without the native `title` of the browser,
which is slow to appear; `Description` adds under the name what the command is for, also given to
assistive technologies (`aria-description`). A long bar stays short: `Overflow = true` puts
a secondary command into the "⋮" menu at the end of the bar, and `ToolbarRows` limits the bar to a
number of rows, the buttons that would open one more row moving, from the end, into that menu
(they come back when the bar widens; the style, size and case lists stay in the
bar). `ToolbarLabels` displays the name next to the icon as long as the bar is at least 64 rem wide.

A built-in command needs only its `LyraHtmlEditorAction`: localised label and icon come
from the editor, and `Label` or `Icon` replace them. A `Custom` command receives a
`LyraHtmlEditorCommandContext`: `Html` (current value, recent typing included), `Mode`,
`InsertHtmlAsync` (at the cursor, replacing the selection), `SetHtmlAsync` (the whole value) and
`ExecuteAsync` (a built-in action). Everything a command writes goes through sanitisation and
history. A `Custom` command without `Execute` throws `InvalidOperationException`. Leading,
trailing or repeated separators are not drawn. The bar wraps by tool groups: a
separator opens the group that follows it and stays with it, so that no row ends with a
separator, and that of a group that starts a row is not drawn.

A host that modifies the document itself with its own script (structure, numbering) passes
`context.SurfaceElement` (the `ElementReference` of the surface, null in the source face) to that script, then
calls `context.CommitDomAsync()`: the editor rereads the surface, sanitises it with the allow list and
the policy of the extensions, makes it a history step and raises `ValueChanged` if the value changes. What
sanitisation removed also disappears from the surface, redrawn from the value. In the source face,
`CommitDomAsync` only takes in the text still held (see "When typed text reaches the host"). Outside a command (click on an inline note, accepted suggestion),
the host calls `LyraHtmlEditor.CommitDomAsync()` on the reference of the component (`@ref`), with the same
effect; the method itself goes through the renderer dispatcher and can therefore be called from a JS callback.
The script of the host then finds the surface by the `Id` of the editor.

A command without an icon displays its label as text; `context.SetHtmlAsync(...)` rewrites the whole
value, which covers a transformation of the entire document.

The toggle buttons carry `aria-pressed` according to the formatting at the cursor (bold, italic,
underline, strikethrough, subscript, superscript, code, lists, quote, code block, link, alignment), and the
style and size lists show the value at the cursor. They do not take focus with the mouse,
so that the selection stays in the document.

### Clipboard, paragraph and tables

Built-in actions of the visual face only (disabled in the source face), usable in `Commands`
or through `LyraHtmlEditorCommandContext.ExecuteAsync`:

- `Cut`, `Copy`, `Paste` (list `LyraHtmlEditorCommands.Clipboard`). Cut and copy go through the
  browser, with a fallback to the asynchronous clipboard (text only) if it refuses. Paste reads the
  asynchronous clipboard: the browser may ask for permission, a refusal pastes nothing, and the
  content goes through the same sanitisation (policy included) as Ctrl+V.
- `InsertParagraph`: splits the block at the cursor into two paragraphs, like Enter.
- Tables (list `LyraHtmlEditorCommands.Table`, which starts with `InsertTable`): `AddRowAbove`,
  `AddRowBelow`, `DeleteRow`, `AddColumnBefore`, `AddColumnAfter`, `DeleteColumn`, `MergeCellRight`,
  `MergeCellDown`, `SplitCell` and, outside this list, the `SetCellSpan` action (argument
  `lignesxcolonnes`, `2x3`; without an argument, the cell goes back to `1x1`). They act on the cell at the cursor, take
  the existing `rowspan`/`colspan` into account, and are active only with the cursor in a cell. A merge that
  would cut another merged cell changes nothing; the content of the absorbed cells joins the
  cell, separated by a line break. Deleting the last row or column removes the table.

Only `Copy` and `InsertTable` have a default icon; the others display their localised label, and `Icon`
sets one.

### Cursor position

`SelectionChanged` (`EventCallback<LyraHtmlEditorSelection>`) is raised in the visual face when the
cursor or the selection stops somewhere else (after 120 ms of calm, and only if the answer
changes). `LyraHtmlEditorSelection` carries `IsCollapsed` (a simple cursor) and `Ancestors`, the
elements that contain the start of the selection, from the nearest to the farthest, the surface
excluded: each `LyraHtmlEditorSelectionNode` gives `TagName` (lowercase), `CssClasses` and
`DataAttributes` (full keys, `data-eid`). `Closest("aside")` and `ClosestWithClass("akn-note")`
search in this chain. The surface computes nothing as long as nobody listens; the source face never
raises the event. A `Custom` command reads the last position through
`LyraHtmlEditorCommandContext.Selection` (null in the source face or without a listener).

`LyraHtmlEditorCommand.Pressed` (`Func<LyraHtmlEditorSelection?, bool>?`) makes a command a
toggle: its button carries `aria-pressed`, true when the function answers true for the current
position (null in the source face or before the first report). Such a command is enough to make
the surface report the position, even without `SelectionChanged`, and replaces the built-in
pressed state of an action.

```csharp
LyraHtmlEditorCommand.Create("note", "Note", InsertNoteAsync) with
{
    Pressed = selection => selection?.ClosestWithClass("akn-authorial-note") is not null
};
```

### When typed text reaches the host

`LyraHtmlEditor` (the body of `LyraMailTemplateEditor` included), `LyraCodeEditor` and an editable `LyraDiffViewer` do
not send each key: the text goes up once the typing paused (250 ms in the visual face, 150 ms in the source face and in Monaco). A host may rely on this:

- **Sent at once, before the page handles the act**: leaving the editor, a press anywhere on the page, Escape, a
  shortcut (Ctrl, Cmd or Alt with a key, so Ctrl+S) and a navigation inside the application (the browser's back and
  forward, a link, `NavigateTo`). A save button, a Ctrl+S handler or the page being left find the last
  words, whatever the binding, while the page still shows the record they were typed in. So does a `NavigationLock`, except
  for a `NavigateTo` called by code without an act of the reader (a timer): Blazor runs its handler before the browser is
  told, so it awaits `CommitDomAsync()` first. The navigation is told by the
  Navigation API of the browser (Chrome and Edge 102, Safari 26.2, Firefox 147); an older browser leaves the text to the
  removal, below.
- **On demand**: `await editor.CommitDomAsync()` takes in what was typed at once (`LyraHtmlEditor` in both faces, also
  right after a lock, `LyraMailTemplateEditor`, `LyraCodeEditor` and `LyraDiffViewer`). **A page that shows another record, changes the
  `@key` or removes the editor by code, without a navigation or an act of the reader (a timer, a message of the server), awaits
  it first**: it is the only way that keeps the last words with every binding. Saving in the host's own `Dispose` is too late to
  call it.
- **Never lost at a lock**: text typed before `Disabled` or `ReadOnly` was set (a save in progress) still reaches
  `ValueChanged`, just after the render that locks the editor. Nothing else changes the value of a locked editor.
- **At a removal by code that did not ask for it**, the text still waiting is asked from the page once the editor is gone, and handed to
  `ValueChanged` (`ModifiedChanged` for the diff), sanitised as usual, only when the bound member (`ValueExpression`,
  `ModifiedExpression` for the diff) proves that it belongs to the record it was typed in: it is read from the same
  object, that object is not a component, it holds the same string as before, and no other editor is bound to it.
  Otherwise the text is dropped and one warning is logged, without the text: losing the last words is accepted, writing
  them in another record is not. Another `Engine` or another face removes no editor: the text is always handed over.

  | Binding | Text still waiting at a removal by code |
  | --- | --- |
  | `var edited = current;` in the markup, then `@bind-Value="edited.Text"` | Handed over to its record |
  | `@bind-Value="current.Text"` | Handed over, or dropped once `current` names another record, or none |
  | Either of them, when another `@key` shows the same record in a new editor | Dropped: the package cannot tell it from a form object reused for the next record |
  | `@bind-Value="_text"`, a member of the page or of any component | Dropped: the field stays the same when the record changes |
  | A callback without expression (`ModifiedChanged="Save"`, `ValueChanged="Save"` of the mail template) | Dropped: nothing names the record |

  An immutable record replaced by the host as it removes the editor is another object. An object reused for one record
  after the other (one form model, loaded again each time) is no better than a member of the page: the package tells the
  change only by the text or by the next editor, so give each record its own object.
- **After such a removal**, the event comes once the editor, and perhaps its parent, are gone. The callback of a removed
  parent runs and its render request is ignored: it must not use what the parent already disposed. An exception thrown
  then, by `ValueChanged`, `ModifiedChanged` or an `EditContext.OnFieldChanged` handler, at once or later, is logged as an
  error and never ends the page. The removal itself waits for the page for two seconds at most; over a slower connection the
  text is handed over when it arrives, by the same rules. While the editor is there, a failure of `ValueChanged` goes unseen, as in any field:
  Blazor's `InputBase` does not wait for it.
- **A value the page gives to the same editor** is one of two things, told by its text alone: a new object proves nothing,
  since a save often answers with one.
  - **An answer** is the last text exchanged, or one the reader typed in the last 30 seconds, or the same text with other white space or other letter case (what
    a server does when it trims a text, adds a final new line or puts an upper case letter). The record is the same one,
    whatever the binding, and nothing typed is dropped. The editor shows the answer when the reader typed nothing since, with the
    caret between the same letters and Ctrl+Z still working. Otherwise **the letters stay where they are and the correction is not
    shown**: they go up after their pause, the record holds them without the correction, and the next save brings it. A
    value equal to the last text exchanged, an empty one included, changes nothing on screen.
  - **Another text** replaces what is on screen. What was typed over the former value and not taken yet, on its way to .NET
    included, is dropped with one warning. What the reader types in the new text, once it is on screen, is kept.
  - In `LyraDiffViewer`, changing `Original` alone leaves the modified text and what is being typed there.
- **After an answer to an older text** (a slow connection: the page puts back what it received two exchanges ago), the record
  has lost the last letters while the screen shows them: the editor sends them again at the next pause, a shortcut or a
  press. `ValueChanged` may then receive a text it already received, because the page replaced it meanwhile. Two cases
  show the older text instead, since the page may be cancelling: the reader has left the editor (a press on a Cancel
  button), or the page showed it by itself before (the text of the record as it was loaded). **A Cancel by a shortcut, that keeps the focus in the editor and
  puts back a text typed less than 30 seconds ago**, is taken for a slow answer: change the `@key` of the editor there.
- **Limit: a correction that changes more than white space and letter case** (a word replaced, a bad tag removed by the server) is
  another text: it is shown, and the letters typed after the text it corrects are dropped with a warning. The package cannot tell
  it from the next record. A page that corrects this much awaits `CommitDomAsync()`, then locks the editor (`ReadOnly`) while it saves.
- **Limit: two different records with the same text need a `@key`.** A page that goes from one to the other in one editor
  without a `@key` of the record gives the last words typed in the first to the second, without a warning: the package
  sees the same text and cannot tell. Two new records, both still empty, are the usual case. So is, more rarely, a next record
  whose text is one the reader typed in the former one within the last 30 seconds, white space and letter case aside. Write `@key="record.Id"` on
  the editor of every page that shows several records, or await `CommitDomAsync()` before the change.
- **Ctrl+Z after another record in the same editor**: the undo history goes with the former record when the editor
  is bound to a member of the record (`current.Text`) and the text is another one. It stays, and Ctrl+Z may bring the text
  of the former record into the next one, in `LyraHtmlEditor`, `LyraMailTemplateEditor` and the Monaco of `LyraCodeEditor` bound to a member
  of the page or, for the mail template, by a callback alone, and wherever both texts are the same: a `@key` of the record gives each its
  own history. `LyraDiffViewer` forgets its history with another text, and keeps it with an answer (above). An immutable record or a structure in
  which the page writes another text, not an answer, counts as another record: the history goes too.
- **During a cut connection** (Blazor Server): what is typed stays in the editor and goes up once the connection is back,
  without another key. That includes a text sent into a connection already dead before the page noticed it: it is sent
  again unless .NET answered. The source face, whose events .NET does not answer, sends again what it raised in the
  35 seconds before the cut showed, which covers the 30 seconds after which Blazor gives a silent connection up by default.
- **Not covered**: closing or reloading the tab, a circuit lost for good, and an editor removed by the server while the
  connection was cut: the text may be lost, without a warning.
- **A module of the host** (`InteropModulePath` of `LyraCodeEditor` and `LyraDiffViewer`, for example one that mounts Monaco in a
  frame) has the same duties:
  - `mount(host, dotnet, options, key)` and `mountDiff(host, dotnet, options, key)` keep the key; `dispose(host, key)` and
    `disposeDiff(host, key)` find the editor by it when `host` is null (the element left the page) and return the text typed and not
    reported yet, or null;
  - `takePending(host)` and `takePendingDiff(host)` return the same without removing the editor;
  - `setValue(host, value, anotherRecord, answered)`: `anotherRecord` empties the undo history. `answered` is null for another text:
    show it. Otherwise it is the text the value answers: when the editor holds neither `answered` nor the last value it
    was given, the reader typed since, so the module leaves the editor alone and, when `answered` equals `value`, reports
    what it holds again after its usual pause. In that last case it shows the value all the same when the editor no longer has the focus;
  - `setDiff(host, original, modified, answered)`: the same for the modified text; the original is always shown;
  - a text shown by the module keeps the caret between the same letters. `model.setValue` of Monaco sends it to the start.

  A module that ignores `answered` shows every value, as it did before: letters typed during a save can then be erased by the
  answer.

### Keyboard

In the surface: Ctrl+B, Ctrl+I, Ctrl+U (browser), Ctrl+Z to undo, Ctrl+Y or Ctrl+Shift+Z to
redo, Ctrl+K to open the link field, Tab and Shift+Tab to move from one table cell to
another (outside a table, Tab leaves the editor). In the link field, Enter applies and Escape closes.
History lives in .NET: a burst of typing (grouped by quarter second) and a command are
each one step, and the undo of the browser context menu is redirected to it too.

### Sanitisation and CSP

The value is always passed through the HtmlSanitizer allow list: text tags, headings, lists,
quotes, code, `http`, `https`, `mailto`, `tel` links (with `rel="noopener noreferrer"`), tables
(`colspan`, `rowspan`) and horizontal rule. The only presentation attribute accepted is `class`,
restricted to `lyra-align-left|center|end|justify` and `lyra-font-size-small|normal|large|xlarge`.
The presentation containers of a paste (`font`, `section`, `article`...) are removed while keeping
their text; a script, a style sheet, an embedded document or a form control goes away
with its content.

Paste and drop never go through as they are: the clipboard HTML is sanitised in .NET
before being inserted, plain text becomes escaped paragraphs. Alignment and size are
set as classes because the native commands would write a `style` attribute. The most common paragraph
joins (deletion at the start or end of a block, deletion or typing over a
selection that crosses blocks) and the pasting of blocks are done by the script itself, because
the editing engine of the browser creates styled `span` elements there, which a strict CSP rejects. A join
in a list or a table is left to the browser; it may then write a `style` attribute, rejected by
a strict CSP (reported in the console, never applied) and removed by the editor at the next
normalisation.

To display the value elsewhere with its alignments and sizes, place it in a container with the class
`lyra-rich-text`: the sheet of the package carries there the rules of the classes above and of tables,
quotes and code blocks.

### Sanitisation policy of the host

The policy of an extension (`LyraHtmlEditorExtension.SanitizerPolicy`, a `LyraHtmlSanitizerPolicy`)
widens the allow list for the markup specific to the host; an extension may carry only that,
and the policies of several extensions are merged. It applies everywhere the editor sanitises: bound value, typing, paste and drop,
`InsertHtmlAsync`, `SetHtmlAsync`, result of the commands, source face and its preview.

```csharp
private static readonly LyraHtmlSanitizerPolicy Policy = new()
{
    AdditionalTags = ["aside", "img", "colgroup", "col"],
    AdditionalAttributes = ["contenteditable"],
    AdditionalTagAttributes = new Dictionary<string, IReadOnlyList<string>> { ["img"] = ["src", "alt"] },
    AdditionalCssClasses = ["akn-authorial-note"],   // or AllowAnyClass = true
    AllowDataAttributes = true                       // all data-*
};


private sealed class PolicyExtension : LyraHtmlEditorExtension
{
    public override LyraHtmlSanitizerPolicy SanitizerPolicy => Policy;
}
// <LyraHtmlEditor Extensions="[new PolicyExtension()]" ... />
```

- `AdditionalAttributes` applies to every accepted element; `AdditionalTagAttributes` only to the
  named elements (above, `src` is still removed from a paragraph).
- The script of the surface follows the same policy when tidying the document: it keeps the accepted
  classes (all of them with `AllowAnyClass`) and no longer unwraps a `span` carrying another attribute.
  An accepted section element (`aside`, `figure`...) is never left inside a paragraph.
- The policy can never reopen what the CSP and safety forbid: `script`, `style`,
  `iframe`, `frame`, `object`, `embed`, `base`, `link`, `meta`, `template`, `svg`, `math`, controls and
  forms, `on*`, `style`, `srcdoc`, `action`, `formaction`, `http-equiv` attributes and namespaced
  names. Naming them throws `ArgumentException` when the editor renders rather than being ignored.
- The addresses of `href`, `src`, `cite`, `poster` and `longdesc` stay limited to `http`, `https`,
  `mailto`, `tel` or relative ones: a `javascript:` or `data:` address is removed. The only exception,
  `AllowImageDataUris` accepts an image carried by its `src` as `data:` (PNG, JPEG, GIF or WebP in
  base 64, on `img` only, which must be accepted); an SVG image is still rejected.
- The editor keeps the sanitiser built for a policy instance: a static instance
  avoids rebuilding it.

### Case, special characters, table import, blocks

Five built-in commands, to be placed in `Commands` like the others (none is in the bar by
default):

- `ChangeCase`: a list (uppercase, lowercase, title case) that rewrites the selected text
  text node by text node, hence without touching the bold, the links or the elements around.
- `InsertSpecialCharacter`: a panel of characters by category (common, currencies, arrows,
  mathematics, Greek, legal), with a search on the localised name; the chosen character is typed
  at the cursor (escaped in the source face). Escape in the search closes the panel, returns the focus to the
  surface and does not bubble up (a dialog that contains the editor stays open); the browser never empties
  the search field on this key (`lyra-html-editor.js` cancels that clearing). Reopening the panel resets
  the search.
- `ImportTable`: a file panel that reads a CSV or a TSV (quoted cells, doubled
  quotes, line breaks within a cell), plus the formats of the extension readers, shows a preview,
  offers the first row as a header (checked by default when it contains no number) and inserts the
  table at the cursor. 100 rows (plus the header) and 50 columns at most, 10 MB.
- `ShowBlocks`: a toggle that draws a dotted outline of each block of the document.
- `Highlight`: highlights the selected text (`mark` element, accepted by the allow list); with the cursor
  in a highlight, it removes it.

`ChangeCase` and `ShowBlocks` are disabled in the source face.

### Characters of the language being typed

`Characters` (`IReadOnlyList<string>?`, null by default, no palette) sets a `LyraCharacterPalette` under the
editing surface: the particular letters of the language the user is typing (é è ê à ç œ « » in French,
ä ö ü ß in German). The host provides the set, and changes it when the language changes; the package contains no
language table. A click types the character at the cursor through the text insertion of the surface, like a keystroke:
a single history step, `ValueChanged` raised. The palette appears only in the visual face, with a non-empty list and
an editable editor (neither `ReadOnly` nor `Disabled`); it carries `aria-controls` towards the surface.

```razor
<LyraHtmlEditor @bind-Value="Text" Characters="@(["é", "è", "ê", "à", "ç", "œ", "«", "»"])" />
```

### Extensions

`Extensions` (`IReadOnlyList<LyraHtmlEditorExtension>`): what an application adds to the editor, without
ever touching the surface itself. An extension is a class that derives
from `LyraHtmlEditorExtension` and overrides only what it needs; several apply in order.
Extensions are compared by instance: a parent may pass a new list again at each render.

| Member | Role |
|---|---|
| `Commands`, `ArrangeToolbar(toolbar)` | Commands brought; by default added after a separator, `ArrangeToolbar` can reorder the whole bar. |
| `SanitizerPolicy` | Merged with those of the other extensions (`LyraHtmlSanitizerPolicy.Merge`); widens only within the limits of any policy. |
| `Shortcuts` | `new LyraHtmlEditorShortcut("Ctrl+Shift+N", "nom-de-commande")`; Ctrl also means Cmd. Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z and Ctrl+K stay with the editor; a duplicate combination or a command that cannot be found throws an exception at render. |
| `InlineElements` | `new LyraHtmlEditorInlineElement(".note[data-marker]", context => ...)`: a click on the element (the nearest that matches) calls the function with the element (`Element`, `Text`); `SetTextAsync` (plain text, the element and its attributes kept), `ReplaceAsync` and `RemoveAsync` change it in one history step. |
| `ContextMenu` | Commands of the menu opened by right click or the menu key in the visual face, instead of that of the browser, served by the common menu engine of the package (`lyra-focus.js`). A right click on an inline element selects it, so that the commands act on it; `Enabled` is evaluated for the selection where the menu opens. |
| `TableReaders` | `new LyraHtmlEditorTableReader([".xlsx"], (nom, flux) => ...)`: rows of cells for a format that `ImportTable` does not read itself (a sheet read by a server). |
| `TracksSelection`, `OnSelectionChangedAsync` | Receives the cursor position, like `SelectionChanged`. |
| `SuggestsText`, `SuggestAsync(texteAvant)` | Proposes what comes next after the cursor when typing pauses (at least five characters before it in its text): displayed greyed out, Tab types it, Escape or any other key dismisses it; it never enters the value. The first extension that proposes wins. |
| `Proofreader` | Spelling or grammar proofreader of the host (`LyraHtmlEditorProofreader`), see [Proofreading](#proofreading). |

#### Proofreading

The editor contains neither engine nor dictionary: a `LyraHtmlEditorProofreader` of the host (Hunspell checker,
word list, grammar check) proofreads the text of the visual face. Nothing changes as long as no
extension provides one.

- The text goes block by block (paragraph, heading, list item, cell, quote), the inline markup
  being crossed (a bold word stays in its sentence), the non-editable elements (`contenteditable="false"`) and the
  text proposed after the cursor excluded. Each block carries its language: the `lang` attribute of the nearest
  element that has one, in the surface or around the editor, then that of the page.
- `CheckAsync` is called at mounting, then when typing pauses (700 ms), for only the
  blocks whose text has changed; it returns `LyraHtmlEditorProofreadingIssue` values (index of the text, start, length,
  `Kind`, `Message`). An exception of the proofreader discards its answer without touching the document. When nothing has been
  proofread (editor locked by `ReadOnly` or `Disabled`, source face, all proofreaders failing), no block
  is held to be correct: they are requested again at the next proofreading.
- The passages are underlined by named highlighters of the CSS Custom Highlight API (`lyra-proofreading-spelling`
  in the danger colour, `lyra-proofreading-grammar` in the information colour): the document is never modified and
  the value remains that of the user. A browser without this API underlines nothing.
- A right click (or the menu key) on an underlined passage opens the menu of the editor, even without `ContextMenu`:
  the `Message` of the passage, then the corrections of `SuggestAsync` (five at most, requested at opening, which
  keeps costly suggestions out of typing; closing the menu or removing the editor cancels the token of a
  request still in progress), "Ignore" (this passage, as long as its block keeps its text),
  "Ignore all" (`CanIgnoreAll`, `IgnoreAllAsync`) and "Add to dictionary" (`CanAddToDictionary`,
  `AddToDictionaryAsync`), followed by the commands of the extensions. A correction replaces the passage like a keystroke:
  a history step and `ValueChanged`. After "Ignore all" or an addition to the dictionary, everything is proofread again.

The context of a command (`LyraHtmlEditorCommandContext`) also offers, in the visual face:
`ReplaceClosestAsync(selecteur, html)` (replaces the nearest element around the selection, for
example a formula, and tells whether it found it), `GetSelectedTextAsync()` and `InsertTextAsync(texte)` (plain
text typed over the selection). The selection kept while a dialog was open counts. For a
cell, `LyraHtmlEditorSelectionNode.ColumnSpan` and `RowSpan` give its merge.

```csharp
public sealed class NoteExtension : LyraHtmlEditorExtension
{
    private static readonly LyraHtmlEditorCommand AddNote = LyraHtmlEditorCommand.Create(
        "add-note", "Add a note", context => context.InsertHtmlAsync("<span class=\"note\">Note</span>"));

    public override IReadOnlyList<LyraHtmlEditorCommand> Commands => [AddNote];
    public override LyraHtmlSanitizerPolicy SanitizerPolicy { get; } = new() { AdditionalCssClasses = ["note"], AllowDataAttributes = true };
    public override IReadOnlyList<LyraHtmlEditorShortcut> Shortcuts { get; } = [new("Ctrl+Shift+N", "add-note")];
    public override IReadOnlyList<LyraHtmlEditorInlineElement> InlineElements { get; } =
        [new(".note", context => context.ReplaceAsync($"<span class=\"note\">{WebUtility.HtmlEncode(context.Text)} (proofread)</span>"))];
}
```

### Word processing

`LyraHtmlEditor` serves as a light word processor with three settings, off by default:
`Sheet` lays a centred white page on a grey background, the toolbar stuck at the top (classes
`lyra-document-editor lyra-document-editor--sheet` on the frame); `ShowStatusBar` adds under
the editor a status bar with the number of words and characters (spaces included, `WordCount` and
`CharacterCount`) and two export buttons; `Commands="LyraHtmlEditorCommands.Document"` gives the bar
of a word processor (paragraph style, text size, bold, italic, underline, strikethrough,
lists, indents, alignments, table of three rows by three, link, clearing, history).
Without `Sheet` or `ShowStatusBar`, the editor is rendered alone, without a frame. The frame carries the accessible
name of the editor, "Word processor" by default with `Sheet`.

```razor
<LyraHtmlEditor @bind-Value="report" Label="Report" Sheet="true" ShowStatusBar="true"
                Commands="LyraHtmlEditorCommands.Document" FileName="report" Rows="20" />
```

- `ExportHtmlAsync()` renders a complete HTML file (`lang` of the current culture, `title` taken from
  `DocumentTitle`, otherwise from the first level 1 heading). The alignment and size classes
  become there the equivalent declarations on the elements, so that the file reads the same in
  a browser or a word processor; this file is handed to the user, never rendered in the
  page.
- `ExportTextAsync()` renders the plain text: blocks separated by an empty line, bullets as `- `, numbered
  lists as `1. `, cells separated by tabs.
- The buttons of the status bar download `FileName.html` and `FileName.txt` through
  `lyra-document-editor.js` (a `Blob` and a download link).
- `Disabled` locks the page, `Rows` gives its minimum height.

## LyraCharacterPalette: letters of the language being typed

A row of buttons, one per character provided by the host; a click raises `OnSelect` with the character.
`LyraHtmlEditor.Characters` sets one under the editor; on its own, it serves any field that the host fills
itself.

| Parameter | Role |
| --- | --- |
| `Characters` | Required, `IReadOnlyList<string>`: one character or grapheme per element (`"é"`, `"«"`, `"ß"`, a letter followed by a combining accent); empty elements are ignored. |
| `OnSelect` | `EventCallback<string>`, the chosen character in the displayed case. |
| `Label` | Accessible name of the bar; null gives the localised "Special characters". |
| `UppercaseLabel` | Accessible name of the uppercase toggle; null gives the localised "Uppercase". |
| `ShowUppercaseToggle` | True by default; false removes the toggle (Shift+click stays active). |

- Uppercase: the toggle (`aria-pressed`, ⇧ glyph) appears only if at least one character has a distinct
  uppercase form (`ToUpper` in invariant culture). When pressed, the buttons show and return the
  uppercase letters; Shift+click returns the uppercase form of a single character. A character without an uppercase form (punctuation, ß,
  which the invariant culture does not change) stays as it is. `IsUppercase` reads the state of the toggle.
- Focus: the `mousedown` of each button is neutralised, so that a click takes away neither the focus nor the
  selection of a neighbouring editor. With the keyboard: `role="toolbar"` and native buttons reached by Tab,
  activated by Enter or Space, like the bar of `LyraHtmlEditor` (no roving focus).
- Each button is named "Insert é" (`CharacterPaletteInsert`), in the 24 languages. Each target keeps
  44 px of width and, through a transparent layer, 44 px of height; the button itself follows the density.

```razor
<LyraCharacterPalette Label="German letters" Characters="@(["ä", "ö", "ü", "ß"])" OnSelect="Append" />
```

## LyraMailTemplateEditor and LyraMailRenderer: mail templates

A mail template is HTML of the editor in which variables are written `{{nom}}` (a letter, then letters,
digits, `_`, `.` or `-`). `LyraMailTemplateEditor` writes it; `LyraMailRenderer`, a static class without
a browser or style sheet, renders it on the server side with the real values, at the time of sending the mail.
The package sends nothing: `LyraMailRenderResult` goes to the sender of the application.

### The editor

| Parameter | Role |
| --- | --- |
| `Value`, `ValueChanged` | The body of the template (`@bind-Value`), sanitised HTML with its `{{variables}}`. |
| `Subject`, `SubjectChanged` | The subject of the template (`@bind-Subject`), plain text with its `{{variables}}`. |
| `ShowSubject` | True by default; false removes the subject field and the rendered subject above the preview. |
| `Variables` | `IReadOnlyList<LyraMailVariable>`: `Name`, `Label`, `SampleValue` (value of the preview, otherwise the label between square brackets), `Description` (added to the tooltip of the button). An invalid name throws `ArgumentException`. |
| `Theme` | `LyraMailTheme` of the preview, the one with which the mail will be sent; otherwise `LyraMailTheme.Default`. |
| `Label` | Name of the tabs; otherwise the localised "Mail template". |
| `Commands`, `Rows` | Bar and height of the body, like `LyraHtmlEditor`. |
| `Disabled`, `ReadOnly` | Lock the subject, the body and the variable and block buttons; the preview stays readable. |
| `OnSendTest` | Displays "Send a test": the mail rendered as it will be sent (`style` attributes, sample values, `LyraMailRenderResult`) is handed to the host, which sends it to whoever checks it in a real mail client; the package sends nothing. The button stays busy until the end of the task; without a handler, no button. |
| `OnSendTestError` | Receives the exception of `OnSendTest`; without a handler, it goes up to the renderer. |

- Variables: one button per variable ("Insert a variable", `Tag` icon, tooltip `{{nom}}`) writes the token
  at the cursor of the last field that had the focus, the subject or the body (the cursor that the editor remembers, its end
  if it never had any). A click leaves the focus where it is, so that the cursor does not move; with the keyboard,
  the button reached by Tab writes at the remembered cursor. In the source face of the body, the token is typed.
- Tokens: each `{{nom}}` of the body text is highlighted (background of the muted accent colour) by the CSS Custom
  Highlight API, like the proofreading passages: the document is not modified and the value remains the template;
  the block markers are highlighted too; the highlighting follows the typing and comes back with the visual face. A browser without this API highlights nothing.
  The address of a link is not text and is therefore not highlighted.
- Tabs: "Template" (the body) and "Preview", both panels staying rendered, so that the editor keeps
  its cursor and a variable can also be inserted from the preview.
- Preview: the mail rendered by `LyraMailRenderer` with the sample values, redone only when the template,
  the subject, the variables or the theme change, and only while the tab is displayed. It is drawn
  by `lyra-mail-preview.js` in a shadow root (the page sheet does not reach it), its declarations
  written by the server in `data-lyra-mail-look` and applied through the CSSOM (see the CSP contract); a link of
  the preview leads nowhere.

### The rendering

`LyraMailRenderer.Render(template, values, options)` returns a `LyraMailRenderResult`: `Html` (complete document),
`Text` (plain fallback text, each link followed by its address), `Subject` (on one line) and `MissingVariables`
(the names without a value, absent or null, each once, in order of appearance, replaced by nothing).
`FindVariables(template)` lists the variables of a template.

- Safety: the template is sanitised like the value of the editor; a value is written as text, never read
  as markup. The address of a link is never decoded: a variable that forms the whole address
  (`href="{{lien}}"`) is replaced by its value as is; a variable placed in a longer
  address (`https://exemple.eu/?q={{terme}}`) is replaced by its percent-encoded value
  (`Uri.EscapeDataString`), the rest of the address staying as written: a `%26` of the template keeps its meaning and
  a value adds neither parameter nor fragment. In both cases the resulting address is kept only if it
  is absolute `http`, `https` or `mailto`, the link losing its address otherwise.
- Layout: presentation tables, each style written on its element (Gmail and Outlook ignore
  style sheets and classes), alignment and size classes of the editor turned into declarations,
  card of `Width` pixels (600 by default, from 320 to 1200), held for Outlook by a fixed-width table
  in its conditional comments. No automatic dark mode, web font or media query: few
  clients follow them, and the mail reads the same without them.
- Options (`LyraMailRenderOptions`): `Theme`, `Subject` and `Preheader` (plain text with variables; the preview
  line of mail lists, hidden in the mail), `Language` (`lang`, otherwise the UI culture), `Width`.
- Theme (`LyraMailTheme`): literal colours, font and radius, since a mail client resolves
  no CSS variable. `LyraMailTheme.From(LyraThemePreset, LyraAppearance)` and `From(LyraThemePalette,
  LyraAppearance)` read them from a theme or a palette of the package, `FromTokens` from any set of
  `--lyra-*` tokens; an absent or non-literal token (`var()`, `color-mix()`) keeps the default value. The font
  is followed by Arial, Helvetica, sans-serif. A theme set by hand with a non-literal value makes
  the rendering throw `ArgumentException`.
  The banners take `Info`, `Success`, `Warning`, `Danger` (the frame) and their `…Subtle` (the background), read from
  `--lyra-color-info`, `--lyra-color-success`, `--lyra-color-warning`, `--lyra-color-danger` and their `-subtle` tokens.

### The blocks

Three blocks complement the text variables, all in static HTML of presentation tables, each style
written on its element, without script: Outlook (Word engine), Gmail and web clients draw them the same way.

| Block | Writing in the template | Rendering |
| --- | --- | --- |
| Action button | A paragraph that contains `{{#button nom}}`; its text (variables written) is the label. | One-cell table with `Accent` background, padded `display:inline-block` link in the `OnAccent` colour, radius of the theme; alignment of the editor (centred, right) carried over by `align`. The address is the value of `nom`, kept only as absolute `http`, `https` or `mailto` (otherwise the button loses its link, like a link). Empty label: no button. Plain text: "label (address)". |
| Banner | A paragraph that contains `{{#banner ton}}`, `ton` being `info` (default), `success`, `warning` or `danger`. | Table over the full width of the card, `…Subtle` background of the tone, 1 px frame of the tone on all four sides, `Text` text; the content of the paragraph (formatting and links) is kept. Empty paragraph: no banner. |
| Block variable | `{{nom}}` alone in its paragraph (or list item, cell, quote), `nom` being a key of `LyraMailRenderOptions.Blocks`. | The HTML fragment of the host, sanitised, in place of the paragraph (or inside the list item, the cell, the quote). Written in the middle of a line, the token takes the plain text of the fragment. |

- Declaration: the host passes its fragments in `LyraMailRenderOptions.Blocks` (`IReadOnlyDictionary<string, string?>`);
  a name present there is a block variable, a name of the values a text variable, always escaped; a
  name present on both sides makes `ArgumentException` be thrown. A null fragment renders nothing and appears in
  `MissingVariables`, like the missing address of a button.
- Sanitisation of the fragment, by an allow list specific to mails: text, list and
  table elements (`p`, `div`, `span`, `strong`, `em`, `ul`, `ol`, `li`, `table`, `thead`, `tbody`, `tr`, `th`, `td`,
  `caption`, `h1` to `h6`, `pre`, `code`, `hr`, `mark`, `small`…), `http`, `https`, `mailto` links (with
  `rel="noopener noreferrer"`), `href`, `colspan`, `rowspan`, `title` and `style` attributes, the latter reduced
  to the properties `color`, `background-color`, `font-weight`, `font-style`, `font-size`, `text-align`,
  `text-decoration`, `vertical-align`, `white-space`, `width`, `padding*`, `border*`. Are removed: scripts,
  `style`, `link`, `iframe`, `object`, forms, images, SVG, MathML, `on*` handlers, classes,
  identifiers, `data-*` attributes, and any `style` that contains `url(`, `expression(`, `@import`, a
  backslash or `javascript:`. Opaque colours are rewritten in hexadecimal (Outlook ignores `rgba()`).
  The declarations of the host follow those of the theme on each element, so that they take precedence.
- No injection through the values: the markers and block tokens are read in the template before the
  values are written, and the text of a fragment is never reread for tokens; a value that contains
  `{{#banner danger}}` is written as text.
- `FindVariables` also lists the block variables and the button addresses (not the banner tones).
  `MissingVariables` follows the order of appearance in the subject, the preheader then the body.
- Banner colours: a banner placed in the first paragraph makes the header of the mail. The backgrounds are set per tone
  with `InfoSubtle`, `SuccessSubtle`, `WarningSubtle` and `DangerSubtle`, the frames with `Info`, `Success`, `Warning`
  and `Danger` (`LyraMailTheme.Default with { WarningSubtle = "#fff3e0" }`).
- Block frame: `LyraMailTheme.BlockBorder` (`string?`, null by default) is the colour of a 1 px line with rounded corners,
  with padding, around each block that delimits an area: the banner and the fragment of a block variable alone in its
  paragraph, then placed in a full-width presentation table. Null, a banner keeps the frame of its tone and a block
  variable has none. The action button and the fragment written in the middle of a line are not framed. A non-literal
  colour makes `ArgumentException` be thrown. The theme carries these settings, so the preview of
  `LyraMailTemplateEditor` (`Theme`) shows them too.

```csharp
// A mail in the colours of the appearance of its recipient (their LyraAppearanceState, or their preferences read from the database).
var preset = appearance.Preset ?? LyraThemePresets.All[0];
var theme = LyraMailTheme.From(appearance.Palette is { } palette ? preset.With(palette) : preset);
var mail = LyraMailRenderer.Render(template.Body,
    new Dictionary<string, string?> { ["client"] = client.Name, ["file"] = record.Number, ["run.url"] = runUrl },
    new LyraMailRenderOptions
    {
        Subject = template.Subject,
        Theme = theme,
        // The table of the failed steps, rendered by the application; written {{steps}} alone in its paragraph.
        Blocks = new Dictionary<string, string?> { ["steps"] = failedStepsHtml },
    });
await sender.SendAsync(recipient, mail.Subject, mail.Html, mail.Text);
```

`ValueExpression` names the field bound to `Value`; `@bind-Value` gives it. It tells which record the last words belong to
when the editor is removed by code: see [When typed text reaches the host](#when-typed-text-reaches-the-host).

```razor
<LyraMailTemplateEditor @bind-Value="body" @bind-Subject="subject" Variables="variables" Theme="theme" />

@code {
    // "run.url" is offered for the action buttons, "steps" is inserted as a block.
    private readonly LyraMailVariable[] variables =
    [
        new("client", "Client"),
        new("run.url", "Run link") { Kind = LyraMailVariableKind.Link },
        new("steps", "Failed steps") { Kind = LyraMailVariableKind.Block, SampleValue = "<table><tr><td>build</td></tr></table>" },
    ];
}
```

## LyraCodeEditor

### Monaco at the host

`LyraCodeEditor` wraps Monaco (`monaco-editor`, AMD `min/vs` build) without embedding it: the
package contains only `lyra-code-editor.js`. The host serves the `min/vs` folder from its own
origin, at the address `MonacoPath` (default `lib/monaco-editor/min/vs`, relative to the base address of
the page); an address on another origin is rejected: a scheme (`https:`, `data:`, `blob:`, `javascript:`),
a leading `//` or a backslash, a space or a control character throw an `ArgumentException`
at render, and the loading script performs the same check. A relative path (`assets/monaco/vs`, `./vs`) or
an absolute one on the host (`/_content/x/vs`) remains accepted. Two reasons for this split:

- Monaco weighs about 14 MB, several times the 2 MB budget of the NuGet package;
- it does not work under the strict CSP of the package: it writes `style` elements at run time.

The policy of the page must therefore allow `style-src 'unsafe-inline'`. It is the only exception:
the workers are launched directly from `base/worker/workerMain.js` (and not through the `blob:` wrapper
that Monaco uses by default), so that `script-src 'self'` and `worker-src 'self'` are enough. A
`window.MonacoEnvironment` defined by the host is respected. Verified in Chromium with Monaco 0.52.2:
loading, typing, links, theme and JSON diagnostics (worker) without any violation under
`default-src 'self'; script-src 'self'; worker-src 'self'; style-src 'self' 'unsafe-inline'`; under
`style-src 'self'`, the editor mounts but its rendering is broken and the console records the rejected
styles.

Under the strict policy, choose `Engine="LyraCodeEditorEngine.PlainText"`: a text area,
without script. If the Monaco files do not load (absent, network down, 30 s timeout), the
component keeps its text area and says so in a status message; the value stays editable and bound.

With the automatic reload of `LyraNewVersionBanner` (`AutoReload`): Monaco types into a hidden text
area whose content it resets itself after each key, so that the banner would see nothing typed there. Each
change made by the reader (not a value pushed by .NET) therefore emits from the host element of the editor
the event `lyra-unsaved-input` (which bubbles up the document and goes out of a shadow root): the host element counts
as a modified field, forgotten by a navigation to another path that removes it from the page or by
`MarkSavedAsync` of the banner (its region, or the editor removed from the page). The text area of the
`PlainText` engine is an ordinary field, tracked like the others.

### Parameters

- `Language` (`string?`): Monaco identifier (`yaml`, `json`, `csharp`, `javascript`, `html`, `css`, `sql`,
  `markdown`, `plaintext`...), changeable on the fly; null, the editor is in `plaintext`.
- `ReadOnly`, `ShowLineNumbers`, `Wrap` (line wrapping), `TabSize`, `Label` (`string?`), `AriaDescribedBy`.
- `Disabled`: Monaco becomes read-only, the fallback text area is disabled and the editor is
  dimmed; the value no longer changes, whether Monaco is loaded or not.
- `Height`: CSS length (`20rem`, `320px`, `50vh`, `%`), set through the CSSOM; any other value throws.
- `ShowStatusBar`: line, column and language under the editor.
- `InteropModulePath`: same-origin JavaScript module that carries the interop of the editor. By default it is that of the package, which uses Monaco in the document of the host; a host can put its own module there, served from the same origin.
  Its `mount(host, dotnet, options, key)` and `dispose(host, key)` receive a key as their last argument: `host` is null
  in `dispose` when the element already left the page, and the key still names it, so the module keeps its hosts by key.
  The value returned by `dispose` is the text typed and not reported yet, or null: the editor hands it to
  `ValueChanged`. A module that returns nothing loses that text at removal, as before. `takePending(host)` returns the same
  text for `CommitDomAsync()`, which throws a `JSException` without it. A module that mounts Monaco in a frame
  hears neither the navigations nor the connection of the page there: on the `navigate` event of `window.navigation`, it
  reports the text of its frame (`takePending`, then `OnCodeChanged`) itself. What it sends during a cut connection is
  not sent again.
- Two-way bound value: typing goes up once it paused for 150 ms, and at once on loss of focus and in the cases of
  [When typed text reaches the host](#when-typed-text-reaches-the-host), removal included; a
  value changed by the application enters the undo history of Monaco instead of erasing it,
  without echo.
- Theme: follows the `data-lyra-theme` of the enclosing `LyraThemeScope` (light, dark, or system) and takes
  as its background the surface colour of the frame, so that a preset theme also repaints the editor.
  Monaco has only one theme per page: with several editors under scopes of different appearance, the
  last repaint wins.
- Localisation of Monaco: the current culture chooses the `nls.messages.*` bundle when Monaco provides
  one (German, Spanish, French, Italian, Japanese, Korean, Russian, Chinese).

### Links

`Links` receives `LyraCodeEditorLink(Name, Pattern)` values: each pattern is a JavaScript
regular expression applied line by line, whose first group (or the whole match) becomes a
Ctrl+click link. The link opens nothing: `OnLinkActivate` receives the name of the pattern, the linked text and the line.
It is the YAML link provider of a client application (`pipeline: nom`) made generic:

```razor
<LyraCodeEditor @bind-Value="Yaml" Language="yaml"
                Links="@([new LyraCodeEditorLink("pipeline", "^\\s*(?:-\\s*)?pipeline:\\s*[\"']?([\\w-]+)")])"
                OnLinkActivate="OpenPipeline" />
```

## LyraCodeViewer: numbered snippet

`LyraCodeViewer` displays read-only code, line numbers beside the text (never inside it,
a manual copy does not take them). `FirstLineNumber` (1 by default, brought back to 1 below) numbers
a snippet as in its file: lines 631 to 640 around a finding keep their numbers.
`HighlightedLines` (`IReadOnlyList<int>?`) and the numbers reported by `OnLinkActivate` count the same way.
`OnCopy` (`EventCallback<bool>`) is raised after a copy, with the acceptance of the clipboard;
`LyraCodeViewer` and `LyraCodeBlock` share the same header (title and copy button).

`ActionsContent` adds buttons to the header, `SidePanelContent` sets a panel beside the code (named
by `SidePanelLabel`). `ShowCopy` (true by default) and `ShowWrapToggle` show or hide the Copy and
Line wrap buttons. `Language` is, as everywhere in the family, the identifier of a language (`string?`, `plaintext`
when null); `LyraCodeBlock.Code` is a `string?` (null means empty) and `LyraCodeBlock.Inline` displays the code
within a line of text.

`EmptyText` (`string?`) says what an empty code shows; null, the localised text of the package ("Nothing to show."). `WrapChanged` (`EventCallback<bool>`) is raised when the line wrap button is pressed, and `Wrap` is bound with `@bind-Wrap`. `CopiedFeedbackDuration` (`TimeSpan`, 2 seconds by default) sets how long the copy button shows its result.

```razor
<LyraCodeViewer Code="@Excerpt" Title="src/Service.cs" FirstLineNumber="631" HighlightedLines="@([635])" />
```

## LyraDiffViewer

`LyraDiffViewer` compares two versions of a text with the Monaco diff editor, side by side
or in one column (`Unified`), the changes marked line by line and within the line. It shares the
Monaco of `LyraCodeEditor` and its conditions: the host serves `min/vs` at `MonacoPath` and allows
`style-src 'unsafe-inline'`. Under the strict policy, `Engine="LyraCodeEditorEngine.PlainText"` shows
the two texts in two named panes, without the differences marked; this is also what is displayed
while Monaco is loading and, with a status message, if it does not load.

- `Original`, `Modified` and `ModifiedChanged`: the modified text is editable only if `ReadOnly` is
  false (it is true by default: a comparison is first of all a view, an editing screen sets it to false); the original never is. `Disabled` also locks the modified text,
  `ReadOnly` false included (Monaco read-only, fallback pane disabled), and dims the comparison. A modification goes up as in
  `LyraCodeEditor`, without echo.
- `ModifiedExpression`: the field bound to `Modified`; `@bind-Modified` gives it. It tells which record the last words
  belong to when the viewer is removed by code: see [When typed text reaches the host](#when-typed-text-reaches-the-host).
- `Language` (`string?`, `plaintext` when null), `Unified`, `Height` (CSS length set through the CSSOM, any other value throws), `Label`
  ("Comparison"), `OriginalLabel` ("Before") and `ModifiedLabel` ("After"); texts and options
  change on the fly.
- Navigation between the changes: `GoToNextChangeAsync()` and `GoToPreviousChangeAsync()` (request
  of a client application, acceptance review R-100) move the Monaco diff editor to the
  next or previous change (`goToDiff('next' | 'previous')`) and display it, so that a page
  wires its own buttons in its own bar. When Monaco is not mounted (loading,
  `PlainText` engine, failure), when the component is destroyed or when the circuit is lost, they do nothing and
  throw nothing. `ShowNavigation` (`bool`, `false`) draws above the comparison a small bar of
  two icon-only buttons (ghost `LyraButton`, small, up and down chevrons), named and given the tooltips
  "Previous change" / "Next change" (keys `DiffViewerPreviousChange` and
  `DiffViewerNextChange`, translated into all the shipped languages), disabled as long as Monaco is
  not mounted. The library adds no keyboard shortcut: only the navigation keys that
  Monaco itself binds in its diff editor apply, once the editor has focus.
- `FillAvailableHeight` (`bool`, `false`, named like `LyraDataGrid.FillAvailableHeight`; request of a
  client application, acceptance review R-101): the component takes the free height of its parent (a block that has
  a height, or a flex container in a column), itself laid out in a column: the `ShowNavigation` bar at the top,
  the comparison (the Monaco host element, or the two fallback panes) on the rest. `Height` then becomes the
  minimum height of the comparison (20rem when null): below it, the component keeps this
  floor and it is the parent that scrolls. The class is `lyra-diff-viewer--fill`, no inline style;
  Monaco lays itself out again when its box changes size (`automaticLayout`, already active at mounting, no
  observer added).
- `InteropModulePath` (`string`, module of the package by default; same role as on `LyraCodeEditor`): the
  same-origin JavaScript module through which the component loads, mounts and drives the diff
  editor. Under a strict style policy, the host puts there a module that mounts Monaco in a frame
  with its own policy. The module exports `setHeight(root, height)`, `load(basePath, culture, timeout)`
  (promise: Monaco available or not), `mountDiff(host, dotnet, options)` (mounted or not; `options` carries
  `original`, `modified`, `language`, `readOnly`, `inline`, `originalLabel`, `modifiedLabel`),
  `setDiff(host, original, modified)`, `configureDiff(host, options)` (same keys, texts null),
  `goToDiff(host, 'next' | 'previous')`, `takePendingDiff(host)` (for `CommitDomAsync()`) and `disposeDiff(host)`, which
  both return the modified text typed and not reported yet, or null, `configureDiff` sends such a text back before it answers when it sets `readOnly`, and the module sends the modifications back through
  `dotnet.invokeMethodAsync('OnModifiedChanged', value)`. `mountDiff` and `disposeDiff` also receive a last argument, a
  key: `host` is null in `disposeDiff` when the element already left the page, and the key still names it. A path that leaves the origin of the page throws,
  with the rule of `MonacoPath`.
- The component is a named `group`; each fallback pane is a named `section` whose text takes
  focus to be scrolled with the keyboard. The theme follows the enclosing `LyraThemeScope`.
- The `DotNetObjectReference` of the bridge is released and the editor destroyed when the component
  is destroyed; a component destroyed while the script is loading releases the module at once.
- Evidence: `DiffViewerComponentTests` (panes, fallback input, height, loading, failure, mounting,
  updates, switch to plain text, release) and `DiffViewerNavigationTests` (navigation
  methods, `ShowNavigation` bar, `FillAvailableHeight`, .NET side with a simulated module). Monaco
  itself has not been exercised in a browser for this component: the showcase shows it in plain text
  (navigation buttons disabled).

## LyraCodeBlock: command or secret to copy

`LyraCodeBlock` displays read-only a block of code, a command or a token, with a button that
copies it to the clipboard; the result is announced by a polite live region. A secret is masked on
screen (its first and last characters kept, to recognise it) until the button that reveals it;
the copy always takes the whole value. `Title` names the block (class `lyra-code-block__title`) and
`OnCopy` reports each copy. The copy goes through `lyraInterop.js`: the asynchronous clipboard
API, or a hidden text area and the copy command when it is refused.

`Secret` (false by default) masks the value on screen until the button that reveals it, the copy always taking the whole value, and marks the code `data-lyra-sensitive`, which makes the capture of a bug report blank it, shown in clear or not; `VisibleCharacters` (4 by default) says how many characters stay visible at each end while it is masked; `CopiedFeedbackDuration` (`TimeSpan`, 2 seconds by default) sets how long the button shows the check mark after a copy.

`AnsiMode` (`LyraAnsiMode`, `Render` by default, as on `LyraLogViewer`) says what the block does with the ANSI sequences of a command output
(`systemctl`, `docker`): `Render` draws the colours and attributes, `Hide` removes the sequences without drawing anything, `Raw` shows the text as written.
A code without sequences does not change in any mode. The copy button takes the text without sequences in `Render` and in `Hide`, and the raw text in
`Raw`; a `Secret` stays masked in all modes, without a visible sequence, and its copy follows the same rule. `Inline` and `Wrap` apply to ANSI
content as to any other. See [data-components.md](data-components.md) for `LyraAnsiText` and `LyraAnsi`.

## LyraUnifiedDiff: unified diff without Monaco

`LyraUnifiedDiff` draws a unified diff (plain text of a `git diff`, or files already parsed by
`LyraUnifiedDiffParser`) without Monaco or inline style: one collapsible section per file with its
path, what happened to it and its numbers of added and removed lines, then its hunks with the
before and after numbers side by side and the added and removed lines tinted. A malformed hunk
header (numbers outside an `int`) is ignored. It therefore works under the strict CSP policy.
`ExpandedByDefault` (true by default) opens each file section; `FileActionsTemplate` adds
actions to the header of each file.

`Diff` (`string?`) receives the text of the diff; it is ignored when `Files` (`IReadOnlyList<LyraDiffFile>?`) is given, which serves to pass files already read by `LyraUnifiedDiffParser.Parse` or built by the host. `Collapsible` (true by default) allows each file to be collapsed by its header. `EmptyText` (`string?`) says what an empty diff shows; null, the localised text of the package ("No changes.").

## LyraInkCanvas: freehand drawing

`LyraInkCanvas` is a drawing area: the mouse, the stylus (with its pressure) or the finger trace
lines on a `<canvas>`, which the component keeps as a list of strokes and can export as a transparent
PNG. A small module (`lyra-ink-canvas.js`) reads the pointer events (`touch-action: none`
in the style sheet, pointer captured so that the stroke continues outside the canvas) and draws;
.NET keeps the value. No inline style, no inline script: the size of the area goes through
custom CSS properties set by the script (CSSOM), like the other components with an adjustable height.

### The stroke: `LyraInkStroke` and `LyraInkPoint`

`LyraInkStroke(Color, Width, Points)` is an immutable record, with an `Id` property (`string?`, `init`,
`null` by default, see "Shared drawing"); `LyraInkPoint(X, Y, Pressure)` is a point of it. `X` and `Y` are **relative** to the area, from 0 (left edge, top edge) to 1 (right edge, bottom edge): a
stroke does not depend on the size at which it was drawn, and is redrawn identically after a
resize. `Pressure` (`double?`, from 0 to 1) is the pressure of the stylus; `null` for a mouse or a
finger. A pressure of 0.5 traces the line at the thickness of the stroke, less pressure thins it, more thickens it.
A stroke of a single point is a dot (a click).

`Width` is the thickness in CSS pixels **for an area `LyraInkStroke.ReferenceWidth` wide (600 pixels)** and
follows the width of the area: on an area of 300 pixels, `Width = 2` traces a line of 1 pixel; on an area
of 1200 pixels, of 4 pixels. The drawing thus keeps its appearance at any size, like an image. At export,
an image `w` pixels wide receives lines of `Width × w / 600` pixels. `Color` is a CSS colour
(`#1a73e8`, `rgb(0 0 0)`, `navy`) or `LyraInkStroke.ThemeColor` (`currentColor`), the text colour of the theme,
which follows a theme change (light or dark) without the drawing being redone.

### Parameters

- `Value` (`IReadOnlyList<LyraInkStroke>`, empty by default, never `null`) and `ValueChanged`: the component never
  modifies the list received, it raises a new one at each stroke, eraser removal, undo and
  clearing of the drawing, and draws the one the host gives when it is not the one it last raised. Without
  a binding, it keeps its drawing.
- `Tool` (`LyraInkTool`: `Pen` by default, `Eraser`) and `ToolChanged`: what the pointer does. With `Eraser`, it
  draws nothing: it follows a path, and on release each **whole** stroke that the path touched is removed,
  in a single `ValueChanged`. A stroke is touched when the path passes within less than half of its drawn width
  (the one that the stylus pressure gives it per section) plus a tolerance of 5 CSS pixels; the path is swept
  segment by segment, so a fast gesture does not skip a thin stroke, and a simple click on a stroke removes it. The
  touched strokes fade during the gesture. The test is done in the script, in pixels, on the geometry of the
  strokes; .NET receives the touched indices and the number of strokes that the script holds, checks them against its own
  list (list given by the host in the meantime, index out of bounds: nothing is removed and the script receives the current
  strokes) then removes. `ReadOnly` and `Disabled` block the eraser like the pencil; the keyboard does not change. The
  toolbar offers the pencil and the eraser (two `LyraToggleButton` with `aria-pressed`, icons `Edit` and `Eraser`); a
  choice in the bar replaces the parameter until it changes, like the colour. The cursor of the eraser is a
  circle (`data:` image of the style sheet, allowed by `img-src` of the CSP contract, `cell` as a fallback), without inline style.
- `StrokeAdded` (`EventCallback<LyraInkStroke>`): a stroke drawn **on this area**, raised after `ValueChanged`
  (it is the last of the new list, with its `Id`). `StrokesRemoved` (`EventCallback<IReadOnlyList<LyraInkStroke>>`):
  the strokes removed by the area, in drawing order, after `ValueChanged`, whatever the gesture (eraser, Ctrl+Z,
  Delete, toolbar, `UndoAsync`, `ClearAsync`). Neither is raised for a `Value` given by the host, nor
  for a rejected stroke (locked area, malformed stroke).
  Exception to the event convention (`On` + subject + verb, [public-api-conventions.md](public-api-conventions.md)):
  `StrokeAdded` and `StrokesRemoved` keep the names requested by a consuming application for shared drawing
  (owner's decision of 2026-11-18, API contract of PLAN-002).
- `Color` (`string?`): the colour of the next strokes; `null` (default) for the text colour of the theme.
  `StrokeWidth` (`double`, 2 by default, above zero): their thickness, at the reference width. The
  colour field and the slider of the toolbar replace them until the parameter changes.
- `Width` and `Height`: the size of the area, CSS lengths validated like those of `LyraLogViewer.Height`
  (digits, unit in lowercase; `Width`: `px`, `rem`, `em`, `ch`, `vw`, `%`, above zero; `Height`: `px`,
  `rem`, `em`, `vh`, `%`); another value throws `ArgumentException`. By default 100% wide and 12rem
  high. `AspectRatio` (`double?`, width divided by height) replaces `Height`: the height follows the width
  (3 for a signature frame three times wider than high); a value that is not a number above
  zero throws `ArgumentOutOfRangeException`.
- `ShowToolbar` (true by default): the toolbar above the area, with the components of the package:
  colour (`LyraColorPicker`), thickness (`LyraSlider`), Undo and Clear (`LyraButton`).
- `Disabled`: nothing is drawn, the toolbar is disabled and the area leaves the tab order. `ReadOnly`:
  the drawing stays visible and focusable, nothing is traced, undone or cleared, the toolbar is
  disabled (same contract as the other input components).
- `Label` (`string?`): the accessible name of the area; `null` gives the localised text "Drawing area".

### Methods

- `UndoAsync()` removes the last stroke drawn on this area that is still in the drawing (failing that, the last
  stroke of the drawing: on its own, the behaviour is the previous one) and `ClearAsync()` removes them all, each raising
  `ValueChanged` then `StrokesRemoved`; on an empty drawing, nothing. These are the methods of the host: they also work in
  `ReadOnly` or `Disabled`.
- `ExportPngAsync(int width, int height, CancellationToken cancellationToken = default)` draws the strokes on a **transparent** background and returns the bytes of a
  PNG of `width` by `height` pixels (1 to 8192, otherwise `ArgumentOutOfRangeException`). The relative positions
  are stretched over the image: giving the ratio of the area keeps its proportions. A stroke in the theme colour
  is written **in black** (an image has no theme). `ExportDataUrlAsync(int width, int height, CancellationToken cancellationToken = default)` returns the same
  image as a `data:image/png;base64,…` address. The export requires the script: called after the end of life of the
  component, it throws `ObjectDisposedException`. The token cancels the export, before or during the drawing by the script: `OperationCanceledException`, no partial result.

### Shared drawing

The area transports nothing: the host sends what it reports to the other browsers (SignalR, WebSocket, other) and gives
it back the result through `Value`.

- **Identifier.** `LyraInkStroke.Id` (`string?`) is set by the area on each stroke it draws, a new `Guid` as
  32 hexadecimal digits (`Guid.NewGuid().ToString("N")`); a stroke built by the host keeps the identifier the host gives
  it, or `null`. The area does not check uniqueness and never rewrites an identifier. It only uses those of the
  strokes it has drawn (to undo); the equality of the record compares `Color`, `Width`, `Id` and `Points` (by
  reference): two strokes drawn on an area are never equal, and it is `Id` that must be compared to recognise a
  stroke from one browser to another.
- **Sending.** `StrokeAdded` gives the stroke to send, `StrokesRemoved` the strokes to have removed (by their `Id`) at the
  others. **Receiving.** The host builds the list (its own plus the stroke received, or without the removed strokes) and gives it through
  `Value`: the area draws it without raising either `StrokeAdded` or `StrokesRemoved`, which prevents a received stroke from being sent back as
  an echo.
- **Undoing.** Ctrl+Z, the button and `UndoAsync` remove the last stroke **drawn on this area** that is still in the
  drawing: a user does not undo the stroke that another one traced after theirs. Without a stroke of its own (an area that drew nothing,
  or whose strokes disappeared from a list given by the host), it is the last stroke of the drawing, as in standalone use. The
  eraser, for its part, removes any stroke touched, one's own or that of another.
- **Transparent background.** Nothing in the area paints a background: the canvas is transparent between the strokes (the PNG export too).
  Only the frame has a background and a border (complete, on all four sides); to lay the area over an image or a video, a
  class of the parent sets the CSS properties `--lyra-ink-background` (background of the frame, `transparent` to remove it; by
  default the card or surface background of the theme) and `--lyra-ink-border-color` (colour of the frame border, by default
  `--lyra-color-border`); `Class` also gives a class to the root of the area. No inline style is needed:
  `.ma-video .lyra-ink-canvas { --lyra-ink-background: transparent; }` is enough.

### Keyboard and accessibility

The area is a `role="img"` named by `Label` and described by a hidden help text; it is focusable (Tab, and a
press on it gives it the focus). When it has the focus, **Ctrl+Z** (Cmd+Z) undoes the last stroke (the last stroke drawn here, see "Shared drawing") and
**Delete** clears the drawing, whatever the tool; each action, the eraser included ("Strokes erased"), is announced in a `role="status"` area. The buttons of the toolbar
(pencil and eraser with `aria-pressed`, undo, clear) are in the tab order and named (name and tooltip). The Clear button
has carried the `Delete` icon (trash can) since the eraser took the `Eraser` icon. The colours come from the tokens of the theme
(light and dark); the drawing is redrawn when the theme, the colour scheme of the system or the size of the
area changes. The texts (area, help, toolbar, pencil, eraser, colour, thickness, Undo, Clear, announcements) are localised
in the 24 languages of the package.

### Limits

The trace is smoothed by curves between the points (mouse, finger) or segment by segment with the pressure
(stylus); the eraser removes whole strokes, never a part of a stroke; there is neither redo nor selection of a stroke. Multi-finger drawing
is not supported: only the primary pointer traces.

## LyraDocumentViewer: document page by page

`LyraDocumentViewer` shows, read-only, a document that the host has converted: the component knows no file format. `Pages` (`IReadOnlyList<LyraDocumentPage>`) carries the pages in reading order; each `LyraDocumentPage(Number, ImageUrl, Image, Html, WidthPt, HeightPt)` has exactly one source: the address of an image (`ImageUrl`), the bytes of a PNG (`Image`, drawn through a `data:` address: the host allows `data:` in `img-src`) or HTML (`Html`). A page without a source, with two sources, with a number below 1, with bytes that are not a PNG or with a size that is not a positive number makes `ArgumentException` be thrown, which names the page. The list is reread when the parameter receives another list: replace it, do not modify it in place. `WidthPt` and `HeightPt` (points, 595.3 by 841.9 for an A4 page) give the size of the page; without them, an image keeps its own width and HTML takes an A4 width. `Label` (`string?`) names the pages area, "Document" when null; each page is a group named "Page n sur N".

**HTML sanitised a second time.** The HTML of the host goes through the allow list of the package (that of `LyraHtmlEditor`, see `LyraHtmlSanitizerPolicy`) augmented with a single attribute, `data-oe-field`. A script, a handler attribute (`on*`), a `style`, an embedded frame or a `javascript:` address are removed; a tag that is not allowed disappears. `SanitizerPolicy` (`LyraHtmlSanitizerPolicy?`) widens this list (images, classes, attributes) and merges with the default list; it can never allow what no policy allows (a forbidden name throws `ArgumentException`). The HTML is not written as markup: it is drawn element by element in the render tree, so that no text of the document is read as markup. Since `style` is removed, a converter that needs classes declares them in `SanitizerPolicy.AdditionalCssClasses` and provides them through the sheet of the application.

**Fields.** An element with `data-oe-field="tag"` is a field: highlighted, focusable (`tabindex="0"`), it displays its label in the tooltip of the package (`data-lyra-tip`, the same engine as the rest of the package) on hover and on focus, and raises `OnFieldClick` (`EventCallback<string>`, with the tag) on click and on Enter. `FieldLabels` (`IReadOnlyDictionary<string, string>?`) gives the label of each tag; an absent tag or an empty label displays the tag itself. `HighlightFields` (true by default) set to false draws a document without fields and never raises `OnFieldClick`. **The fields exist only on the HTML pages**: the image of a page has no field coordinates, nothing is highlighted or clickable there (request of the client application, PLAN-010). Nested fields each raise their own tag; a link inside a field also raises the field.

**Zoom and fit.** `Zoom` (`double`, 1 = 100%, from 0.25 to 4, 1 if it is not a number) and `ZoomChanged` apply to images and to HTML in the same way (the CSS `zoom` property of each page). `Fit` (`LyraDocumentFit`, `Width` by default): with `Width`, the zoom is computed by `lyra-document-viewer.js` so that the widest page fills the area, at each resize and at each image loaded, then reported by `ZoomChanged`; with `None`, the page stays at the `Zoom` of the reader. `FitChanged` is raised when the toolbar changes the fit: the fit button sets it to `Width`, a zoom in or out sets it to `None` (the steps fall on multiples of 25%). A `Zoom` that the host changes ends the fit and takes the value; a `Fit` that the host changes is taken as is. `ShowToolbar` (true by default) shows zoom out, zoom in, fit to width (toggle button, `aria-pressed`) and the "Page n / N" indicator; the page in view is the page that fills the most of the area, reported by the same script on scroll.

The difference from `LyraImage.Fit` is intentional: `LyraImageFit` says how an image fills its frame (`Contain`, `Cover`, `Natural`), `LyraDocumentFit` says whether the zoom follows the width of the viewer. The script writes only the CSSOM (`--lyra-document-zoom` on the area, `--lyra-document-page-width` and `--lyra-document-page-height` on each page), never a `style` attribute: the strict CSP holds. The colours are tokens (light and dark themes without a rule of their own); `--lyra-document-viewer-height` (40rem) caps the scrolling area, `--lyra-document-background` and `--lyra-document-page-background` replace the desk and the paper.

```razor
<LyraDocumentViewer Pages="@Pages" FieldLabels="@Labels" @bind-Zoom="Zoom" OnFieldClick="OpenField" />
```

Limits: the tooltip of a field opens with the keyboard as with the mouse (visible focus), but touch has not been tested on a real screen. The computation of the fit and of the page in view is verified by tests of the script (`tests/js/document-viewer.test.mjs`); the showcase page shows them, but no browser probe measures them yet, and the script stays outside the JavaScript coverage of the probes as long as no probe exercises it.

## LyraDocumentEditor: structured document

`LyraDocumentEditor` is a minimal structured editor for a document that the host has converted: the component knows no file format and the package references no document library (the host turns its document, for example a word processing file, into a `LyraDocument`, then applies the change set back). It has neither a formatting bar nor paragraph editing: you modify the text of the runs, fill in fields, draw under a paragraph.

**The model.** `LyraDocument(Blocks)` carries `LyraDocumentBlock(Id, Inlines, Drawing?)` values (a paragraph). A paragraph is a sequence of `LyraDocumentInline`: `LyraDocumentRun(Id, Text, StyleKey?)`, a run of text, or `LyraDocumentField(Id, Tag, Label, Kind, Value?, Items?, AllowFreeText)`, a field. `Kind` is a `LyraDocumentFieldKind` (`Text`, `Date`, `List`, `Number`). A value is always a string: a date is written `yyyy-MM-dd`, a number in invariant culture (`1250.5`), a list value is one of the `Items` (or any text when `AllowFreeText` is true). `LyraDocumentDrawing(Strokes, WidthPt, HeightPt)` is a drawing of `LyraInkStroke` values on a sheet whose size is in points. The identifiers are those of the host, unique in the document (blocks among themselves, runs and fields together): the change set takes them over, never an index. The model is checked when the document arrives: an empty or duplicate identifier, a list field without items that does not accept free text, a value that does not suit the type of the field, a drawing without a usable size throw an `ArgumentException` that says what to fix, `null` an `ArgumentNullException`. The component never modifies the document received.

**The text.** A run is modified in place, as plain text on a single line (`contenteditable="plaintext-only"`, `"true"` in a browser that does not know this value): Enter does nothing, a paste or a drag and drop inserts the plain text of the clipboard, line breaks replaced by spaces. `lyra-structured-document.js` rereads the text at each input and when leaving the run; .NET draws the text only once per document, so that a render never overwrites what the reader has typed. `StyleClasses` (`Func<string, string?>`) gives the CSS class of a run from its opaque `StyleKey`: this is rendering, the change set does not mention it.

**The fields.** A field is a badge (label and value, "to fill in" without a value) that opens, on click, Enter or Space, a `LyraPopover` bubble with the input of its type: `LyraTextBox` for `Text`, `LyraDatePicker` for `Date` (its calendar unfolds in the bubble), `LyraNumeric` for `Number`, `LyraDropDown` over the `Items` for `List`, `LyraAutocomplete` over the `Items` when `AllowFreeText` is true. A choice applies as soon as it is made (a text or a number as it is typed) and the bubble stays open; Escape or a click outside closes it, Escape returning the focus to the badge. `Culture` (null by default: the culture of the page) sets the date and the number of the badge, and it is passed to the date picker (text written and read, names of months and days, first day of the week) and to the numeric field (reading of a text without a dot: `1,5` is 1.5 in `de-DE`) that the badge opens. The numeric field always writes its value in invariant culture, the only form that an `<input type="number">` reads: the decimal separator it draws remains that of the browser.

**The drawings.** With `AllowDrawings` (true by default), each paragraph has an "Insert a drawing" button (then "Replace the drawing") that opens a `LyraDialog` around a `LyraInkCanvas` with the proportions of the sheet (400 by 150 points for a new drawing). Valider stores the strokes and a transparent PNG (`ExportPngAsync`, at `points x 96 / 72` pixels) in the change set and draws the strokes under the paragraph, as inline SVG (attributes only, no `data:` address); the paragraph shows each stroke as a single line of its thickness, the stylus pressure shapes only the PNG. `AllowDrawings` set to false still shows the drawings of the document.

**The change set.** `OnChange` (`EventCallback<LyraDocumentChangeSet>`) is raised after each modification with what has changed since the document received last: `Runs` (`LyraRunTextChange(RunId, Text)`), `Fields` (`LyraFieldValueChange(FieldId, Tag, Value?)`), `Drawings` (`LyraDrawingChange(BlockId, Drawing, Png)`), each in document order, `IsEmpty` saying whether there is nothing. Putting a run or a field back to what the document says removes it from the set, and still raises `OnChange`. `GetChangeSet()` returns the current set at any time; `ResetChanges()` empties it and redraws the document as received. Giving another instance of `Document` starts from scratch; keeping the same one keeps the modifications. `ReadOnly` turns off any modification (text, badges, drawing buttons). `Label` names the region ("Document" by default); each paragraph is a group named "Paragraphe n sur N".

```razor
<LyraDocumentEditor Document="@Order" StyleClasses="@StyleOf" OnChange="@(changes => Changes = changes)" />
```

The style sheet (`14-document-editor.css`) uses only tokens: the light and dark themes have no rule of their own. The calendar of a date field is placed in the flow of the bubble, because the fixed placement of the picker does not hold there (the bubble creates its own positioning reference, which sent the calendar outside the window, measured in a browser).

Limits: input is verified in Chromium by the `structured` probe (see [testing.md](testing.md)); IME composition, touch and Firefox or Safari have not been tested. The drawing displayed under a paragraph is that of the last validated drawing: there is neither a drawing per run nor editing of an existing stroke. The dark theme has not been checked on screen (the colours are tokens).

## Known limits

- The visual surface relies on `document.execCommand`, deprecated but without a replacement; the
  fine behaviour (nested lists, merging of blocks) follows the engine of the browser.
- IME composition has not been tested on a real Asian keyboard.
- Operation in a real browser is verified by a test page outside the repository; the CDP probe
  of the catalogue covers only the source face.
