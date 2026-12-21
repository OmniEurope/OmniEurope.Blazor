# Changelog

Notable changes to this project are documented here, following the Keep a Changelog format.

## [Unreleased]

### Added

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

### Changed

- `LyraTextBox` keeps an `aria-invalid` passed by its host when it is outside any form, where it used to be dropped.
  In a form (an `EditContext`) the messages of the form alone decide, as before: Blazor removes the attribute of the host.

### Fixed

- `LyraSelectBar`: in a place too narrow for its options, the chosen one is scrolled into view, clear of the chevrons, when
  the bar is first shown and when the choice changes. Neither the page nor the focus moves.

## [1.0.0]

Formerly OmniEurope.Blazor. The package is renamed LyraEuropa.Blazor and its version restarts at 1.0.0. The
components, their parameters and their behavior are those of OmniEurope.Blazor 1.15.6 plus its unreleased changes;
only the names change.

### Renamed

For a host that used OmniEurope.Blazor, every public name changes with its prefix, and nothing else:

- Namespaces, assemblies and package id: `OmniEurope.Blazor*` becomes `LyraEuropa.Blazor*`
  (`@using LyraEuropa.Blazor.Components`).
- Components, types and extension methods: `Omni*` becomes `Lyra*` (`OmniButton` is `LyraButton`, `OmniDataGrid`
  is `LyraDataGrid`, `IOmniPreferenceStore` is `ILyraPreferenceStore`, `AddOmniEuropeBlazor` is
  `AddLyraEuropaBlazor`, `AddOmniEuropePreferences` is `AddLyraEuropaPreferences`, `AddOmniEuropeReleaseNotes` is
  `AddLyraEuropaReleaseNotes`, `AddOmniEuropeTextOverrides` is `AddLyraEuropaTextOverrides`, `AddOmniEuropePreset`
  is `AddLyraEuropaPreset`).
- Static assets: the stylesheet `_content/OmniEurope.Blazor/omnieurope.blazor.css` is
  `_content/LyraEuropa.Blazor/lyraeuropa.blazor.css`, the scripts `omni-*.js` are `lyra-*.js` (the service worker
  imports `lyra-new-version-worker.js` and calls `LyraNewVersion`), and the boot global `OmniBoot` is `LyraBoot`.
- CSS: the classes `omni-*` are `lyra-*`, the custom properties `--omni-*` are `--lyra-*` (a host palette or theme
  stylesheet renames its variables), and the attributes `data-omni-*` are `data-lyra-*` (`data-lyra-theme`,
  `data-lyra-density`).
- Browser event: `omni-new-version:reload` is `lyra-new-version:reload`.
- Text overrides: the default key prefix of `AddLyraEuropaTextOverrides` is `Lyra_` instead of `Omni_`.
- MSBuild: `OmniEuropeConsumerId` is `LyraEuropaConsumerId`.

### Kept

- The preference keys already stored by hosts and browsers (`omni.appearance`, `omni.grid.*`, `omni.density` and
  the browser cache keys `omni:pref*`) keep their names, so the appearance and grid layouts saved by users survive
  the rename.
- The analyzer id `OE0001` and the `data-oe-field*` attributes read from documents converted by LyraEuropa.Documents.
