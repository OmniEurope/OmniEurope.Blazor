# Layout (Layout family)

These components set the structure of an application and of a page: the shell and its landmarks, the containers, the settings and the theme scope. They render semantic HTML and classes of the static stylesheet; `LyraThemeScope`, `LyraMain`, `LyraStack`, `LyraFieldset` and `LyraBootSplash` also load a JavaScript module (theme tokens written through the CSSOM, see [csp-contract.md](contracts/csp-contract.md)); `LyraAccordion` loads one only on the first focus in the list, for the arrow keys between the headers.

| Component | Role |
| --- | --- |
| `LyraLayout` | Full-width page shell that holds the header, the sidebar and the body. |
| `LyraHeader` | The application's `header` landmark, sticky or not: brand (logo, name, home link; `BrandContent` places markup from the host, SVG or icon, in place of the `BrandLogo` image, which it supersedes when both are given), actions and window buttons; `Surface` (`LyraHeaderSurface`: `Surface`, the default, or `Accent`, the application band) sets its paint. The bar stays on a single line, even at 420 px: the brand gives way first (the name, cut with an ellipsis, leaves the screen below 40 rem when a logo or a `BrandContent` represents it, while remaining the accessible name of the link), actions and menus keep their size; only a bar that contains a `LyraSiteSearch` wraps, its field taking a line of its own on a phone. |
| `LyraBody` | Flexible area between the landmarks, which arranges the sidebar and the main content. |
| `LyraMain` | `main` landmark, target of the skip link; can center the content at a capped width and become the scrolling container. |
| `LyraSkipLink` | Skip link (WCAG 2.4.1), to be placed first in the layout: hidden until focused, it gives focus to `TargetId` (otherwise to the first `main`) by script, without following its address, which a `<base href="/">` tag would lead to the root page. `Text` replaces "Skip to main content". |
| `LyraWindowControls` | Caption buttons of a borderless desktop window (minimize to the notification area, minimize, maximize or restore, close), drawn at the end of the header; a button appears only if its action is provided. |
| `LyraBootSplash` | Fades out the startup screen that the host writes in its page, once the application is rendered; it renders no element itself. |
| `LyraStack` | Vertical or horizontal flex stack (`Orientation`, a `LyraOrientation`), with spacing, alignment, wrapping or scrolling, and fallback of a row that is too narrow. |
| `LyraRow`, `LyraColumn` | Row and columns over twelve units, with responsive variants. |
| `LyraCard` | Card: a surface that groups content, with optional header and footer (`HeaderContent`, `FooterContent`); can carry its own density; `DoubleWidth` spreads it over two columns of a `LyraTileGrid`; `Href` or `OnClick` make it a single link or a single button (see "Clickable card"). |
| `LyraTileGrid` | Grid of tiles: `LyraCard`, `LyraSelectableCard`, `LyraStatTile`, `LyraFactTile` and `LyraNavTile` placed inside it have the same width and, by default, exactly the same height (`EqualHeights="false"` gives each tile back its natural height), `MinColumnWidth` makes the number of columns follow the width of the grid rather than that of the window, `UniformSize` applies the application's common size rule (columns following the grid from `--lyra-tile-min-width`, same height of at least `--lyra-tile-height`), a `DoubleWidth` tile takes two, nothing overflows. See "Tile rule". |
| `LyraFieldset` | Native field group with a mandatory `legend`, can be disabled and collapsed. |
| `LyraAccordion`, `LyraAccordionItem` | List of rows whose body unfolds under the header, one at a time (default) or several together (`Multiple`). The header is free (label, "?" help, value, badge) and the component draws the chevron. See "Accordion" below. |
| `LyraDivider` | Thin 1 px line between two blocks, horizontal or vertical (`Orientation`), without margin: the gap of the stack that carries it spaces it. See "Divider" below. |
| `LyraSettingsSection` | Card of a settings section: its title, one line on what it changes, then its settings. The section takes the full width of its container, without a cap; `Paired` arranges its tiles two per line (each one half, stacked below about 24 rem per tile), a `FullWidth` tile taking the whole line. `Flat` (`bool`, false by default) draws the tiles flat: no backdrop, no frame and no frost layer, so that they do not make a box inside the card; a thin line in the border color separates two tiles of a column, spacing alone separates them in a `Paired` section. The hover, and the tint when a control of the tile has keyboard focus, remain: the tile still shows what a click reaches. The tiles of a `LyraSettingsDangerZone` are not concerned (the zone has no `Flat`). |
| `LyraSettingsTile` | One setting in a tile of its section: icon, name and effect on the left, control on the right; a switch or a checkbox next to the name turns the whole tile into its clickable label. |
| `LyraSettingsDangerZone` | Section of the irreversible actions, at the end of a settings page: the card of a `LyraSettingsSection` whose line and title take the danger color of the palette (in every theme, light and dark alike), a region named by its level 2 heading. `Title` is "Danger zone" by default, `Description` is optional. |
| `LyraSettingsDangerAction` | An irreversible action in a tile of the zone: name and what it destroys on the left, a `Danger` button on the right that first asks through the package confirmation. See "Danger zone" below. |
| `LyraThemeScope` | Appearance scope: light, dark or system mode (always dark under a `DarkOnly` theme), theme, palette, density, font and animated backdrop, applied to all its content; a theme that asks for it draws its backdrop there in a `canvas` (`lyra-black-hole.js`). A word too long for its line is broken inside its box (`overflow-wrap: break-word`), except in code. |

Parameters to specify. `LyraHeader.Sticky` (false by default) keeps the header at the top of the page while the page scrolls. `LyraMain.AriaLabelledBy` (`string?`, null by default) is the `id` of the element that names the `main` landmark (`aria-labelledby`), the page title for example. `LyraStack.Align` (`LyraAlignment`: `Start`, `Center`, `End`, `Stretch` by default) says how the items are placed across the direction of the stack, and `LyraStack.Justify` (`LyraJustification`: `Start` by default, `Center`, `End`, `Between`) how they are distributed along that direction. `LyraRow.Align` (`Stretch` by default: columns of equal height) places the columns vertically and `LyraRow.Justify` (`Start` by default) distributes them along the row. `LyraColumn.Span` (12 by default, the whole row) is the share of the row in twelfths, at every width.

Details: shell, content width, stacks, rows and columns in [foundation-components.md](foundation-components.md); `LyraBody` and the sidebar in [form-components.md](form-components.md); themes, palettes and density in [foundation-components.md](foundation-components.md), "Themes, palettes and density".

## Tile rule

All the tiles of the package (`LyraCard`, `LyraSelectableCard`, `LyraStatTile`, `LyraFactTile`, `LyraNavTile`) obey a common size rule (request from a consuming application, R1-20), carried by `LyraTileGrid`: a CSS grid whose direct children are the tiles. A grid has three modes, from the simplest to the strictest:

1. **By default** (no setting): the columns follow the window and no script is loaded. This is the historical rendering of the grid, which the two options below do not change.
2. **`MinColumnWidth`**: the columns follow the grid itself, with a minimum specific to that grid.
3. **`UniformSize="true"`**: the application's common size rule (owner decision of 2026-10-24), opted into by a grid: columns following the grid from the `--lyra-tile-min-width` token, same height for all tiles, never less than `--lyra-tile-height`.

- **Width** (default mode): `Columns` equal columns (from 1 to 6, 4 by default), `Gap` for the spacing (`LyraSpacing.Medium` by default). Like the columns of `LyraRow`, the grid follows the window breakpoints of the package: one column below 40 rem, at most two from 40 rem to 64 rem, all the columns from 64 rem. Every tile therefore has the same width, give or take the spacing.
- **Columns following the grid**: `MinColumnWidth` (`string?`, `null` by default: columns of the window, as above) is the minimum width of a column, a positive CSS length (`18rem`, `240px`, `30ch`, `40%`; units `px`, `rem`, `em`, `ch`, `vw`, `%`, otherwise `ArgumentException`). The number of columns then follows the width of the grid itself, at any window width: the largest number that keeps each column at least `MinColumnWidth` wide, at most `Columns` (which becomes a maximum), one column at minimum, without ever exceeding the grid. Next to a side menu of 15.6 rem, four tiles of 10.5 rem at 1024 px become three or two columns of at least `MinColumnWidth`. The grid carries the `lyra-tile-grid--fluid` class; the package script (`lyraInterop.js`) writes the length into the `--lyra-tile-min` property through the CSSOM (no `style` attribute, strict CSP) and removes it when it becomes `null` again. A `DoubleWidth` tile takes two columns there where the grid has two or more, only one otherwise: when the grid contains a double tile (each `DoubleWidth` tile announces itself to its grid through an internal cascading value), the script observes the grid (`ResizeObserver`) and sets `lyra-tile-grid--multi-column` as long as it has two columns or more, and only that class spreads the double tile. A grid rendered without interactivity (or before the script) has only one column and its double tiles keep the width of the others. `EqualHeights` is set separately, independently.
- **Common size**: `UniformSize` (`bool`, `false` by default) applies the application's common size rule to this grid: all its tiles have roughly the same width and exactly the same height, whatever their content, a double tile counts as two side by side, nothing overflows. The columns follow the width of the grid itself, never the window: the largest number that keeps each column at least `--lyra-tile-min-width` wide, at most `Columns` (which remains a maximum, 4 by default), one at minimum, without ever exceeding the grid. `--lyra-tile-min-width` is an application token (`18rem` on `:root`, `01-foundation.css`) that the host sets once on the root or on a scope; `MinColumnWidth` set on the same grid replaces it for that grid alone (the grid then carries the `lyra-tile-grid--uniform` and `lyra-tile-grid--fluid` classes). The calculation is made by the stylesheet (`repeat(auto-fill, minmax(…, 1fr))`): the columns are right from the first rendering, without script or window breakpoint. Next to a side menu, the grid has fewer, wider columns, instead of four narrow tiles. The height is that of the tallest tile of the grid, never less than `--lyra-tile-height` (see "Height"). `UniformSize="true"` with `EqualHeights="false"` is a contradiction (one height for all tiles against the natural height of each one): `ArgumentException`, like `Href` and `OnClick` of a clickable tile. The grid loads `lyraInterop.js` only if it contains a double tile (to know whether it has two columns) or if it has a `MinColumnWidth` (to write); without either, no script.
- **Height**: each row takes the height of the tallest tile of the grid (`grid-auto-rows: 1fr`), and each tile fills it: tiles with different content (with or without `Detail`, long or missing description) have exactly the same height, on all rows. `EqualHeights="false"` (`true` by default) lifts this equality: each row takes the height of its own tallest tile (`grid-auto-rows: auto`) and each tile keeps the height of its content, aligned at the top of its row (`align-items: start`, no more `block-size: 100%`), so that a two-line fact tile is not stretched to the height of an eight-line neighbor. Widths and columns do not change. `LyraSelectableCardGroup.Columns` does not expose this parameter: its cards keep equal heights. With `UniformSize="true"`, each row is `minmax(var(--lyra-tile-height), 1fr)` (`grid-auto-rows`): all tiles have exactly the same height, that of the tallest tile of the grid, never less than `--lyra-tile-height`, a density token that is `10rem` in comfortable, `8.5rem` in compact and `11.5rem` in spacious (in rem, so the text size is followed). A tile taller than this floor (a fact tile with many lines) sets the height of its grid; a short tile (a figure without detail, a card to choose) is raised to the floor. There is no other setting: an application that wants another floor sets `--lyra-tile-height`.
- **Double tile**: `DoubleWidth="true"` (on each of the five tiles) spreads the tile over two columns of the row, that is two tiles side by side, spacing included, with `UniformSize`. It does so only where the grid has two columns or more: on one column, it is as wide as the others, and the grid never opens an implicit column that would overflow (with `MinColumnWidth` or `UniformSize`, the implicit columns have zero width, `grid-auto-columns: 0px`). In the default grid, the stylesheet alone decides, through the window breakpoints (two columns from 40 rem, a single column if `Columns` is 1). When the columns follow the grid itself (`MinColumnWidth`, `UniformSize`), the stylesheet cannot decide without a container query, and the container query is ruled out here: a `container-type` on the grid would make it apply layout containment, therefore would make it the containing block of its `position: fixed` descendants (dialogs, menus). It is therefore a script, loaded only by a grid that contains a double tile: each `DoubleWidth` tile announces itself to its grid through an internal cascading value, the grid loads `lyraInterop.js` when it counts one, and the script observes the grid (`ResizeObserver`) and sets `lyra-tile-grid--multi-column` as long as it has two real columns or more; only that class spreads the tile (`grid-column: span 2`). A default grid loads nothing, double tile or not. In the two other modes, without the script (server rendering before the circuit, or interactivity absent), the grid keeps its columns and heights and a double tile stays as wide as the others: nothing breaks.
- **No overflow**: a tile can shrink below its content (`min-inline-size: 0`); its words break or wrap inside the tile (`overflow-wrap: anywhere`; the value of a `LyraStatTile` shrinks then wraps without ever being cut, its label stays on one line, cut with an ellipsis; the label and value of a `LyraFactTile` line too, read in full in the tooltip; its title wraps), and the body of a `LyraCard` or the lines of a `LyraFactTile` scroll (header and footer, or title, stay) instead of overflowing.
- **Clickable tile**: `LyraStatTile`, `LyraFactTile` (`Href`, `OnClick`) and `LyraCard` (`Href`, `OnClick`) can be a single link or a single button without changing place: the grid and `DoubleWidth` classes stay on the root element (the link or the button), which is the direct child of the grid. See "Clickable card".
- **Aligned content**: in a tile with 18 rem of content or more, the lines of a `LyraFactTile` (icon, label, value) share three columns of fixed widths (icon 1.25 rem, label 6.5 rem, the value takes the rest), expressed in rem and not as a share of the tile: icons, labels and values fall on the same verticals from one line to another and from one tile of the grid to another, a `DoubleWidth` tile included, and follow the text size. Below 18 rem of content (four tiles on one row of the default grid, or a `UniformSize` column that only has the minimum of 18 rem, whose tile content is a little narrower, padding and frame deducted), each line decides alone: label and value on the same line when they fit together, the value under the label otherwise. See [page-components.md](page-components.md), "Fact tile".
- **Fitted titles**: the `LyraNavTile`s with `FitTitle` in a grid all have the same title size, the one required by the longest title of the grid according to the real width of a tile (`lyra-tile-grid--fit-N` class on the grid, without script or inline style), instead of one step per tile; the grid renders again only when this length changes. See `LyraNavTile` in [page-components.md](page-components.md).
- **Outside a grid**, the tiles keep their behavior: `LyraNavTile`, `LyraFactTile` and `LyraStatTile` take the height of their `LyraColumn`, a card and a card to choose that of their content. `LyraSelectableCardGroup.Columns` applies the default mode rule to the cards of a group (columns of the window, equal heights, double tile on two columns from 40 rem); the group has neither `MinColumnWidth` nor `UniformSize`.

```razor
<LyraTileGrid Columns="4">
    <LyraStatTile Value="12.4 k" Title="Tokens" Detail="Resets at 18:00"><Icon><LyraIcon Name="LyraIconName.Database" /></Icon></LyraStatTile>
    <LyraStatTile Value="8.2 k" Title="Week" />
    <LyraNavTile Href="admin/users" Title="Users" Description="Accounts and roles" DoubleWidth="true" />
    <LyraCard DoubleWidth="true"><ChildContent>The content of the card.</ChildContent></LyraCard>
</LyraTileGrid>
```

```razor
<LyraTileGrid Columns="4" MinColumnWidth="18rem">
    <LyraStatTile Value="12.4 k" Title="Jetons" />
    <LyraStatTile Value="8.2 k" Title="Week" />
    <LyraNavTile Href="admin/utilisateurs" Title="Utilisateurs" DoubleWidth="true" />
</LyraTileGrid>
```

```razor
<LyraTileGrid Columns="4" UniformSize="true">
    <LyraStatTile Value="12.4 k" Title="Jetons" />
    <LyraFactTile Title="Source">…</LyraFactTile>
    <LyraNavTile Href="admin/users" Title="Users" Description="Accounts and roles" DoubleWidth="true" />
    <LyraCard>A text longer than the other contents.</LyraCard>
</LyraTileGrid>
```

The number of columns, the spacing, `EqualHeights="false"`, `MinColumnWidth` and `UniformSize` are classes (`lyra-tile-grid--columns-N`, `lyra-tile-grid--gap-*`, `lyra-tile-grid--natural-heights`, `lyra-tile-grid--fluid`, `lyra-tile-grid--uniform`): the grid writes no `style` attribute (strict CSP). The tokens of the common size rule are CSS properties: `--lyra-tile-min-width` (minimum width of a column, `18rem` on `:root`, which the host sets once on the root or on a scope) and `--lyra-tile-height` (height floor of a row, a density token: `10rem` comfortable, `8.5rem` compact, `11.5rem` spacious); `--lyra-tile-min` is the minimum width read by the grid itself, declared on each `UniformSize` grid from the token (so a nested grid does not inherit that of its neighbor) and written by the script for a `MinColumnWidth`. Both tokens concern only `UniformSize` grids; the default grid does not read them. Proof: bUnit tests (`TileRuleAndBadgeWidthTests`, `TileGridMinColumnWidthTests`, `TileGridUniformSizeTests`, `TileGridDoubleWidthTests`), script tests (`tests/js/tile-grid.test.mjs`), in-browser measurements in the showcase (page "Mise en page", probe `eng/scripts-probe/requests.mjs`, step "règle des tuiles").

## Clickable card

Request from a consuming application (acceptance review R1-20): a grid tile that leads somewhere or triggers an action, without wrapping the `LyraCard` in a native `div` or `a` (which took the tile out of the size rule).

- **`Href`** (`string?`): the whole card is a single real link (`a`). The address goes through the package URI policy, like `LyraNavTile.Href`: a dangerous scheme such as `javascript:` throws `InvalidOperationException`. A link accepts flow content: the header, the body and the footer are `div`s, and a heading (`h3`) placed in the header stays exposed to assistive technologies.
- **`OnClick`** (`EventCallback<MouseEventArgs>`, the same type as `LyraStatTile.OnClick`): the whole card is a single real button (`button type="button"`), which responds to `Enter` and `Space`. A button accepts only phrasing content: the header, the body and the footer are `span`s drawn as blocks, and `HeaderContent`, `ChildContent` and `FooterContent` must contain only text, `span`s, a `LyraIcon`, no heading, paragraph or `div`. A button exposes its content as its accessible name (its descendants are not separate elements); an `aria-label` passed as an additional attribute shortens it.
- **Both together** throw `ArgumentException` (`Href` or `OnClick`, not both). Without either, the rendering is exactly the previous one (`section`).
- **No interactive element inside**: a button, a link or a field in a clickable card is an invalid nesting, which the component does not detect. A card whose footer carries actions stays a plain card.
- **Appearance**: the root is keyboard focusable with the package focus ring (`--lyra-focus-ring`, like `LyraStatTile`); on hover, the backdrop takes the tint of the clickable statistic tile. The button takes back the font, color and alignment of the card, takes the full width of its cell and its full height in a grid. The body of a clickable card is cut instead of scrolling (a scrolling area in a link or a button is a nested focus stop): the card summarizes, the detail is behind the click. No `style` attribute, no script.

```razor
<LyraTileGrid Columns="4">
    <LyraCard OnClick="Ouvrir" DoubleWidth="true">
        <HeaderContent>Dossiers</HeaderContent>
        <ChildContent>12 files to process</ChildContent>
    </LyraCard>
    <LyraCard Href="admin/utilisateurs">
        <HeaderContent><span>Utilisateurs</span></HeaderContent>
        <ChildContent><div>Accounts and roles</div></ChildContent>
    </LyraCard>
    <LyraStatTile Href="admin/jetons" Value="12.4 k" Title="Jetons" />
</LyraTileGrid>
```

Proof: bUnit tests (`ClickableTilesTests`) for the root, the attributes, the click, the grid classes, the refused address and the two parameters together; the measured sizes and the focus ring are checked in a browser in the showcase (page "Mise en page").

## Accordion

`LyraAccordion` arranges `LyraAccordionItem`s in a bordered list, whose rows are separated by a neutral line. A row consists of a header and a body that opens below it:

```razor
<LyraAccordion Level="LyraHeadingLevel.H3">
    <LyraAccordionItem Title="Reliability" Help="Issues that can break the product." Expanded="true">
        <SummaryContent>0 issues <LyraBadge Tone="LyraTone.Success">A</LyraBadge></SummaryContent>
        <ChildContent>Measured: 0, threshold: 0.</ChildContent>
    </LyraAccordionItem>
    <LyraAccordionItem Title="Couverture" @bind-Expanded="CoverageOpen">...</LyraAccordionItem>
</LyraAccordion>
```

**Parameters of `LyraAccordion`** (with `Id`, `Class`, `PresetName` and the additional attributes of `LyraComponentBase`):

| Parameter | Type | Default | Effect |
| --- | --- | --- | --- |
| `ChildContent` | `RenderFragment?` | | The rows, `LyraAccordionItem`s. |
| `Multiple` | `bool` | `false` | True: several rows open together. False: opening a row closes the one that was open, which reports its closing through its `ExpandedChanged`. |
| `KeepContent` | `bool` | `false` | False: the body is rendered only while its row is open and disappears on closing (a long list only costs its headers). True: a body opened once stays rendered, hidden, which keeps the scroll position, the filters of a grid and the input. A row never opened never renders its body. |
| `Level` | `LyraHeadingLevel` | `H3` | Level of the heading (`role="heading"`, `aria-level`) that wraps each toggle button, to be chosen according to the page outline. |
| `Density` | `LyraDensity?` | `null` | Density specific to the component; null inherits that of the theme scope. |

**Parameters of `LyraAccordionItem`** (with `Id`, set on the toggle button, `Class`, set on the row, `PresetName` and the additional attributes, set on the row):

| Parameter | Type | Default | Effect |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Text of the header, accessible name of the button. |
| `HeaderContent` | `RenderFragment?` | `null` | Replaces `Title`: label area, inside the button, which can wrap and carry a second line. Non-interactive content only (a button does not contain a control). |
| `Help` | `string?` | `null` | Text of the help: a "?" mark (a `LyraTooltip` opened on hover and focus, reached by Tab) next to the label. Using it never opens the row. |
| `ActionsContent` | `RenderFragment?` | `null` | Controls specific to the row (link, menu, custom help), next to the button, interactive if needed. A click or a key press on them never toggles the row. |
| `SummaryContent` | `RenderFragment?` | `null` | Value or badge at the end of the header, before the chevron. Non-interactive: a click on it toggles the row, and a screen reader reads it as the description of the button (`aria-describedby`). |
| `ChildContent` | `RenderFragment?` | `null` | The body, revealed under the header. |
| `Expanded` | `bool` | `false` | State of the row: that of the first rendering, then, at each change of the value by the host, the one the row takes; between two changes, the reader's clicks prevail. |
| `ExpandedChanged` | `EventCallback<bool>` | | Reports the state when the reader opens or closes the row, and `false` when a sibling that opens closes it (one row at a time mode); allows `@bind-Expanded`. A change set by the host is not reported. |

Design choices:

- **ARIA pattern**: that of the APG accordion. Each header is a heading (`role="heading"`, `aria-level`) that contains a single real `<button type="button">`, carrying `aria-expanded` and `aria-controls`; the body is a `role="region"` named by this button (`aria-labelledby`), present but `hidden` while the row is closed, so that `aria-controls` always designates an element. The container has no role.
- **Nothing interactive in the button**: the "?" help and the controls of `ActionsContent` are siblings of the button, drawn next to it, never inside. The button nevertheless covers the whole row: its `::after` pseudo-box extends over the header and passes under the neighboring controls (positioned after it in the tree), so that clicking the label, the value or the badge toggles the row and clicking the help or a control does not. Only a control receives the clicks of the controls area, the empty space between them lets them through.
- **Keyboard**: Tab reaches each button, `Enter` and `Space` (native) toggle the row; Up, Down, Home and End move the focus between the headers of the same accordion (Up on the first goes to the last, Down on the last to the first), without opening a row. These keys are those of the page of `lyra-focus.js` (`data-lyra-accordion`), activated on the first focus in the accordion: an accordion that is not reached by keyboard loads no script. A nested accordion keeps its own headers. Without script, Tab, `Enter` and `Space` work on their own.
- **Body**: by default not rendered while the row is closed, see `KeepContent`. The chevron is drawn by the component (decorative, `aria-hidden`) and rotates 90 degrees on opening (the transition stops under `prefers-reduced-motion`).
- **Look**: no colored line on the side, neutral separators between the rows, the backdrop color and card border of the theme, the margins of the density. The header wraps when it is too narrow (375 px included), without horizontal scrolling, and does not cut its tooltips (no `overflow` clips the list).
- **Alone**: a `LyraAccordionItem` outside a `LyraAccordion` is a plain unfoldable area that opens and closes on its own.
- **Limits**: in one row at a time mode, rows opened together by `Expanded` at the start are displayed as they are; the `region` role multiplies the landmarks for a screen reader, beyond six rows open together the APG advises doing without it.

## Page body: the spacing between blocks

The sibling blocks of a page (page header, alerts, cards, tile grids, data grids, tabs)
are separated by the container, never by a margin set on each block: the page body is a
`LyraStack` without parameters, vertical and with `Gap` `Medium` (`--lyra-space-md`, which follows the density). No
block root of the package carries an outer margin; the only one, that of `LyraPageHeader` (`--lyra-space-lg` below
it outside a stack), is cancelled inside a `LyraStack`, so that each gap between two sibling blocks is the
same token, from the header to the last block. A section that asks for more air is a nested `LyraStack` or a
larger `Gap` on the stack, not a margin.

```razor
<LyraStack>
    <LyraPageHeader Title="Run 2" />
    <LyraAlert Severity="LyraSeverity.Info">…</LyraAlert>
    <LyraTileGrid Columns="4">…</LyraTileGrid>
    <LyraDataGrid … FillAvailableHeight="true" />
</LyraStack>
```

## Divider

`LyraDivider` draws a thin line between two distinct blocks, typically between the children of a `LyraStack`: the summary of a wizard thus separates the project, the architecture, the pipelines and what remains to be done before creation.

```razor
<LyraStack Gap="LyraSpacing.Medium">
    <p>Projet</p>
    <LyraDivider />
    <p>Architecture</p>
</LyraStack>

<LyraStack Orientation="LyraOrientation.Horizontal" Gap="LyraSpacing.Medium">
    <span>Brouillon</span>
    <LyraDivider Orientation="LyraOrientation.Vertical" />
    <span>Published</span>
</LyraStack>
```

| Parameter | Type | Default | Role |
| --- | --- | --- | --- |
| `Orientation` | `LyraOrientation` | `Horizontal` | Direction of the line itself, not of the stack that carries it: `Horizontal` runs across the width and separates stacked blocks, `Vertical` runs down the height and separates blocks side by side. |

- **Markup**: a single `div` with `role="separator"` and `aria-orientation` (`horizontal` or `vertical`), without content or inline style. A `div` rather than an `hr`: the `hr` brings its margins and its border, which a vertical line would have to undo, and a single element keeps the markup, the ARIA state and the style identical in both directions. `Id`, `Class`, `PresetName` and the additional attributes of `LyraComponentBase` go onto this element. A value outside the enumeration is drawn horizontally.
- **Spacing**: the divider has no margin; it is the gap (`Gap`) of the stack that carries it that spaces it from the previous and next blocks. It stretches on the cross axis of the stack (`align-self: stretch`) and does not shrink on the main axis.
- **Look**: a 1 px line in the theme border color (`--lyra-color-border`), with no colored line on the side; a vertical line has a minimum height of `1em` when the row imposes none.

## Danger zone

A settings page puts its irreversible actions (deleting a project, resetting an account) in a `LyraSettingsDangerZone`, one `LyraSettingsDangerAction` per action:

```razor
<LyraSettingsDangerZone Description="The actions of this zone cannot be undone.">
    <LyraSettingsDangerAction Title="Delete the project"
                              Description="The project, its reports and its history are erased."
                              ConfirmMessage="@($"The project {_project.Name} and its reports will be deleted permanently.")"
                              OnConfirm="DeleteProjectAsync" OnConfirmError="ShowError" />
</LyraSettingsDangerZone>
```

- The button (`ActionText`, "Delete" by default; `Icon`, a fragment, usually a `LyraIcon`; `LyraIconName.Delete` by default) opens `LyraOverlayService.ConfirmAsync`: title `ConfirmTitle` (by default the `Title` of the action), question `ConfirmMessage` (by default "This action cannot be undone. Do you want to continue?"; better to name there what disappears), action `ConfirmText` (by default the text of the button) in `Danger`, with the same icon, then Cancel. Without a `LyraComponentsHost` around, the question is that of the browser (`confirm`), as for `LyraUnsavedChangesGuard`.
- Only the confirmation calls `OnConfirm`; Cancel, Escape, the close button and the backdrop do nothing, and the dialog gives the focus back to the button. The button stays busy (`lyra-busy`, `aria-busy`, never `disabled`, as the shared rules require of a busy button) until the end of the task; a click during that time is ignored.
- A failure of `OnConfirm` goes to `OnConfirmError`, which receives the exception (it is up to the host to say so, for example through `LyraOverlayService.Notify`); without a handler, the exception goes up to the renderer, as for `LyraMarkdownExportButton.OnExportError`. A cancellation (`OperationCanceledException`) never goes through it.
- `Disabled` disables the button (action forbidden to this user).
- The button keeps its visible text as accessible name; it is described (`aria-describedby`) by the name and description of the tile, so a screen reader hears which action it starts. `Id` goes on the button, with the additional attributes; `Class` on the tile.
- An action that asks for something before running (deleting an account: the current password; deleting a project: its name) puts its input in `ConfirmDetails` (a `RenderFragment`, displayed under the question, with the host's field bound to its own state) and its validity in `CanConfirm` (`bool`, true by default):

  ```razor
  <LyraSettingsDangerAction Title="Supprimer le compte" CanConfirm="@(_password.Length >= 8)"
                            OnConfirm="DeleteAccountAsync" OnCancel="@(() => _password = string.Empty)">
      <ConfirmDetails>
          <LyraFormField For="current-password">
              <LabelContent>Mot de passe actuel</LabelContent>
              <ChildContent><LyraPassword Id="current-password" @bind-Value="_password" /></ChildContent>
          </LyraFormField>
      </ConfirmDetails>
  </LyraSettingsDangerAction>
  ```

  While `CanConfirm` is false, the action button of the dialog is disabled and `OnConfirm` is never called; the dialog follows the value each time the host renders the action again (the input that changes makes the page render, therefore the action). The focus goes to the first field of the dialog on opening; the tab order is the field, the action (skipped while it is disabled), Cancel, then the close cross. The component reads, keeps and logs nothing of what is typed: the field is the host's, which decides on the check and empties it at the outcome (`OnCancel`, raised when the question closes without confirmation: Cancel, Escape, the cross, the backdrop; never after a confirmation). Without `LyraComponentsHost`, the browser has no room for a field: a click with `ConfirmDetails` throws `InvalidOperationException` rather than asking the question without it, and a false `CanConfirm` without details asks no question. The same mechanism exists for any confirmation dialog: `LyraConfirmRequest.Details` and `LyraConfirmRequest.CanConfirm` (`Func<bool>`), with `Refresh()` to have the dialog redrawn; `LyraOverlayService.ConfirmAsync` renders them.
- The package has no input control of its own for this confirmation: the field is always the host's.
