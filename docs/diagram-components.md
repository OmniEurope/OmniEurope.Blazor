# Mind map (Diagram family)

The Diagram family provides an interactive mind map drawn in SVG: `LyraMindMap`, its action bar
`LyraMindMapToolbar` and its panel `LyraMindMapNodeProperties`. The behavior is that of
the original mind map editor, ported without a dependency on or borrowing from another component
library; only keyboard and accessibility were added, because the contract requires them.
Added to these are the layered layout of a directed graph (`LyraGraphLayout`) and the commit
history as a graph (`LyraGitGraph`), described further below.

## Document

`LyraMindMapDocument` is the map: `RootId`, `Nodes`, `Edges` and `Notes`. It is immutable; each
modification produces a new document, sent up through `DocumentChanged`, and the history keeps the
last thirty.

`LyraMindMapDocument.FromJson` and `ToJson` read and write the graph format that this editor stores
(`{"rootId","nodes","edges","notes"}`), by hand and in the property order of the format. Unknown
properties are kept at every level (`AdditionalProperties`) and rewritten as they
are. Accented characters and apostrophes are written as the original editor wrote them,
without escaping: a document read back then rewritten gives the stored text byte for byte, which is proved
by a test on the three real graphs of its test set. This text is data to be stored; it
is never inserted into markup. `FromJson` only throws `JsonException`: invalid text, number outside the range of a `double`, or more than 50,000 nodes, edges or notes.

A node carries `Id`, `Label`, `Group`, `X` and `Y` (center), `FontSize`, `Bold`, `Italic`, `Width` and
`Height` (0 fits the box to the text). A node whose identifier is not made of 1 to 64 letters,
digits, `_` or `-` stays in the document but is not drawn, as in the original editor. A
graph whose nodes are all at the origin is laid out once as a star on opening, without this
counting as a modification.

```razor
<LyraMindMap @bind-Document="Carte"
             @bind-ViewState="Vue"
             ReadOnly="LectureSeule"
             Label="Carte du projet"
             OnNodeSelect="SurSelection">
    <ToolbarContent>
        <LyraMindMapToolbar />
    </ToolbarContent>
    <PanelContent>
        <LyraMindMapNodeProperties />
    </PanelContent>
</LyraMindMap>
```

## Parameters and events

| Member | Role |
| --- | --- |
| `Document` / `DocumentChanged` | The map, and the new map after each modification (add, move, rename, color, delete, link, rearrangement, undo, redo). |
| `ReadOnly` | The map can be selected, moved, zoomed, centered and fitted, but nothing is added, moved, recolored or deleted. |
| `ContextLabels` | `LyraMindMapLabels`: action texts for a host whose vocabulary differs. A text left null comes from the resources. The context menu, the bar and the announcements use the same ones. |
| `OnNodeSelect` | The selected node, or `null` when no single node is (nothing, a link, several nodes). |
| `ViewState` / `ViewStateChanged` | Offset and zoom (0.1 to 5). Null at first render: the map fits the canvas, and fits again when the canvas changes size as long as the reader has not acted on the map (press, click, key, menu) and the host has not moved the view. After that, a resized canvas (the properties panel that opens on selection and closes on a click on the background) no longer changes the zoom: only the wheel, the pinch, the zoom keys and the actions of the bar or menu do. |
| `OnNodeRename` | Rename request (double click, F2, Enter, menu). Without a handler, focus goes to the text field of a `LyraMindMapNodeProperties` of the map. |
| `Label` | Accessible name of the canvas (`string?`), "Mind map" by default. `LyraMindMapToolbar.Label` likewise names the action bar. |
| `ToolbarContent`, `PanelContent` | Slots above and beside the canvas. |

`LyraMindMapToolbar` offers exactly the actions of the original page: node, delete, duplicate,
link, center, rearrange, fit; in read-only, center and fit only.
`LyraMindMapNodeProperties` edits the text, color (list and badges), font size (8 to
48), bold, italic, width (0 to 500) and height (0 to 300) of the selected node; without
a selection it keeps its place, with its title and "Select a node to edit its properties", so that
pressing a node does not shrink the drawing under the pointer. It stays visible but disabled in read-only. Both must be
placed in their slot of the map and otherwise throw.

## Pointer, keyboard and announcements

With the pointer: dragging a node, dragging a multiple selection, lasso on the background, panning with the middle
button or with a finger, zooming with the wheel or a pinch, double click on a node to rename it and
on the background to create a node there, context menu on right click or long press.

The canvas is a named `role="application"`, described by a keyboard help, with `aria-activedescendant`
on the selected node and a polite live region that announces selection, addition, deletion, link, zoom,
undo and redo. The arrows follow the drawn position of the nodes: the canvas is an SVG in
absolute coordinates that the page direction does not mirror, so Left Arrow goes to the node drawn on
the left in a right-to-left page as in the others.

| Key | Action |
| --- | --- |
| Arrows | Nearest node in that direction |
| Home | Central node |
| Shift + arrows | Move the selection by 10 units |
| Enter, F2 | Rename; in link mode, choose the end |
| N, D, C | New node, duplicate, center |
| Delete, Backspace | Delete the selection |
| +, -, 0 | Zoom in, out, fit |
| Ctrl+Z, Ctrl+Y (or Ctrl+Shift+Z) | Undo, redo |
| Menu, Shift+F10 | Context menu; arrows to go through it, Escape to close it and return focus |
| Escape | Close the menu, cancel the link, otherwise deselect |

## CSP and theme

Razor renders the whole drawing; `lyra-mindmap.js` only follows the gesture in progress by writing SVG
attributes (`transform`, `d`, `x`, `y`, `width`, `height`, `visibility`) and classes, then returns the
result to .NET. It writes no `style`, no CSS property and no `innerHTML`. The context menu is placed
by the geometric attributes of a `foreignObject`. The map therefore works under `style-src 'self'`.

Each node color is a group of three tokens, `--lyra-mindmap-{groupe}-fill`, `-stroke` and
`-text`, for `root`, `green`, `blue`, `yellow`, `red`, `pink`, `orange`, `purple`, `teal`, `indigo`,
`gray` and `note`, plus `--lyra-mindmap-edge` for the links. The text of each group reaches at least
4.5:1 on its background. The selection, the link in progress and the lasso reuse the accent, success
and danger tokens of the theme. `prefers-reduced-motion` turns off the transition of the node outline.

## Directed links, node content and layered layout

Three parameters, all off by default, make the map a directed graph:

- `Directed`: each link starts from the edge of its source and stops on the edge of its target, under an
  arrowhead (an SVG `marker`, tint `--lyra-mindmap-edge`); it runs horizontally when the boxes
  are farther apart in width than in height, vertically otherwise. `lyra-mindmap.js` recomputes the
  same path during a drag.
- `NodeTemplate`: the host content (icon, status, counter) drawn in the box in place of the
  label, in a `foreignObject` that does not capture the pointer. The node is still announced by its label
  and is selected, moved and linked like any other; the content must therefore carry no
  control. A node drawn this way should set `Width` and `Height`.
- `LayeredLayout` (`LyraGraphLayoutOptions`): the automatic layout, applied to a document without
  positions and by the "Reorganise" action, becomes the layered layout below, centered on the
  canvas, instead of the radial layout around the root.

## Layered layout: `LyraGraphLayout`

`LyraGraphLayout.Layered(nodes, edges, options)` places a directed graph in layers, in the manner of
Sugiyama, in .NET, for the mind map or for a host that draws its own graph. Each link goes from
one layer to a later layer (a cycle is broken by reversing one of its links), a long link
crosses the intermediate layers, the order in each layer is chosen to reduce crossings
and each node is centered on its neighbors as far as spacing allows. The result
(`LyraGraphLayoutResult`) gives the center of each node (`LyraGraphPoint`) and the size of the drawing; the
same graph, in the same order, always gives the same drawing.

- `LyraGraphLayoutNode(Id, Width, Height)`: a repeated identifier is ignored, a negative or non-finite
  size counts as zero. `LyraGraphLayoutEdge(From, To)`: a link to an unknown node, a self-loop or
  a repeated link are ignored.
- `LyraGraphLayoutOptions`: `Direction` (`LyraGraphDirection.LeftToRight` by default, or
  `TopToBottom`), `NodeSpacing` (40) and `LayerSpacing` (80).
- `LyraGraphLayout.Layered(document, options)` returns the mind map document with each node placed,
  positions rounded to the unit, nothing else changing.

## Commit history: `LyraGitGraph`

`LyraGitGraph<TItem>` draws a commit history as a graph: one row per commit, from the most recent
to the oldest, its lanes computed from the parent identifiers alone (`KeyOf`, `ParentsOf`, the
first parent first) and drawn beside the host row (`RowTemplate`). Each commit
extends the lane of the first child that awaits it; its first parent takes it over, every other parent
opens one (or joins its own), and the lanes of the other children close onto it. A parent absent
from the page, older, keeps its lane down to the bottom. The lanes take in turn the eight chart
colors (`--lyra-chart-color-0` to `-7`); a merge commit is a hollow dot.

`Items` (required) gives the commits, from the most recent to the oldest, each before its parents.

- Each row carries its own small SVG drawing, hidden from assistive technologies; all the
  rows have the same height, `--lyra-git-graph-row-height` (by default the control height minus 0.25 rem, 1.5 rem in comfortable density), so that the strokes of one
  row join those of the next, and a longer text is cut with an ellipsis.
- The list is an `ol` named by `Label` ("Commit history" by default); a merge
  commit is announced by a visually hidden sentence ("Merge commit."), the only information of the drawing
  that the host row might not give. Without a commit, `EmptyText` ("No commits").
- Geometry in SVG attributes only, no script.

## Evidence and limits

- bUnit tests: format and round trip, rendering, events, keyboard, read-only, menu, link mode,
  bounded history, bar and panel, fr and en resources.
- `MindMapLayeredTests` (directed links, node content, layered layout on opening and by
  the action), `GraphLayeredLayoutTests` (exact positions computed by hand on a chain, a diamond
  and both directions, cycle, crossings, invalid inputs, and on a graph of thirty nodes:
  links going forward, no overlap within a layer, same drawing on each call),
  `GitGraphComponentTests` (lanes of a linear history, of a merged branch, of an absent parent,
  paths, colors, announced merge).
- `eng/Test-ShowcaseMindMapProbe.mjs` drives the demonstration of the published showcase in Chromium with
  trusted events (drag, wheel, keyboard, context menu, double click) and fails on any
  CSP violation or console error. It is the `MindMap` probe of `eng/Test-ShowcaseHost.ps1`, which
  serves the published showcase and opens the browser itself ([testing.md](testing.md)): a manual
  gate, not yet wired into CI.
- Pinch and long press have not been exercised on a real touch screen.
- No node is created beyond 500 and no link beyond 1,000, as in the original editor. A
  larger document received from the host is on the other hand drawn and rewritten in full, where the original
  editor truncated it on loading.
