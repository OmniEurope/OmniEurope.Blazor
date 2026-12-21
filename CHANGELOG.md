# Changelog

Notable changes to this project are documented here, following the Keep a Changelog format.

## [Unreleased]

### Added

- `LyraNewVersion.respond(event, fallback, { everyNavigation: true })` in `lyra-new-version-worker.js`: the application's
  service worker answers every navigation, and the requests of the page it creates, from the network first, so a load,
  a reload or a return to the link always runs the newest build; its cache answers only offline.

### Changed

- `LyraNewVersionBanner` also reads the deployed version at once when the window gets the focus back and when the
  browser shows the page again from its back-forward cache (`pageshow` with `persisted`, read without the 5 s spacing),
  besides the first render, the timer, a visible tab, coming back online and a new service worker.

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
