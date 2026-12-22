# Reproducibility of the artifacts

## Official legal text

The `LICENSE` file keeps verbatim the two em dashes of the official English EUPL-1.2 text. They constitute the only exception to the U+2014 typographic gate; code, scripts, configurations and other documents must stay free of this character. The reference version is published by the European Commission in the [official EUPL-1.2 texts](https://interoperable-europe.ec.europa.eu/collection/eupl/eupl-text-eupl-12).

The build enables `Deterministic` in `Directory.Build.props` and the dependencies are locked by the `packages.lock.json` files. `global.json` declares an SDK floor (`version: 11.0.101`, `rollForward: latestFeature`): any `11.0` band from `11.0.101` upwards is suitable, and the implicit SDK packages are pinned in `Directory.Build.targets`, so the locks do not depend on the resolved band (ADR-002). `eng/Test-SdkBand.ps1` reads `global.json` and applies this floor in both CI jobs, without copying the number. The workload set is no longer frozen, because `setup-dotnet` installs none and the pin made MSBuild resolution fail for every project, including those that use no workload; only the MAUI job installs `maui-windows`.

`.gitattributes` imposes LF on every tracked file, except `docs/third-party-licenses/`, left without conversion. These texts are copied byte for byte from the NuGet packages then hashed as evidence: converting them would make the hash diverge between a Windows machine and CI for identical content.

## State of the NuGet package

Until 2026-11-14, two `dotnet pack --no-build` runs of the same build gave the same files, but different `.nupkg` and `.snupkg` archives: only the timestamps of the ZIP entries changed, set at the time of packaging (observed on 2026-11-14 with SDK `11.0.100`: identical decompressed contents, timestamps `07:16:14` then `07:16:20`).

`Deterministic` is active in `Directory.Build.props` and NuGet receives it, but it also needs `DeterministicTimestamp`, a date and not a boolean (the value `true` is ignored without a warning). `LyraEuropa.Blazor.csproj` sets `DeterministicTimestamp` to the time of the `HEAD` commit (target `_LyraSetPackTimestampFromCommit`, `git log -1 --format=%cI HEAD`, just before `GenerateNuspec`; the pack fails outside a git repository unless `-p:DeterministicTimestamp=...`): two packagings of the same build are then identical byte for byte (equal SHA-256 for the `.nupkg` and the `.snupkg`, verified on 2026-11-14). Up to 1.14.0 the time was the constant `2000-01-01T00:00:00Z`; NuGet gives the time of the entry to the extracted files, and the webcil conversion of the WebAssembly SDK is incremental by timestamp (`Inputs`/`Outputs`), so an updated WASM consumer without a clean build kept the assembly of the previous version. The commit time increases from one version to the next. For the consumer that compiled the old version after the commit of the new one, the package ships `buildTransitive/LyraEuropa.Blazor.targets`: it remembers from which library files the webcil outputs are drawn and deletes them when these files change, so that the SDK converts them again, for a build and for a publish, on .NET 10 and on .NET 11. `eng/Test-DeterministicPack.ps1` proves it at each CI run: it packs the Release build a second time, into a new folder, and requires the same SHA-256 as the published package. The guarantee covers two packagings of one same build; two builds on two machines give the same assemblies only if the source paths are normalized, which `ContinuousIntegrationBuild` does in CI only.

The checks currently replayable in the repository verify separately:

- the `--locked-mode` restore;
- the complete API baseline described in [public-api-conventions.md](public-api-conventions.md);
- the contents of the main package and of the symbols package;
- two packagings of the same build identical byte for byte (`eng/Test-DeterministicPack.ps1`);
- the package dependencies (`HtmlSanitizer`, `Microsoft.AspNetCore.Components.Web`, `Microsoft.Extensions.Localization`), compared with the central versions;
- the EUPL-1.2 license;
- the size budgets of the assembly and of the NuGet package, and the minification of the shipped stylesheet.

## Limits of the current evidence

- The CSP check of the catalogue verifies the sources and the HTTP responses, then `eng/Test-CatalogProbe.mjs` drives Chromium through CDP (navigation, dialog, focus, notification, editor) and requires a console without errors and no CSP violation; it covers only these paths, not every component. The eight showcase probes (`eng/Test-ShowcaseHost.ps1`, see [testing.md](testing.md)) cover more paths, but remain a manual gate, outside CI.
- The provenance comparison metrics announced during the review are not accompanied in the repository by their reference versions, scanner, parameters and raw results. They are therefore not independently reproducible as things stand.
- The double run of `dotnet pack` from before 2026-11-14 left no hashes; the `eng/Test-DeterministicPack.ps1` gate now writes them in the log of each CI run.
