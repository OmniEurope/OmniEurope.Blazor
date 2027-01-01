# Changelog

Notable changes to this project are documented here, following the Keep a Changelog format.

## [Unreleased]

## [1.2.1] - 2027-01-01

### Added

- `CommitDomAsync()` on `LyraCodeEditor`, `LyraDiffViewer` and `LyraMailTemplateEditor`, as on `LyraHtmlEditor`: takes in
  what was typed since the last pause, for a page that saves, shows another record or removes the editor by code.
- `LyraDiffViewer.ModifiedExpression` and `LyraMailTemplateEditor.ValueExpression`, which `@bind-Modified` and
  `@bind-Value` give by themselves: they tell which record the text belongs to when the editor is removed by code (below).

### Changed

- `LyraDataGrid`: the export buttons are now at the bottom right by default, at the end of the footer bar (left in a
  right-to-left page). They were at the start of each bar shown, top left with `ShowHeaderBar`. A grid that shows a
  bar needs no setting: a header bar asked for the export alone is replaced by the footer bar, a header bar with host
  content or the column chooser keeps them, and a grid with both bars has the buttons once, below. A header bar with
  no side written, no host content, no column chooser and no button is no longer drawn. A side written with
  `HeaderBarExport` or `FooterBarExport` is kept.
- The package asks for `HtmlSanitizer` 11.0.113 (from 11.0.90).
- The `Debounce` of `LyraTextBox` and `LyraAutocomplete`, and the `NewRowHighlight` of `LyraDataGrid`, are counted on the
  `TimeProvider` registered by the host, the system clock otherwise. Only a test that registers a clock of its own sees it:
  it advances that clock.
- Tests and the Hybrid sample, outside the package: bUnit 2.16.3 and WebView2 1.0.4443.33.
- The types behind the charts no longer depend on each other in a circle. Nothing public changes, and the drawings are the same.

### Fixed

- `LyraHtmlEditor` (both faces), `LyraCodeEditor`, `LyraDiffViewer` and `LyraMailTemplateEditor` no longer lose what was
  typed since the last pause (`docs/editor-components.md`, "When typed text reaches the host"):
  - It is sent at once on a navigation (the browser's back, a link, `NavigateTo`), a press anywhere, Escape and a
    shortcut, whatever the binding: the page left and a host's Ctrl+S find the last words. A
    browser without the Navigation API (before Chrome and Edge 102, Safari 26.2, Firefox 147) does not tell the navigation.
  - Text typed just before `Disabled` or `ReadOnly` is set is no longer dropped.
  - An editor removed by code (a condition, another `@key`) hands it to `ValueChanged` or `ModifiedChanged` after the
    removal when it is bound to a member of the record (`@bind-Value="edited.Text"`). When it is not proved to belong to the
    record it was typed in, it is dropped and a warning is logged, never written in another record. An exception of the
    host's callback is then logged as an error, and the page goes on.
  - An editor kept for the next record, without a `@key`, no longer writes in it what was typed in the former one and
    was still on its way: that text is dropped with a warning. Limit, as before: when both records hold the same text (two
    empty ones), the editor takes them for one record, and the last words go to the second. Such a page needs a `@key` of
    the record.
  - The source face of `LyraHtmlEditor` no longer erases, under Blazor Server, the letters typed while .NET takes in the ones before.
  - A save answered with the text received, or with the same text but for its white space and letter case (a final new line,
    an upper case letter), no longer erases the letters typed meanwhile, over a slow connection either. They stay and the correction
    comes with the next save. A correction that changes more than that is another text, and replaces them with a warning.
  - In Monaco, a value given by the page leaves the caret between the same letters: it went to the start, and so did the next letters.
  - `LyraHtmlEditor.CommitDomAsync()` takes in the text of the source face too.
- Under Blazor Server, what is typed in these editors during a cut connection is sent once the connection is back, also when
  it was sent before the page noticed the cut. It waited for the next key, and was lost without one.
- Ctrl+Z in an editor kept for the next record no longer brings the text of the former one, in `LyraHtmlEditor`,
  `LyraMailTemplateEditor` and the Monaco of `LyraCodeEditor` bound to a member of the record (`@bind-Value="current.Text"`), when the
  two texts differ. Bound to a member of the page, the editor cannot tell: give it a `@key` of the record.
- A row of `LyraDataGrid` that enters edit mode no longer takes the focus, nor selects a text, once the reader is in
  one of its fields: on a slow connection the call comes late, and what was being typed lost its first letters or went
  into another field. A list, a calendar or a panel open in a cell of the row keeps the focus too.
- The same late call no longer pulls a reader back elsewhere: a `LyraDialog` leaves the field of its content already
  entered as it opens, a closed one leaves the field of the page the reader went on to, the toggle of
  `LyraAutocomplete` gives the focus before its search ends rather than after, and the cell editor of
  `LyraSpreadsheet` keeps the caret of a reader who clicked into it. `LyraWizard` leaves a field of the step just shown
  already entered, instead of moving the focus to the body of the step.
- `LyraTextBox`, `LyraTextArea` and `LyraPassword` no longer lose characters typed faster than a slow connection
  answers: the render answering one keystroke wrote its older text back over the field. As a consequence, a host that
  refuses a typed value now sees the field show the value it kept.
- An application in a WebView host (MAUI, WPF, Windows Forms) no longer stays blank after quick reloads of a page with a
  `LyraDataGrid`: the grid waited without end for an answer of the page that was gone, and Blazor attaches the new page
  only once the former one is disposed. The disposal of every component, and of `LyraPreferences`, now waits for its
  scripts for two seconds at most in all; a page that was only slow is still cleaned up when it answers, the text it held in
  an editor included, and a script that fails after that delay is written as a warning to `System.Diagnostics.Trace`.
- `LyraPreferences` and `LyraAppearanceState` no longer log an `ObjectDisposedException` warning when a page closes, or
  another user signs in, during a save or a background read. A value the closed page had not sent stays in the browser,
  and the next page sends it. A value that was nowhere but in that page (no browser cache, or a browser that refuses its
  storage) is lost, and a warning says so; the warning of a write the store refuses says where the value is kept.

### Upgrading

The export buttons of a grid. What an application sees after the version change alone, with its grids written as before:

| The grid | In 1.2.0 | In 1.2.1 |
|---|---|---|
| neither `ShowHeaderBar` nor `ShowFooterBar` | no export button | no change |
| `ShowHeaderBar="true"` | buttons top left | buttons bottom right, in a footer bar under the rows (above the pager); the header bar stays only for its host content or the column chooser |
| `ShowFooterBar="true"` | buttons bottom left, before the host content | buttons bottom right, after the host content |
| both bars | buttons in both bars | buttons once, bottom right |
| header bar and `FooterBarExport="LyraDataGridBarExport.None"` | buttons top left | buttons top right |
| one of `HeaderBarExport` and `FooterBarExport` written `Start` or `End` | buttons on that side, and at the start of the other bar shown | buttons on that side only |

- Nothing has to change in an application that wants the buttons at the bottom right. `ShowHeaderBar="true"` still
  turns the export on; keep it.
- To keep the buttons at their former place above the rows, write `HeaderBarExport="LyraDataGridBarExport.Start"`.
  At their former place under the rows (a grid with `ShowFooterBar` alone), write
  `FooterBarExport="LyraDataGridBarExport.Start"`. A grid that showed them in both bars keeps both only when both
  sides are written.
- `HeaderBarExport` and `FooterBarExport` are now `LyraDataGridBarExport?`, `null` by default: code that reads them
  (a test, a wrapper that passes them on in C#) receives a nullable value.
- A test or a style sheet that looks for the export buttons under `.lyra-data-grid__bar--header` now finds them
  under `.lyra-data-grid__bar--footer`.
- A project that pins `HtmlSanitizer` itself below 11.0.113 must raise it, or its restore fails with NU1605.

The text typed in an editor. No change is needed for the last words to survive a navigation, a press, a shortcut or a lock. Check four things:

- A page that shows several records one after the other in the same editor sets `@key` to the record (`@key="record.Id"`).
  Without it, two records with the same text, empty ones included, are one record for the editor: the last words typed in
  the first go to the second.
- A page that shows another record, changes the `@key` or removes the editor by code, on a timer or a message of the
  server, awaits `CommitDomAsync()` of the editor first. Otherwise the last words are kept only when the editor is bound to a member
  of the record, through a variable that still names it (`var edited = current;` in the markup, then
  `@bind-Value="edited.Text"`, or `ModifiedExpression="() => edited.Text"` beside a `ModifiedChanged` written by hand).
  They are dropped as before in the other cases, now with a warning in the log.
- In that last case `ValueChanged` and `ModifiedChanged` are raised just after the removal. A callback that uses what the
  page already released or set to null then throws: the text is not taken, and the exception is logged as an error.
- A module of the host (`InteropModulePath`) returns the pending text from `dispose` and `disposeDiff`, exports
  `takePending` and `takePendingDiff` for `CommitDomAsync()`, follows the last two arguments of
  `setValue(host, value, anotherRecord, answered)` and the last one of `setDiff(host, original, modified, answered)`
  (`docs/editor-components.md`, "When typed text reaches the host"), and reports the text of its own frame on a navigation. Without it,
  the text is lost at the removal and at a navigation, as before.
- bUnit tests of a host: `LyraTextBox`, `LyraTextArea` and `LyraPassword` get a new input handler at each render. An element kept from `FindAll` before an input throws `UnknownEventHandlerIdException` at the next one on the same field or on a field rendered again by it: find the element again before each input. Pages are not concerned.

## [1.2.0] - 2026-12-25

### Added

- `LyraChart.ShowTooltipCard`: the shared tooltip as a card, with a row per series (colour, name, value, share), the
  total and a small ring of the shares. It follows the pointer, opens on a tap and with the keyboard (the plot is a
  slider over the categories), stays inside the window and follows the theme. `FormatTooltipValue` writes its values,
  `ShowTooltipTotal="false"` drops the total and the shares, and `IsTotal` on a column, line or area series makes it the
  total row (several totals have a row each). Off by default: existing charts keep their tooltips.

### Changed

- Chart text is no longer shown under 12 px once the page is interactive. A chart, a range navigator and an arc gauge
  measure the width they are drawn at (a new script, `lyra-chart.js`, loaded by each chart) and write their text larger
  in the drawing when needed, thinning labels and widening margins rather than shrinking it; a wide chart in a narrow
  card keeps at least 176 px of height; a legend that no longer fits goes under the drawing. The outside labels of a pie
  stay joined to their slices: they are written on up to three lines, spread so that none covers another, and go under
  the drawing only when the disc would become too small.
- The drawing of a chart, of an arc gauge and of a range navigator keeps its left-to-right direction in a right-to-left
  page, where its texts left the chart.
- `LyraChart.MinWidth="Auto"` no longer imposes a minimum width on an interactive chart, whose text stays readable at
  any width; it scrolled sideways in a card narrower than that width. A host's own `--lyra-chart-min-width` still holds.

### Fixed

- The room of a chart text is estimated for its letters: a name in capitals or in ideographs was given the width of small
  letters, and its first or last letters left the drawing. An entry of a legend, or of the list of slice names, made of
  one very long word breaks instead of leaving its box.
- A dialog that the application keeps open after a press on its backdrop takes the focus back also when the page has a
  main region that takes the focus (`LyraMain`): the focus stayed on that region, where neither typing nor Escape
  reached the dialog.
- Chart text shrank with its card, under 5 px on a phone (reported by consuming applications). Long value labels and
  names of horizontal bars are no longer cut at the edge of a narrow chart.
- On a phone, a long title of `LyraPageHeader` now wraps and is read whole, without scroll arrows; it was cut to the
  width left beside the header buttons (reported by a consuming application). A very long single word breaks instead of
  widening the page, the header grows with the title, and wider screens keep the one line that scrolls.
  Beside the header buttons, a title of one line keeps its height and place.
- A `LyraTabs` strip too narrow for its tabs now brings the selected tab into view when it first renders and when the
  selection changes by code: a page opened on a far tab showed the first tabs only (reported by a consuming
  application). Only the strip scrolls, without animation, and the focus does not move. A tab added or removed leaves
  the strip where the reader scrolled it, unless that change hides the selected tab that was in view.
- Removing from the group panel of `LyraDataGrid` a group whose column no longer exists (an old saved state, a column
  removed by the application) no longer raises an unhandled error.
- Grouping a `LyraDataGrid` by a column whose values have no order (your own objects) or are of several types no longer
  crashes the grid: those are grouped by their texts. The `Min` and `Max` of a footer no longer crash on such values
  either.
- A large `LyraDataGrid` with `Select`, `Combo` or `MultiSelect` filters no longer reads every row again at each render
  to list their values.
- A `LyraTree` used without `Value`/`ValueChanged` now shows a single selected item: selecting another one left the
  previous one selected.
- A branch of `LyraTree` loaded on demand is loaded once: opening it with `@bind-Expanded`, or `ExpandAllAsync`, loaded
  it twice, and a `LoadChildren` written as a lambda that captures the item of a loop loaded it again at each render of
  the page. The branch still loads again when the lambda captures another object, such as the nodes rebuilt by a refresh.
- `LyraTree` follows the keyboard pattern of a tree: Up, Down, Home and End move between the items, Right and Left also
  go into a branch and back to its parent, and Tab stops once on the tree instead of on every item and button.
- A disabled item of `LyraTree` is announced as disabled by screen readers (`aria-disabled`); only its button was.

### Upgrading

- To release the script below and their place in the chart, `LyraArcGauge` and `LyraRangeNavigator` now implement
  `IAsyncDisposable`, and `LyraAxisTitle` implements `IDisposable`. Blazor calls them: an application that only writes
  these components in its pages has nothing to change. `LyraRangeNavigator` was already `IDisposable`: Blazor now
  releases it through `DisposeAsync`, which calls its `Dispose`. Code that creates one of these components itself
  releases it the same way.
- A class of yours that derives from one of these three components may have to change. Their `Dispose` and
  `DisposeAsync` are not virtual, so they cannot be overridden:
  - from `LyraArcGauge` or `LyraRangeNavigator`, a class with something of its own to release names `IAsyncDisposable`
    in its declaration and declares `public new async ValueTask DisposeAsync()`, which releases it, then awaits
    `base.DisposeAsync()`. Blazor no longer calls a `Dispose` that the class already had: move its content there;
  - from `LyraAxisTitle`, it names `IDisposable` in its declaration and declares `public new void Dispose()`, which
    releases it, then calls `base.Dispose()`. A class that is `IAsyncDisposable` calls `Dispose()` in its `DisposeAsync`;
  - an override of `OnAfterRenderAsync` (gauge, navigator) awaits `base.OnAfterRenderAsync(firstRender)`, and an override
    of `OnParametersSet` (navigator, axis title) calls `base.OnParametersSet()`.
- A chart, an arc gauge and a range navigator now load a script after their first interactive render. A test that expects
  one of them to make no JavaScript call has to allow the import of `lyra-chart.js` and its `attach` and `detach` calls.
- An interactive chart is drawn twice when its page opens: at its first render its width is not known, so its text and
  margins take their final size once it is measured. The height of the drawing is reserved from the first render, but
  what stands around it can still move a little: a legend that goes under the drawing on a phone, or the graduations of
  a range navigator.
- An outside label of a pie written on several lines is one `tspan` per line: a test that reads the text of the label
  finds no space where the line breaks.
- `LyraTree` is now one stop for Tab: a test or a script that went from item to item with Tab uses the arrow keys.

## [1.1.0] - 2026-12-23

### Added

- `LyraSystemJournalPage`, the first ready-made page of the package: the logs of an application, with their filters, the
  lines set aside by exclusion rules, the detail of a line, the rules, the download of a file, the export of every
  filtered line and the purge, and new lines that come in by themselves without a visible reload. It works with any
  `ILyraJournalSource` the application provides, can start with a text to search for (`InitialText`) and takes the host's
  own content in its header and above its rules (`Subtitle`, `ActionsContent`, `RulesContent`). LyraEuropa.Diagnostics is the
  package to use with it: the documentation gives a complete adapter for its JSON API (`docs/system-journal.md`).
  `LyraJournalRules` and `LyraJournalEntryView` are usable on their own. All are in the namespace
  `LyraEuropa.Blazor.Components.Journal`. The page needs a `LyraComponentsHost` for its dialogs and notifications, offers
  only what its source says it can do, and its live updates can be paused. It declares no route and protects nothing:
  the address and the authorization are the application's. Texts in the 24 languages of the package.

### Changed

- The loading bar of `LyraDataGrid` waits as `LyraLoadingBar` does: it is drawn only once a load has lasted 400 ms, so a
  quick page, sort or filter no longer flashes it, and once drawn it runs to its end before it leaves. A load the
  application signals with `Busy` waits the same way. Over rows that stay in place, `aria-busy` follows the bar; a grid
  with no row yet still reads as busy from the start, and tells the reader that it loads only with the bar.
  `ShowLoadingBar="false"` changes nothing: the loading row replaces the rows at once.
- A `LyraButton` given `aria-disabled="true"` now looks like a disabled one, with no hover or press effect, while Tab
  still reaches it. This is its look only: its click still reaches your handler.

### Fixed

- The rows of a `LyraDataGrid` given `KeyOf` belong to their item. When rows came in above, a menu open in a row, the focus
  on one of its buttons and its open detail passed to the item that took its place, and the action chosen was done to that
  other item. They now follow their item, and leave with it: the menu closes, and the focus goes to the nearest row in view
  instead of falling on the page, also when a dialog or a menu was to give it back to a row that is gone. A grid without
  `KeyOf` has nothing to tell its rows apart and keeps them by place, as before: give `KeyOf` to any grid that refreshes
  while it is read.
- A virtual `LyraDataGrid` with a `Load` that fails no longer asks again at each render, without end: the failure stays on
  screen, and the reader (Retry, a scroll) or a refresh asks again.
- Escape in a column filter of `LyraDataGrid` gives the focus back to the button of the filter, where it fell on the page
  and the browser scrolled the grid away.
- The options of a checkable column filter of `LyraDataGrid` follow the density, as those of `LyraMultiSelect` do.
- A form validated by `LyraDataAnnotationsValidator` no longer crashes on submit when the `Validate` of its model returns
  `ValidationResult.Success` among its results.
- A validation attribute of your own now shows the message it answers with, instead of "The field is invalid." (a message
  written as a resource key of your `Localizer` is translated). So does one that derives from a framework attribute, such as
  an `EvenRange` built on `RangeAttribute`, instead of the range message. One that answers no message, or only the
  framework's default ("The field Rooms is invalid."), keeps the package's.
- A dialog no longer closes, losing what was typed, when a press begun inside it (a text selection, a resize) is released
  on the veil around it.
- In a modal dialog, Tab now reaches editable content (the surface of `LyraHtmlEditor`), frames and audio or video
  controls, which the keyboard could not get to. A Tab the content uses itself (the next cell of a table in
  `LyraHtmlEditor`) no longer leaves it at the same time. As it opens, a popover or a dialog can now
  put the focus on editable content or on audio or video controls.
- A dialog or a popover never puts the focus in a frame as it opens, where Escape would not close it. In a modal dialog
  that holds nothing else, Tab and Shift+Tab come back from the frame to the dialog, where Escape closes it.
- A dialog opened just as another one closes (two `LyraOverlayService.ConfirmAsync` in a row) keeps the focus, so Escape
  works at once; when it closes, the focus goes back to where it was before the first one.
- A dialog your application keeps open when the reader asks to close it keeps the focus and its Tab trap, instead of
  giving the focus back to the page behind it.
- A Blazor Server connection lost while a dialog opens or closes no longer raises an unhandled error.
- The automatic reload of `LyraNewVersionBanner` no longer reloads over unsaved work in editable content: a change that
  leaves the text alone (an empty line, bold, an image) counts, and so does what `LyraHtmlEditor` writes itself
  (tables and the other commands, paste and drop, undo and redo), in its visual face and in its HTML source.

### Security

- A bug report's capture that honours `data-lyra-sensitive`, as that of LyraEuropa.Diagnostics does, now blanks the
  field of `LyraPassword` and the value of a `LyraCodeBlock` marked `Secret`, even while the reader shows them in clear:
  both carry the attribute.

### Upgrading

Nothing has to change in the code of an application: no public name is removed or changed. Two behaviours are worth a
look:

- A validation attribute of your own that answered a message never meant to be read was hidden behind "The field is
  invalid.". That message is now shown: write it for the reader.
- A test that waits for a `LyraDataGrid` that already has rows to read `aria-busy="true"` right after an action no
  longer sees it for a load shorter than 400 ms: wait for the rows you expect instead.

## [1.0.0]

Formerly OmniEurope.Blazor. The package is renamed LyraEuropa.Blazor and its version restarts at 1.0.0. It holds the
components of OmniEurope.Blazor 1.15.5, its last published version, under new names, plus the changes listed below.

### Renamed

For a host that used OmniEurope.Blazor, every public name changes with its prefix, and nothing else:

- Namespaces, assemblies and package id: `OmniEurope.Blazor*` becomes `LyraEuropa.Blazor*`
  (`@using LyraEuropa.Blazor.Components`).
- Components, types and extension methods: `Omni*` becomes `Lyra*` (`OmniButton` is `LyraButton`, `OmniDataGrid`
  is `LyraDataGrid`, `IOmniPreferenceStore` is `ILyraPreferenceStore`, `AddOmniEuropeBlazor` is
  `AddLyraEuropaBlazor`, `AddOmniEuropePreferences` is `AddLyraEuropaPreferences`, `AddOmniEuropeTextOverrides` is
  `AddLyraEuropaTextOverrides`, `AddOmniEuropePreset` is `AddLyraEuropaPreset`).
- Static assets: the stylesheet `_content/OmniEurope.Blazor/omnieurope.blazor.css` is
  `_content/LyraEuropa.Blazor/lyraeuropa.blazor.css`, the scripts `omni-*.js` are `lyra-*.js` (the service worker
  imports `lyra-new-version-worker.js` and calls `LyraNewVersion`), and the boot global `OmniBoot` is `LyraBoot`.
- CSS: the classes `omni-*` are `lyra-*`, the custom properties `--omni-*` are `--lyra-*` (a host palette or theme
  stylesheet renames its variables), and the attributes `data-omni-*` are `data-lyra-*` (`data-lyra-theme`,
  `data-lyra-density`).
- Text overrides: the default key prefix of `AddLyraEuropaTextOverrides` is `Lyra_` instead of `Omni_`.
- MSBuild: `OmniEuropeConsumerId` is `LyraEuropaConsumerId`.

### Kept

- The preference keys already stored by hosts and browsers (`omni.appearance`, `omni.grid.*`, `omni.density` and
  the browser cache keys `omni:pref*`) keep their names, so the appearance and grid layouts saved by users survive
  the rename.
- The analyzer id `OE0001`, the `data-oe-text-size` and `data-oe-control-size` attributes of the document root, and the
  `data-oe-field*` attributes read from documents converted by LyraEuropa.Documents.

### Added

- `LyraLoadingState.Background()`: loads tracked inside this scope count for nothing, so an automatic refresh never shows
  `LyraLoadingBar`. The mark follows the asynchronous call down to an HTTP handler that tracks every request, which does
  not change.
- Automatic update of the tabs left open during a deployment. `LyraNewVersionBanner.AutoReload` (`false` by default)
  reloads an outdated tab by itself at the first moment nothing typed is unsaved and `HoldReload` is `false`, once per
  deployed version. A typed field counts as unsaved, even after a submission or once it has left the page, until its value
  comes back, a navigation to another path finds it out of the page, or the host reports its save with `BeginSaveAsync()`
  and `MarkSavedAsync()` or `MarkSavedAsync(region, since)`.
- Release notes. With `AddLyraEuropaReleaseNotes()` (`LyraReleaseNotesOptions.Url`, `release-notes.json` by default), the
  first load of a new version shows an "Updated to version X" alert and a "What's new" window with the entries the reader
  has not seen, once per version (`LyraNewVersionBanner.UpdatedTo`), and the version of `LyraAppMenu` becomes a button that
  opens the release notes. The service `LyraReleaseNotes` reads the document; its format is `LyraReleaseInfo` (`Version`,
  `DeployedAt`, `Entries` of `LyraReleaseNote`), read by `Parse` and written by `ToJson` for a server, which sends it with
  `LyraReleaseInfo.ContentType` and `LyraReleaseInfo.CacheControl` (`no-store`); `EntriesSince` gives what a reader has not
  seen and `SameVersion` compares two versions without their build metadata. Texts in the 24 languages of the package.
- A public hook on the reload button of `LyraNewVersionBanner`: the `lyra-new-version:reload` event on `window`
  (`CustomEvent`, `detail.version` is the deployed version), dispatched once per press before the service worker is asked
  and before the page reloads, and `OnReload` (`EventCallback<string>`) at the same moment for a .NET host. The automatic
  reload raises neither.
- `LyraPieSeries.InsideLabels` (`LyraPieLabels`, `None` by default) writes the name of each slice, alone or with its value
  or its percentage, in the slice itself, in black or white, whichever contrasts better with its colour. A slice too thin
  for its text writes nothing. It combines with `OutsideLabels`.
- `LyraCronEditor` and `LyraCronFormat`: an editor for a cron expression bound to a string. Simple choices (every
  day, chosen weekdays, every N hours, a day of the month) write the expression, and the one they replace comes back
  until a setting is edited; an advanced field takes the raw expression, shows its error without overwriting the bound
  value and holds the form meanwhile; a sentence in the interface language says what it means and the next five runs
  (over about nine years) are listed in `TimeZone`. A value the host refuses, normalises or fails to save, at once or
  late, is replaced by the one the host holds once the last call of `ValueChanged` has ended; until then what is chosen or
  typed stays, whatever the host renders. No value of the host replaces a typed text that is not yet an expression: a form
  marked unmodified while nothing is being saved, another `@key`, a locked editor (`Disabled`, `ReadOnly`) or a change of
  `Format`, which applies at once even during a save, does. A failure of the handler
  reaches the error boundary of the host. The syntax, the days (both day fields must match, unlike a Linux crontab) and
  the clock changes are those of Cronos, with no new dependency; `L`, `W`, `#` and macros are kept but have no preview.
  `Format` selects five fields or six with the seconds, `TimeZoneLabel` names the zone. Texts in the 24 languages of the
  package.
- `LyraPasswordStrength`: the criteria of a new password, each met or not while it is typed, with a bar and a level (weak,
  fair, good, strong). `MinimumLength`, `RequireUppercase`, `RequireLowercase`, `RequireDigit` and `RequireNonAlphanumeric`
  repeat the policy of ASP.NET Core Identity and read the characters the same way, white space alone meeting no length;
  each can be switched off. `RequiredUniqueChars` has no criterion: a server that asks for several different characters
  can still refuse a password that meets all of these.
  `SatisfiedChanged` tells the host when all are met. It sits beside a `LyraPassword`, which does not change. Texts in the
  24 languages of the package.
- `LyraNewVersion.respond(event, fallback, { everyNavigation: true })` in `lyra-new-version-worker.js`: the application's
  service worker asks the network first for every navigation, so a load, a reload or a return to the link runs the build
  the server holds, and each page keeps the build it started with: a page of the build the worker holds gets its files,
  hashed or not, from the worker's cache after a newer build is deployed, a page of another build from the network, whatever
  the number of tabs and after the browser stopped the idle worker. The build is named by the Blazor assets manifest, or by
  the `build` option, compared whole. The first files of a page wait one second at the most for its build to be known.
  What is not guaranteed is listed in the README.
- `LyraNewVersion.respond`: a navigation the server leaves without an answer for 5 seconds gets the page the worker's rules
  hold for it, while one those rules send to the network (a report, a sign-in return) is waited for and never cut; a file the server declares `immutable` comes from the HTTP cache without a request; a file the server no longer has
  and that a cache holds as `immutable` is given from there.
- The showcase opens the release notes of the library from the version of its application menu.

### Changed

- `LyraLoadingBar` is drawn only once a load has lasted `Delay` (`TimeSpan`, 400 ms by default, new), so a quick call no
  longer flashes it; `TimeSpan.Zero` draws it at once, as before. Calls awaited one after the other count as one load. Once
  drawn it stays one second at the least, and a quick call during its finish no longer starts it again. It also follows a
  load already running when it is first rendered.
- The full frames and the top, bottom and end lines that 1.14.4 and 1.15.0 had removed are drawn again, with the
  highlights on the top edge of buttons and layers, as in 1.14.3: header, sidebar, card, accordion, dialog, wizard, lists,
  data grid, editors, viewers, date pickers, split button and progress segments, and the themes Galet, Octet, Velours,
  Givre and Trou noir. The tints, stripes, shadows and margins that stood in for them are gone, and
  `--lyra-elevation-highlight` is read again. Nothing draws a bar on the left side of an element.
- `LyraScheduler`: the first slot of a new date (`DayEnd` before `DayStart`) is marked by a stronger line again, at the
  top of its row or, in `Horizontal`, at the end of the slot before it, instead of a tinted background.
- `HtmlSanitizer`, a dependency of the package, goes from 11.0.88 to 11.0.90.
- `LyraTextBox` keeps an `aria-invalid` passed by its host when it is outside any form, where it used to be dropped.
  In a form (an `EditContext`) the messages of the form alone decide, as before: Blazor removes the attribute of the host.
- `LyraNewVersionBanner` also reads the deployed version at once when the window gets the focus back and when the
  browser shows the page again from its back-forward cache (`pageshow` with `persisted`, read without the 5 s spacing),
  besides the first render, the timer, a visible tab, coming back online and a new service worker.
- `LyraNewVersion.respond` shows an HTTP error as the server sent it (404 and 500 included) instead of the cached page;
  a network failure, or 502, 503 or 504 (a deployment in progress), still falls back to the worker's own answer. The host
  must therefore answer the application's deep links with its shell.

### Removed

- `LyraMailTheme.BannerRule`: a mail banner no longer draws a coloured bar at its start. It keeps the pale background of
  its tone and is framed on all four sides in the tone's colour, or in `BlockBorder` when given; a quotation in a mail
  is set apart by a muted panel instead of a bar.

### Fixed

- `LyraHeader` stays on one line in a narrow window, where it wrapped and pushed the user menu to a second line. The brand
  gives way first: its name is cut by an ellipsis, then leaves the screen under 40rem when a logo or `BrandContent` stands
  for it, and remains the accessible name of the home link. A header that holds a `LyraSiteSearch` still wraps.
- The package's tooltips on chart parts, `title` attributes and cut texts work under a finger or a pen: a tap opens the
  tooltip where it lands, and it stays until a tap elsewhere, a second tap, a scroll or Escape. A tap on a button, a field,
  a link or a tab only activates it. Mouse hover is unchanged.
- A WebAssembly host no longer keeps the previous version of the library after an upgrade, or after a change from a
  project reference to the package, when the files of the new one are older than its earlier webcil conversion: the
  package drops those conversions when a file of the library changes path or date, for a build and a publish, on
  .NET 10 and on .NET 11, and the marker of the trimming with them so a publish trims again.
- `LyraSelectBar`: in a place too narrow for its options, the chosen one is scrolled into view, clear of the chevrons, when
  the bar is first shown and when the choice changes. Neither the page nor the focus moves.
- `LyraNewVersion.respond`: when the network fails and the worker's fallback finds nothing for a navigation (`/` or a deep
  link, with a cache that holds `index.html`), the cached `index.html` answers instead of a network error. The documented
  example now gives the worker's own rules as the fallback.
- `LyraNewVersion.respond`: a fallback that ends in `fetch(request)` no longer asks the server a second time after a
  network failure or a 502, 503 or 504; the request it receives is then already aborted.
