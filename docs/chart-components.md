# Charts (Charts family)

Charts are drawn in SVG in a box 100 high, without `style` attribute. A small script
(`lyra-chart.js`) reports the size a drawing is shown at, so that its text stays readable
(see Text size), and drives the tooltip card (see Tooltip card).
All the parts of a `LyraChart` (series, axes, grid lines, legend, axis titles) read
their coordinates from the same context: they align by construction.

## Parts of a chart

| Component | Role |
| --- | --- |
| `LyraChart` | SVG container: accessible name (`Label`, mandatory, set as `aria-label` of the SVG and as caption of the data table; it is not a visible title, like the `Label` of `LyraArcGauge`, `LyraLegend` and `LyraRangeNavigator`), description (`Description`, `string?`, set as `desc` and `aria-describedby` only when it is given), width to height ratio; all the parts read their coordinates from it. `DataTableContent` provides the table alternative; without it, a visually hidden data table is generated from the series. `SharedTooltip` gives a hover text per category (see Layout), and `ShowTooltipCard` shows it as a card (see Tooltip card). `HighlightOnHover` (`bool`, `true` by default) shows what the pointer targets (see Hover). `FooterContent` receives the HTML parts placed under the drawing, before a bottom legend (`LyraRangeNavigator`). `MinWidth` (`LyraChartMinWidth`): `None`, the default, lets the chart shrink with its card; `Auto`, to be enabled chart by chart, keeps a minimum width derived from the width to height ratio (about 12.5 rem per unit: 12.5 rem for a square chart, 50 rem beyond 3.5), under which the chart scrolls horizontally in its card with its legends and its footer. That derived width only applies while the drawing is not measured (static rendering): an interactive chart keeps its text readable at any width and takes no minimum from `Auto`. A host sets its own length through `--lyra-chart-min-width`, which applies either way. `MaxHeight` (`string?`) caps the height of the drawing, `min(32rem, 70vh)` by default (see Layout). |
| `LyraCategoryAxis`, `LyraValueAxis` | Category axis and value axis (fixed or automatic bounds), ticks and labels. |
| `LyraAxisTitle` | Title of an axis: `Orientation` (`LyraOrientation`) `Horizontal` by default, centered at the bottom of the plot, or `Vertical`, at the far left, rotated. |
| `LyraGridLines` | Grid lines of the plot. |
| `LyraLineSeries`, `LyraAreaSeries` | Line or area series, stackable (`Stacked`); `Dashed` draws the line, or the outline of the area, in dashes. |
| `LyraColumnSeries` | Vertical columns grouped by category, stackable (`Stacked`); `Horizontal="true"` makes them horizontal bars on rotated axes; `ColorByPoint="true"` gives each rectangle its color from the palette. |
| `LyraPieSeries` | Sectors of a disc, or of a ring (`Donut`). `FormatValue` writes the value in the tooltip of the slice and in `OutsideLabels`. `SliceGap` (`double`, in degrees, 0 by default, 30 at most) separates the slices, the gap keeping its width across the whole ring. `OutsideLabels` (`LyraPieLabels`: `Name`, `NameAndValue` with `FormatValue`, `NameAndPercent`) writes each slice outside the disc, linked to the middle of its sector by a leader line; the labels on each side stack without overlapping and the disc shrinks to leave them room (a label still too long is cut, its full text on hover). `InsideLabels` (`LyraPieLabels`, same values, `None` by default) writes the name of each slice in the slice itself, in the middle of the ring (`Donut`) or at two thirds of the radius of a disc: in black or white depending on which reads better on the color of the slice (relative luminance, contrast of at least 4.58, WCAG AA), at a size derived from the thickness of the ring, without taking the pointer (the tooltip of the slice remains). A slice too thin to contain its text away from `SliceGap` writes nothing: its name and value remain in the tooltip, the legend and the data table. Intended for short names (a letter, a grade); combines with `OutsideLabels`. |
| `LyraMarkers` | Points marked on the values of a series. |
| `LyraSeriesDataLabels` | Values written on the points of a series, with their format (`FormatValue`); `Inside="true"` writes them in the bar; `InsideContrast` (`bool`, `true` by default) makes them readable there (see Hover and readability). A label that would leave the plot area, according to its estimated width, anchors to the edge it would cross (start on the left, end on the right), instead of overflowing by half its width at the first and last points. A label that would overlap the previously kept one is hidden, the last one always kept (the rule of the category axis); the hidden value stays readable on hovering its point. |
| `LyraLegend` | Legend outside the plot, on the right, below or above. |
| `LyraArcGauge`, `LyraArcGaugeScale`, `LyraArcGaugeScaleValue` | Semicircular gauge, its scale and the value it shows (`FormatValue`); the accessible name of the gauge carries its value. |
| `LyraRangeNavigator` | Range navigator under the chart, written in the `FooterContent` of `LyraChart`: overview of all the categories in small columns and two handles, start and end, which choose the categories drawn (see Range navigator). |

The parts of a chart are declared through their content and data parameters. `ChildContent` of `LyraChart` receives its parts (series, axes, grid lines, legend, axis titles); that of `LyraArcGauge` receives the scale and its values, that of `LyraArcGaugeScale` the `LyraArcGaugeScaleValue`s it carries. `Labels` of `LyraCategoryAxis` gives the names of the categories, in the order of the points; the data table of the chart lists them all. `Data` of `LyraLineSeries`, `LyraAreaSeries` and `LyraColumnSeries` is a list of `LyraChartPoint`: `X` places the point among the categories and `Y` gives its value. `Data` of `LyraPieSeries` is a list of `LyraChartSlice` (a `Label` and a `Value`), drawn clockwise from the top. `LyraMarkers` and `LyraSeriesDataLabels` receive through `Data` the same points as the series they decorate; `LyraMarkers.Radius` (`double`, 1.5 by default) is the radius of each point, in the units of the drawing (100 high). `ColorIndex` (`int`, 0 by default) of `LyraLineSeries`, `LyraAreaSeries`, `LyraColumnSeries`, `LyraMarkers` and `LyraArcGaugeScaleValue` is the rank of the color in the palette of eight chart colors; a larger rank starts the palette over.

## Text size

Text is sized in the units of the drawing, so on its own it shrinks with the card (3 units are
under 5 px on a phone). Once the page is interactive, each drawing is measured, at its first
render and at each change of width, and **no chart text is shown under 12 CSS pixels**: the chart
writes a larger size on its parts and makes room for it, instead of shrinking the text.

- Axis labels are thinned out (the first and the last kept, anchored inside the drawing), the value
  axis writes one graduation every so many when they would stand less than a line apart, and the
  margins widen to the longest label and to the axis titles. The names of horizontal bars take up to
  45 % of the drawing, past which they are cut with their whole name on hover.
- Widths are estimated, not measured: an average advance per letter, more for capitals, for other wide
  letters and for ideographs, so a name in capitals takes more lines or is cut sooner, inside the drawing.
- A wide drawing in a narrow card is drawn less wide than `AspectRatio` asks, so that it keeps
  176 px of height (its `MaxHeight` when that is lower).
- A legend that no longer fits beside the plot goes under the drawing.
- The outside labels of a pie stay joined to their slices, whole: each is written on up to three
  lines, broken at its spaces (never inside the figure), the labels are spread so that none covers
  another, and the disc gives them room. When the disc would become too small, on a card of the
  width of a phone, they are listed under the drawing and the disc takes its full size (names alone
  are left to a legend, when the chart has one).
- The first render does not know the width: the height of the drawing is reserved from it, then the
  text and the margins take their final size. A legend that goes under the drawing and the
  graduations of a navigator can still move what follows.
- A drawing keeps its left-to-right direction in a right-to-left page.
- The graduations of a `LyraRangeNavigator` follow its own width, and a `LyraArcGauge` its own.
- A chart rendered without interactivity is not measured: its text keeps the sizes of the drawing.

## Layout

- The plot area goes from 14 to 96 in width and from 4 to 86 in height, at the drawn text size (3
  units); large text moves these edges in. The values of the vertical axis
  are placed on its left, centered on their tick; the categories below; a horizontal axis
  title at the bottom, a vertical title at the far left, rotated.
- When `AspectRatio` is not set, the chart chooses: 2 for a time series (more than 12 categories,
  labels or points of a series, on a vertical chart), 1 (square) otherwise. Any value set,
  1 included, is respected. A drawing wider than tall carries `lyra-chart__svg--wide`: below
  a 40 rem window, the text of its axes goes from 3 to 4.5 units, and the category axis is
  thinned out for that size.
- The drawing is capped in height: `min(32rem, 70vh)` by default, the `--lyra-chart-max-height` property
  of the host's stylesheet for all its charts, `MaxHeight` (`string?`: CSS length in px, rem,
  em, vh or %, or `none`) for a single one, written by the interop script (without interactivity, the cap of
  the stylesheet remains). When capped, the drawing keeps its proportions, fitted whole in the middle of the width
  of its card, its text reduced with it; the HTML legends and the footer keep the whole width. With
  `MinWidth`, the minimum width remains that of the box of the drawing.
- `LyraLegend.Placement` is `Auto` by default: the legend occupies the column to the right of the plot (24
  wide, the plot stops at 76 in a square) as long as its longest entry fits there or fits
  in a fifth of the drawing; beyond that, it goes below the chart. `Right` keeps it on the right and
  widens the column to the longest entry, up to 40% of the drawing. `Bottom` (or `Auto` with
  long entries) draws it under the SVG as an HTML list (`ul.lyra-chart__legend--below`): it
  keeps the text size of the page instead of shrinking with the drawing, wraps on a
  narrow screen, and the plot takes back the whole width. `Top` draws the same list above the SVG
  (`ul.lyra-chart__legend--above`), the plot also keeping the whole width. The entries are built from the series of the chart,
  each with the hue of the series it names; `Items` replaces them. `Label` (`string?`) names the
  legend. `AllowToggle` (`true` by default) turns an entry that names a series into a
  switch: a click hides the series (and its markers and labels), the axis is recomputed without it,
  the entry stays dimmed and struck through; a second click shows it again. Below or above the chart
  the entry is a button (`aria-pressed`, keyboard); on the right, inside the drawing, it is also reached by Tab
  and activated by Enter or Space (`role="button"`, `aria-pressed`). An image cannot contain a
  control (its children are presentational, axe rule `nested-interactive`): as long as such an entry is
  in the drawing, the SVG is a named group (`role="group"`, same `aria-label`); without it, it remains an
  image (`role="img"`). The data table remains the alternative read by assistive technologies.
  The slices of a pie chart do not toggle.
- The left margin of a vertical plot holds the longest tick of the value axis
  (at least 14 units, 1.7 per character): a long amount is never drawn outside the chart.
- `LyraCategoryAxis` writes only the labels that fit without overlapping: when not all
  fit, one out of N, the first and last always kept. The width of a label is
  estimated at 1.7 units per character (0.57 em), which leaves a little margin. The hover text of
  each column, bar or marker without a `Label` of its own names its category and value
  ("05/09 · 123"), and the data table of the chart (`DataTableContent`, or the generated one) remains
  the complete accessible alternative. Numbers (ticks, values, hover text) follow the
  current culture, and `FormatValue` of `LyraValueAxis`, `LyraSeriesDataLabels` and `LyraArcGaugeScaleValue`
  replaces their text.
- `LyraChart.SharedTooltip` replaces these per-point texts with one text per category: a transparent
  band per category (`lyra-chart__hover-band`), over the whole height of the plot (its whole
  width for bars), drawn after the series to receive the pointer everywhere, carries a
  text of the form "March", then "Sales · 12" and "Target · 15", one line per series in
  their order (a series without a title takes the fallback name of the table, "Series 2"). The values there are
  written by the `FormatValue` of `LyraValueAxis`, otherwise in the current culture. The categories are
  counted by rank, as for the axis and the table: band `i` covers the points of rank `i`;
  with columns or bars it is exactly their band, with lines only it goes from
  one point halfway to the neighboring points. The bands are `aria-hidden`, the data table
  remaining the accessible alternative; the hovered band darkens slightly. The text appears in
  the package tooltip, without inline style.
- Columns or bars cut the category axis into bands, one per category, and each
  label is placed in the middle of its band. Several `LyraColumnSeries` are placed side by side in the
  band; all the stacked series share one place there. A line plotted with columns passes
  above their centers.
- A `LyraColumnSeries Horizontal="true"` rotates the chart: the categories go down on the left, the
  values run along the bottom, the grid lines become vertical; `Stacked` stacks them like
  columns. The eight series colors are fixed, one list in light and one in dark, the same in all themes and all palettes.
- `LyraGridLines` draws `Count` regular lines over the height of the plot: with as many lines as
  ticks, each line passes through a tick.
- The strokes (lines, areas, axes, grid, marker outlines) have a thickness in screen
  pixels (`vector-effect: non-scaling-stroke`): a small chart in a card or a wide one on a
  page keeps the same stroke. A `LyraLineSeries` is never filled, and a marker is a circle of
  the surface color ringed with the hue of its series.
- `Dashed` of `LyraLineSeries` and `LyraAreaSeries` draws the line, or the outline of the area, in dashes
  (`lyra-chart__line--dashed`: 8 pixels, gap of 7, the rounded ends lengthening each dash;
  `lyra-chart__area--dashed`: 6 and 4); the fill of an area does not change. Since the stroke remains
  unscaled, the dashes are also measured in screen pixels and keep their length at any
  size of the drawing.

- `LyraValueAxis.Automatic` fits the axis to the series: bounds rounded outwards (steps of 1, 2, 2.5 or 5
  times a power of ten) for `TickCount` ticks, from zero (or from the lowest value) to the highest
  value, stacks included. Without it, an axis keeps `Minimum` and `Maximum` (0 and 100 by default) and a
  chart without an axis fits to the data without written ticks.

## Tooltip card

`LyraChart.ShowTooltipCard` (`bool`, `false` by default) shows the shared tooltip as a card
instead of a text. It implies `SharedTooltip`; the other charts keep their tooltips as they are.

```razor
<LyraChart Label="Running costs by month" ShowTooltipCard="true">
    <LyraCategoryAxis Labels="Months" />
    <LyraValueAxis Automatic="true" FormatValue="Money" />
    <LyraColumnSeries Title="Supplies" ColorIndex="0" Stacked="true" Data="Supplies" />
    <LyraColumnSeries Title="Energy" ColorIndex="1" Stacked="true" Data="Energy" />
    <LyraLineSeries Title="All costs" ColorIndex="2" Data="Total" IsTotal="true" />
</LyraChart>
```

The card gives the category as its title, a row per series (colour mark, name, value right
aligned, share), the total, and a small ring of the shares.

| Parameter | Default | Effect |
| --- | --- | --- |
| `LyraChart.ShowTooltipCard` | `false` | The card instead of the text tooltip. |
| `LyraChart.FormatTooltipValue` (`Func<double, string>?`) | `null` | Writes the values; null takes the `FormatValue` of `LyraValueAxis`, else the current culture. |
| `LyraChart.ShowTooltipTotal` | `true` | The total, the shares and the ring. `false` for series that do not add up: every series is a plain row. |
| `IsTotal` of `LyraColumnSeries`, `LyraLineSeries`, `LyraAreaSeries` | `false` | The series is the total of the others: it is written as the total row and takes no part in the shares. Several series may be totals (this year and last year): each has its total row, in the order they are declared. |

Without a series declared the total, the total is the sum of two series or more. Shares are
written when there are two parts or more, none negative and their sum above zero; the ring needs
two positive parts.

- **Pointer.** The card follows the pointer over the plot and leaves with it; it never takes the
  pointer from the bands.
- **Touch.** A tap on a category opens its card above the plot; a second tap on it, a tap
  elsewhere or a scroll closes it.
- **Keyboard.** The plot is one stop of the Tab order, a slider over the categories
  (`role="slider"`, the category and its values as `aria-valuetext`): arrows move by one
  category, Home and End to the ends, Escape closes the card. The drawing keeps the focus ring of
  the theme as long as it holds the focus, card open or not: a page that scrolls as Tab reaches the
  plot closes the card, and an arrow opens it again. The SVG is then a named group.
- The card is a popover in the top layer, kept inside the window; it follows the theme tokens,
  fades in only without `prefers-reduced-motion: reduce`, and needs interactivity. The script
  sets its position through the CSSOM and writes no `style` attribute in the markup.

## Hover and readability

Three behaviors are active by default. `LyraChart.HighlightOnHover="false"` removes the first two, and `LyraSeriesDataLabels.InsideContrast="false"` the third.

- **Lines.** Anywhere on a `LyraLineSeries`, the closest point gets a disc of the hue of its series (radius 2.5 in the drawing, ringed with the surface color) and its text is shown in the package tooltip. The text is `LyraChartPoint.Label`, as is; without it, the title of the series, the category and the value. The line is cut into one transparent zone per point, 14 screen pixels wide, from the middle of one segment to the next, drawn after the parts so as to also pass above `LyraMarkers`. The closest point is therefore measured along the line. A chart with a line loads `lyra-tooltip.js`; without interactivity, the zones and their disc remain, without hover text. Each visible point adds three elements to the drawing (group, zone, disc). The zones are `aria-hidden`, the data table remaining the accessible alternative. Hover only applies to a pointer.
- **Tooltips.** Only the parts have one: a point, a bar, a slice, a hidden label. The text is carried by `data-lyra-tip`, never by an SVG `title`: the browser draws no box of its own, there are never two. It is shown immediately, at the pointer, and survives 200 ms after leaving the part, the time to reach the next one; leaving the chart closes it immediately. On a line, a tooltip opened on the line stays where it opened, then comes onto the point when the pointer reaches its disc. The chart itself has none, its name is an `aria-label`; a host that wants one sets `data-lyra-tip` on `LyraChart`. `LyraChart.Tooltips="false"` removes those of the parts. With a finger, a tap on a part (a `SharedTooltip` band included) opens its tooltip when the finger is lifted; it stays there until a tap elsewhere or a second tap on the same part (details in [overlay-components.md](overlay-components.md)).
- **Columns, bars and slices.** The hovered rectangle or slice gets a 2-pixel outline in the text color, and the other parts of its series go to 60% opacity (`lyra-chart--no-highlight` on the figure removes these rules). The highlight lasts 200 ms after leaving, or until entering the next part: moving from one to the other does not flicker (`lyra-chart__part--held`, set by `lyra-tooltip.js`). Leaving the chart releases it immediately. A label never takes the pointer from the bar under it.
- **`LyraChart.SharedTooltip`.** Its bands cover the series: they replace these two hovers.
- **`LyraChart.IsolateLineOnClick`.** Disabled by default. A click on a line keeps only its series: the others are hidden as through the legend, an automatic value axis readjusts to what remains, and `LyraLegend.AllowToggle` brings them back. The click goes through the hover zones: it requires `HighlightOnHover`, without `SharedTooltip`, and interactivity. Without a legend, nothing brings the other series back. The keyboard goes through the legend.
- **Labels in bars.** With `Inside`, a label that its bar contains, according to its estimated width, is written in black or white depending on the lightness of the color of that bar in the current theme (`ColorByPoint` included), without outline: `oklch(from var(--lyra-chart-part-color) ...)`, lightness threshold 0.58. A browser without relative colors keeps the text color and its outline. A label that its bar does not contain goes where it would be without `Inside`, after the end of the bar or above the column, in the text color. With `InsideContrast="false"`, every label stays in the bar, text color and surface outline, a long one overflowing from its end. On a stacked series, the 75% opacity does not enter into the calculation. `Inside` on a series without a bar (a line) keeps the outline.

`ChartHoverHighlightTests` pins the zones (cut at the middles, order after the markers, host text), the installation of the tooltip, the deactivations, the choice of inside the bar or after it and the stylesheet rules. The `charts` probe of `eng/Test-ShowcaseScriptsProbe.mjs` (`LYRA_SCRIPTS_ONLY=charts`) measures in Chromium, showcase published under strict CSP, with real mouse movements: the disc and the text of the closest point at 30 and 70% of the segments and on a marker, the rectangle brought out under a label, the immobility once disabled, and the real contrast (at least 4.5) in light and in dark.

## Range navigator

`LyraRangeNavigator` (acceptance review R-034) is written in the `FooterContent` of its `LyraChart`, never among the
parts of the drawing (there it throws `InvalidOperationException`). It draws under the chart an overview of
all the categories, one small column per category (total of the series not hidden by the legend),
and two handles: the chart above shows only the chosen categories and is redrawn during
the drag. The categories are counted by rank, like the axis and the data table: index `i`
is label `i` of the axis and point `i` of each series.

| Parameter | Type | Role |
| --- | --- | --- |
| `RangeStart` / `RangeStartChanged` | `int?` / `EventCallback<int?>` | Index of the first category shown, bindable (`@bind-RangeStart`); `null`: the first. |
| `RangeEnd` / `RangeEndChanged` | `int?` / `EventCallback<int?>` | Index of the last category shown, inclusive, bindable; `null`: the last, followed when categories are added. |
| `Label`, `StartLabel`, `EndLabel` | `string?` | Accessible names of the group and of the two handles; `null`: localized texts ("Displayed range", "Start of the range", "End of the range", 24 languages). |

- The initial range is the one given: one year out of three years of months is written `RangeStart="24"`. A
  value outside the categories is brought back inside; a host that does not bind the range keeps the handles where
  the reader left them.
- Each handle is a native `input type="range"` (`role="slider"`, `aria-valuemin`,
  `aria-valuemax`, `aria-valuenow`, `aria-valuetext` = name of the category): pointer, finger and keyboard
  of the browser (arrows by one category, Page Up and Page Down by a larger step, Home and
  End to the bounds). The handles do not cross: the start stops at the end and vice versa, at least one
  category stays shown. The two inputs are superimposed on the overview, their transparent
  track lets the pointer through and only the handle takes it; a handle is a thin line
  that marks the edge of the range and an accent grip striped with three lines, in a target
  of 2.75 rem (44 px) in width and of the height of the navigator, which follows the density (control height
  plus 1 rem: 44 px in Confortable). Two handles on the same category in the right half: that
  of the start goes on top.
- Under the overview, regular ticks name the categories, thinned out like the category
  axis (the first and last always); under them, the start and end of the range.
- Without script or inline style: the overview is SVG geometry, the handles are styled by the
  stylesheet (`lyra-range-navigator__*`).
- While a range is shown, the series, the category axis, the bands of the shared
  hover text and the generated data table keep the categories of the range; the X domains and
  `LyraValueAxis.Automatic` are computed on them alone. The aspect of the drawing (time series) is
  always decided on all the data, so that it does not change during a drag. The
  value labels (`LyraSeriesDataLabels`) go through all their points: those out of range are
  sent far above the drawing, outside the clipping (`clipPath`) that the chart sets on its parts
  as long as a range is active. A range that covers all the categories is not one: the
  chart is drawn as without a navigator, without clipping.

`ChartRangeNavigatorTests` pins the initial range (handles, axis, table, overview), the binding raised by
a moved handle and the redrawn chart, the drawn points limited to the range (columns,
line, markers, hover bands, readjusted value axis, out-of-range labels outside the clipping), the
handles that do not cross, the bounds, the refusal inside the drawing and the return to all the categories
when the navigator disappears. bUnit raises the `input` event that the browser produces for a key
or a drag. Checked in Chromium on the showcase published in Release and served under strict CSP
(`/components/line-charts`, console without error): arrow, Page Down (3 months out of 36), Home
and End on the real keys, handles stopped one on the other, mouse drag (the handle
stops on the targeted month, the chart is redrawn during the gesture), dark theme and phone
width without horizontal scrolling. Finger dragging was not exercised (the control browser
only sends mouse events).

## Gauge

`LyraArcGauge` draws a semicircle that starts from its left end and passes through the top;
`LyraArcGaugeScale` writes its bounds in it under both ends, and each `LyraArcGaugeScaleValue`
its arc and its value at the center, in bold. A value takes the bounds of its scale (0 to 100 outside
a scale). The value is bounded: beyond the maximum the arc is
full, below the minimum it is empty.

## Sectors

A single sector is a whole disc (or ring), drawn in two half arcs: a single arc cannot
end where it starts, and left a notch.

## Proofs

`ChartTextSizeTests` pins the layout of a measured drawing (text size, margins, thinning, legend and
pie labels joined on several lines or moved under the drawing, navigator and gauge) and `ChartTooltipCardTests` the content of
the card. The `ChartText` probe of `eng/Test-ShowcaseHost.ps1` measures in Chromium, on the published
showcase under its strict CSP, every chart text of the four chart pages at 320, 375, 768, 1280 and
1920 px: none under 12 px, none over another, none outside its chart, no chart scrolling sideways, and
from 768 px every outside label of a pie joined to its slice. The `ChartCard` probe drives the card
there at 375, 768, 1280 and 1920 px with the mouse, the finger and the keyboard, and measures its
colour marks and its ring, also in a right-to-left page.

`ChartLayoutTests` and `ChartComponentTests` pin the geometry (gauge, inherited bounds, columns
side by side, rotated bars, legend, whole disc) and the stylesheet rule that keeps lines
empty. The rendering of the four chart pages of the demo module of a consuming application was checked in
Chromium on static pages produced by bUnit with the real stylesheet, in light, and in dark
for the lines and the gauges.

`ChartSeriesOptionsTests` pins the dashes (classes and stylesheet rules), the bands of the shared hover
text (one per category, last in the drawing, `aria-hidden`, geometry with columns, with
lines only and with bars, text and `FormatValue`) and the `Top` legend. Checked in Chromium on
a static page produced by bUnit with the real stylesheet, served under strict CSP (empty console):
dashes of 8/7 and 6/4 pixels, unscaled stroke, area fill kept, legend before the
drawing, and the point at the center of a column hits the band of its category (whose `data-lyra-tip` carries the
three series) which darkens on hover. The package tooltip carries this text.
