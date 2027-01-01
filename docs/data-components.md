# Data: grid, list, pagination, tree and spreadsheet

This lot covers `LyraDataGrid<TItem>`, `LyraDataGridColumn<TItem>`, `LyraDataList<TItem>`, `LyraPager`,
the tree (`LyraTree<TValue>`, `LyraTreeItem<TValue>`), the `LyraSpreadsheet` spreadsheet, the card board
`LyraKanban<TItem>`, the `LyraLogViewer` log and the Markdown export `LyraMarkdownExportButton<TItem>`. The grid's
surface is sized on the parameters that consuming applications actually use.

## Data sources

The grid accepts two exclusive sources.

- `Items`: the collection is projected locally. Filtering, sorting and pagination are applied
  in memory by a pure projection, separate from rendering.
- `Load`: a cancellable asynchronous delegate receives a `LyraDataGridLoadRequest` and returns a
  `LyraDataGridResult<TItem>`. The request carries `Page`, `PageSize`, `Skip`, `Top`, the active sorts and
  filters, as well as a `CancellationToken`. An older request that completes after a
  newer one is ignored. The first request is sent once the columns are rendered and the
  saved state (`StateKey`) is read: it already carries the default filters and sorts of the columns
  (`DefaultFilterValue`, `SortOrder`), with no unfiltered request beforehand. It is sent at the first
  interactive render: during a prerender, the grid shows its loading state and loads nothing, and
  a page rendered statically, without an interactive mode, stays there. A column rendered after this
  first request (under a condition, or added later) that declares a default filter or
  sort makes the rows reload with that default.

`Count` sets the total when the host already knows it. `Busy` says that the host loads the
data of a grid fed by `Items` itself: the grid shows the same indicator as for its own requests,
and reads as busy with it.

Loading (R-432, request from the team of a client application): every load, a grid request (first
load included, page, sort, filter, block of a virtualized grid requested on scroll) or
a host load signalled by `Busy`, draws, when it lasts, a bar between the headers and the first row, over
the table only, in a row with no height: nothing moves when it comes or goes, and the rows already
there stay in place and readable below; a grid with no row yet keeps its empty body under the bar
(or `LoadingContent`). `ShowLoadingBar` (true by default) set to `false` instead replaces the rows, on
every load, with the loading row (`LoadingContent` or the localized text). `LoadingBarMode`
chooses between the sweep (`Sweep`, by default) and the continuous fill (`Continuous`)
of `LyraLoadingBar`. A live refresh keeps its rows and shows no bar.

The bar appears when the one of the page does (see "When the loading bar appears" in
[feedback-components.md](feedback-components.md)): once a load has lasted 400 ms, so a quick one shows nothing, then
until the end of its short finish. Over rows that stay in place, `aria-busy` is `true` with the bar only; a grid with no
row yet is busy from the start, and its status ("loading") is filled with the bar. `ShowLoadingBar="false"` does not wait:
the loading row replaces the rows at once.

`NewRowHighlight` (`TimeSpan?`, null by default: nothing is marked) shows in bold, for that duration, a row brought by `RefreshAsync()`; rows are recognized by `KeyOf`, without which nothing is marked either.

Failure: when `Load` throws, the grid displays a localized message followed by a retry button;
`ErrorContent` (`RenderFragment<Exception>`) replaces the message, the button staying, and `OnLoadError`
receives the exception so that the host logs it (a cancelled request is not a failure).
`LyraDataList` has the same `OnLoadError`.

With `LoadingContent`, the initial preparation shows the template under the headers until
the virtualized range has stabilized and the visible images are loaded. The grid keeps its
geometry during this wait and then reveals its content all at once. An already prepared instance
does not show this template again when it becomes visible again.

## Columns

A column is declared by lambda or by property name.

```razor
<LyraDataGrid TItem="Order" Items="@orders" Height="600px">
    <Columns>
        <LyraDataGridColumn TItem="Order" Property="Customer.Name" Title="Client" Frozen="true" Width="220px" />
        <LyraDataGridColumn TItem="Order" Property="Total" Title="Total" FormatString="{0:n2}" Filterable="false"
                            TextAlign="LyraAlignment.End" SortOrder="LyraDataGridSortOrder.Descending" />
    </Columns>
</LyraDataGrid>
```

- `Property` accepts a dotted path (`Customer.Name`). A null link returns `null` instead of throwing.
  `SortProperty` separates the sorted value from the displayed value; `SortValue` (`Func<TItem, IComparable?>`) does the same through an accessor, for example the position of a rank in an order that is not alphabetical. Display, filters and export always read `Value`. With `Load`, the sort descriptor stays unchanged: sorting is the host's job.
- `Key` is optional: it falls back to `Property`, then to `Title`.
- `FormatString` applies a composite format, `Template` a free rendering.
- `Width` and `MinWidth` are CSS lengths. `Frozen` sticks the column to the start edge; the
  expansion and selection columns that precede it are then frozen with it, and the
  offset of each frozen cell is recomputed after every render (new page, sort, filter).
- The table never goes below the sum of the declared widths, of the `MinWidth` values and, for a
  column without a width, of the floor `--lyra-data-grid-column-min-width` (8 rem): narrower, the
  viewport scrolls sideways instead of crushing the columns without a width to zero. A width in
  percent counts as a column without a width. The columns without a width share the
  space in equal parts; the `MinWidth` of such a column is a floor of the column itself:
  when its share falls below it (title cut under `HeaderWrap.Truncate`, narrow screen), the script
  (`fitColumns`) gives it exactly that `MinWidth`, and a wider share stays intact. A declared `Width`
  always wins.
- `TextAlign` (a `LyraAlignment`: `Start` by default, `Center`, `End`) aligns the cells of a column, never its header: the title stays at the start of the header, even for a numeric column aligned to the end. `HeaderAlign` (`LyraAlignment?`, null by default: at the start) aligns the header alone, to the end or the center, the title always before its filter and sort icons. `Stretch` has no meaning for text: it reads as `Start`.
- `TextAlign`, `Class`, `HeaderClass`, `Visible`, `Hideable`, `Resizable`, `Sortable`, `Filterable` and
  `Groupable` complete the declaration (`Hideable`: see "Reordering, hiding and resetting
  columns"). `HeaderContent` replaces the title, `FooterContent` the footer
  cell (fragments without context).
- A text cell (column without a `Template`) holds on one line and ends with an
  ellipsis instead of overflowing onto the neighbouring column. A templated cell is not clipped, for
  its badges, buttons, menus and edit fields; `Class="lyra-data-grid__cell--text"` puts it
  under the same rule. In card display (`Responsive`), the text wraps.
- **A column without a width sizes itself on its content.** Without `Width`, without a width chosen by the
  reader and without `Truncate`, the column takes the width of its longest value, title included:
  no text cell is cut by default. `lyra-grid.js` measures the text cells of the
  rendered rows (the current page, the window of a virtualized grid; a cell with a `Template` is
  not measured) and widens the column by what is missing, at the first layout then at every render that
  brings other rows or other text (a page, a sort, a filter, scrolling). The measurement reads
  everything before writing: a render costs one layout pass, not one per cell. The width **only
  grows** as long as the grid lives, so that a scroll that brings rows in and out does not
  make the column jump: it does not shrink when a shorter page follows, and it is forgotten only
  when the column receives a width (declared or chosen), switches to `Truncate`, leaves the grid or when
  the grid is removed from the page. When the sum of the widths exceeds the frame, the viewport scrolls
  sideways, and the columns that have no width (a `Truncate` column, a templated column, a
  short column) keep the floor `--lyra-data-grid-column-min-width` (8 rem) instead of being crushed
  (`--lyra-grid-fit-min`, set by the script, which the stylesheet compares with the table minimum).
  The frozen columns have their offset recomputed after each widening.
- **The leftover space goes to a data column.** Under `table-layout: fixed`, a table wider than
  the sum of its columns (wide frame, or table minimum above the fitted widths) spreads
  the remainder over all the columns that have a width, control columns included: the
  selection column went from 44 to 74 px in the showcase (minimum of 1200 px for a 635 px frame). The script therefore marks the last column fitted to its
  content (`data-lyra-fill`, width `auto` in the stylesheet): it takes all this remainder, never
  less than its fitted width, and the selection, detail and edit columns keep
  `--lyra-data-grid-control-width` / `--lyra-data-grid-edit-width`. A drag on this column starts from its
  displayed width and saves it like any chosen width; the previous fitted column then
  takes over. A grid whose columns all declare a width (or in
  `ColumnSizing.Content` mode, which shares the space itself) keeps the browser's distribution.
- `Truncate` (`bool`, false by default) takes the column out of this measurement: it keeps the width that the
  layout gives it, its overlong values end with an ellipsis and
  the whole value is read in the tooltip of the cut cell. It is the choice for a column whose long
  text is meant to be cut (a description). A width always wins over the content:
  declared `Width`, width chosen by dragging (`AllowColumnResize`), fit on double click
  (`AllowColumnAutoFit`) or width restored by `StateKey`; the cell cut by this width keeps
  its ellipsis and its tooltip. `HeaderWrap="Truncate"` concerns titles only: the cells of the
  columns without a width fit their content all the same.
- **A title is never cut under `HeaderWrap="Wrap"` (default), even with a `Width`.** The width of a
  column does not go below its longest title word and its header icons (sort, filter, grouping):
  `Width` stays the preferred width, the title wraps between its words and it is `fitColumns`
  (`grid/columns.js`) that raises the width of a title that does not fit. Only `HeaderWrap="Truncate"` and
  `Truncate` on the column cut a title, with ellipsis and tooltip. Demo `demo-grid-title-floor`
  (four `4rem` columns with titles made of a single long word); the "whole titles" step of the
  `boards` probe checks `scrollWidth <= clientWidth` for each `.lyra-data-grid__title` at 1280 and 375 px.
- **`ColumnSizing="LyraDataGridColumnSizing.Content"`: each column at the width of its content.** The
  default, `Declared`, is the behaviour above, unchanged. In `Content`, the width of each column is
  that of its widest content, **title on a single line with its sort, filter and
  grouping icons** included, measured on the loaded rows (those of the page, of the virtualized window and the
  text of all the other loaded rows, supplied by .NET) with the code of the fit on double click
  (`measureRenderedColumns` from `grid/resize.js`, `GridColumnLayout`, `GridScriptBridge`), with no second
  measurement. The computation is in `grid/content-sizing.js` (`planColumnWidths`). The width never goes below the
  content: when the frame shrinks, the columns tighten down to their content, then the viewport scrolls
  sideways, without cutting anything. `Width` is **ignored** (the content decides), `MinWidth` stays a floor and a
  width chosen by the reader (drag, double click, `StateKey`) still always wins. The remaining space
  goes to the columns marked `Grow="true"` (in equal whole shares), otherwise to all the measured columns. The
  cells and titles stay on one line, without an ellipsis, except for a column that asks for
  `Wrap="true"` (line wrapping between words, it takes the space the others leave it, floor
  `MinWidth`) or `Truncate` (cut, as before). `HeaderWrap` has no effect on a measured column: its
  title never wraps. Limits: a column with a `Template` is measured on its rendered cells
  only, and the inline filter row does not enter the measurement. Demos `demo-grid-sizing` (name,
  status badge, number, project, date) and `demo-grid-sizing-wrap`. To make it the default of an
  application, through the preset of `LyraDataGrid<>`:

  ```csharp
  services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "content",
      new Dictionary<string, object?> { ["ColumnSizing"] = LyraDataGridColumnSizing.Content },
      isDefault: true);
  ```

  During the first measurement, the grid does not scroll and does not hide its headers. As long as the table is not
  sized (`data-lyra-sized`), only its rows and its footer are hidden, their space kept, and its viewport
  is in `overflow: hidden`. A grid that loads its first rows (`aria-busy`) first measures its
  headers alone, without its loading rows, then displays them under the loading bar
  (`data-lyra-headed`, `sizingStage` from `grid/content-sizing.js`); its rows appear only once
  sized on the first real rows, which keeps the display correction free of body
  jumps. The header widths, measured on the titles alone, can still widen on the arrival of
  rows wider than them. In an interactive render, the rows wait for their real sizing,
  with no timed reveal that would make provisional columns appear on a loaded machine.
  If the JavaScript initialization fails explicitly, the fallback table is displayed and the error is
  logged by the host when its logging service is available; the JavaScript gestures
  are no longer initialized until this grid is recreated.
  An interop call that stays pending keeps the preparation state. A static render without interactivity
  keeps its fallback after one second (five at most during a load). Decision of 2026-10-30,
  PLAN-009: priority to visual stability.

  A `ColumnSizing` written on the grid wins over the preset (`PresetName="none"` discards it).
- Columns declared in a `@foreach` can capture the loop variable in their
  `Template` or their `Value`: a delegate coming from the same lambda does not re-register the column. The
  cells show the captured state of the parent's render from that render on (the grid redraws once
  more in the same batch), and a `FilterValues` or `FilterOperators` written as a literal in the loop
  is compared by its content.
- `AllowColumnAutoFit` (disabled by default) gives the double click on the right edge of a column,
  or Enter on its handle, the behaviour of Excel: the column takes the width of its widest
  content. `AutoFit` on the column wins both ways; without a value, it follows the grid.
  The gesture is distinct from the drag of `AllowColumnResize`: a column can be fitted without being dragged,
  and the reverse. The measurement takes the title, the displayed rows and the text of all the other loaded
  rows, supplied by .NET (value or `FormatString`), including off-screen virtualized
  rows. A column with a `Template` is measured on its displayed rows only, its rendering not
  being a text known to .NET. The retained width respects the grid floor and the `MinWidth` of
  the column, is persisted with the state (`StateKey`) and announced only once by `OnColumnResize`.
- With no column declared, the grid renders a single column carrying the value of the item.

### Detaching the frozen columns

Wide frozen columns eat up the space of the scrolling columns. As soon as the table scrolls
sideways, a button placed on the end edge of the frozen columns, at header level, lets the reader
detach them to read the rest of the row. Detaching is a choice of the reader that lasts (the user's
decision of 2026-12-12): it survives a return to the start of the table and, on a grid
that saves its state (`StateKey` or `PersistGridState`), reloads and later visits
(`frozenDetached`, see "Saving the state"). As long as the columns are detached, the button
stays visible, even at the start of the table, to freeze them again in one gesture. Freezing or releasing each column
is another gesture, saved too: `AllowColumnFreeze` (see "Reordering, hiding and
resetting columns").

| State | Horizontal scroll | Frozen columns | Button |
|---|---|---|---|
| **Frozen, at the start** | `scrollLeft` at 0 | stuck to the start edge | hidden (`hidden`) |
| **Frozen, scrolled** | `scrollLeft` different from 0 | stuck, the rows pass underneath | visible, `aria-pressed="false"`, open padlock icon, tooltip "Detach the frozen columns" |
| **Detached** | any, start included | scroll with the rest of the row (no more `position: sticky`, no more shadow) | visible at the same place, `aria-pressed="true"`, closed padlock icon, tooltip "Freeze the columns again" |

Transitions:

1. Frozen, at the start → Frozen, scrolled: the table leaves the start.
2. Frozen, scrolled → Frozen, at the start: return to the start.
3. Frozen, scrolled → Detached: click, Enter or Space on the button.
4. Detached → Frozen, scrolled: second click on the button, the table scrolled.
5. Detached → Frozen, at the start: second click on the button, the table at the start; the button hides.

Returning to the start does not freeze again: the detachment stays, and so does the button. Each click saves the state
of the grid; a grid reloaded detached displays detached, button visible at the start of the table. The
layout reset freezes the columns again, and a grid without a frozen column has nothing to
detach.

A new horizontal scroll in the Detached state **does not freeze** the columns again. This is the least
surprising choice: one detaches precisely to scroll the rest of the row, freezing again at the first
wheel notch would cancel the gesture just requested, and the inertia of a touchpad, which
prolongs the scroll right after the click, would freeze the columns again without any action from the user.
Only the button closes the cycle (and the layout reset). Vertical scrolling
has no effect.

Accessibility: a real `<button type="button">` outside the scrolling area, reached by tabbing
just before the table and activated by Enter or Space. Its accessible name stays "Detach
the frozen columns" in both states (toggle button pattern: `aria-pressed` says whether the
detachment is active); the tooltip and the icon describe the next action. The texts come from the
localized resources (`GridDetachFrozen`, `GridRefreezeFrozen`). Hidden at the start of a table with frozen columns, it leaves
the tab order; if it had the focus at that moment (return to the start with the wheel right after
a click), the focus falls back to the document, as for any hidden element.

Implementation: the script notifies .NET only when the start position is crossed, never on
every scroll frame; it repositions the button during scrolling and after every render. In
right-to-left writing, a negative `scrollLeft` counts as scrolled.

## Table height

`Height` accepts any CSS length: `600px`, `50vh`, `100%`. The value is set on the
viewport as a CSS custom property from `lyra-grid.js`, never as a `style` attribute, which
respects the CSP contract. Without `Height`, the table grows with its content; in virtualization it
falls back to the default height of the stylesheet. As soon as the viewport scrolls (`Height`,
`FillAvailableHeight` or virtualization), the whole header (titles, filter row, total
row at the top) stays stuck at the top.

`MaxHeight` (CSS length, not set by default) caps the viewport instead of fixing it: the
table takes the height of its content up to this cap, then scrolls. A virtualized grid of
three rows therefore takes only three rows instead of the default virtual height (30rem), and
a grid of ten thousand rows still scrolls while rendering only its window, the spacers counting
in the content height. A non-virtualized grid likewise grows up to the cap. The cap
goes through the `--lyra-grid-viewport-max` property, set by `lyra-grid.js` (`applyMaxHeight`) and
read by the `lyra-data-grid__viewport--capped` class. It is ignored when `Height` or
`FillAvailableHeight` already sizes the table. Without `MaxHeight`, nothing changes: no class, no
extra script call.

`FillAvailableHeight` gives the grid the height that remains below it in the area that makes it
scroll (measured by `attachFill` in `lyra-grid.js`), never less than its floor: `MinHeight`
(`60dvh` by default, that is 60 % of the window height) for the rows viewport, plus the header bar, the footer bar, the summary and the
pager. The floor applies to the rows viewport only (the bars are added
above and below): the row scrolling is therefore never shorter than `MinHeight`, even if
the page then scrolls to reach the bottom of the grid. When the free remainder is larger, the grid
takes that remainder, without exceeding it (no useless page scrollbar when everything fits).
When the content placed above already fills the visible part of that area (settings
in a preview on a phone), the measurement is 0 and the grid keeps this floor: the area
scrolls down to it. The frame that gathers the bars and the table cuts its corners without becoming a
scrolling area (`overflow: clip`): a flex or grid parent can no longer crush it below its
content, bars and viewport included.

Host contract: an application rule that puts `flex: 1 1 0` and
`min-block-size: 0` on the grid replaces the height and the floor that the package gives it. In a parent without a
height, the grid then measures 0 px whatever `Height` is; the frame keeps its height but overflows
the grid and covers what follows it. To fill the space, `FillAvailableHeight`; for a
fixed height, `Height`; a flex basis of 0 is given to the grid only in a parent whose
height is defined.

The script observes the viewport with a `ResizeObserver`: a height in percent or dependent on
the layout follows the size changes of the container without reloading the grid.

`WheelScrollScope` (CSS selector, not set by default) names an ancestor of the grid, for example
the page that contains it. A vertical wheel turn above this ancestor then scrolls the
rows, without aiming at the table. The wheel keeps its native behaviour above the grid, above
another area that can still scroll in that direction, with Shift (horizontal scroll) or with Ctrl
(zoom). A grid that is not displayed, for example in a hidden tab that shares the same ancestor, lets
the event through. Once at the end of the list, the rows stop without scrolling the page.
`attachWheelScope` and `detachWheelScope` from `lyra-grid.js` carry the listener; no `style` attribute.

## Virtualization and continuous scrolling

`ScrollMode` chooses how to reach off-screen rows: `Paged` (by default) renders `PageSize` rows under
a pagination bar, `Virtual` replaces pagination with a scroll over the entire row set,
`All` renders all the rows at once, without pagination or virtualization. A tree grid
(`ChildrenOf`) follows `Virtual` on its visible rows (see "Tree rows").

```razor
<LyraDataGrid TItem="LogLine"
              Load="LoadWindowAsync"
              ScrollMode="LyraDataGridScrollMode.Virtual"
              Height="70vh"
              EstimatedRowHeight="36"
              VirtualBlockSize="200"
              VirtualizationOverscanCount="6">
```

Mechanics:

- `GridVirtualWindow` holds the vertical offsets in a Fenwick tree. Each row starts from
  `EstimatedRowHeight`, then its real height measured in the browser replaces the estimate; the
  following rows shift accordingly. Position lookup and update stay
  logarithmic, including over millions of rows.
- `FixedRowHeight` makes `EstimatedRowHeight` the exact height of every row: no measurement, and the
  rows are drawn at this height (overflow cut), for homogeneous sets. Without
  `EstimatedRowHeight` (`null` by default), it is the row height of the grid density
  (token `--lyra-grid-row-estimate`: 24, 36 or 44 px in compact, comfortable or spacious): the
  stylesheet draws the rows at this token and virtualization counts the same one, read by the script, so
  that both agree in every density. A given value is imposed as it is, whatever
  the density. A row being
  edited (`lyra-data-grid__row--editing`) keeps this height: its cells lose their vertical
  margin and its controls fit in the row. The other cells have their own line height
  (1.25 rem) and a vertical margin reduced to what is left of the row once the line height and the rule
  are removed: the row keeps its height under any font (`line-height: normal` followed the metrics of
  the font, 41.2 px instead of 40 under Paper).
- `VirtualizationOverscanCount` (3 by default) renders that many rows beyond each edge of the viewport.
- Two spacer rows frame the rendered window. Their height is set as a custom
  property by the script, which gives a scrollbar covering the whole total without
  rendering the absent rows.
- With `Load`, `GridVirtualDataSource` loads in blocks of `VirtualBlockSize` rows around the
  window, ignores stale responses and evicts distant blocks: an endless scroll does
  not make the cache grow indefinitely. The rows not yet loaded render a
  waiting row announced to screen readers.
- `ScrollToIndexAsync(index)` brings a precise row to the top of the viewport.
- The table carries `aria-rowcount` and each row `aria-rowindex`, since the DOM contains only a
  window.

Virtualized groups and details: with `Items`, the grid also virtualizes in the presence of `Groups`
or `DetailTemplate`. The scroll unit becomes the "slot" of an item: its open group
headers before it, its row, and its detail row if it is open. Each `tr` carries
`data-lyra-slot`, the script adds up the heights of the same slot, and collapsing a group or opening
a detail recomputes the slots then resets the measurements. A collapsed group becomes a slot
reduced to its headers.

Accepted limits: with `Load`, virtualization rejects `Groups` and `DetailTemplate` with
an explicit exception, because the server delivers only blocks of rows and no group can be
computed without the whole set. Pagination is ignored in this mode.

`EmptyContent` replaces the `EmptyText` text when the grid has no row; without it, the
text stays displayed as before.

`LyraDataList` with `Virtualize` applies the same mechanics without a viewport of its own: it follows the
scrolling ancestor, or the page, renders only the items close to the visible area, measures their height
(grid gap included) and sizes its two spacers with the custom property
`--lyra-data-list-spacer`, set from `lyra-grid.js`. No `style` attribute is rendered.

`LyraDataList.Density` (`LyraDensity?`, null by default: the list then follows the density of the `LyraThemeScope` or of the section around it) gives the list its own density, like `LyraCard.Density`: it sets `data-lyra-density` on the root, and the inner margin of each item (`--lyra-space-md`) as well as the gap between items (`--lyra-space-sm`) follow it, along with everything the item template contains. `Compact` tightens a list with one line per entry (a dictionary, a log) without overriding the stylesheet: an item of one line of text goes from 0.75 to 0.5 rem of margin on each side and from 0.5 to 0.375 rem of gap.

## Sorting, filters and grouping

- `AllowSorting`, `Filterable`, `AllowColumnResize` and `AllowGrouping` switch off the
  functions at grid level; the column parameters refine at column level.
  On the grid, the first three are `true` by default and `AllowGrouping` is `false`. On a
  column, `Sortable` and `Groupable` are `true` by default.
- The `Filterable` of a column has three states. Not set, it follows that of the grid, provided the
  column has something to filter with (`Property`, `Value`, `FilterPredicate` or `FilterTemplate`): a column
  made of a single `Template` (row actions) never has a filter without asking for it. `false` removes the
  filter from a column in a filtered grid; `true` gives one to a column in a grid whose
  `Filterable` is `false`. The two uses: filter everything and exclude a few columns, or filter
  nothing and choose the columns one by one.
- `FilterMode` is `Simple` (one input per column), `SimpleWithMenu` (input plus operator
  selector) or `Advanced` (two conditions joined by `Et`/`Ou`, applied on an explicit action).
  In `Advanced`, the filter row shows a trigger that summarizes the applied condition and
  opens a panel; two conditions do not fit in the height of a control.
- The filter row keeps the height of a control whatever the filter shape. An "Clear"
  cross appears next to a filter, and only while it filters; in the panels,
  "Clear" is always the same square button reduced to its cross, of the standard size of a control,
  named "Clear" for screen readers, whatever the filter shape.
- `LyraDataGridColumnFilterType.Number` gives a numeric input and the ordered operators to a
  column read by `Value`, whose type the grid does not know. `FilterOperators` restricts and orders
  the operators offered by a column; an operator that its type does not allow is discarded.
- In a panel, a simple condition keeps operator, value and "Clear" on one line; the
  checkable list, the date range and the advanced filter stay stacked.
- `FilterPlacement` (`LyraDataGridFilterPlacement`) says where the filter editor is. `HeaderMenu`, the default since acceptance review R-041, puts it away (operator in `SimpleWithMenu`, both conditions in `Advanced`) in a menu opened by the funnel of the title: the header stays on one line. `Row` renders instead the inline filter row under the header.
- `HideFilterMenuOnSelect` (false by default) closes the filter menu of a header as soon as a value is chosen in it; a click outside or Escape always closes it, whatever this setting.
- `HighlightActiveColumn` (false by default) tints a whole column, header included, as long as it carries a sort or a filter.
- The panels (header menu, advanced filter, collapsed checkable list) and the suggestion list
  of the `Combo` filter are placed in fixed position by `lyra-grid.js` under their trigger: the
  scrolling viewport no longer clips them. Only one is open at a time; a click elsewhere or Escape
  closes it, applying or clearing too.
- `LyraDataGridFilterOperator` covers contains, does not contain, equals, not equal, starts with, ends
  with, greater than, greater than or equal, less than, less than or equal, is null, is not null, is empty
  and is not empty, plus `In` and `NotIn` (the row matches one of the candidate values, or
  none): `In` is the operator of the `MultiSelect` filter, and their multi-candidate value is read
  and written through `LyraDataGridFilterValues`. Filters ignore case; `CaseSensitiveFilters` makes it count.
  Accents count by default: `IgnoreDiacritics` makes them ignored, and a host that filters
  itself behind `Load` applies the same rule through `LyraDataGridFilterText.Normalize`.

### Filter control shape

`FilterType` (`LyraDataGridColumnFilterType`) chooses the shape of the control, on a single axis, among seven shapes:

| `FilterType` | Rendered control |
| --- | --- |
| `Text` (default) | free input, compared with `FilterOperator` |
| `Select` | closed drop-down list of the distinct values, compared by equality |
| `Combo` | free input with a suggestion list |
| `MultiSelect` | checkable list, the row matches a checked value |
| `DateRange` | optional start and end (`LyraDataGridFilterDateRange`); a single day covers the whole day, `FilterIncludesTime` adds the hours, and a remote loader receives two bounds (`LyraDataGridDateRange`) |
| `Number` | numeric input and ordered operators (equal, greater than, less than...), for a column whose value is read by a function and whose type the grid cannot infer |
| `Date` | a text input for a day (`05/03/2026`), a month (`03/2026`) or a year (`2026`) (`LyraDataGridFilterDate`, read by `LyraDataGridDateText`) |

**Date filter.** A column that reads a `DateTime`, a `DateTimeOffset` or a `DateOnly` and says nothing receives `Date` (or `DateRange`, the two pickers, with `FilterIncludesTime`, since the input does not read the time); `FilterType="DateRange"` keeps the two pickers on a date column. The input reads a day, a month or a year, with `/`, `.` or `-` between the numbers and spaces tolerated, in the day and month order of the current culture (`jj/mm/aaaa` for French, `mm/dd/yyyy` for `en-US`); a year written first (`2026-03-05`) reads year, month, day whatever the culture. The year has four digits (`0001` to `9999`): a year with two or five digits, a `31/02/2026` or any other text is not a date, the input then carries `aria-invalid` and filters nothing (its text remains to be corrected, and a filter already set by it is removed). It reads on validation (Enter or leaving the field), not on every keystroke. The text becomes the half-open period `[start, end)` (the whole day, month or year), kept as the encoded value of `LyraDataGridDateRange` (`2026-03-01/2026-03-31`): a remote loader receives the same two bounds as for `DateRange`. `LyraDataGridDateText` (`TryParse`, `ToValue`, `Format`, `Pattern`) is public and pure: the culture is always passed to it.

A `Date` column has only one editor, depending on the filter placement. In the header menu (the default), it has only the **Du / Au** range (`LyraDataGridFilterDateRange`), each bound optional, including a single one: `HeaderMenuDateFilter` (`LyraDataGridDateFilterEditor`, `Range` by default, on the grid or on a column that wins over the grid) is `Single` to put the input there in place of the range. In the inline filter row (`FilterPlacement="Row"`), it has only the input, and `HeaderMenuDateFilter` changes nothing there: `AdvancedFilter` (per column, false by default) adds the range to it, opened by a calendar button in the column header, and, in `Advanced` mode, in the column window under the input. The input and the range are two editors of **a single** filter, not two combined filters: the last editor used replaces the other, and each shows what the other has set (a typed month makes its first and last day appear in the range; a range that is not a single day, month or year reads `du - au` in the input). `AdvancedFilter` and `HeaderMenuDateFilter` are ignored by the other types, and by a column that has a `FilterTemplate`. The native pickers of `DateRange` are bounded to four-digit years (`min`/`max`), and a bound that the grid cannot read (five year digits) carries `aria-invalid` and does not filter.

The controls of `Combo`, `MultiSelect`, `Date` and `DateRange` are also public, `LyraDataGridFilterCombo` (`OnPick` when a suggestion is chosen), `LyraDataGridFilterMultiSelect` (`Filterable`, `FormatValue`), `LyraDataGridFilterDate` (`Placeholder`, which defaults to the culture's format) and `LyraDataGridFilterDateRange`, to be placed by hand in a `FilterTemplate`; they render their additional attributes and their `Id`.

Placed by hand, their parameters are as follows. `LyraDataGridFilterCombo.Suggestions` (`IReadOnlyList<string>`) lists the candidates under the input, reduced to those that contain the typed text (case and accents ignored); `MaxSuggestions` (50 by default) bounds the number of rendered suggestions and `Placeholder` is the hint text of the input. `LyraDataGridFilterMultiSelect.Suggestions` lists the values of the checkable list; `MaxSuggestions` (200 by default) bounds the number of options rendered at once and `Placeholder` is the text of the search box, repeated in the collapsed summary as long as nothing is checked. `LyraDataGridFilterDateRange.IncludesTime` (false by default) makes the reader choose the hours in addition to the day.

The distinct values of `Select`, `Combo` and `MultiSelect` are read from `Items` and kept, so a large grid does not
read every row at each render. They are read again when the host renders the grid again (rows changed inside the same
list included), when `Items` changes list or count, when the columns change, and when a row edit is saved or cancelled.

`FilterSearchable` adds a search box above a `MultiSelect` list (the `Filterable` of
that list), for a column whose catalogue is too long to scan by eye. The other shapes
ignore it. `FormatFilterValue` gives the text displayed for each candidate value (the translated name of an
enumeration member), the filtered value staying the same. Both names carry the `Filter` prefix
because `Filterable` and `FormatValue` already designate the filter of the column and its cells
([public-api-conventions.md](public-api-conventions.md)).

In the filter row, the `MultiSelect` list is collapsed on one line that summarizes the checked
values and opens on demand; in a header menu it is displayed open.
`LyraDataGridFilterMultiSelect.Display` (`Compact` by default, or `List`) chooses between the
two when it is placed by hand in a `FilterTemplate`, and `LyraDataGridFilterContext.InPopover`
tells the template where it is rendered.

```razor
<LyraDataGridColumn TItem="Order" Property="Country" Title="Country"
                    FilterType="LyraDataGridColumnFilterType.MultiSelect" FilterSearchable="true" />
```

`FilterValues` (`IReadOnlyList<string>?`) imposes the list of candidates, offered in the given order and unsorted (levels from TRACE to FATAL, for example), when the grid cannot infer it, notably on a
grid fed by `Load` that sees only the current page.

### Fully custom filter

When none of the six shapes fits, `FilterTemplate` replaces the control without touching the
grid. The context carries the identifier to set on the field, the current value, the candidate
values, the hint text and the callback that applies a new value.

```razor
<LyraDataGridColumn TItem="Order" Property="Total" Title="Total">
    <FilterTemplate Context="filter">
        <input id="@filter.Id" class="lyra-input" type="number" value="@filter.Value"
               placeholder="@filter.Placeholder"
               @onchange="args => filter.ValueChanged(args.Value?.ToString() ?? string.Empty)" />
    </FilterTemplate>
</LyraDataGridColumn>
```

The written value remains a string: it goes through the projection, the `Load` request and the persisted state
like any other filter.

- The filter texts (labels, operators, Apply, Clear) come from the package resources;
  the grid no longer has a per-instance text parameter, a host replaces them through
  `AddLyraEuropaTextOverrides` ([localization.md](localization.md)).
- `Groups` lists the active groupings by column key, `GroupsChanged` publishes them, and the
  `ShowGroupPanel` panel displays them with one removal per grouping. `AllGroupsExpanded` sets
  the initial state; each group header collapses individually. Since 1.15.1, the grid
  holds its own groupings, like its page and its page size: the header button works even
  without `@bind-Groups`, and a new value passed by the host (different content) replaces them.
- `ShowExpandAllGroups` (`bool`, `false` by default) adds, after the grouping panel (or alone, without
  `ShowGroupPanel`), a button that opens or closes all the groups of all levels at once: it appears only
  while a grouping is active. Its text says the action of the next click ("Collapse all groups" when everything
  is open, "Expand all groups" otherwise) and it has no `aria-expanded`, which would duplicate that name.
  `ExpandAllGroupsAsync()` and `CollapseAllGroupsAsync()` do the same from code, like
  `ExpandAllTreeRowsAsync()` for tree rows. Once closed, only the group headers remain, each with
  its aggregate footer; the order of application wins over `AllGroupsExpanded` and over the groups collapsed one by one, and
  a change of `AllGroupsExpanded` by the host takes over again. A paginated grid counts its pages in data
  rows: closing the groups does not change the number of pages. A virtualized grid recomputes its slots (a closed
  group is only a header slot).
- A group naming a column the grid no longer has (an old saved state) groups nothing; its chip shows the key and
  removes it. Group values need no order of their own: values of one comparable type keep it, any other values, and
  values of several types in one column, are ordered by their texts.
- `GroupLabel` (`Func<object?, int, string>?`) writes the text of a group header from the group value and its row count; null, the header shows `Title : value (count)`.

### Aggregates and group footers

`Aggregate` (`LyraDataGridAggregate`: `None` by default, `Sum`, `Average`, `Min`, `Max`, `Count`) makes a
column compute. The result goes into the grid footer row, over all the rows that the
filters retain (all the pages of a grid with `Items`, the loaded rows of a grid with `Load`),
and, while groups are active, into a row that closes each group, over the rows of the group.
`AggregateFormat` writes the grid footer (`Total : {0:n2}`), `GroupAggregateFormat` the group footer
(`Sous-total : {0:n2}`); without them, `FormatString` then the value as text. `Sum` and `Average` add up
numbers (in `decimal`, in `double` as soon as a value is `double` or `float`), `Min` and `Max` compare
values of the same type (numbers, dates, texts), `Count` counts the rows; an empty value is
ignored. A column that has a `FooterContent` keeps it in the grid footer.

`GroupFooterTemplate` (`RenderFragment<LyraDataGridGroupContext<TItem>>`) replaces the aggregate in the group
footer row: the context gives the grouped value (`Key`), the grouped column (`ColumnKey`), the level
(`Level`, 0 for the outer grouping) and the rows of the group (`Items`, nested groups included).

```razor
<LyraDataGrid TItem="Line" Items="Lines" AllowGrouping="true" Groups="@([new LyraDataGridGroup("Group")])">
    <Columns>
        <LyraDataGridColumn TItem="Line" Property="Group" Title="Group">
            <GroupFooterTemplate>@context.Key</GroupFooterTemplate>
        </LyraDataGridColumn>
        <LyraDataGridColumn TItem="Line" Property="Emissions" Title="tCO2e" Aggregate="LyraDataGridAggregate.Sum"
                            AggregateFormat="Total: {0:n2}" GroupAggregateFormat="Subtotal: {0:n2}" />
    </Columns>
</LyraDataGrid>
```

The group footer row (`lyra-data-grid__group-footer`, `data-lyra-group-level`) exists only if a
visible column carries an `Aggregate` or a `GroupFooterTemplate`. It follows the last row of the group,
the inner groups before the outer ones; a collapsed group keeps its own under its header, a group
hidden by a collapsed ancestor has none. Like the header counters, it covers the rows of the
view: the displayed page of a paginated grid. The export writes neither group footers nor aggregates.
The header, the table footer and the group footer row are set apart by a line on the body side (under the header, above the footer and above the subtotals), the header keeping in addition its tinted backdrop (`--lyra-header-fill`). Only the bar on the left side of an element is forbidden (edge line, the owner's rule of 2026-12-15): a line at the top, at the bottom or at the end is not one. The lines between rows and between columns chosen by `GridLines` and the cell lines of `LyraSpreadsheet` remain those of a real grid.

## Selection, rows and editing

- `SelectionMode` and `Value`/`ValueChanged` (chosen rows, `IReadOnlyList<TItem>`); `KeyOf` gives the
  key that recognizes a row from one page to another. The page, the page size and the selection are an
  internal state of the grid, copied from the parameters when the host changes them.
- A row belongs to its item. With `KeyOf`, the menu open in a row, the focus on one of its controls and its
  detail follow the item when rows come in, go or change order, and leave with it: the focus then goes to the
  nearest row in view, never to a control of another row, and a dialog or a menu that was to give it back to a row
  that is gone does the same. Without `KeyOf`, or for a key that repeats, a row keeps its place and an open menu acts
  on whatever item is there by then: give `KeyOf` to any grid that refreshes while it is read.
- In multiple selection, a header checkbox checks or unchecks the selectable rows of the displayed
  page; the selections of the other pages stay in place. It does not exist in virtualization.
- `OnRowClick`, `OnRowDoubleClick`, `OnRowExpand`, `OnRowCollapse` and
  `AllowRowSelectOnRowClick`. A clickable row becomes reachable by keyboard and responds to Enter
  and Space. The control cells (checkbox, chevron, edit buttons) and the cells of a row
  being edited keep their clicks and keys: checking a box is not also a row click
  that would uncheck it, and a space typed in an editor does not select the row.
- Keyboard between rows. When the rows are clickable, the grid has only one tab stop
  among them (roving tabindex): the row that took the focus last carries `tabindex="0"`, the
  first one as long as none has taken it, and the others `tabindex="-1"` (they stay focusable by click).
  Down and Up carry the focus to the next or previous row, Home and End to the first or the
  last rendered row, without wrapping to the opposite edge, and the page does not scroll for these keys. A
  non-selectable row (`RowRender`) is skipped. Only a key pressed on the row itself moves:
  in a control of the row (button, link, field), the key stays with that control. Enter, Space and,
  in a tree, Left and Right do not change. The move is done by the focus script of the
  page (rows marked `data-lyra-row-nav`), loaded at the first focus of a row. In virtualization, it
  stops at the last rendered row: the window does not scroll by itself to reach the next one.
- `OnRowClick` and `OnRowDoubleClick` receive a `LyraDataGridRowMouseEventArgs<TItem>`: the item, its
  position and the Ctrl, Shift, Alt and Meta keys held (all false when the row is activated by
  keyboard), to select with Ctrl or Shift click and act on a plain click. `OnRowContextMenu` receives the
  same object on right click of a row, without the browser menu; the event bubbles up, so that a
  `LyraContextMenu` that wraps the grid opens at the pointer.
- `OnCellClick` and `OnCellDoubleClick` receive a `LyraDataGridCellMouseEventArgs<TItem>`: the item and its
  position (`RowIndex`), the column of the cell (`ColumnKey`, `ColumnTitle`, `ColumnProperty`, `ColumnIndex`
  among the visible data columns, control columns not counted), the value read by the column
  (`Value`, unformatted) and the keys and the pointer position, to open the detail of the double-clicked
  figure. The cell event is raised first, the row event (`OnRowClick`, `OnRowDoubleClick`)
  next; both stay active together. These are pointer events only: the keyboard
  activates rows, not cells, and the host gives the keyboard another path to the same action.
  Neither the control cells nor a row being edited raise them; without a handler, the cell
  carries no listener.
- `RowRender` receives a `LyraDataGridRowRenderArgs<TItem>`: additional CSS class (`Class`), non
  selectable row, non expandable row. It cannot produce inline style.
- `ShowEditColumn`, active by default, adds the edit actions column as soon as at least one
  visible column carries an `EditTemplate`; setting it to `false` removes this column and lets the host
  trigger editing itself. Its actions are icon buttons (pencil, check, cross) named and
  titled "Edit", "Save" and "Cancel", in a real table cell.
- `EditMode` (`LyraDataGridRowMode`: `Single` by default, `Multiple`). The grid holds its own edit
  state through `EditRowAsync`, `UpdateRowAsync` and `CancelEditAsync`, and signals it through `OnRowEdit`,
  `OnRowUpdate` and `OnRowEditCancel`. A row that enters edit mode gives the focus to a field, its
  text fully selected to type directly: that of the cell just pressed in
  this row when it has one (double click, click that the host turns into `EditRowAsync`), otherwise the
  first editable field of the row (`lyra-grid.js`, `focusEditor`). On a slow connection this call comes late: a
  reader already in a field of the row (an input, a select, a text area, a rich text, a field in a shadow root, or a
  list, calendar or panel open in a cell) keeps the focus and the caret; a button of the row is not a field. A list
  or a window that a template draws outside its row is not recognised. A key typed in an
  editor stays with the editor: Enter or Space do not raise `OnRowClick` there.
- `EditTrigger` (`LyraDataGridEditTrigger`: `Action` by default, `Cell`). `Action` keeps the current
  behaviour: the row enters edit mode through its "Edit" button (or `EditRowAsync`). `Cell` adds a single
  click anywhere in a cell whose column carries an `EditTemplate`, even empty: the row enters
  edit mode through the path of `EditRowAsync` (`OnRowEdit`, `Single` or `Multiple` mode) and the field of that
  cell takes the focus, text selected. The click triggers nothing when it comes from a control of the
  cell (link, button, field, `summary`, role `button`, `checkbox`, `combobox`, etc.), when the reader
  is selecting text, nor in a column without an `EditTemplate`; in a row already being edited it only
  moves the focus to the field of the cell. The script (`grid/edit-cell.js`) classifies the click, because a
  Blazor event has no DOM target, and signals it to .NET. With the keyboard, each editable cell carries a
  hidden native button, named "Modifier {colonne}" (`GridEditCell`): Tab reaches it (focus ring on the
  cell), Enter or Space press it. The name follows that of `EditMode` and `LyraDataGridRowMode` (an
  enumeration parameter, without the `Row` prefix, because it describes what triggers and not the mode). The actions
  column (`ShowEditColumn`) remains to save or cancel. Demo `demo-grid-edit-cell`.
- In a row being edited, Enter saves the row and Escape cancels it: the script presses the
  "Save" and "Cancel" buttons of the row, hence the same path as a click (`OnRowUpdate`,
  `OnRowEditCancel`), after having made the field validate the typed value (a click validates it by
  taking its focus, a key does not). Enter stays with a multiline field (`textarea`, `contenteditable`,
  `aria-multiline="true"`) and with a button of the cell (the calendar button, for example); both
  keys stay with an editor whose list, calendar or pane is open in the cell
  (`aria-expanded="true"`, `details[open]`), which handles them itself. The keys with Shift, Ctrl, Alt
  or Meta are not taken. Once the row is left, the focus returns to the row when it takes it, otherwise to
  its "Edit" button. Without an edit column (`ShowEditColumn="false"`), the row does not have these
  buttons and the keys stay with the host. The script listens to the document in the capture phase
  (`grid/edit-focus.js`), to read the editor in the state in which the key found it.
- A row being edited keeps its reading height in every density: a reading cell is made of
  two vertical margins and a line of text, an editor the height of a control
  (`--lyra-control-height`, taller than the line of text in the three densities). The cells that
  carry an editor give up from each margin half of the difference, and their controls (`input`,
  `select`, `button`, `.lyra-input`, `.lyra-button`, including in a wrapped editor such as the drop-down
  list or the calendar) sit at the top of their line, which then makes exactly the height of the
  control. An editor taller than a reading row (a text area) enlarges the row. The
  fixed height (`FixedRowHeight`) keeps its own rule, below.
- `DetailTemplate` with `ExpandMode` (`LyraDataGridRowMode`, `Multiple` by default), `ShowExpandColumn`
  and `ShowExpandAll`; the accessible name of the chevron comes from the resources. The header button of
  `ShowExpandAll` opens or closes the rows of the displayed page, without touching the other pages, and is
  offered only in `LyraDataGridRowMode.Multiple`.
- `ExpandedKeys` / `ExpandedKeysChanged` (`IReadOnlyList<object>`) bind the keys (`KeyOf`) of the rows whose detail is open: the host keeps the list (`@bind-ExpandedKeys`) and the grid gives it back at each opening or closing, with a single key in `ExpandMode` `Single`.

## Tree rows

`ChildrenOf` (`Func<TItem, IReadOnlyList<TItem>?>`) turns the grid into a tree: `Items` gives the
first-level rows and `ChildrenOf` the children of a row (null or empty for a leaf). The rows
are recognized by `KeyOf`.

```razor
<LyraDataGrid TItem="Line" Items="Categories" KeyOf="p => p.Id" ChildrenOf="p => p.Children"
              CanToggleTreeRow="p => p.Level > 0" InitiallyExpanded="p => false"
              ToggleTreeOnRowClick="true" @bind-TreeExpandedKeys="Expanded" OnCellDoubleClick="ShowDetailAsync">
```

- **Rendering.** The tree column (`TreeColumnKey`, failing that the first visible column) starts with an indent
  per level (`--lyra-data-grid-tree-indent`, 1.25 rem; the 8th level and beyond share the same one), then the
  chevron of a row that has children, or a blank of the same width on a leaf to align the texts.
  The row carries `data-lyra-tree-level` (depth from 0), on which the host can style a
  level (`RowRender` also gives a class per row).
- **State.** `TreeExpandedKeys` / `TreeExpandedKeysChanged` bind the keys of the open rows; the grid holds
  its own state, replaced by a new list from the host. `InitiallyExpanded` decides only once on
  the state of a row that the grid meets and that the list has not already decided; without it, everything starts closed.
  `CanToggleTreeRow` set to `false` makes a row always open and without a chevron: its children stay visible.
  Closing a row hides all its descendants. `ExpandAllTreeRowsAsync()` and `CollapseAllTreeRowsAsync()`
  open or close all the rows that can be and report it once.
- **Keyboard and accessibility.** The table takes `role="treegrid"`, each row `aria-level` (from 1) and, if
  it can open, `aria-expanded`. The chevron is a real button (name "Expand row" or "Collapse
row"), which keeps its clicks and keys. With `ToggleTreeOnRowClick`, a click on the row, Enter
  or Space open or close it, Right opens it and Left closes it; the rows become focusable.
  Each click toggles the row, so that a double click leaves it in its state (opened then closed again, or
  the reverse): the double click on a cell (`OnCellDoubleClick`) keeps its action without changing the tree.
- **Sorting and filters.** Sorting orders the siblings under their parent, at each level. A filter keeps the rows
  it retains, their ancestors (to situate them) and their descendants; while it is active, each row
  kept is shown open, without touching the saved state.
- **Virtualization.** With `ScrollMode="LyraDataGridScrollMode.Virtual"`, the tree grid virtualizes its
  visible rows: the scrolled list is the flattened tree (the open branches only), and only the rows of
  the window, with the usual overscan, are in the page, the two spacer rows holding the height of the
  rest (5,000 open nodes: about fifteen rows in the DOM). Opening or closing a branch (chevron, row
  click, Left and Right, `ExpandAllTreeRowsAsync`, `CollapseAllTreeRowsAsync`, `TreeExpandedKeys`) changes the
  total and the window, and resets the measured heights, the rows changing index. `aria-level` and
  `aria-expanded` remain those of the node; `aria-rowcount` is the number of visible nodes and `aria-rowindex` their
  rank in that list, as for a virtualized flat grid (there is no `aria-setsize` nor
  `aria-posinset`, virtualized or not). `DetailTemplate` works as in flat virtualization (one
  slot per node, detail included). As for any virtualized grid, the header checkbox and the
  "expand all" button of the details are not offered, and the Down or Up arrow stops at the last rendered
  row. Tree virtualization is local: it assumes `Items`, the window being computed on the whole
  tree; `Paged` and `All` always render all the rows.
- **Limits.** Outside `ScrollMode="Virtual"`, a tree grid renders all its rows: pagination does not
  apply to it, nor does grouping (`Groups` is ignored). `Load` is rejected with an exception, the tree
  requiring all the rows, virtualized or not. The grid footer aggregate covers the first-level rows; the export
  writes all the retained rows, at all levels and in tree order, without indent.

## Pagination

`LyraPager` serves the grid and remains usable on its own: previous, page number and next buttons, first and last with `ShowFirstLast`, page size selector. Its texts (titles and accessible names of the buttons, page size label, summary) come from the package resources, replaceable through `AddLyraEuropaTextOverrides` ([localization.md](localization.md)); it has no per-button text parameter, and each numbered button is named by its digit.

- On its own, it takes its own parameters: `Page`/`PageChanged` and `PageCount`, `PageSize`/`PageSizeChanged` and `PageSizeOptions`, `NumericPageCount` (number of numbers displayed), `ShowFirstLast`, `Justify`, `Label` (name of the navigation) and `Disabled`.
- In the grid, it is not placed by hand: the grid renders it and sets it through its own parameters, `PageSize`/`PageSizeChanged`, `PageSizeOptions`, `NumericPageCount`, `PagerJustify` (passed on as `Justify`), `PagerPlacement` (`LyraDataGridPlacement`: `Bottom`, `Top` or `TopAndBottom`, like `FooterPlacement` for the total row) and `ShowPagingSummary` (localized summary "first to last out of total"); first and last are always shown there.

In the grid, the bar appears only in `ScrollMode` `Paged` and if there is more than one page. `AlwaysShowPager` keeps it visible even on a single
page, for a layout that must not rearrange itself as filters change. A local list
that shrinks below the current page is shown from its last page, and `PageChanged` tells the
host: the bar and the summary no longer announce "page 5 sur 1".

## Presentation

`GridLines` (`Horizontal` by default, `None`, `Vertical`, `Both`), `Density` (`LyraDensity?`: null by default, the grid then follows the density of the `LyraThemeScope` around it, `Comfortable` outside any scope; a value fixes it for the grid alone), `AllowAlternatingRows` and
`Responsive`. In responsive mode, each cell
carries its heading in a `data-lyra-label` attribute and the stylesheet stacks the row as a card
below 40 rem.

Rows alternate by default (`AllowAlternatingRows`, `true` since 1.8.0): every other row
takes a share of the text colour laid over the frame, read in the scope token
`--lyra-grid-stripe-share` (4 % by default and on light scopes, 5 % on dark scopes, where
4 % left two neighbouring rows at 1.055:1 on a black frame; `DataGridEditRowAndDefaultsTests`
measures each theme and each palette in dark. Measurement of 2026-10-23 over the 225 sets of each mode, between two neighbouring rows:
light 1.063 to 1.093:1 (median 1.082), dark 1.072 to 1.150:1 (median 1.123), that is a CIE L* lightness difference of 2.4 to 3.5 in light
and of 3.3 to 5.8 in dark: dark is not weaker than light). `AllowAlternatingRows="false"` keeps rows of a
single backdrop, separated by their rule.

The header titles take the size of the cell text: `--lyra-grid-header-font-size`, which
the stylesheet reads with `1em` as fallback (the size of the grid, `--lyra-font-size-base` by default).
The header keeps the padding of the cells and grows with its titles as a row does with its text.
For the 12 px titles from before 1.8.0, set on the grid or the scope
`--lyra-grid-header-font-size: var(--lyra-font-size-sm)`.

`HighlightRowOnHover` tints the row under the pointer; `HighlightColumnOnHover` (disabled by default)
tints the whole column of the body cell under the pointer, header, filter row and footer
included, to follow a figure in a wide table. Hovering a header, a control cell
or a nested grid tints nothing. `HighlightOnHover="false"` on a column takes it out of the game:
hovered, it tints nothing (class `lyra-data-grid__column--no-hover`). Implementation: the root carries
`lyra-data-grid--column-hover` and `grid/column-hover.js` (`attachColumnHover`, `detachColumnHover`
of `lyra-grid.js`) adds and removes the class `lyra-data-grid__column--hover` on the cells of the column,
without a .NET round trip or a `style` attribute; the stylesheet paints the tint as a background image, over the
colour of a frozen cell and the row state. A cell redrawn by Blazor during the hover
gets its tint back at the next pointer movement.

## Saving the state (`StateKey`)

`StateKey` enables saving the grid state: filters, sorts, page size,
groupings, chosen widths, order, visibility, chosen frozen columns and their detachment. Without `StateKey` (and
without the global option described below), nothing is read or written. The state is a user
preference held by `LyraPreferences`, under the key `omni.grid.` followed by `StateKey`
(`omni.grid.commandes` for `StateKey="commandes"`): in the application database when it
registers an `ILyraPreferenceStore` (`AddLyraEuropaPreferences`), in the browser's `localStorage`
cache otherwise. Each sort, filter, page size choice, grouping, resize or
layout change rewrites the preference.

- Format: JSON (web conventions of `System.Text.Json`, names in camelCase) with a `version` number.
  Version 2 adds `columnOrder` (column keys in the chosen order, `null` for the declared
  order) and `columnVisibility` (key to visible or not, only for the columns that
  the user changed). Version 3 (1.15.1) adds `pageSize` (the size chosen in the
  pagination selector), `groups` (the groupings set by the reader, `{ key, descending }`)
  and `columnFrozen` (key to frozen or not, only for the columns that the user changed);
  each is `null` as long as the reader has not touched it, and the host value applies.
  Version 4 adds `frozenDetached` (`true` when the reader has detached the frozen columns, `null`
  otherwise); a state from an earlier version keeps them frozen. A state
  from version 1 (filters, sorts, widths only) or 2 is read back without loss: what it does not carry
  stays as declared. A missing part or an incomplete entry is ignored, the rest is
  restored; an unreadable value keeps the declared state.
- Restored page size and groupings: the grid applies and publishes them like a gesture of the
  reader (`PageSizeChanged`, `GroupsChanged`), bound or not. A size absent from `PageSizeOptions`
  (which the reader could not choose again) is discarded; groupings apply only on a
  grid with `AllowGrouping`, outside a tree and outside a virtualized remote grid. A different value passed
  afterwards by the host is its decision: it replaces the saved choice, which is no longer rewritten.
- Frozen columns: like visibility, the saved choice counts only on a grid with
  `AllowColumnFreeze`, where the reader can undo it; without it, the declared `Frozen` applies and the choice
  stays kept.
- Column identity: the `Key` of the column (failing that `Property`, then `Title`), the same as for
  sorts, filters and widths.
- Order: a column absent from the saved order (added since) is placed just after the column
  declared before it; a saved key whose column no longer exists is ignored. The frozen
  columns (`Frozen`) keep their frozen places: the order permutes the frozen columns among themselves and
  the others among themselves, never from one group to the other, because a frozen column is stuck to the edge by the
  width of the frozen columns that precede it.
- Visibility: `Visible` on the column is the declared visibility; a saved visibility
  wins, but only where the reader could undo it: on a grid with `AllowColumnHide`
  and for a `Hideable` column. Without `AllowColumnHide`, or for a `Hideable="false"` column, the saved
  state (database, other tab, old layout) hides nothing: the declared visibility
  applies, and the kept state counts again if the host allows hiding once more. A state that would hide
  all the columns keeps, in displayed order, the first column declared visible, as the chooser always keeps
  one. A hidden column disappears from the header, the cells, the footer, the filters and
  the export, and keeps its sort and its filter.
- Layout reset (`ResetLayoutAsync`, or the action of the column chooser): the order,
  visibility, frozen columns (frozen again if they were detached) and widths return to the
  declaration, and the state is rewritten without them (`columnOrder`, `columnVisibility`, `columnFrozen` and
  `frozenDetached` set to `null`, `columnWidths` empty); the
  filters, sorts, page size and groupings remain, and the rows are not reloaded. The preference is not deleted: deleting it
  would also take away the filters and sorts (owner's decision, PLAN-019, lot 4). The user's other
  workstations receive this layout like any modified state.
- Change received: a state modified elsewhere (another workstation through the database, another tab of the same
  browser) is reapplied to the displayed grid, without reloading the page. The rows are
  reloaded (return to the first page) only if the filters or sorts changed. A preference
  deleted elsewhere brings the grid back to its declaration.
- Prerender: with a database, the state is read from the prerender on; without a database, the browser is not yet
  reachable and the state is restored at the interactive render. The first request of a `Load` grid waits for
  this read.
- Migration from versions earlier than 1.8: `ILyraDataGridStateStore`,
  `LyraLocalStorageDataGridStateStore` and the `StateStore` parameter are removed. A grid that does not
  find its preference but finds in `localStorage`, under the `StateKey` alone, the entry that the old
  default store wrote there (an object carrying `Filters`, `Sorts` and `ColumnWidths`) takes it over
  once as a preference, then removes the entry. Another value stored under this key belongs to
  the application and is not touched. This takeover happens only without a database (`local` scope): the bare key
  is common to all users of the browser, and with an `ILyraPreferenceStore` it could
  carry the grid of another user; the entry is then left in place (see
  [preferences.md](preferences.md), "Migration to 1.8.0"). Storage refused by the browser
  takes nothing over, and the grid is displayed. A state held by an `ILyraDataGridStateStore` of the
  application's own is not taken over: it is migrated on the application side to its `ILyraPreferenceStore`, under
  the key `omni.grid.<StateKey>`.

### Every grid without `StateKey`: deduced key

An application that wants to keep the state of all its grids without writing a `StateKey` enables it
once: `services.Configure<LyraPreferencesOptions>(options => options.PersistGridState = true)`, or
`AddLyraEuropaPreferences<TStore>(options => options.PersistGridState = true)`. The option is `false`
by default: without it, nothing changes for the other applications.

- `PersistState` (`bool?`, `null`) on the grid: `null` follows the host (a `StateKey`, or the global
  option); `true` keeps the state of this grid even without the global option; `false` keeps nothing, not
  even under its `StateKey`.
- Key: a `StateKey` always wins. Without it, the key is `route:` followed by the page path
  relative to the base address, without query or fragment, in lowercase, each integer or GUID segment
  replaced with `*` (`/projets/12` and `/projets/34` share `route:/projets/*`), then `#id:` and the `Id`
  of the grid when it has one, otherwise `#cols:` and a signature (FNV-1a 64 bits, 16 hexadecimal
  characters) of the keys of the declared columns, in declaration order. The preference is therefore
  `omni.grid.route:/projets/*#id:taches`. A key that would exceed the 200 characters of the recommended
  column (see [preferences.md](preferences.md), "Recommended table") is replaced with
  `route:~` and a hash of itself.
- Reading: a grid with an `Id` reads its state before the first render, like a `StateKey`; without an `Id`,
  the signature waits for the columns to have registered, hence the end of the first render, and the first
  request of a `Load` grid waits for this read. A grid with `Items` can then be drawn once
  in its declared state before the restored state. The old entry of the pre-1.8 store is never
  taken over under a deduced key.
- Collision risk: two grids of the same page, without an `Id` and with the same columns, share
  a key and therefore a state. Likewise, a column declared under a condition (`@if`) changes the signature and
  the state is not found again. To avoid it, give an `Id` to each grid of the page, or a
  `StateKey`.

## Reordering, hiding and resetting columns

Four grid options, all disabled by default, hand the column layout to the
reader; with `StateKey`, it is kept (see above) and follows the user from one workstation to another.

- `AllowColumnReorder` (`bool`, `false`): a header is dragged onto another with the mouse. Beyond
  six pixels the press becomes a drag: the dragged header fades, a line in the accent colour on the
  start or end edge of the hovered header marks where the column will land (the hovered half
  decides), and releasing places it without sorting the column; below that, the press remains a click that sorts. Escape
  cancels the drag. The resize handle and the filter menu keep their own gestures.
  A frozen column lands only among the frozen ones, another among the others: no line appears
  on a header of the other group. The gesture lives in `grid/reorder.js` (`attachReorder`,
  `detachReorder` of `lyra-grid.js`), through classes only, without a `style` attribute; .NET is called
  only on release (`OnColumnDroppedAsync`). Each move, by drag as by keyboard, raises
  `OnColumnReorder` (`LyraDataGridColumnOrderChange`: `Key` of the moved column, `Order`, the keys
  of all the columns in the new order, hidden ones included); neither a reset nor a state
  received from elsewhere raises it.
- `AllowColumnHide` (`bool`, `false`): one checkbox per column shows or hides the column. The last
  visible column keeps its checkbox disabled: a grid without a column would have nothing left to show.
  `LyraDataGridColumn.Hideable` (`bool`, `true`) set to `false` keeps a column as declared
  (actions column, column that names the row): it is not listed when the chooser only
  hides, and its checkbox is disabled when it also reorders.
- `AllowColumnFreeze` (`bool`, `false`, 1.15.1): each row of the chooser carries, after the checkbox and
  the arrows, a pin icon toggle button (`LyraToggleButton`) named and titled "Figer la
  colonne …", whose `aria-pressed` says whether the column is frozen. A click, or Enter and Space, freezes or
  releases the column. The frozen columns stay contiguous at the start, as their sticking requires: a
  frozen column joins the end of the frozen columns, a released column the start of the others, the order
  kept is the order shown. The focus returns to the same button once the row has moved in the
  list. The choice is saved (`columnFrozen`), announced ("Column City frozen", "Column City
  unfrozen") and undone by the reset. This choice is distinct from the "Detach
the frozen columns" button (see above), which detaches all the frozen columns in one gesture and is saved separately
  (`frozenDetached`). Several frozen columns side by side each stick after the width of the
  previous ones (offsets recomputed after every render); only the last one carries the edge shadow.
- The column chooser: as soon as one of the three options is active, the header bar (see "Grid header
  and footer bars, export") is displayed, even without `ShowHeaderBar`, and carries at its end an
  icon-only button (`Columns`) named and titled "Choose columns". It opens a `LyraPopover`:
  one row per column in displayed order, hidden columns included, with the checkbox (`LyraCheckBox`
  named by the column title, or by its key without a title) then, with `AllowColumnReorder`, two
  arrows "Move … left" and "Move … right": this is the path of the keyboard and of
  assistive technologies to reorder. An arrow that would leave the list or cross the
  boundary of the frozen columns is disabled. After a move, the focus returns to the same arrow
  of the moved column, or to the other one when that arrow can no longer be used. Without `AllowColumnHide`, the
  row shows the name without a checkbox. The panel fits in a 375 px screen; while it is open, the
  frame of the grid stops clipping its content, so as not to cut the panel at the bottom of a short
  grid.
- Reset: `ResetLayoutAsync()` brings the order, the visibility, the frozen columns and the
  widths back to the declaration, keeps the filters, sorts, page size and groupings, and saves the state (see "Saving the state").
  `ShowResetLayout` (`bool`, `false`: owner's decision, the action exists but stays hidden by
  default) adds at the foot of the chooser the action "Reset layout", which does the same thing;
  a host that does not display it can offer the method elsewhere.
- Announcements: the grid holds a polite `role="status"` area, present as soon as the chooser exists, which
  says each change: "Column Amount moved to position 2 of 5" (place among the displayed
  columns; for a hidden column moved in the chooser, its place in the list), "Column
  Country hidden", "Column Country shown", "Column layout reset" (after the action of the
  chooser only: a call to `ResetLayoutAsync()` by the host announces nothing). The texts are
  in the 24 languages (`GridColumnChooser`, `GridColumnMoveLeft`, `GridColumnMoveRight`,
  `GridColumnShown`, `GridColumnHidden`, `GridColumnMoved`, `GridResetLayout`, `GridLayoutReset`,
  `GridColumnFreeze`, `GridColumnFrozen`, `GridColumnUnfrozen`).
- The header and all the cells of a column are rendered with the column key (`@key`): a
  moved column takes with it its elements and the components of its templates (a filter being typed
  stays with its column).

The "Grid, full view" demo of the showcase shows the four options, `Hideable="false"` on
the reference and `ShowResetLayout`, with a `StateKey`: the layout survives a reload. The
Chromium probe below does not yet cover `AllowColumnFreeze`: the toggle is proven by the
bUnit tests (`DataGridColumnFreezeTests`, `DataGridStateVersion3Tests`). The
script probe (`eng/scripts-probe/columns.mjs`, `LYRA_SCRIPTS_ONLY=columns`) verifies it in
Chromium: drag, Escape, frozen boundary, keyboard and focus, hiding, reload, reset,
375 px, without a CSP violation or a console error.

## What is deliberately not provided

- `Style`: a `style` attribute would violate the CSP contract. The replacement is `Class`, `Height`,
  `GridLines`, `Density` and the column widths.
- Dragging and dropping headers onto the grouping panel: grouping is driven by the
  header button and by `Groups`.
- A filter rendering of the host's choice outside the two provided locations: the filter row, or
  the header menu (`FilterPlacement`); `FilterTemplate` replaces the control, not its frame.
- Dragging a header by touch: on a touch screen, a press on the header scrolls the
  table; the column chooser remains the path to reorder.
- An event for hiding a column: only the move is reported (`OnColumnReorder`);
  the chosen visibility is read in the saved state.

## Tree: `LyraTree` and `LyraTreeItem`

`LyraTree<TValue>` is a tree (`role="tree"`) of `LyraTreeItem<TValue>`, with single or multiple selection
(`aria-multiselectable`), the selection being bound by `Value`/`ValueChanged`; `Label` (`string?`) names it.
Each entry (`role="treeitem"`) declares its children in its content or loads them on demand at its
first opening (loading state announced, failure signalled and reported through `OnLoadError`), including
when it is open from the start.

**Keyboard** (the WAI-ARIA tree pattern, [accessibility-contract.md](contracts/accessibility-contract.md)). The tree is a
single tab stop: Tab enters on the selected entry (the first one without a selection), then on the entry last left, and
the buttons of a row are not tab stops of their own. Up and Down move to the previous and next entry on screen, Home and
End to the first and last. Right opens a closed branch, then enters its first child; Left closes an open branch, and
otherwise goes to the parent entry (the two are swapped in a right-to-left page). Enter and Space select, without bubbling
up to the ancestor. `lyra-tree.js` moves the focus: without it, every entry stays a tab stop, and Right and Left still
open and close.

`LyraTreeItem.LoadChildren` (`Func<CancellationToken, Task>?`) loads the children at the first opening of the entry, which the host then renders in `ChildContent`; a newer opening cancels a load still in progress.
The branch is loaded once. It is loaded again when the entry receives another loader: another method, or another
object's. A lambda written in the markup of a loop, `token => LoadAsync(node, token)`, is a new delegate at each render
of the host. It counts as the same loader while `Value` does not change and the local variables it captures hold the
same objects; texts, numbers and structures are compared by content. Nodes rebuilt by a refresh are therefore loaded
again, even under the same `Value` and `@key`, and even when their `Equals` calls them equal.

Two consequences. An object made at each render (`var node = new Node(path)` in the loop) loads an open branch at each
render, even when only another lambda of the same block captures it: keep such objects in a field. A field or parameter of the host read by the lambda is not a captured variable: when
it changes (a search text, for example), copy it to a local variable that the lambda uses, or give the entry a new `@key`.

### Enriched row

`LyraTreeItem.TextContent` replaces the text of the row with a fragment (icon, formatted label,
note), independently of the child elements of `ChildContent`. It is rendered in the button of the
row, hence without an interactive element, and `Text` then becomes the accessible name of the row. Without it,
the row displays `Text` as before.

### Expand all, collapse all

`ExpandAllAsync()` opens each entry that has children, then those it reveals as they
render (a branch with on-demand loading loads its children); `CollapseAllAsync()` closes them all.
Each entry reports it through its `ExpandedChanged`, so that a `@bind-Expanded` of the host follows.

### Drag and drop

`AllowDragDrop` (disabled by default) lets one entry be dragged onto another with the mouse (HTML
drag and drop); the tree does not reorganize itself: `OnItemDropped` receives a `LyraTreeDropEventArgs<TValue>`
(`Dragged`, the dragged value, and `Target`, that of the destination entry), and the host makes the target the
new parent in its data, then renders the tree again (one `@key` per entry keeps the state of each).

```razor
<LyraTree TValue="string" AllowDragDrop="true" CanDrag="n => n.Length > 1" CanDrop="(n, target) => target != n"
          OnItemDropped="Move">
```

- **Rules.** `CanDrag` says whether an entry can be dragged (all active entries by default); `CanDrop` says whether
  the dragged entry can arrive on a target. Never on itself nor in its own branch: the package
  forbids it before asking the host. A refused target is not highlighted and the browser shows
  the drop as forbidden (the `dragover` is not cancelled).
- **Visual feedback.** The dragged row fades (`lyra-tree__row--dragging`), the row that accepts the entry
  under the pointer takes a tinted backdrop and a dashed outline (`lyra-tree__row--drop-target`), the
  root carries `lyra-tree--dragging` during the drag. No `style` attribute.
- **Script and CSP.** `lyra-tree.js` (`attachTreeDrag`, `detachTreeDrag`) only gives the drag the
  data that some browsers require to start it; the state stays in .NET, without an inline
  handler. It also moves the focus with the arrows, Home and End, keeps the tree a single tab stop and swaps the two
  horizontal arrows of a right-to-left page before .NET receives them (`attachTreeKeys`, `detachTreeKeys`), and is
  therefore loaded for any tree, drag and drop or not.
- **Limits.** No keyboard equivalent: a host that needs one offers its own "Move to" action.
  No drop between two entries nor at the root: the drop is made on an entry, which becomes the parent.
  Verified in Chromium; a drag that starts on the button of the row is not guaranteed in all
  browsers.

## Spreadsheet

`LyraSpreadsheet` is a simple spreadsheet, not an Excel: a grid of cells named by column letters
and row numbers, an active cell, in-place entry, a formula bar and
formulas computed on the sheet.

```razor
<LyraSpreadsheet @bind-Value="budget" ShowFormulaBar="true" ShowGridLines="true" />

@code {
    private LyraSpreadsheetData budget = LyraSpreadsheetData.FromRows(
    [
        ["Item", "January", "February"],
        ["Rent", "850", "850"],
        ["Total", "=SUM(B2:B2)", "=SOMME(C2:C2)"]
    ], rowCount: 10, columnCount: 6);
}
```

- **Model.** `LyraSpreadsheetData` is immutable and serializable: `ColumnCount` and `Rows`, rows
  of entries as typed (`12`, `Loyer`, `=SUM(B2:B6)`), never results. `GetInput`,
  `WithInput` (which enlarges the sheet to reach a position), `AddRow`, `AddColumn`,
  `Evaluate` (the computed value, as `LyraSpreadsheetValue`), `ColumnName`, `Address`, then `ToJson`
  and `FromJson` (`{"columnCount":3,"rows":[[...]]}`, written and read without reflection, hence safe under
  trimming). Each modification produces a new sheet, reported through `ValueChanged`.
- **Size.** A sheet holds at most `MaxRows` (10,000) rows, `MaxColumns` (500, that is up to column
  `SF`) columns and `MaxCells` (250,000) cells: each modification copies the cells and the component
  draws them all, without virtualization: the advertised practical size is 10,000 cells, the one measured by its performance budget ([performance-budgets.md](performance-budgets.md)). `Create`, `FromRows`, `WithInput` (a distant address such as
  `A9999999` no longer allocates the intermediate rows), `AddRow` and `AddColumn` throw an
  `ArgumentOutOfRangeException` beyond that; `FromJson` throws the documented `JsonException`. The add buttons
  of the component are disabled at the limit.
- **Entries.** A number is read in the current culture or with a point; a trailing `%` divides by
  one hundred; a leading apostrophe forces text; `=` opens a formula.
- **Formulas.** References `B3` (or `$B$3`, without anchoring effect for lack of fill copy), ranges `A1:A5`
  as argument, `+ - * / ^`, sign, trailing `%`, parentheses, text in quotes, and the functions
  `SUM`, `AVERAGE`, `MIN`, `MAX`, `COUNT`, `ROUND`, `ABS`, also as `SOMME`, `MOYENNE`, `NB` and
  `ARRONDI`. Arguments are separated by `,` or `;`, and the decimal separator of a formula is the
  point. In a range, text and blank are ignored; in arithmetic, blank counts as zero.
- **Errors.** `#REF!` (reference outside the sheet), `#DIV/0!`, `#NAME?` (unknown function),
  `#VALUE!` (text or range where a number is expected), `#NUM!` (non-finite result), `#CIRC!`
  (formula that depends on itself) and `#ERROR!` (unreadable formula, or nesting of parentheses, signs or cell references beyond 256 levels). An error propagates to the
  cells that read it. Each cell is computed once per version of the sheet.
- **Keyboard.** Arrows (Ctrl to go to the edge), Tab and Shift+Tab along the row, the sheet
  being left at the end of the row; Enter or F2 opens the cell, typing replaces it, Enter
  validates and moves down, Tab validates and goes to the next column, Escape cancels, Delete empties; Home, End, Ctrl+Home,
  Ctrl+End, Page Up and Page Down. In replace entry, an arrow validates and moves; in
  edit mode (Enter, F2, double click), it moves the cursor. The formula bar edits the
  active cell in the same way. In a right-to-left page, where the next column is on the left,
  the Left arrow goes to it and the Right arrow to the previous one (the script swaps the two keys before
  .NET receives them); Tab always follows the column order.
- **Accessibility.** A single focus stop, `role="grid"`, the active cell announced through
  `aria-activedescendant`, row and column headers, `aria-readonly` in read-only.
- **Parameters.** `ReadOnly`, `ShowFormulaBar`, `ShowGridLines`, `AllowAddRows`, `AllowAddColumns`,
  `Label`, `ActiveCellChanged` (A1 address). `AddRowAsync` and `AddColumnAsync` are public.
- **CSP.** No `style` attribute. `lyra-spreadsheet.js` only decides about the keys whose effect the browser
  keeps (Blazor cannot cancel a key case by case), places the cursor at the end of the
  entry and brings the active cell into the visible area. The column width
  (`--lyra-spreadsheet-column-width`, 7.5 rem) and the height of the scrolling area
  (`--lyra-spreadsheet-height`, 26 rem) are redefined on a host class.

Out of scope, deliberately: range selection, copy and paste, formula fill, per-cell
number formats, per-column width, insertion or deletion in the middle of the sheet,
conditional functions and comparison operators.

## Log: `LyraLogViewer`

`LyraLogViewer` displays a log: numbered lines with their time and severity, warnings and
errors tinted. It follows the last line as long as lines arrive and lets go as soon as the reader
scrolls up, with a button to return to the most recent one. A level filter hides the lines below a
severity (`ShowLevelFilter`, `MinimumLevel`), and a search (`ShowSearch`, `SearchText`) marks each
occurrence of a text and goes from one line that contains it to the next (the counter counts these lines) without hiding any line; `Wrap` wraps long
lines. Without `Wrap`, the log scrolls in width and the number and time of each line,
grouped in a gutter (`lyra-log-viewer__gutter`), stay stuck to its start, opaque, on the
tint of their line. The component
opens no connection: the host passes it the lines, append-only (a line replaced before the
last position already seen is not detected; a shorter list, or one whose line at that position changed, starts again
from zero).

Log parameters. `Lines` (`IReadOnlyList<LyraLogLine>`, required) gives the lines, from the oldest to the most recent. `Follow` (true by default) says whether the view follows the last line: the reader who scrolls up switches it off, a return to the bottom or the button restores it, and `FollowChanged` reports both. `MinimumLevelChanged` is raised when the level filter changes and `SearchTextChanged` when the searched text changes, so that `MinimumLevel` and `SearchText` bind through `@bind`. `ShowLineNumbers` (true by default) shows the number of each line, counted in the whole log even when a filter hides lines; `ShowTimestamps` (true by default) shows before the text the time of the line (`LyraLogLine.Timestamp`), in the `TimestampFormat` format (`HH:mm:ss` by default) and in the `TimeZone` time zone (the local time zone by default); `ShowLevels` (false by default) writes the level name of each line, warnings and errors staying tinted and named to screen readers. AnsiMode (LyraAnsiMode, Render by default) reads the ANSI sequences of a line (next section).

### ANSI sequences: `AnsiMode`, `LyraAnsiText`, `LyraAnsi`

A command-line program log carries escape sequences (`ESC [ 32 m`): without processing, the browser
draws the escape byte as nothing and leaves `[32m` on screen. `AnsiMode` (`LyraAnsiMode`, `Render` by default) says what `LyraLogViewer` does with them; the line
is never modified, only the display changes:

| `AnsiMode` | Display |
| --- | --- |
| `Render` | Colours, bold, dimmed text, italic and underline are drawn; no sequence is visible. |
| `Hide` | The sequences are removed without drawing anything: the text alone. |
| `Raw` | The line as written, sequences included (the escape byte itself is not drawn, the rest of the sequence stays visible). |

The search (`ShowSearch`), the marking of its occurrences and its counter apply to the displayed text: without the sequences in `Render`
and in `Hide` (an occurrence can straddle two ranges of different colours, it is marked in both), on the raw line in
`Raw`; changing `AnsiMode` restarts the search. Line numbers do not change. `LyraLogViewer` offers neither export nor copy: the host
that exports the log writes `LyraLogLine.Text` as it stored it, sequences included, and a text selection on screen (`Render`,
`Hide`) is copied without sequences.

`LyraAnsiText` (`Text`, `Mode`, `LyraAnsiMode`, `Render` by default) does the same for a line outside a log, a grid cell for example
(`<LyraAnsiText Text="@row.Message" />`). It writes a `span` (`lyra-ansi`); white-space handling and line wrapping are those of its host.
`LyraAnsi` is the same reading without a component: `LyraAnsi.Parse(texte)` returns the ranges (`LyraAnsiSegment`: `Text`, `Bold`, `Dim`, `Italic`,
`Underline`, `Foreground`, `Background`, the colours being an index from 0 to 15 or `null`), `LyraAnsi.Strip(texte)` the text alone.

What is recognized, by a hand-written reader (no regular expression, hence no backtracking; a sequence of more than 256 characters, 4096
for a string, is not one):

- The formatting sequences `ESC [ … m` (and the single-character introducer U+009B): reset (0), bold (1), dim (2), italic (3),
  underline (4, `4:0` turns it off), their ends (22, 23, 24), the sixteen text colours (30 to 37, 90 to 97) and background colours (40 to 47, 100 to 107) and their defaults (39, 49).
  The extended colours (`38;5;n`, `38;2;r;g;b`, with semicolons or colons) are read in full then brought back to the closest of the sixteen, so that
  the tint stays guaranteed readable; an incomplete code is consumed without any digit being displayed. The other codes (blink, reverse video, strikethrough…) are read and ignored.
- Every other control sequence (cursor movement, erase, window title, hyperlink, device control string) is removed from the display, as is a lone escape.
  The text outside sequences is preserved character for character.
- A code in brackets **without** its escape byte (`[90m`) is ordinary text and stays displayed: it cannot be told apart from a bracketed word of the log, and
  nothing must be lost from a line. A host whose transport removes the escape byte restores it before storing the line.
- A malformed sequence loses its introducer and keeps the rest as text; a sequence cut by the end of the line is removed entirely.

Colours. The sixteen colours are the tokens `--lyra-ansi-0` to `--lyra-ansi-15` (0 to 7: black, red, green, yellow, blue, magenta, cyan, white; 8 to 15: their bright versions),
generated with each palette in both modes, with values specific to light and to dark: in light the "black" is the strong ink and the "white" a dark
grey, in dark the reverse, a bright colour is always lighter than its normal one. Each is held to at least 4.5:1 on the log surface (grid, card or page backdrop), on the
surface tinted with what a background colour adds to it, on the tint of a warning or error line and on that of a search occurrence, in every theme and every palette
(`AnsiThemeContrastTests`). Rule for a background colour: `lyra-ansi-bg-N` paints 12 % of the colour over the surface; the default text and each of the sixteen text colours
keep 4.5:1 there (same tests, against the worst possible backdrop). Dimmed text takes the theme's muted text colour, never an opacity that would lower the ratio.
A host that redefines one of these tokens answers for its contrast itself.
## Markdown export: `LyraMarkdownExportButton`

A grid exports through its own bars (next section). `LyraMarkdownExportButton<TItem>`
serves exports outside a grid: a list of cards, a dashboard, a report. It is a button that
downloads rows as a Markdown file, to be read by an AI: all the announced rows, read by the page
provider of the export, and not only the displayed page. It is busy during the read, and a failed page produces no file.

A single export model serves the grid and this button, and Markdown is only one format among others in it
(`LyraTableExportFormat`). `Export` describes the source with a `LyraTableExport<TItem>`: `Title`, `Columns`
(`LyraTableExportColumn<TItem>` entries: title and cell text), `LoadPage` (a `LyraTableExportPageRequest`
numbered from 1 that gives `Skip`), `Fields` (`LyraTableExportField` entries, like `ExportFields` of the grid),
`RowLimit`, `PageSize`, `RowKey` (a row read twice is written only once) and `EmptyText`. The
`LyraTableExporter` service (registered by `AddLyraEuropaBlazor`) draws from it a `LyraTableExportDocument` through `ReadAsync`,
which `RenderAsync` writes in any format: a host that also wants CSV or Excel from this source
does not read its pages twice. `ToMarkdown(document)` gives the Markdown text, `EscapeCell` and `EscapeInline`
the escaping of a cell and of a header line. Every data text (title, header labels and
values, empty text, column titles, cells) is written inert in it: the backslash and the vertical
bar are preceded by a backslash (a value `a\|b` stays a single cell with text
`a\|b`); the Markdown punctuation that opens a link, an image, an emphasis, code, a heading or a strikethrough
(`` ` * _ [ ] ( ) ! # ~ ``) is too; `&`, `<` and `>` become `&amp;`, `&lt;` and `&gt;`, so
that no HTML tag, automatic address `<http://…>` or entity from the data is active. In a cell,
a line break (CRLF, LF or CR) then becomes a real `<br>`; `EscapeInline` changes it to a space and
additionally escapes a leading `-`, `+` or `=` and the dot that follows leading digits (`1.`), so that a line
opens neither a list nor a heading underline.
`OnExport` receives the produced `LyraTableExportDocument` once the file is handed over (an exception from its handler propagates, it is not an export failure), `OnExportError` the exception of a failure; `Text` (`string?`) replaces
the localized label of the button. When the source announces no total and the read stops on a
full page at the row limit, the document writes "N sur au moins M" and a note says so:
`LyraTableExportDocument.TotalIsLowerBound` is then true and `IsComplete` false. The file is named
`{FileName}-{yyyy-MM-dd-HHmm}.md`, UTC time (`FileName` is `export` by default).

`LyraMarkdownExportButton.Variant` (`LyraButtonVariant`, `Secondary` by default) sets the emphasis of the button, like that of `LyraButton`.

## Grid header and footer bars, export

`ShowHeaderBar` and `ShowFooterBar` (`bool`, `false`) add a bar above or below the rows,
inside the table frame: the border and the backdrop that surrounded the table then surround bars and rows
together, each bar separated from the rows by a line. Without a bar, the grid renders as before. Each
bar receives the host's content (`HeaderBarContent`, `FooterBarContent`, `RenderFragment`), and the column
chooser stays at the end of the header bar.

**The export buttons are at the bottom right**, at the end of the footer bar (left in a right-to-left page),
as soon as either `ShowHeaderBar` or `ShowFooterBar` is `true`, with nothing else to set: a grid that only asks
for a header bar gets the footer bar for its buttons, and a header bar left with neither content nor column
chooser is not drawn. The footer bar is under the rows and outside their scrolled area, so it stays in place
with `Height`, `MaxHeight`, virtual scrolling and `FillAvailableHeight`; the pager, when there is one, comes
under it. On a narrow screen the buttons wrap and stay at the end.

`HeaderBarExport` and `FooterBarExport` (`LyraDataGridBarExport?`, `null`) write another place: `Start`,
`End` or `None` for that bar. What is written is kept:

| Written | The buttons |
|---|---|
| nothing | end of the footer bar |
| `FooterBarExport` `Start` or `End` | that side of the footer bar |
| `HeaderBarExport` `Start` or `End` (header bar shown) | that side of the header bar, and not repeated below |
| both sides | both bars, once each side is shown |
| `HeaderBarExport` `None` | not in the header; still at the end of the footer bar when `ShowFooterBar` is `true`, else none |
| `FooterBarExport` `None` | not in the footer; in the header bar when it is shown, at its end unless `HeaderBarExport` says otherwise |

A hidden header bar carries nothing.

The formats are chosen one by one: `ExportMarkdown`, `ExportCsv`, `ExportExcel`, `ExportPdf` (`bool`,
`true` by default). `Markdown`, `Csv` and `Excel` are written by the package, without a dependency; `Pdf` is written
by the host, which registers an `ILyraTableExportRenderer` (a format that nobody writes has no button;
a host engine that writes one of the first three replaces that of the package). Each button is an icon
alone, smaller than a `Small` button and following the density, named and titled "Exporter en Markdown"
(`FileMd`, `FileCsv`, `FileXls`, `FilePdf`); the group is named "Table export". The buttons use the
`Secondary` variant (neutral grey), an export being another action of its area; `ExportVariants`
gives another one per format (Markdown in `Primary`, for example).
`ShowExportButtonText` (`bool`, `false`) writes the format name next to the icon ("Markdown", "CSV",
"Excel", "PDF"), for a wide bar where the icon alone reads poorly; the accessible name and the title
stay "Exporter en Markdown", which contains the visible text (WCAG 2.5.3), and the cancel button,
when `ShowExportCancel` shows it,
likewise displays "Cancel".
`ShowExportCancel` (`bool`, `false`) shows an "Cancel" button next to the buttons during an export. By
default, only the button of the format in progress changes (busy), the others are disabled and nothing else
appears: a cross popping up after the click read as an error (acceptance review R1-23). A grid that
leaves the page abandons its export in both cases.
`BarButtonSize` (`LyraControlSize?`, `null`) sets the size of the bar buttons: export buttons,
their cancellation and the trigger of the column chooser. Null, they stay compact, smaller than a
`Small` button (class `lyra-data-grid__bar-button--compact`), for a low bar; a size makes them
`LyraButton` instances of that size, like the other buttons of the page (`LyraControlSize.Medium` for the default
size of buttons).

```razor
<LyraDataGrid TItem="Order" Load="LoadAsync" KeyOf="@(c => c.Id)"
              ShowFooterBar="true"
              ExportCsv="false" ExportExcel="false" ExportPdf="false"
              ExportFileName="orders" ExportTitle="Orders"
              ExportFields="@(new LyraTableExportField[] { new("Application", "Shop") })">
    <FooterBarContent><span>Data as of yesterday</span></FooterBarContent>
    <Columns>
        <LyraDataGridColumn TItem="Order" Property="Reference" Title="Reference" />
        <LyraDataGridColumn TItem="Order" Title="Status" ExportValue="@(c => Label(c.Status))">
            <Template Context="c"><LyraBadge>@Label(c.Status)</LyraBadge></Template>
        </LyraDataGridColumn>
    </Columns>
</LyraDataGrid>
```

- **Former parameters removed in 1.9.0.** ExportFormats and ExportPosition no longer exist: the bars (ShowHeaderBar,
  ShowFooterBar) and the four format switches above replace them.

- **Rows.** All those that the current filters retain, in the current sort, and not the displayed page or
  window: the filtered and sorted set of a grid with `Items`; for a grid with `Load`, successive
  calls of 200 rows with the current sorts and filters, up to the announced total or to
  `ExportRowLimit` (5,000 by default). `ExportLoad` replaces `Load` for this read when `Load` does
  more than answer its request (it retains the served page, for example). The export changes nothing of what
  the grid displays; an "Cancel" button interrupts it, and so does leaving the page.
- **Copying a short export.** `CopyMaxRows` (10 by default, 0 or less: never; request from a client
  application, acceptance review R-10): next to the Markdown button (`ExportMarkdown`), a "Copy as Markdown"
  button (copy icon, after the format buttons, class `lyra-data-grid__export-copy`) puts on the
  clipboard the very Markdown document that the `.md` file contains, without a download. It is
  offered only when the rows retained by the filters are known and at most `CopyMaxRows`: the
  count of the filtered set of a grid with `Items`, the announced total of a grid with `Load` (without an announced
  total, no copy). The button says "Copied" for two seconds, or "Copy failed" when the
  browser refuses the clipboard (same fallback as `LyraCopyButton`, polite announcement). A copy does not raise
  `OnExport`; a document that cannot be read raises `OnExportError` like an export.
- **Columns.** The visible columns that read a value (`Property` or `Value`). A column made of a
  single `Template` (actions) is not written, unless it gives `ExportValue`, which also replaces the
  value of a column whose template shows something else (a translated status). `Exportable="false"` removes
  a column from the export. Conversely, `ExportOnly="true"` (request from a client application, acceptance review R-18)
  declares a detail column that the screen never draws (no header, no cells, no column
  chooser, no sort, filter or grouping) but that every export writes; it needs a value source
  (`Property`, `Value` or `ExportValue`). In the file, it follows the written column declared just before it.
  A column that the reader hides in the chooser stays out of the export. Do not give it a
  `DefaultFilterValue`: that filter would still apply to the rows without being visible.
- **Document.** `LyraTableExportDocument`: title (`ExportTitle`, failing that `Caption`), header lines
  (`ExportFields`, then one active filter per line, added by the grid), columns with their kind
  (`Text`, `Number`, `Date`, `Boolean`), cells (the displayed text, and the typed value when there is
  one), generation time, announced total, limit, culture. It carries neither delegate nor component: it
  serializes as it is to JSON, which lets a WebAssembly host send it to its server, which writes
  the workbook or the PDF there.
- **CSV.** RFC 4180, CRLF line ends, UTF-8 with byte order mark; `;` separator when the
  culture writes decimals with a comma; a number is written as a value, without a thousands
  separator; a text that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is
  preceded by an apostrophe, so that a spreadsheet does not execute it as a formula.
- **Excel.** An Office Open XML workbook (`.xlsx`) written by the base library alone
  (`System.IO.Compression` and an XML writer), hence also under WebAssembly, without any additional NuGet package
  (`LyraTableExporter.ToXlsx`). A sheet named after the title (31 characters at most, without the
  characters `[ ] : * ? / \` that a sheet name refuses), a header row in bold, frozen on scroll
  and carrying an automatic filter, then one row per exported row: a number as a number, a date as a
  date (short format of the machine, or `yyyy-mm-dd hh:mm` when it has a time), a boolean as a boolean, the
  rest as text. Each column is as wide as its longest text, between 8 and 60 characters. No
  cell carries a formula; a text that starts like a formula (`=`, `+`, `-`, `@`, tab,
  carriage return) is marked as text (`quotePrefix`): editing it in the spreadsheet does not execute it. The
  control characters forbidden in XML are removed. As in CSV, the title and the header lines of the
  document are not written into the sheet.
- **File.** `{ExportFileName}-{yyyy-MM-dd-HHmm}.{extension}`, UTC time (`shop-logs-2026-10-01-0840.md`); without `ExportFileName`, the name comes from `ExportTitle`, then from `Caption`, in lowercase without accents and with hyphens (`export` by default). `OnExport` receives the document
  once the file is handed to the browser. An export cut by the limit says so in the bar; a failure
  displays "The export failed." there, produces no file and passes the exception to `OnExportError`.
  An exception raised by the `OnExport` handler is not an export failure (the file is
  already handed over): it propagates like that of any event handler.
- **Outside a grid.** `LyraTableExporter` (service registered by `AddLyraEuropaBlazor`) writes a document
  in a format: `Supports`, `RenderAsync`, `ToMarkdown`, `ToCsv`, `ToXlsx` (and `XlsxContentType`).
  `LyraTableExportDownloader` (same registration) writes a table that the host builds itself, an
  income statement or a balance sheet, and hands it to the browser: `DownloadAsync(document, format, fileName)`
  downloads `{fileName}.{extension}` and returns the file.
- **Any file.** `LyraFileDownloader` (same registration) hands the browser a file that the host holds: `DownloadAsync(byte[] content, fileName, contentType)` or, for a large file, `DownloadAsync(Stream content, fileName, contentType)` (the stream is read through `DotNetStreamReference` and stays open, the caller has to dispose it). A Blob behind an object URL that a hidden link follows, then revoked: no network, no CSP authorization. An empty name or type throws `ArgumentException`. `LyraTableExportDownloader` relies on it.
- **Filtered text.** `LyraFilterHighlight` (`Text`, `Filter`, `IgnoreCase`) marks each occurrence of the filter in a text, for a cell or a list that a filter field narrows: same comparison and same class `lyra-combo__match` as the suggestions of the grid filters.

```csharp
@inject LyraTableExportDownloader Downloader

var document = new LyraTableExportDocument
{
    Title = "Income statement 2026",
    Columns = [new("Item", LyraTableExportValueKind.Text), new("2026", LyraTableExportValueKind.Number)],
    Rows = Lines.Select(p => (IReadOnlyList<LyraTableExportCell>)[new(p.Label), new(p.Amount.ToString("n2")) { Number = p.Amount }]).ToArray()
};
await Downloader.DownloadAsync(document, LyraTableExportFormat.Excel, "income-statement-2026");
```

```csharp
// Host: the format that the package does not write (and, here, its own workbook instead of that of the package).
builder.Services.AddScoped<ILyraTableExportRenderer, ServerSideRenderer>();

public sealed class ServerSideRenderer(HttpClient http) : ILyraTableExportRenderer
{
    public bool Supports(LyraTableExportFormat format) => format is LyraTableExportFormat.Excel or LyraTableExportFormat.Pdf;

    public async Task<LyraTableExportFile> RenderAsync(LyraTableExportDocument document, LyraTableExportFormat format, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync($"api/exports/{format}", document, cancellationToken);
        response.EnsureSuccessStatusCode();
        return new(await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString(), format == LyraTableExportFormat.Pdf ? "pdf" : "xlsx");
    }
}
```

## Card board: `LyraKanban`

`LyraKanban<TItem>` arranges cards in columns and lets the reader move a card from one column
or place to another, with the mouse or entirely with the keyboard. The board never modifies
`Items`: a move is reported through `OnItemMove` (`LyraKanbanMove<TItem>(Item, FromColumn,
ToColumn, Index)`, `Index` counted among the other cards of the destination column) and the host applies it
then saves it; without that the card stays where it was. Without an `OnItemMove` handler, the cards
do not move at all (read-only board).

```razor
<LyraKanban TItem="Case" Columns="Columns" Items="Cases" ColumnOf="@(d => d.State)"
            KeyOf="@(d => d.Id)" ItemLabel="@(d => d.Reference)" OnItemMove="MoveAsync">
    <CardTemplate Context="d"><strong>@d.Reference</strong>: @d.Requester</CardTemplate>
</LyraKanban>
```

- **Parameters.** `Columns` (`LyraKanbanColumn(Key, Title)`, in drawing order), `Items`, `ColumnOf`
  (a card whose key names no column is not drawn), `CardTemplate`, `KeyOf` (stable
  identity of the items, the item itself by default), `ItemLabel` (name of the card in the announcements,
  its text by default), `ColumnHeaderTemplate` (replaces the title and the counter), `Label`
  ("Kanban board" by default) and `EmptyColumnText` ("No cards").
- **Keyboard.** Each card takes the focus. Space or Enter grabs it; the arrows carry it along
  its column and from one column to another, the card being drawn where it would fall; Space or
  Enter drops it and Escape puts it back. With no card grabbed, the arrows move the focus from one
  card to another (an empty column is skipped). In a right-to-left page, where the next
  column is on the left, the Left arrow goes to it and the Right arrow to the previous one. A key pressed on a control placed in a card
  stays with that control. A key on another card abandons the move in progress.
- **Announcements.** A polite live region announces the grab, each position ("A : colonne En cours,
  position 2 sur 3."), the drop and the cancellation; a repeated announcement is rendered differently so as to be
  read again. The keyboard help is linked to each card through `aria-describedby`.
- **Accessibility.** The board is a named `region`; each column is a `section` and a list
  named by their header, whose counter is read in full words ("Cartes : 2").
- **Mouse.** Native drag and drop: the targeted column is tinted and a dashed slot opens
  before the card that the dragged card would precede. A drop at its own place reports nothing.
- **Script and CSP.** `lyra-kanban.js` does only what Razor cannot: keep the keys of
  inner controls, cancel the scrolling of the arrows and space, pass the keys of the
  card to .NET through a `DotNetObjectReference` released on destruction, move the focus and
  supply to the browsers that require it the data of a drag. It writes no style and depends
  on no animation frame. No state is marked by a side line: backdrop, dashes and shadow.
- **Proofs.** `KanbanComponentTests` (rendering, roles and names, complete keyboard move, cancellation,
  abandonment, board without a move handler, drag and drop, release of the bridge).

## Reorderable list: `LyraSortableList` and `LyraDropZone`

`LyraSortableList<TItem>` shows items as a list or a grid of thumbnails and lets the reader put them back in
order, one at a time or several selected together, with the mouse, finger, stylus or entirely with the keyboard, and
drop them on a `LyraDropZone` (an album, a trash bin). Where `LyraKanban` arranges cards in named
columns, this list has only one order. It never modifies `Items`: a move is reported through `OnItemsMove`
(`LyraSortableMove<TItem>(Items, Index)`, `Index` counted among the remaining items once the moved ones are removed) and
`ApplyTo(items)` gives the new order; a drop on a zone is reported through `OnDropToZone`
(`LyraSortableDrop<TItem>(Items, Zone)`). Without either handler, nothing can be grabbed (read-only list).

```razor
<LyraSortableList TItem="Photo" Items="Photos" Layout="LyraSortableLayout.Grid" KeyOf="@(p => p.Id)"
                  ItemLabel="@(p => p.Title)" Group="photos" @bind-SelectedItems="Selected"
                  OnItemsMove="@(m => Photos = m.ApplyTo(Photos))" OnDropToZone="DropAsync">
    <ItemTemplate Context="p"><img src="@p.Thumbnail" alt="" /> @p.Title</ItemTemplate>
</LyraSortableList>
<LyraDropZone Group="photos" Key="album" Label="Album" />
```

- **Parameters.** `Items`, `ItemTemplate`, `KeyOf` (stable identity, the item by default; the selection follows it),
  `ItemLabel` (name in the announcements, its text by default), `Layout` (`LyraSortableLayout.List` by default, `Grid`:
  thumbnails of at least `--lyra-sortable-tile`, 9rem, that wrap), `Label` ("Sortable list"), `Group`
  (the accepted zones), `SelectedItems` and `SelectedItemsChanged` (multiple selection, only with this handler),
  `OnItemsMove`, `OnDropToZone`. `LyraDropZone`: `Group`, `Key`, `Label` (required, accessible name and announcement) and
  `ChildContent` (the label by default).
- **Pointer.** The mouse and the stylus carry the item off as soon as they have moved it by a few pixels; the finger
  first holds it pressed for a moment (450 ms), so that a swipe scrolls the page without grabbing anything, and no
  context menu opens. The item follows the pointer and the others make room for it where it would fall; above a
  zone of the group, the list returns to its order and the zone fills with the accent colour. Escape during the drag
  cancels; the click that follows a drop does not reach the item.
- **Selection.** A click selects one item alone, Ctrl or Cmd + click adds or removes one, Shift + click
  selects a range, a touch of the finger or stylus adds or removes. An item grabbed while it is selected
  carries the whole selection, as a single block, with a counter.
- **Keyboard.** Each item takes the focus; with nothing grabbed, the arrows move the focus (by one row with
  Up and Down in a grid). Space or Enter grabs the item (and its selection); the arrows carry it, beyond
  the last place to the zones of the group in page order; Space or Enter drops it, Escape puts it back in
  place. Ctrl + Space selects or deselects the item. In a grid written right to left, the horizontal
  arrows are reversed. A key pressed on a control placed in an item stays with that control.
- **Announcements and accessibility.** The list is a named `listbox` (`aria-multiselectable` with selection), each
  item an `option` (`aria-selected`) described by the keyboard help; a polite live region announces the grab, each
  position ("Position 2 sur 4."), the hovered zone, the drop, the cancellation and the number of selected items. An
  item being an `option`, its template contains no interactive control.
- **Script and CSP.** `lyra-sortable.js` distinguishes the press from the drag, captures the pointer on the list, moves
  the carried item through two custom properties set by the CSSOM (no `style` attribute), computes the targeted place
  in reading order and the zone under the pointer, keeps the keys of inner controls and moves the focus. No
  state is marked by a side line: backdrop, full frame, dashes and shadow.
- **Limits.** The list does not scroll by itself when the carried item approaches an edge: a list taller than
  the screen is reordered with the keyboard or in steps. The drag happens within a single list and towards the zones; two lists do not
  exchange items.
- **Proofs.** `SortableListTests` (rendering, roles and names, keyboard in list and grid, zones by keyboard, cancellation,
  drop without change, selection by click, Ctrl, Shift and Ctrl + Space, block of a selection, pointer drag,
  zones by pointer, list without a handler, destruction, `ApplyTo`) and `tests/js/sortable.test.mjs` (targeted place in
  list and grid in both reading directions, columns, zones of the group, mouse, stylus and finger drag with long
  press, swipe, selection by click, Escape, keyboard).
