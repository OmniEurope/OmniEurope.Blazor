# Architecture

`LyraEuropa.Blazor` deliberately remains a single Razor Class Library as long as additional boundaries are not justified by real consumers.

## Structure

- `src/LyraEuropa.Blazor/Components`: common import point and the families `Actions`, `Charts`, `Data`, `Diagram`, `Editor`, `Feedback`, `Forms`, `Foundation`, `Layout`, `Navigation`, `Overlays`, `Pages`, `Preferences` (services for the user's preferences, [preferences.md](preferences.md)), `Scheduling`, `Selection` and `Theming`; the public namespace remains `LyraEuropa.Blazor.Components` independently of the folder;
- `src/LyraEuropa.Blazor/Components/Journal`: the system journal page ([system-journal.md](system-journal.md)), the first ready-made page of the package, with the source interface and the models an application implements. It has a public namespace of its own, `LyraEuropa.Blazor.Components.Journal`, so that the models of a page do not mix with the components every page imports; its engines are in `Internal/Journal`, in the same namespace;
- `src/LyraEuropa.Blazor/Internal`: non-exposed utilities (engines, theme and palette catalogues, CSP guards); the folder shares the `LyraEuropa.Blazor.Components` namespace (decision of 2026-11-23, which removes the `Components` <-> `Internal` namespace cycle) and all its types remain non-public;
- `src/LyraEuropa.Blazor/Localization` and `src/LyraEuropa.Blazor/Resources`: replacement localizer for the texts and `AppStrings` resources of the 24 languages ([localization.md](localization.md));
- `src/LyraEuropa.Blazor/Styles`: ordered parts of the stylesheet, assembled by the build into a single `lyraeuropa.blazor.css`, served minified in Release (hence in the package) and readable in Debug (`eng/LyraEuropa.Stylesheet.targets`);
- `src/LyraEuropa.Blazor/wwwroot`: served fonts and JavaScript modules loaded on demand;
- `src/LyraEuropa.Blazor.Analyzers`: the `OE0001` analyzer, shipped in the package under `analyzers/dotnet/cs` ([analyzers.md](analyzers.md));
- `tests/LyraEuropa.Blazor.Tests`: render contract, CSP safeguards, guards for architecture, conventions and showcase coverage;
- `tests/LyraEuropa.Blazor.Analyzers.Tests`: tests of `OE0001` on the real output of the Razor generator;
- `samples/`: reference Server host (`LyraEuropa.Blazor.Catalog`) and WebAssembly, Interactive Auto (server and client) and MAUI Hybrid smoke hosts, the latter outside `LyraEuropa.Blazor.slnx` ([compatibility.md](compatibility.md));
- `site/LyraEuropa.Blazor.Showcase`: showcase, WebAssembly front end (product page, documentation, gallery, theme customizer), with its projects `site/LyraEuropa.Blazor.Showcase.Back` (ASP.NET Core API, EF Core, PostgreSQL), `.Shared` (contracts) and `.Examples` (gallery examples);
- `docs`: contracts, conventions and family guides;
- `eng`: verification and generation scripts, described in [testing.md](testing.md) (scope) and [reproducibility.md](reproducibility.md) (locks and package), the repository's convention analyzers `GEN001` to `GEN008` (`eng/LyraEuropa.Analyzers`, tests in `eng/LyraEuropa.Analyzers.Tests`) and the extractor of the public API baseline (`eng/LyraEuropa.PublicApiGuard`);
- `artifacts/packages`: local packages, ignored by Git.

The complex components keep a public declarative facade and delegate their mechanisms to internal engines: projection/loading for the grid, projection/domains for the charts and ordered coordination for the overlays. The cascading contexts of grid, tabs, steps and tree are not part of the public API.

## Direction of dependencies

The demonstration hosts and the tests depend on the RCL; the RCL depends on no host. The public components may depend on the `Internal` engines. Two kinds of classes live there. A pure engine (projection, chart domains, reading of an imported table, coordination of the overlays) works on explicit data and functions and depends on no concrete public component. A component adapter carries a responsibility extracted from a component (state, editing, export, columns, keyboard, interop) and receives that component at its construction: this is the case of the collaborators of `LyraDataGrid<TItem>` (`Grid*`), of `LyraMindMap` (`MindMap*`) and of `LyraHtmlEditor` (`HtmlEditor*`), all in the `Internal` folder. `Guards/ComponentArchitectureGuardTests` checks it by reading the declarations of the folder's sources, since the namespace no longer distinguishes the tier: every type declared under `Internal/` remains non-public, an internal class that receives a public component at its construction is declared under `Internal/`, and a class of `Internal` that receives none keeps no public component in its fields. This dependency is accepted (decision of 2026-10-12, targeted audit ARCH-001): the split serves the size and readability of the files, not dependency inversion. A computation that needs neither rendering nor interop is extracted into a pure engine when an isolated test asks for it, not on principle. Composition between children and containers goes through internal contexts, while consumers see only the documented public parameters and services.

The canonical taxonomy is that of the 16 folders of `Components`. Any aggregated view in the roadmap, the catalogue or the coverage registers must keep these names, even if it then presents explicitly labelled secondary groupings.

