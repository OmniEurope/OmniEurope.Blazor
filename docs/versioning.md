# Versioning, deprecation and breaking changes

The owner chooses the number of every published version (decision of 2026-10-16). SemVer is a reference point for proposing a number, not a blocking rule: the owner is the only consumer of the package and the owner's applications follow the library.

- An agent proposes the number SemVer would give (patch, minor, major) and points out the gap when the owner chooses another one; it never publishes without that choice.
- The chosen number needs no exception section in this document. Only obligation: every breaking change or changed default value is listed in `CHANGELOG.md` ("Breaking changes" or "Changed"), with its migration, whatever the number.
- A removed or renamed API may be so without an `[Obsolete]` alias when the owner decides it; otherwise it receives `[Obsolete]` and a documented alternative.
- The complete baseline of the public API (`docs/public-api.txt`, canonical dump of every public or protected type and member of the compiled assembly) and the package content are compared in CI. The limits of the API extraction are documented in [public-api-conventions.md](public-api-conventions.md).

No promise of binary compatibility with another component library is made.

The sections that follow record the departures from SemVer decided before this rule; they remain as history, without calling for new ones.

## Justified exception: `1.0.1`

`1.0.1` carries a breaking change in a patch: the shipped appearance changes (the Default theme with the Default palette, today Essentiel, replaces the look of `1.0.0` for every page, whether or not it places a `LyraThemeScope`), and a few default behaviors change with it (see `CHANGELOG.md`). The rule above would call for a version `2.0.0`. The move from twenty themes to ten themes and ten palettes, however, breaks nothing published: the catalogue of twenty themes arrived after `1.0.0` and was never shipped.

The exception is accepted for a single reason: the two previously published versions, `0.1.0-alpha.1` and `1.0.0`, are unlisted from NuGet.org, so that `1.0.1` becomes the only installable version and therefore the default version. No known consumer depends on the published package: the organisation's applications reference the library through `ProjectReference`.

Unlisting is not deleting: a project that pins `1.0.0` keeps restoring it, with the old look. The number `1.0.1` is only justified once both earlier versions are unlisted; until that is done, the general rule applies. The exception sets no precedent: every other breaking change follows the major version rule.

## Accepted breaking change: `1.1.0`

`1.1.0` carries a breaking change in a minor version: `LyraDropDown` throws `InvalidOperationException` when `ValueProperty` or `TextProperty` names a property the item does not have, instead of silently falling back to the item. Decision of 2026-09-26: no compatibility layer is kept for the old behavior. The breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with the migration.

## Accepted breaking change: `1.2.0`

`1.2.0` carries breaking changes in a minor version, without moving to `2.0.0`: components, parameters, enumerations and types removed, renamed or merged, default values changed, and an unknown parameter that no longer compiles (`OE0001`) or renders (guard of `LyraComponentBase`). Owner decision of 2026-09-29 (PLAN-007): the owner is the only consumer of the package, the owner's applications follow the library, so no `[Obsolete]` alias and no compatibility layer is kept for the old names, as an exception to the deprecation rule above. Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration.

## Accepted breaking change: `1.3.0`

`1.3.0` carries breaking changes in a minor version: `LyraDataGridColumn.Filterable` becomes `bool?` and follows the grid when it is not set, the package texts that follow a number carry an ICU `plural` block (a direct read through `IStringLocalizer<AppStrings>` with arguments throws `FormatException`), and two CSS classes change (`LyraAppearanceWindow`, hidden tables of `LyraChart`). Owner decision of 2026-09-30 (PLAN-009): number `1.3.0` rather than `2.0.0`, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration.

## Accepted breaking change: `1.4.0`

`1.4.0` changes a default value in a minor version: without `ExportFileName` (now `string?`, null by default instead of `"export"`), the exported file takes the name of the grid's title or caption, timestamped to the minute. The other visible changes of this version (badge alone for `LyraDialog.Intent`, `Push` menu overlaid on a phone, appearance window that restores its opening setting when it is closed with the cross or Escape) are marked **Appearance** or **Behavior** in the changelog. The breaking change was only recorded after publication: the notes of the GitHub release `1.4.0` still file it among the additions ("Added"), and the message of the publication commit (`1ed6c26`) says "No breaking change".

## Accepted breaking change: `1.5.0`

`1.5.0` changes a default value in a minor version: the header filter of `LyraDataGrid` (`ShowHeaderFilterMenu`) is on by default and the inline filter row is now only rendered on request (`ShowHeaderFilterMenu="false"`). Owner decision of 2026-10-03: number `1.5.0` rather than `2.0.0`, for the same reason as in `1.2.0` (the owner is the only consumer of the package). The breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration; the other default behavior changes, without migration, are under "Changed": the "modified" state of `LyraTemplateForm` compared with the values, export buttons in `Secondary` and disabled while the grid has no row, tooltip with the whole text on every truncated cell of every grid, user name hidden in the `LyraAppMenu` button below 40rem, font of `LyraAppearanceSettings` set in the window only.

## Behavior changes: `1.6.0`

`1.6.0` removes and renames nothing. It changes the look of the `LyraDataGrid` export (icon-only buttons, label "Tout exporter" removed, bar inside the table frame) and makes `ExportFormats` and `ExportPosition` obsolete: still supported, they raise warning CS0618, which becomes an error in a project that treats warnings as errors. A displayed bar (`ShowHeaderBar`, `ShowFooterBar`) carries the export buttons at its start unless `HeaderBarExport` or `FooterBarExport` is `None` (owner decision of 2026-10-06). A number `1.7.0` declared for a while on `develop` before its publication was folded back there: `1.6.0` carries the whole. Every change is under "Changed" or "Deprecated" in `CHANGELOG.md`.

## Behavior changes: `1.7.0`

`1.7.0` removes and renames nothing. It changes visible default values: the height of controls in each density (28 px instead of 36 in `Comfortable`, the default density, 24 instead of 26 in `Compact`, 34 instead of 44 in `Spacious`), the width of an open `LyraSidebar` (12.5 rem instead of 18), and the legend of `LyraChart`, where a click now hides the named series (`LyraLegend.AllowToggle`, `true` by default, `false` gives back the old legend). A host that wants the old look sets the properties `--lyra-control-height` and `--lyra-sidebar-width`. It also changes behaviors: the internal identifiers of `LyraDataGrid`, `LyraPager` and `LyraSpreadsheet` without `Id` take a prefix specific to the instance (a host selector on `#lyra-grid-filter-…`, `#lyra-pager-page-size` or `#lyra-spreadsheet-formula` no longer finds them: give the component an `Id`), radio button groups are now a single Tab stop traversed with the arrow keys, the notification area sits at the bottom on a narrow screen, an `LyraDataGrid` row put into editing gives focus to a field (its text selected), the cells of a grid with `FixedRowHeight` have a line height of 1.25 rem and a reduced vertical margin to fit in the row, and `LyraPageHeader` loses its bottom margin in a `LyraStack`. `LyraChart` has a default minimum width (`MinWidth` `Auto`): in a narrower card, it scrolls horizontally instead of shrinking (`LyraChartMinWidth.None` gives back the old behavior); the value labels of `LyraSeriesDataLabels` that would overlap are hidden, and the label of `LyraStatTile` stays on one line, reduced then truncated, instead of wrapping. Every change is under "Added", "Changed" or "Fixed" in `CHANGELOG.md`.

## Accepted breaking change: `1.8.0`

`1.8.0` carries breaking changes in a minor version: `ILyraDataGridStateStore`, `LyraLocalStorageDataGridStateStore` and `LyraDataGrid.StateStore` are removed in favor of user preferences (`LyraPreferences`, `ILyraPreferenceStore`), the content width chosen in the appearance window acts on the outermost `LyraMain`, and a `LyraThemeScope` placed without any appearance parameter follows the saved appearance (`LyraAppearanceState`) instead of drawing the defaults. It also changes a default value: `LyraChart.MinWidth` is `None` (the chart shrinks with its card), `Auto` is set chart by chart. Owner decision of 2026-10-11 (PLAN-019): number `1.8.0` rather than `2.0.0`, for the same reason as in `1.2.0` (the owner is the only consumer of the package), without an `[Obsolete]` alias for the removed types (clean removal confirmed on 2026-10-12). The `localStorage` entry of the old default store is picked up automatically; a store specific to the application is not. Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration, detailed in [preferences.md](preferences.md).

Finally, it changes default renderings of `LyraDataGrid`, visible in the applications and intended (decisions D3, D4 and D7 of PLAN-001, lot 5): rows alternate by default (`AllowAlternatingRows` is `true`; `AllowAlternatingRows="false"` gives back the old look), header titles take the size of the cell text (`--lyra-grid-header-font-size: var(--lyra-font-size-sm)` gives back the 12 px titles), Enter saves and Escape cancels a row being edited, and a row being edited keeps its reading height. These changes are listed under "Changed", "Added" and "Fixed" in `CHANGELOG.md`.

`LyraFormField.Required` becomes `bool?` (acceptance review R3-6, owner agreement of 2026-10-12): null by default, it follows the `[Required]` attribute of the property bound to the control the label names, so that a required model field shows the asterisk without markup. `Required="false"` removes it.

It likewise changes four default renderings outside the grid, intended and validated by the owner (PLAN-001, lot 5, recurring feedback from the applications): the `LyraStatTile` tiles of a row take the height of the tallest one (`block-size: 100%`), the drawing of a `LyraChart` is capped at `min(32rem, 70vh)` while keeping its proportions (`MaxHeight="none"` gives back the old behavior), a `LyraButton` whose content is a lone `LyraIcon` is square whatever names it and takes its `title` as its name when it has no other, and the number and time of an `LyraLogViewer` line stay at the start of the log when it scrolls horizontally, in a `lyra-log-viewer__gutter` gutter. Each one is listed under "Changed" in `CHANGELOG.md`, with its migration; `LyraChart.MaxHeight` under "Added".

## Additions in a patch: `1.8.1`

`1.8.1` carries public API additions in a patch version, where SemVer would call for `1.9.0`: `LyraAutocomplete.AllowFreeText` and `ParseFreeText`, `LyraDataGrid.BarButtonSize`, the mail template editor and renderer (`LyraMailTemplateEditor`, `LyraMailRenderer` and their types), `LyraPreferences.ResetUserAsync`, `LyraPreferences.NoUserScope` and `LyraPreferenceChangeOrigin.UserChanged`. Owner decision of 2026-10-13: number `1.8.1` for a short delivery, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Every addition has no effect until it is used; a single behavior changes: an empty scope returned by `ILyraPreferenceStore.GetScopeAsync`, refused until then, now means that no user is signed in ("Changed" in `CHANGELOG.md`).

## Additions in a patch: `1.8.2`

`1.8.2` carries public API additions in a patch version, where SemVer would call for `1.9.0`: the blocks of mail templates (`LyraMailRenderOptions.Blocks`, `LyraMailVariable.Kind` and `LyraMailVariableKind`, `LyraMailTemplateEditor.ShowBlocks`, the banner colors of `LyraMailTheme`). Owner decision of 2026-10-16: `1.8.1` has just been deployed, the next publication is called `1.8.2`, for the same reason as in `1.2.0` (the owner is the only consumer of the package). A single default behavior changes: `LyraMailTemplateEditor` shows the group "Insert a block" (`ShowBlocks="false"` gives back the old editor, "Changed" in `CHANGELOG.md`).

## Accepted breaking change: `1.9.0`

`1.9.0` carries breaking changes in a minor version, without moving to `2.0.0`: the public API consistency pass (PLAN-002) renames, merges or removes components, parameters, enumerations and types (`Content` suffix for replaceable areas, `Title` and `Term` for visible captions, `LyraOrientation`, `Placement`, `Level`, `View`, `Justify`, `Minimum` and `Maximum`, merge of `LyraMarkdownTable*` into `LyraTableExport*`, events in `On` + subject + verb, icons as fragments), removes the remaining `[Obsolete]` members and changes a few default behaviors: `LyraDataGrid.Density` inherits from the theme scope, `MonacoPath` must be of the same origin, `LyraUriPolicy` refuses protocol-relative addresses, `LyraSpreadsheetData` is bounded, `LyraTemplateForm` only keeps a snapshot with `GuardUnsavedChanges`. Owner decision of 2026-10-22: number `1.9.0` rather than `2.0.0`, without an `[Obsolete]` alias or compatibility layer, for the same reason as in `1.2.0` (the owner is the only consumer of the package, the owner's applications follow the library). Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration; the resulting conventions are in [public-api-conventions.md](public-api-conventions.md).

## Additions in a patch: `1.9.1`

`1.9.1` carries public API additions in a patch version, where SemVer would call for `1.10.0`: `LyraTileGrid.EqualHeights`, `LyraTileGrid.MinColumnWidth`, `LyraTileGrid.UniformSize` and the tokens `--lyra-tile-min-width` and `--lyra-tile-height`, `LyraPreferencesOptions.MinSyncGap`, `LyraCard` and `LyraNavTile` which implement `IDisposable`. Owner decision of 2026-10-24: the number must not move that much, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Four default renderings change, listed under "Changed" in `CHANGELOG.md`: the layout of `LyraSelectableCard`, `LyraDataGrid.MinHeight` at `75dvh`, the lines of `LyraFactTile` in a narrow tile, and the synchronisation of preferences on returning to the tab, limited by `MinSyncGap`.

## Additions in a patch: `1.9.2`

`1.9.2` again carries public API additions in a patch version, where SemVer would call for `1.10.0`: `LyraTextBox.CopyIconOnly` and `LyraCopyButton.IconOnly`. Owner decision of 2026-10-25, for the same reason as in `1.9.1`. Default renderings and behaviors change, listed under "Changed" in `CHANGELOG.md`: the group titles and the opening on click and on focus of `LyraAutocomplete`, the opening of a native list by its label, the hover of lists, the height of `LyraDialog` capped in `dvh` and the icon of `LyraBadge` at text size.

## Additions in a patch: `1.9.3`

`1.9.3` still carries public API additions in a patch version, where SemVer would call for `1.10.0`: `LyraDiffViewer.GoToNextChangeAsync()`, `LyraDiffViewer.GoToPreviousChangeAsync()`, `LyraDiffViewer.ShowNavigation` and `LyraDiffViewer.FillAvailableHeight`. Owner decision of 2026-10-25, for the same reason as in `1.9.1`. No default rendering or behavior changes.

## Additions in a patch: `1.9.4`

`1.9.4` still carries one public API addition in a patch version, where SemVer would call for `1.10.0`: `LyraDiffViewer.InteropModulePath`. Owner decision of 2026-10-26 (number given at the request of a client application), for the same reason as in `1.9.1`. Changing by default, listed under "Changed" in `CHANGELOG.md`: the stricter origin check of `LyraCodeEditor.InteropModulePath`, and the tooltip with the whole text on column titles, every grid data cell, the text line of `LyraPageHeader` and the summary of `LyraMultiSelect` truncated by their ellipsis, and the `MinHeight` floor of `LyraDataGrid` capped by the measured space, the spacing of titles, texts and tab panels in a `LyraStack` or a `LyraRow`, and the width of the labels of `LyraDescriptionList`. Fixed, under "Fixed": the table of a grid with `ColumnSizing="Content"` stays hidden until its content widths are set.

## Accepted breaking change: `1.10.0`

`1.10.0` carries breaking changes in a minor version: `LyraDataGridDateText.Pattern(culture)` becomes `Pattern(culture, day, month, year)`, without an alias, and default values change: `LyraBadge` as a pill (`Shape="LyraBadgeShape.Rounded"` gives back the old rendering), the `Date` filter (text input) instead of `DateRange` for date columns without `FilterType`, the `LyraWindowControls` buttons at 2.875rem wide, and the error line always reserved under a `LyraFormField`. Owner decision of 2026-10-29: number `1.10.0` rather than `2.0.0`, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration; the API additions (`LyraBadge.OnClick`, `Href`, `Label` and `Shape`, `LyraNavTile.FitTitle`, `LyraDataGridColumnFilterType.Date`, `LyraDataGridFilterDate`, `LyraDataGridDateText`, `LyraDataGridColumn.AdvancedFilter`) are under "Added".

## Accepted breaking change: `1.11.0`

`1.11.0` carries breaking changes in a minor version: `LyraDataGrid.ShowHeaderFilterMenu` is replaced by `FilterPlacement`, without an alias, `ILyraPreferenceStore.SaveAsync` returns the preference kept, `LyraDataGrid` requires a `RendererInfo` in a bUnit test, and `LyraNotificationOptions.Placement` is `BottomEnd`. Default renderings also change: `LyraChart.HighlightOnHover`, `LyraSeriesDataLabels.InsideContrast`, the fixed series colors, the chart tooltips carried by `data-lyra-tip`, the drawing of `LyraScheduler` appointments over their duration, and the export cancel button of `LyraDataGrid` hidden (`ShowExportCancel`). SemVer would propose `2.0.0`; the target `1.11.0` was decided by the owner on 2026-11-01 and its publication requested on 2026-11-02. Every breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration; the rendering changes under "Changed" or "Added".

## Accepted breaking change: `1.11.1`

`1.11.1` carries a breaking change and API additions in a patch version: `LyraPreference` receives a fourth positional parameter `ReceivedAt` (binary breaking change, three-variable deconstruction refused), and `LyraNavTile.IconAlign`, `LyraNavTile.TitleAlign`, `LyraScheduler.SlotHeight`, `LyraScheduler.DayHeaderFormat` and `LyraScheduler.ShowPeriodTitle` are added. Default renderings also change: tinted hover of `LyraNavTile`, language at the end of the line and sign-out button in `Primary` in `LyraAppMenu`. SemVer would propose `2.0.0`; the number `1.11.1` was requested by the owner on 2026-11-04. The breaking change is listed under "Breaking changes" in `CHANGELOG.md`, with its migration; the additions under "Added", the rendering changes under "Changed".

## Additions in a patch: `1.12.1`

`1.12.1` carries public API additions in a patch version, where SemVer would call for `1.13.0`: `LyraDataGridColumn.ExportOnly`, `LyraStatTile.Size`, `LyraBadge.Size` and the public overload `LyraNavTile.SetParametersAsync`. Owner decision of 2026-11-08: stay in `1.12` and only increase the last digit, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Two default renderings change, listed under "Changed" in `CHANGELOG.md`: the `LyraNavTile` tiles of a `LyraTileGrid` without `Tone` take an automatic tint instead of the accent, and the value of `LyraStatTile` shrinks then wraps instead of being truncated with an ellipsis. The runtime dependency `HtmlSanitizer` moves to its major version `11`.

## Additions in a patch: `1.12.2`

`1.12.2` carries public API additions in a patch version, where SemVer would call for `1.13.0`: `LyraScheduler.Orientation`, `LyraBadge.Removable`, `LyraNavTile.IsFavorite`, `LyraFilterHighlight`, `LyraInlineFormKeyHost`, `LyraFileDownloader`, `LyraDurationPicker`, `LyraCountryFlag`, `LyraDataGrid.HeaderMenuDateFilter`, `LyraDataGridColumn.HeaderAlign` and `LyraIconName.ShieldX` (complete list under "Added" in `CHANGELOG.md`). Owner decision of 2026-11-09: only increase the last digit, for the same reason as in `1.2.0` (the owner is the only consumer of the package). Three default behaviors change, listed under "Changed": the header of an `LyraDataGrid` column stays at the start of the cell whatever the alignment of its cells, a date column has only one filter editor depending on where the filter is placed, and text fields write a `name` that keeps the browser history.

## Additions and breaking change in a patch: `1.15.1`

`1.15.1` carries public API additions and a behavior change in a patch version, where SemVer would call for `1.16.0`: `LyraDataGrid.AllowColumnFreeze`, `LyraDataGrid.PersistState`, `LyraPreferencesOptions.PersistGridState`, `LyraDataGrid.ShowExpandAllGroups` with `ExpandAllGroupsAsync()` and `CollapseAllGroupsAsync()`, `LyraBackToTop`, `LyraMediaTile.DrawingReadOnly` and eleven weather icons at the end of `LyraIconName`. Changing by default, listed under "Changed" in `CHANGELOG.md`: `LyraDataGrid` holds its own groupings (the grouping button works without `@bind-Groups`). Owner decision of 2026-11-24, relayed by a client application: only increase the last digit, even for a breaking change, for the same reason as in `1.2.0` (the owner is the only consumer of the package).

## Addition in a patch: `1.15.2`

`1.15.2` carries one public API addition in a patch version, where SemVer would call for `1.16.0`: `LyraAppMenu.DeployedAt`, which becomes the tooltip of the version line. Owner decision of 2026-11-24: only increase the last digit for small changes, even breaking ones, for the same reason as in `1.2.0` (the owner is the only consumer of the package).

## Additions and breaking change in a patch: `1.15.4`

`1.15.4` carries public API additions and a breaking change in a patch version, where SemVer would call for `2.0.0`: the detached window of `LyraMediaTile` (`ShowPopOut`, `PopOutAsync()`, `ClosePopOutAsync()`, `PoppedOut`, `PopOutChanged` and `PopOutBlocked`, requested by a consuming application), as well as `LyraMediaTile.Status`, `LyraMediaTile.StatusTone`, `LyraMediaStage.Layout` and `LyraMediaStage.Columns` (complete list under "Added" in `CHANGELOG.md`). Breaking change, listed under "Removed" with its migration: the public property `LyraHtmlEditorCommandContext.Command` is removed, to eliminate the cycle between `LyraHtmlEditorCommand` and `LyraHtmlEditorCommandContext`. Owner decision of 2026-12-01: remove this property now and only increase the last digit, according to the decision of 2026-11-24 and for the same reason as in `1.2.0` (the owner is the only consumer of the package).

## Additions in a patch: `1.15.5`

`1.15.5` carries public API additions in a patch version, where SemVer would call for `1.16.0`: `LyraMapLine.Text` (the permanent text in the middle of a map path), with what was already on `develop` since `1.15.4`: `LyraMap.TileLayers`, `LyraMap.OnLineClick`, `LyraMap.OnLineDrag`, `LyraMap.OnMarkerMoved`, `LyraMapLine.Draggable`, `LyraMapMarker.Draggable`, `LyraNewVersionBanner`, `LyraSortableList<TItem>`, `LyraDropZone`, `LyraMediaTile.Zoomable` and its zoom parameters, `LyraAppMenu.TimeZone` (complete list under "Added" in `CHANGELOG.md`). Owner decision of 2026-11-24: only increase the last digit for small changes, for the same reason as in `1.2.0` (the owner is the only consumer of the package); number `1.15.5` requested by the orchestrator on 2026-12-15. The underline of the selected tab of `LyraTabs` returns to the look from before 1.15.0 ("Changed" in `CHANGELOG.md`).
