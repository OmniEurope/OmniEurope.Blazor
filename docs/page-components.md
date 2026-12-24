# Pages (Pages family)

The Pages family gathers the compositions that dress an application page: the header and its
breadcrumb, the detail record, the sign-in page, the lost connection veil, the empty state,
the step wizard, the description list and the relative date. They are made of the base
components of the package (`LyraBreadcrumb`, `LyraHeading`, `LyraButton`, `LyraIcon`, `LyraSkeleton`,
`LyraSteps`, `LyraProgressBar`, `LyraTooltip`, `LyraCard`) and stay on the browser side: none
makes a network call or holds a connection, authentication or a clock. The data arrives
through parameters, delegates and fragments; the time, through the `TimeProvider` registered by the host (the system clock otherwise).

## Page header: `LyraPageHeader` and `LyraBreadcrumbService`

```razor
<LyraPageHeader ShowBack="true" Subtitle="@Project.Description">
    <Badges><LyraBadge Tone="LyraTone.Warning">Archived</LyraBadge></Badges>
    <ActionsContent><LyraButton OnClick="Edit"><Icon><LyraIcon Name="LyraIconName.Edit" /></Icon><ChildContent><span>Edit</span></ChildContent></LyraButton></ActionsContent>
    <MenuContent>
        <LyraMenuItem OnClick="Archive">Archive</LyraMenuItem>
        <LyraMenuItem Tone="LyraTone.Danger" OnClick="Delete">Delete</LyraMenuItem>
    </MenuContent>
    <Filters><LyraTextBox @bind-Value="Search" /></Filters>
</LyraPageHeader>
```

Two lines of fixed height (R-395, request from the team of a consuming application), so that all pages
start their content at the same height:

- line 1: back button, icon, title, badges, actions, then the "⋮" menu (`MenuContent`). A title
  that is too long scrolls between two chevrons placed on each side instead of wrapping. On a phone
  (below 40rem) it wraps instead, a very long word breaking, so it is read whole without a chevron;
  line 1 and the block grow with it, and a title of one line keeps the usual height, with or without
  pinned actions (with them and no button at all on line 1, that line takes at most the height of a
  button). On a phone,
  and at any width when line 1 lacks room, a "Show more" button (`aria-expanded`)
  unfolds badges and actions, the "⋮" menu staying visible. The pinned actions
  (`PinnedActionsContent`) never fold;
- line 2, always reserved: the breadcrumb under the title, whose last crumb is the title of the
  page, or the subtitle when the page has no ancestor to show (or with `ShowTrail="false"`).

The block has a bottom margin of its own, except inside a `LyraStack`, whose gap already spaces the blocks: the
margin was added to it and pushed the header further from the next block than the blocks from each other.

The subtitle, when line 2 carries the trail, and the filters come below the block. The script
`lyra-page-header.js` (title scrolling, folding when line 1 overflows, through the `data-compact` attribute) is released by `DisposeAsync`.
Folding and title scrolling assume a container that bounds the width of the header: in an
`auto` grid track or a flex item without `min-inline-size: 0`, the header grows with its content,
line 1 never overflows and nothing folds. Give the track `minmax(0, 1fr)` or the item
`min-inline-size: 0`.

| Parameter | Role |
| --- | --- |
| `Title` | The title. When empty, the last crumb of the trail titles the page, and a crumb still loading shows a skeleton in its place. |
| `Level` | Heading level, `H1` by default. |
| `Subtitle`, `Filters` | One line of explanation (on line 2 without an ancestor, below the block otherwise) and a row of filters, below the block. |
| `ShowTrail`, `TrailLabel` | The breadcrumb on line 2 (true by default) and its accessible name. With `false`, line 2 shows the subtitle. The line keeps its height in every case. |
| `ShowBack`, `BackHref`, `BackLabel` | The back button: to `BackHref`, otherwise to the closest ancestor that carries a link, otherwise one step back in the browser history. |
| `BackVariant` | The look of the back button: `Primary` by default, the same accent arrow on every page; `Ghost` for a discreet back button. |
| `Badges`, `ActionsContent` | After the title, on line 1. On a phone, and at any width when line 1 lacks room, they fold behind the "Show more" button (`aria-expanded`). |
| `PinnedActionsContent` | Actions that are never folded (`null` by default, nothing rendered): neither behind "Show more" nor behind a chevron, whatever the compact mode. At any width, they end line 1 just before the "⋮" menu. Below 40rem, they take a line under line 1, aligned at the end, the block growing by that line; the "⋮" menu stays on line 1, at the far end of the title line, with "Voir plus" closed or open (the unfolded badges and actions come after them). For the page action that must stay within reach, for example "Rerun". |
| `MenuContent` | The `LyraMenuItem`s of the "⋮" menu at the end of line 1, a `LyraOverflowMenu`; no menu without it. It stays visible on a phone. |
| `Icon` | Icon before the title (`aria-hidden`, primary color). The title is then trimmed to its capitals, so that the center of the icon falls on the center of the text whatever the font. |
| `Framed` | `false` by default: the two lines laid directly on the page, without border, backdrop or padding, the title starting flush with the content. `true` puts them in a bordered block on the surface. The block keeps its fixed height in both cases. |

`LyraBreadcrumbService` (registered by `AddLyraEuropaBlazor`, scoped) holds the trail of the displayed
page. The library knows no route: the host registers an `ILyraBreadcrumbResolver`, whose
`Resolve(relativePath)` returns the trail of a route (path relative to the base, without query, fragment or
edge slash). At each path change, the service installs that trail; a navigation that
changes only the query or the fragment (tab, filter, results page), a trailing slash or
the casing keeps the trail that the page set. The page then replaces it when it knows more:

```csharp
Breadcrumb.Replace(1, Breadcrumb.Items[1] with { Text = project.Name, Loading = false });
```

`Set`, `Push`, `Replace` and `Reset` modify the trail and raise `Changed`; `Items`, `Current`,
`Ancestors` and `ParentHref` read it. A `LyraBreadcrumbEntry` crumb carries `Text`, `Href` and
`Loading`. Without a resolver, the initial trail is empty.

## Detail record: `LyraDetailShell`

```razor
<LyraDetailShell State="State" BackHref="/servers" NotFoundTitle="Server not found">
    <HeaderContent><LyraPageHeader ShowBack="true" /></HeaderContent>
    <ChildContent>@Body</ChildContent>
</LyraDetailShell>
```

`State` is `Loading` (default), `Found` or `NotFound`. While loading, `HeaderContent` is painted and a
skeleton (or `LoadingContent`) follows it, the container carries `aria-busy`. The content is always rendered,
masked by `hidden` while the entity is not there: a child that triggers the loading from its
own lifecycle must exist to trigger it. `NotFound` replaces the header with an empty state
(`NotFoundTitle`, `NotFoundDescription`) and a back button (`BackHref`, `BackText`, otherwise
the history); `NotFoundContent` replaces that whole state.

## Sign-in page: `LyraLoginShell` and `LyraReturnUrl`

`LyraLoginShell` places `Logo` above a centered card (25rem at most) that carries the title
(`Title`, "Sign in" by default, level `Level`), `Description`, the form (`ChildContent`) and
`FooterContent`. The card is named by its title. No authentication is embedded. The sign-in
button stays in the host's form, in a `LyraFormActions` at the end of the form, aligned to the
right; the card footer does not receive it, since it would be outside the `<form>`.

A site that offers registration passes `SignUpHref`: the footer then starts with a discreet line
of text, "Pas de compte ? S'inscrire" (`SignUpPrompt`, `SignUpText`), the link at the rank of "Forgot
password", never a second button next to the sign-in button. `SignUpContent` replaces the question and the
link (an access request, a link that starts an action) while keeping the place and style of the line.
Without either, nothing is rendered. The footer of a sign-in card reads like text from the
start (links, version line): it does not take the end-of-line alignment of the actions of a card.

`LyraReturnUrl` keeps the return address inside the application: `IsLocal` accepts only a path that
starts with a single slash, without scheme or host (`//hote`, `/\hote`, `https://hote`), without
backslash or control character, of 2048 characters at most. `Resolve(returnUrl, "/")`
returns the address if it is local, the fallback otherwise; `Append("/login", returnUrl)` adds it as a
query parameter (`returnUrl` by default) only if it is local. The host excludes its own
authentication pages itself if it wishes.

## Lost connection: `LyraConnectionOverlay`

A blocking veil above everything (`--lyra-z-blocking`) as long as `State` is not `Connected`:

| State | Default title | Action |
| --- | --- | --- |
| `Reconnecting` | "Connection lost" | "Reconnect now", `OnReconnect`. An indicator spins while `Busy` is false, and `TimeUntilRetry` (`TimeSpan`) displays the countdown. |
| `Failed` | "Unable to connect" | "Reconnect now", `OnReconnect`. No more countdown. |
| `Rejected` | "Session ended" | "Reload the page", `OnReload`, otherwise a full page reload. |

`Reason` is displayed as is ("Cause : ..."). `Title` and `Description` replace the texts of the state,
`ReconnectText` and `ReloadText` those of the two actions.
The card is a named and described modal `alertdialog`; it takes focus on its action, keeps Tab inside
it and gives focus back on reconnection. The countdown stays outside the live region, which a
screen reader would otherwise read every second. The host keeps the count: the component has no clock.

## Empty state: `LyraEmptyState`

`Icon` (an empty tray by default, decorative), `Title`, `Description` and `ActionsContent`. The title is a
paragraph; `Level` makes it a heading when the empty state opens a section.

## Statistic tile: `LyraStatTile`

`Value` (already formatted), `Title` (mandatory, the visible caption, like `LyraNavTile.Title`), `Detail` (optional muted line) and `Icon` (tinted
square, decorative). With `OnClick`, the whole tile becomes a button, named "title: value"; with `Href` (`string?`, request from a consuming application, acceptance review R1-20), it becomes a single link (`a`) with the same name and the same look (hover, focus ring), the address going through the package URI policy like `LyraNavTile.Href` (a dangerous scheme such as `javascript:` throws); `Href` and `OnClick` together throw `ArgumentException`; without either, a plain block that nothing activates, rendered unchanged. Its elements are `span`s, valid in a button as in a link; do not place any interactive element in `Icon` (invalid nesting, not detected); the `Help` mark is the only interactive part provided for (see below). The root, button or link, keeps the classes of the tile: in a `LyraTileGrid`, it has the same size as its neighbors and `DoubleWidth` spreads it. The value does not
wrap. The title stays on one line: a script reduces it to 0.6875 rem when it does not fit,
then cuts it with an ellipsis, its full text in a title (tooltip), including when `OnClick` or `Href` appears or disappears and the tile changes element; the detail can be cut.
Like `LyraNavTile`, it takes the height of its column (`block-size: 100%`): the tiles of a
`LyraRow` row have the height of the tallest, the one that carries a `Detail` included; alone in a block or
stacked on a phone, it keeps its own height. `DoubleWidth` spreads it over two columns of a
`LyraTileGrid` (see [layout-components.md](layout-components.md), "Tile rule").

`Help` (`string?`, request from a consuming application) adds a "?" mark in the top end corner of the tile, drawn and behaving like `LyraHeading.Help` and `LyraFormField.Help`: a focusable `LyraTooltip` (the mark is in the Tab order, the text is shown on hover and keyboard focus, `role="img"` named "Help", text as accessible description, never in the name of the tile). With an `Id`, the mark has the identifier `{Id}-help` and the text `{Id}-help-content`. Null or empty, nothing is rendered and the markup stays what it was. The mark being focusable, it cannot be in the button or in the link: with `Help` and `OnClick` or `Href`, the root becomes a `div.lyra-stat-tile.lyra-stat-tile--action.lyra-stat-tile--help` (same size classes, `DoubleWidth`, `WrapTitle`, `Id` and additional attributes, same element followed by the fitting script) that contains the real `button type="button"` (or `a href`) `lyra-stat-tile__action`, with the same accessible name and the same content, stretched over the whole tile by a pseudo-element, and the mark above it: a click or Enter on the mark does not raise `OnClick` and does not follow `Href`, a click elsewhere on the tile activates it; the tile shows the focus ring when the button or the link has keyboard focus (`:has()`), not when the mark has it. Without `OnClick` or `Href`, the plain block gains the mark. The value keeps an end margin so as never to pass under the mark (the tile script counts it in its measurement). No actions slot: `OnClick` and `Href` cover "open the detail".

`WrapTitle` (`bool`, false by default; request from a consuming application) lets the title wrap, at its
normal size, instead of keeping it on a line that shrinks and then gets cut: for a long caption such as
"Longest streak of correct answers". The tile script no longer touches it (no reduction, no cut, no
title tooltip) and it follows the change of the `lyra-stat-tile--wrap` class if the parameter toggles. The tile
grows, words that are too long break rather than overflow. In a `LyraTileGrid` with equal heights (the
default, `grid-auto-rows: 1fr`), all the tiles of the grid take the height of the tallest, as with
a `Detail`; with `EqualHeights="false"`, only those of the row.

The value is never cut (request from a consuming application, acceptance review R-25): it starts from the size of the tile (1.375 rem in `Medium`) and, when it does not fit in the width, the tile script marks it `data-fit="shrink-1"`, then `shrink-2`, then `shrink-3` (the stylesheet then writes it at 84%, 72% then 62% of the starting size, never below 0.8125 rem); if it still does not fit at the smallest size, `data-fit="wrap"` makes it wrap (words that are too long break rather than overflow), without ellipsis or tooltip. A short value keeps its size. The measurement follows the resizing of the tile and the change of the text; it depends on the script, like that of the title: before its first measurement, a value that is too wide is only clipped, without ellipsis. `Size` (`LyraControlSize`, `Medium` by default) sets the tile: `Small` makes it compact (reduced margins, starting value 1.125 rem), `Large` airier (widened margins, 1.75 rem); classes `lyra-stat-tile--small` and `lyra-stat-tile--large` (none for `Medium`), the icon and the title keep their size.

## Fact tile: `LyraFactTile` and `LyraFactTileRow`

A tile of facts about one thing (the source of a run, its status, its durations), sister of `LyraStatTile` (request from a consuming application, acceptance review R-28): a title, then `LyraFactTileRow` lines of icon, label and value. `LyraFactTile`: `Title` (mandatory, wraps rather than overflows), `Icon` (decorative fragment before the title), `TitleAlign` (`LyraAlignment`, `Center` by default; `Stretch` has no meaning for a line of text and reads as `Start`), `ChildContent` (the lines), `Href` or `OnClick` and `DoubleWidth`. `LyraFactTileRow`: `Icon` (decorative fragment), `Term` (mandatory, the term like `LyraDescriptionItem.Term`: `Label` designates an accessible name, never a displayed text), the value in `ChildContent` and an optional `Href` for a link value (a `LyraLink`, address checked by the URI policy).

```razor
<LyraTileGrid Columns="3">
    <LyraFactTile Title="Source">
        <Icon><LyraIcon Name="LyraIconName.FolderOpen" /></Icon>
        <ChildContent>
            <LyraFactTileRow Term="Repository" Href="repositories/blazor">
                <Icon><LyraIcon Name="LyraIconName.Database" /></Icon>
                <ChildContent>lyra-europe-blazor</ChildContent>
            </LyraFactTileRow>
            <LyraFactTileRow Term="Status">
                <Icon><LyraIcon Name="LyraIconName.Info" /></Icon>
                <ChildContent><LyraBadge Tone="LyraTone.Success">Succeeded</LyraBadge></ChildContent>
            </LyraFactTileRow>
        </ChildContent>
    </LyraFactTile>
</LyraTileGrid>
```

- **Alignment**: in a tile with 18 rem of content or more (see "Narrow tile" for the rest), all the lines share three columns: the icon (`--lyra-fact-tile-icon-width`, 1.25 rem), the label, as wide as the longest label of the tile but never more than half of the rest (R1-4, then a request from a consumer of 2026-11-15: a short label no longer holds half of the tile), and the value, over all the remaining room. A host can set the label column with `--lyra-fact-tile-label-width` (any track size, `8rem` or `1fr` for example). The value is in `--lyra-font-size-label`, one notch below body text, the label in `--lyra-font-size-sm`. Each line is a subgrid of these columns (the same tracks where `subgrid` is missing), and the icon cell exists even without an icon: the labels keep their column. Since the label column follows the labels of each tile, two neighboring tiles align their values only if the host sets `--lyra-fact-tile-label-width` on the grid (`1fr` restores the previous equal split). The height of a line follows the density (that of a control). A host changes the widths once, on the grid or on a class of a tile, by setting the two properties.
- **Narrow tile**: the tile is a size container (`container-type: inline-size`), never the window: below 18 rem of content (four tiles on one row of a `LyraTileGrid`, for example), the shared label column would eat the room of the value. The lines then leave the shared columns and each one is a flex line that wraps, **decided line by line**: the icon (fixed width), the label (its own width) and the value (all the rest, text set against the end) stay on a single line as long as all three fit, even with a long label and a short value ("Identifier of the run" and "2"); when they do not fit, the value moves whole to a second line, from the edge of the icon, as wide as the line. The break is made on the one-line size of each item (the label, never more than the room next to the icon; the value, never more than the line): the value goes down whole before being squeezed, and the ellipsis remains the last resort for a value wider than a whole line or a label wider than the room next to the icon. In this mode, only the icons and the starts of the labels keep common verticals; the values are set against the end edge. The threshold is in rem, therefore it follows the text size, and it does not follow `--lyra-fact-tile-label-width`. A wider tile keeps the three aligned columns; a label longer than its column is cut there (the tooltip gives it in full): a host widens the column once with `--lyra-fact-tile-label-width`.
- **Cut and tooltip**: the label and the value of a line stay on one line; when too long, they are cut with an ellipsis and read in full in the package tooltip, on hover and keyboard focus, only as long as they are cut (the same `lyra-tooltip.js` script as the grid cells, which the tile activates on its first rendering and releases at its end; no new script). The full text stays in the page for screen readers.
- **Badges**: a `LyraBadge` in a value is drawn small (three quarters of the height of a control of the density, font `--lyra-font-size-xs`) by the rule of the cell, without a size parameter; it never exceeds the cell.
- **Whole tile clickable**: `Href` or `OnClick` make the tile a single link or a single button, with the rendering and focus of `LyraStatTile`; the check (both together throw `ArgumentException`, a dangerous address throws `InvalidOperationException`) is shared with `LyraStatTile`. The accessible name is the content (the title, then each label and its value) and not the title alone, so that the facts are read; without `Href` or `OnClick`, the tile is a group named by its title. The elements are `span`s, valid in a button as in a link. A line `Href` in a tile that is itself a link or a button throws `InvalidOperationException` (a link cannot be in a link or in a button); no other interactive element either in a clickable tile (not detected).
- **In a `LyraTileGrid`**: the tile is a direct child and follows the tile rule (same width and, by default, same height as its neighbors, `EqualHeights="false"` on the grid leaving it its natural height; `DoubleWidth` over two columns, nothing overflows, see [layout-components.md](layout-components.md), "Tile rule"). The lines scroll when the tile is too tall, and are cut in a clickable tile (an area that scrolls in a link or a button is a nested focus stop). Outside a grid, the tile takes the height of its column.
## Navigation tile: `LyraNavTile`

The home page of an administration or of a grouping of sections: `Icon` on a square tinted with the
`Tone` tone (`Accent` by default), `Title` (mandatory) and `Description` (optional muted line), the
whole tile being a real link to `Href` (middle click, address visible on hover; address checked
by the package URI policy like that of `LyraLink`, a dangerous scheme such as `javascript:` throws). On hover,
only the shadow changes, the tile does not move. It takes the height of its column: placed in a
`LyraRow` of `LyraColumn`s, the tiles of a line align whatever their descriptions; in
a `LyraTileGrid`, all tiles have the same width and the same height, and `DoubleWidth` spreads one
over two columns ("Tile rule" in [layout-components.md](layout-components.md)).

In a `LyraTileGrid`, a tile without `Tone` (request from a consuming application, acceptance review R1-17) takes the tint
of its rank among the tiles of the grid, six tints in turn (amber, blue, red, cyan, magenta, green):
no tile has the tint of the previous one, and the application has no color to choose. These are the bright
ANSI colors of the theme (`--lyra-ansi-9` to `--lyra-ansi-14`), held at 4.5:1 on the tile and on their square tinted at
12%, light and dark alike; a host can replace them with `--lyra-tile-hue-1` to `--lyra-tile-hue-6`. A
`Tone` set explicitly, `Accent` included, wins. A tile with `IsFavorite` is wrapped in its box
(`lyra-nav-tile-host`), a direct child of the grid in its place: the rank counts the tiles and these boxes together, so
a favorite tile takes the tint of its place like the others. Outside a grid, or if the tile (or its box) is not
a direct child of the grid, the default stays `Accent`.

`Tinted` (`false` by default, request from a consuming application) tints the whole tile with its tone, and not only the square of
the icon: a diagonal gradient of the tone over the card backdrop, from 16% to 8% at rest and from 34% to 20% on hover or focus
in light mode, from 12% to 6% and from 20% to 12% in dark mode, and a border drawn from the tone. In a `LyraTileGrid`, it is the tint
of the rank: each destination of a home menu has its color, favorite tiles included. The description takes the
text color, the muted grey falling to around 3:1 on a tint; the title and the description hold 4.5:1 on the
strongest tint of each rank, on every theme and palette, light and dark alike (`NavTileTintedTests`).

`IsFavorite` (`bool?`, null by default: no toggle) draws a star in the corner of the tile, filled for a
favorite, empty otherwise; `IsFavoriteChanged` (`EventCallback<bool>`) receives the new value, hence `@bind-IsFavorite`. The star is a
real `<button type="button">` with `aria-pressed` and a localized name ("Add to favorites", "Remove from favorites"),
a sibling of the link and never inside it (a button in a link is an invalid nesting): activating it never follows the link. With
`IsFavorite`, the link and the star are in a `div.lyra-nav-tile-host` box that takes the place of the link in a `LyraTileGrid`
(`DoubleWidth` then goes on the box). Without `IsFavorite`, the markup is the previous one.

`Disabled` (false by default; request from a consuming application, lot W-8) is for the tile that leads
nowhere for now (nothing to examine, a missing permission): it no longer has an `href` attribute, so it opens neither
on click nor on middle click and does not take keyboard focus; it carries `role="link"` and
`aria-disabled="true"` to be announced as an unavailable link, and the `lyra-nav-tile--disabled` class
dims it (opacity of 0.55 like the other disabled elements of the package, "not allowed" cursor, no raised effect
on hover). Its size does not change, in a `LyraColumn` as in a `LyraTileGrid`. `Href` is still checked.

`FitTitle` (false by default; request from a consuming application, acceptance review R-57) keeps the title on one line
in a narrow column, six tiles per row for example: the font size of the title decreases with the
width of the tile (container query units, without script) until the whole title fits, no
word is cut, and the title and the description are left-aligned instead of centered. The size is
computed from the length of `Title`, rounded to a step (8, 12, 16, 20, 24, 32 or 48 characters, a
class and never an inline style) and stops at 0.75rem; below that, the title is cut with an
ellipsis. The calculation counts 0.6em per character: a very wide font can cut a title a little early.
In a `LyraTileGrid`, the tiles with `FitTitle` share a single title size (acceptance review R-9): each one
declares the length of its title to the grid, which retains the longest (exact up to 32 characters, then the
steps 40 and 48) and carries it as a class (`lyra-tile-grid--fit-N`, a CSS property that the tiles inherit). The
size is then computed from the real width of a tile and this longest title: "Quality" is not
smaller than "Environments" as long as the latter fits, then all shrink together, down to the same floor
of 0.75rem, when the longest would touch the edge. The grid renders again only if this length changes;
adding, removing or changing the title of a tile updates it. Outside a grid, the tile keeps its own step.

`IconAlign` and `TitleAlign` (`LyraAlignment?`, null by default; request from a consuming application, acceptance review R-57)
place the icon, and the title with its description, separately across the tile: `Start`, `Center` or
`End`, `Stretch` counting as `Start`. When null, the tile keeps its placement: centered, or at the start with `FitTitle`.
With `FitTitle`, the title keeps adapting its size to its length whatever the alignment.

On hover (acceptance review R-58), a tile that leads somewhere takes the tint of its `Tone` on the border and
the backdrop, in addition to the shadow, to stay visible on a dark theme; a `Disabled` tile does not change.

```razor
<LyraRow Gap="LyraSpacing.Medium">
    <LyraColumn Span="12" MediumSpan="4">
        <LyraNavTile Href="admin/users" Title="Users" Description="Accounts and roles" Tone="LyraTone.Info">
            <Icon><LyraIcon Name="LyraIconName.Users" /></Icon>
        </LyraNavTile>
    </LyraColumn>
</LyraRow>
```

## Wizard: `LyraWizard` and `LyraWizardStep`

```razor
<LyraWizard @bind-Value="Step" FinishText="Create" OnFinish="CreateAsync" OnCancel="Close">
    <LyraWizardStep Title="Identity" CanContinue="@NameEntered">...</LyraWizardStep>
    <LyraWizardStep Title="Options" Validate="ValidateOptionsAsync">...</LyraWizardStep>
    <LyraWizardStep Title="Summary">...</LyraWizardStep>
</LyraWizard>
```

The progress (`LyraProgressBar`, "Step 2 of 3"), the list of steps (`LyraSteps`), the current
step in a single body that the step buttons control, then Previous, Next or
`FinishText`, and Cancel as `Secondary` if `OnCancel` has a handler. Going back is free.
Moving forward, through Next, Finish or an already reached step of the list, first asks the current step:
`CanContinue` set to false disables the button, `Validate` answers the click and keeps the step if it returns false
(the step says why). A step not yet reached cannot be clicked. When the user changes step, the
focus moves to the body; a status region announces "Step 2 of 3 : Options". The wizard draws no
veil: in a `LyraDialog`, Escape and the close cross remain those of the dialog.

`OnFinish` is raised by the `FinishText` button once the last step lets the user continue.

The buttons stay in the same place whatever the step: the body has a controlled height,
`BodyHeight` (CSS length such as `24rem`, `400px`, `50vh` or `100%`), failing that the
`--lyra-wizard-body-height` property of the host's stylesheet, failing that `min(24rem, 60vh)`. A taller step
scrolls inside the body, above the footer (`lyra-wizard__foot`); a shorter step leaves empty space. The
value is set by the interop script as a custom property (never as a `style` attribute); without
interactivity, the height of the stylesheet applies. The same body is used in a `LyraDialog`, where the default
height fits in the window (`60vh`). `BodyHeight="auto"` restores the old behavior: the body follows
its content and, in a column container, the footer sticks to the bottom edge. The button band takes a backdrop
(`--lyra-wizard-actions-background`, the card surface by default) only while it is stuck, through a
`scroll-state` container query: a short step paints no bar on the page. Without this
query, the band stays transparent. The progress track has the common thickness of the bars (2 px).

The steps take their rank in the order of their first rendering: a step shown later under a
condition goes to the end of the list. A wizard with variable steps declares them all.

The wizard passes to its `LyraStepsItem`s, through an internal cascading value, the identifier of its
body: the button of each step controls that panel and the item renders no panel of its own. Outside
a wizard, each step keeps its own panel.

`LyraStepsItem.Icon` (fragment, like the `Icon` of the other components, usually a `LyraIcon`) displays
an icon in the badge of the step in place of its number (a completed step, for example);
the icon is decorative and the number is still read by assistive technologies.

## Description list: `LyraDescriptionList` and `LyraDescriptionItem`

A `dl` in which each `LyraDescriptionItem` (`Term`, the value in `ChildContent`, `ActionsContent` after it)
is a `dt`/`dd` group. `Icon` (usually a `LyraIcon`, decorative) precedes the label, in the accent
color and at the size set by the package, on the same line as the text. `Columns` arranges the items over 1 to 4 columns (bounded); below a 40rem screen, a
single column. Side by side, the label and its value are vertically centered on the same line, even
when the label runs over two lines.

`Responsive` (`true` by default) stacks each label above its value, both at the start, when
the list itself measures less than 30rem (side panel, narrow card), whatever the width of
the screen: it is a container query on the list (container named `lyra-description-list`), each
item then takes a whole line, whatever `Columns`. The list then sizes itself on its
container and not on its content: `Responsive="false"` for a list that must take the width of its
content (parent fitted to the content). The threshold is fixed, since a container query accepts no
CSS variable.

## Tooltip: width and long text

`LyraTooltip.MaxWidth` bounds the width of the open box: `Standard` (18 rem, default), `Narrow`
(12 rem) or `Wide` (28 rem). Beyond that, the text wraps; it is never cut by the width.
A text longer than `CompactLength` (240 characters by default) opens on a preview cut at the
last word boundary, ended with an ellipsis, and an "Show more" action that unfolds everything;
"Show less" folds it back, and leaving the tooltip folds it back too. The box of such a text takes the
pointer: a transparent bridge covers the gap between it and the pointer, and it stops following the pointer as soon
as the pointer enters it. The full text remains the accessible description of the trigger. `CompactLength` set to 0
or null always keeps the whole text.

## Relative date: `LyraRelativeTime`

`<LyraRelativeTime Value="Signal" RefreshInterval="TimeSpan.FromMinutes(1)" />` writes "il y a 2 min"
("2 min ago" in English) in a `time` element whose `datetime` carries the exact instant in UTC. The absolute
date (`Format`, full date and time of the culture by default, in `TimeZone`, the local time zone
by default) is shown in a tooltip on hover and keyboard focus, and describes the element to screen
readers. The unit is the largest one contained at least once, rounded down: seconds,
minutes, hours, days, months of thirty days, years of 365 days; less than five seconds gives "just
now", a future date "in 5 min" (its units come from keys specific to the future,
`RelativeTimeFutureSeconds` to `RelativeTimeFutureYears`, for languages where the unit agrees differently
after the word for "in"). Now is the time of the `TimeProvider` registered in the host's services
(`TimeProvider.System` if it registers none). `RefreshInterval` redraws the label on a
timer created by that clock, started after rendering, destroyed with the component.
