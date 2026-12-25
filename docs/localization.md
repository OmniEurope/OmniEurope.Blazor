# Localization

`LyraEuropa.Blazor` provides the public marker `AppStrings` and its resources in the 24 official languages of the European Union: French as the neutral culture (`AppStrings.resx`, without a suffix), then `en`, `bg`, `cs`, `da`, `de`, `el`, `es`, `et`, `fi`, `ga`, `hr`, `hu`, `it`, `lt`, `lv`, `mt`, `nl`, `pl`, `pt`, `ro`, `sk`, `sl` and `sv`, as neutral cultures (`pt` and not `pt-BR`): a regional culture such as `de-AT` falls back to `de`. Every language other than French is shipped as a satellite assembly (`lib/net10.0/<langue>/LyraEuropa.Blazor.resources.dll` and `lib/net11.0/<langue>/LyraEuropa.Blazor.resources.dll`), and `eng/Test-Package.ps1` fails if the package loses one. The host enables the contract only once:

```csharp
builder.Services.AddLyraEuropaBlazor();
```

The components use `IStringLocalizer<AppStrings>`. Brand names, identifiers, technical values and content supplied by the consumer are not translated automatically.

The descriptions of the themes, palettes, backdrops and fonts of the catalogue are translated in the 24 languages and read in the current UI culture; their names are not translated, they are the keys of the preferences ([foundation-components.md](foundation-components.md), "Themes, palettes and density"). These descriptions are read from the package resources, without the localizer: `AddLyraEuropaTextOverrides` does not replace them, and a host that wants its own text builds its entry with `with { Description = ... }`.

## Replacing a package text

A text that depends on the business context is replaced in two ways:

- by parameter, when the component exposes the text (label, title, action text): a `string?` parameter whose value `null` keeps the localized text ([public-api-conventions.md](public-api-conventions.md)). Mechanical texts have no per-instance parameter (pagination and filters of `LyraDataGrid`, buttons of `LyraPager`);
- from the host resources, for any package text:

  ```csharp
  builder.Services.AddLyraEuropaBlazor();
  builder.Services.AddLyraEuropaTextOverrides<HostStrings>();
  ```

  `AddLyraEuropaTextOverrides<THostResource>` (to be called after `AddLyraEuropaBlazor`) registers `LyraTextOverrideLocalizer` in place of the package localizer. A host key named with the prefix (`Lyra_` by default, second argument of the method) followed by the package key wins, in every culture the host translates: `Lyra_ConnectionReconnectNow` replaces `ConnectionReconnectNow`. A key the host does not define keeps the package text, and a replacement adds no key that the package does not have.

## Texts agreeing with a number

A text whose wording depends on a number carries one form per plural category of its language, in the `plural` block of the ICU message syntax:

```text
{0, plural, one {# fichier} other {# fichiers}} au plus
Možete odabrati najviše {0, plural, one {# datoteku} few {# datoteke} other {# datoteka}}.
```

- The first element of the block is the index of the counted argument; `#` writes this number in the chosen form. The `{n}` placeholders keep their .NET meaning, format included (`{0:N0}`), and a text may carry several blocks and ordinary placeholders around them.
- The category comes from the cardinal plural rules of the Unicode CLDR for the display language (`CurrentUICulture`): `one` and `other` in most languages; `few` in addition in Czech, Slovak, Croatian, Lithuanian and Romanian; `few` and `many` in Polish; `two` and `few` in Slovenian; `zero` in Latvian; `two`, `few` and `many` in Irish and Maltese. French groups 0 with 1. The Portuguese shipped is that of Portugal: only 1 is `one`. A language the package does not ship displays the French text and therefore follows the French rule.
- `=N` names an exact number and takes precedence over the rule (`=0 {no file}`). A missing category falls back to `other`, which is mandatory.
- Only whole numbers are categorized; a number with decimals takes `other`. The rest of the ICU syntax (`select`, apostrophe quoting, nested blocks, offsets) is not read.
- A text without a block remains an ordinary format string. The form "Label: {0}", which has nothing to agree, remains used where it reads naturally (Czech, Polish, Lithuanian, Latvian above all).
- A host replacement (`Lyra_UploadMaximumFiles`) may carry its own blocks, or none.

The following agree: the file counts of `LyraUpload`, the lengths of the messages of `LyraDataAnnotationsValidator`, the days, months and years of `LyraRelativeTime`, the lines of `LyraLogViewer`, of `LyraUnifiedDiff`, of the table import of `LyraHtmlEditor` and of the Markdown exports, the results of `LyraAutocomplete`, the count of `LyraMultiSelect` and the age of the files `LyraSystemJournalPage` purges. `PluralTextTests` checks the rule of each language, that every block of the 24 files carries exactly the categories of its language, and the numbers that were wrong (Romanian 20, Croatian 1 and 21, Latvian 21 and 31).

These texts are read by the package components. Code that read one of these keys itself through `IStringLocalizer<AppStrings>` with arguments would receive a `FormatException`: the block is not a .NET format string.

## Guarantees

A missing key is a regression: the tests must check `ResourceNotFound == false` in the supported cultures. The French resource without a suffix remains the deterministic fallback of the library. `LibraryTranslationTests` requires a file for each of the 23 languages other than French, and, for each one, exactly the keys of the neutral resource, the same numbered arguments (each counted once, format and `plural` block ignored; the forms are checked by `PluralTextTests`) and no empty value where French has one: a key added without its translations fails the suite instead of displaying French in a German or Greek page.

## Showcase

The showcase is offered in English (neutral resources, default language, `en-IE` culture) and in French (`fr-FR`), chosen in a selector in the header (owner decision, PLAN-005). The choice is kept in `localStorage` (`lyraeuropa.showcase.culture`) and the page reloads in the new culture, with the EFIGS ICU fragment that covers both languages; the euro remains the symbol of amounts. `ShowcaseText_EveryCulturePresentHasTheNeutralKeys` requires that the French resource of `ShowcaseStrings` and of each gallery family (`Resources/Gallery/<Famille>Strings.fr.resx`) have exactly the keys of the neutral resource. The gallery examples (`site/LyraEuropa.Blazor.Showcase.Examples`) keep their hard-coded English texts; the package texts follow the chosen language.

## Known limits of the translations

The 23 languages other than French were reviewed on 2026-09-29 by agents, without a native speaker (`5b8827a`). What the review left as is, to be taken up with a native speaker or by a decision:

- **Plural forms**: the forms added on 2026-09-30 (341 texts, see above) were written without a native speaker, like the rest. To be reviewed first: Irish (mutation of the noun after the number: `2 chomhad`, `8 gcomhad`, `8 mbliana`) and Maltese (`2 jumejn`, `12-il jum`, singular from 20 on).
- **Date hint letters** (`DateHintDay`, `DateHintMonth`, `DateHintYear`, acceptance review R-84, 2026-10-28): the day, month, year letters of the date input of the grids (`jj/mm/aaaa`, `TT.MM.JJJJ`, `gg/mm/aaaa`, `pp.kk.vvvv`...) are the usual initials of each language, chosen without a native speaker.
- **Alert and warning**: a single word in Dutch ("Waarschuwingen") and in Swedish ("varning") for the Alerts component and for the warning severity.
- **Folder**: "comhad" in Irish and "fajl" in Maltese also designate a computer file.
- **Irish**: "Deais" (dashboard) and "tiomantas" (git commit) have not been checked on téarma.ie.
- **Maltese**: the borrowings "Progress" and "Debugging" are kept.
- **Hover**: rendered by "Überfahren" in German and "prejdenie myšou" in Slovak, terms that are consistent but are not those of Microsoft.
- **Notifications**: "Notifikationer" in Danish, where Microsoft writes "Meddelelser".
- **Card header and footer**: Swedish and Finnish use the terms for page header and footer.
- **Tooltip**: "Popisek" and "Tip" coexist in Czech, "Popis" and "Tip" in Slovak.
- **Contrast pairs** of the showcase (`ContrastPair*`): in Romanian and Bulgarian, the tokens "attention" and "échec" follow the French source and differ from the severity names of the alerts.
- **Ghost button**: two names in all languages, as in the source ("Discret" in the button demonstration, "Fantôme" in that of the states).
- **Greek**: the column headers of the time picker (ώ, λ, δ) remain abbreviated, for lack of width.
- **Latvian**: "Atcelt atsaukšanu" (redo) in the menus and "atkārtot" in the keyboard help of the mind map; "pilnvara" for an access token, "marķieri" for theme tokens.
- **Italian**: "caricamento" is used both for loading and for uploading.
- **Grid, column layout** (PLAN-019): the 8 texts added for choosing, moving and resetting columns (`GridColumnChooser`, `GridColumnMoveLeft`, `GridColumnMoveRight`, `GridColumnShown`, `GridColumnHidden`, `GridColumnMoved`, `GridResetLayout`, `GridLayoutReset`) were translated into the 23 languages without review by a native speaker.
- **Settings danger zone** (PLAN-001, lot 7, 2026-10-12): the 3 package texts (`SettingsDangerZoneTitle`, `SettingsDangerActionText`, `SettingsDangerConfirmMessage`) and the 15 texts of its demonstration in the showcase (`SettingsProject`, `SettingsDeleteProject`, `SettingsResetHistory`, `SettingsTransferProject` and their complements) were translated into the 23 languages without review by a native speaker; the button text reuses the already translated "Delete" of the mind map (`MindMapDelete`).
- **Mail template and free input** (PLAN-001, lot 8, 2026-10-13): the 9 package texts for `LyraMailTemplateEditor` (`MailTemplateEditorLabel`, `MailTemplateEditorSubject`, `MailTemplateEditorVariables`, `MailTemplateEditorTemplate`, `MailTemplateEditorBody`, `MailTemplateEditorPreview`, `MailTemplateEditorPreviewSubject`, `MailTemplateEditorVariableHint`, `MailTemplateEditorSendTest`) and the 11 texts of the demonstrations (`DemoInputsModel*`, `DemoEditorMail*`, including the sample mail template) were translated into the 23 languages without review by a native speaker.
- **Mail template blocks** (acceptance review R1-75, 2026-10-16): the 7 package texts for the "Insert a block" group of `LyraMailTemplateEditor` (`MailTemplateEditorBlocks`, `MailTemplateEditorBanner`, `MailTemplateEditorBannerInfo`, `MailTemplateEditorBannerSuccess`, `MailTemplateEditorBannerWarning`, `MailTemplateEditorBannerDanger`, `MailTemplateEditorButton`) and the demonstration text `DemoEditorMailPieces` were translated into the 23 languages without review by a native speaker.
- **Drawing area** (PLAN-010, lot 1, 2026-11-04): the 9 package texts for `LyraInkCanvas` (`InkCanvasLabel`, `InkCanvasHelp`, `InkToolbar`, `InkColor`, `InkWidth`, `InkUndo`, `InkClear`, `InkUndone`, `InkCleared`) were translated into the 23 languages without review by a native speaker; in the `InkCanvasHelp` help, the delete key carries the keyboard name in French, German, Spanish and Italian (Suppr, Entf, Supr, Canc) and remains "Delete" in the other languages.
- **Pencil and eraser of the drawing area** (PLAN-002, lot 1, 2026-11-18): the 3 package texts added for `LyraInkCanvas` (`InkPen`, `InkEraser`, `InkErased`) were translated into the 23 languages without review by a native speaker; "trait" reuses in each language the word already chosen for `InkUndone`.
- **Structured document editor** (PLAN-010, lot 3, 2026-11-04): the 7 package texts for `LyraDocumentEditor` (`DocumentEditorBlockLabel`, `DocumentEditorRunLabel`, `DocumentEditorFieldEmpty`, `DocumentEditorInsertDrawing`, `DocumentEditorReplaceDrawing`, `DocumentEditorDrawing`, `DocumentEditorDrawingApply`) were translated into the 23 languages without review by a native speaker; "Cancel" and "Document" reuse already translated texts.
- **Map** (2026-11-19): the 5 package texts for `LyraMap` (`MapLabel`, name of the region; `MapZoomIn` and `MapZoomOut`, zoom buttons; `MapAttributionOsm`, OpenStreetMap attribution; `MapKeyboardHelp`, keyboard help) were translated into the 23 languages without review by a native speaker.
- **Media stage** (PLAN-002, lot 3, 2026-11-18): the 4 package texts for `LyraMediaStage` (`MediaStageLabel`, `MediaStageShowLarge`, `MediaStageShownLarge`, `MediaStageItem`, the two middle ones taking the name or position of the item as `{0}`) were translated into the 23 languages without review by a native speaker.
- **Video tile** (PLAN-002, lot 2, 2026-11-18, and detached window, 2026-12-01): the 11 package texts for `LyraMediaTile` (`MediaTileLabel` and `MediaTileLabelUnnamed`, accessible name of the group, the first taking the name as `{0}`; `MediaTileMicrophoneMuted`, `MediaTileScreenSharing`, `MediaTileCameraActive`, `MediaTileFullscreen`, `MediaTileExitFullscreen`, `MediaTileDrawingLabel`, `MediaTileActions`; `MediaTilePopOut` and `MediaTileClosePopOut`, buttons of the detached window, added on 2026-12-01) were translated into the 23 languages without review by a native speaker.
- **Theme catalogue descriptions** (2026-11-14): the 55 descriptions of the themes, palettes, backdrops and fonts (`ThemeDescription*`, `PaletteDescription*`, `BackdropDescription*`, `FontDescription*`) were translated into the 23 languages without review by a native speaker.
- **Back to top** (request of a consuming application, 2026-11-22): the package text for `LyraBackToTop` (`BackToTopLabel`, "Back to top") was translated into the 23 languages without review by a native speaker; German ("Nach oben") and Swedish ("Till toppen") keep the short form usual on their sites.
- **New version available** (request O-29, 2026-12-12): the three texts of `LyraNewVersionBanner` (`NewVersionTitle` "A new version is available", `NewVersionMessage` "Reload the page to use it.", `NewVersionReload` "Reload") were translated into the 23 languages without review by a native speaker.
- **Appearance settings** (2026-11-12): the 6 package texts added for the settings panel (`SettingsSectionStyle`, `SettingsSectionText`, `SettingsSectionLayout`, section titles; `SettingsScaleValue`, scale value as `{0:0} %`; `SettingsBackdrop` and `SettingsBackdropNone`, choice of the animated background) were translated into the 23 languages; no review by a native speaker is recorded.
- **Grid Markdown export** (2026-11-19): the package text `GridExportCopy` ("Copy as Markdown") was translated into the 23 languages; no review by a native speaker is recorded.
- **Grid groups** (2026-11-21): the 2 package texts for `ShowExpandAllGroups` of `LyraDataGrid` (`GridExpandAllGroups`, `GridCollapseAllGroups`) were translated into the 23 languages; no review by a native speaker is recorded.
- **Drop in the calendar** (2026-11-21): the package text `SchedulerDropAt` of `LyraScheduler` (announcement of the drop, the item as `{0}` and the slot as `{1}`) was translated into the 23 languages; no review by a native speaker is recorded.
- **Chart tooltip card** (2026-12-25): the package text `ChartTooltipTotal` (the total row of `LyraChart.ShowTooltipCard`, "Total") was translated into the 23 languages without review by a native speaker.
- **Frozen grid columns** (2026-11-24): the 3 package texts for `AllowColumnFreeze` of `LyraDataGrid` (`GridColumnFreeze`, `GridColumnFrozen`, `GridColumnUnfrozen`, the column as `{0}`) were translated into the 23 languages; no review by a native speaker is recorded.
- **Deployment date** (2026-11-27): the package text `AppMenuDeployedAt` of `LyraAppMenu` (version tooltip, the date as `{0}` and the time as `{1}`) was translated into the 23 languages; no review by a native speaker is recorded.
- **Automatic update and version history** (request D19-4, 2026-12-19): the 5 texts added for `LyraNewVersionBanner` and `LyraAppMenu` (`WhatsNewTitle` "What's new", `WhatsNewUpdated` "Updated to version {0}", `WhatsNewShow` "See what's new", `ReleaseNotesTitle` "Release notes", `ReleaseNotesEmpty` "No changes are described.") were translated into the 23 other languages without review by a native speaker.
