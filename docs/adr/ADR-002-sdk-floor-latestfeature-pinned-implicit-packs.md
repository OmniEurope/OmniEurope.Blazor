<!-- SPDX-License-Identifier: EUPL-1.2 -->
# ADR-002: SDK floor `10.0.100` in `latestFeature`, implicit SDK packages pinned

## Status

Accepted. Supersedes [ADR-001](ADR-001-global-json-rollforward-latestpatch.md).

## Date

2026-09-25

## Context

ADR-001 overrode the shared one-SDK-floor rule (single floor, `rollForward:
latestFeature`) by keeping `version: 10.0.401` and `rollForward: latestPatch`. Its reason was
observed, not theoretical: the WebAssembly hosts of the repository (showcase, Catalog, WasmSmoke, AutoSmoke and
its client) receive from the SDK three implicit package references at the version of the runtime it
ships, read from `Microsoft.NETCoreSdk.BundledVersions.props`:

- `Microsoft.NET.ILLink.Tasks` (item `KnownILLinkPack`);
- `Microsoft.NET.Sdk.WebAssembly.Pack` (item `KnownWebAssemblySdkPack`);
- `Microsoft.AspNetCore.App.Internal.Assets` (item `KnownAspNetCorePack`).

Left implicit, these versions follow the SDK band (`10.0.6` under `10.0.202`, `10.0.11` under
`10.0.303`, `10.0.12` under `10.0.401`), and each `packages.lock.json` restores in `--locked-mode`
only under the band that wrote it.

Reproduced on 2026-09-25 before this decision, with `global.json` moved to `10.0.100` in `latestFeature` and
a machine allowed by this floor simulated at `10.0.303` then `10.0.202`: the locked
restore fails on the five WebAssembly hosts, for example
`error NU1004: The package reference Microsoft.NET.ILLink.Tasks version has changed from [10.0.12, ) to [10.0.11, )`
under `10.0.303` and
`error NU1004: The package reference Microsoft.AspNetCore.App.Internal.Assets version has changed from [10.0.12, ) to [10.0.6, )`
under `10.0.202`. ADR-001 was therefore well founded. Its exit condition provided for the present case: that the
WebAssembly hosts no longer have an implicit package tied to the SDK runtime.

## Decision

1. The cause is removed rather than worked around: `Directory.Build.targets` updates the three
   `Known*Pack` items by their name and sets their version to `LyraImplicitSdkPackVersion` (`10.0.13`), aligned
   with the `Microsoft.AspNetCore.*` packages of `Directory.Packages.props`. The versions no longer
   depend on the SDK that restores.
2. `global.json` returns to the form of the rule: `version: 10.0.100`, `rollForward: latestFeature`,
   `allowPrerelease: false`. `Microsoft.CodeAnalysis.CSharp` was already at `5.0.0`, the compiler of
   this floor, and does not move.
3. The four guards of ADR-001 are rewritten on this form: `ConventionGuardTests`
   (`GlobalJson_DeclaresTheSdkFloorWithoutAWorkloadVersion`), `eng/Test-SdkBand.ps1` (floor and same
   `10.0` line, any later band accepted), the `toolchain` block of `eng/dependency-policy.json`
   and `eng/Test-DependencyPolicy.ps1`, which still compares the two.
4. Two guards are added: `CodeAnalysisPackages_MatchTheCompilerOfTheSdkFloor` (the floor-to-Roslyn table
   of the one-SDK-floor rule, for the three `Microsoft.CodeAnalysis` packages) and
   `ImplicitSdkPacks_ArePinnedToTheCentralAspNetCoreVersion`, which prevents the pin of the implicit packages
   from diverging from the central ASP.NET Core packages.
5. `.github/dependabot.yml` excluded from updates the three `Microsoft.CodeAnalysis` packages, and
   only them; the file was removed on 2026-10-07 and added again on 2026-10-28 with the same exclusion, so that updates are
   proposed weekly. The one-SDK-floor exclusion of the local configuration of the rules check is removed.

## Evidence

Recorded on 2026-09-25 with the pin in place:

- green Release `--locked-mode` restore under `10.0.202`, `10.0.303` and `10.0.401`;
- under `10.0.202`, the oldest band available on the machine: compilation of the solution with no
  warning or error, 1571 green tests, publish then green browser probes of the
  WebAssembly (`eng/Test-WasmHost.ps1`), Interactive Auto (`eng/Test-AutoHost.ps1`) and Catalog
  (`eng/Test-CatalogHost.ps1`) hosts;
- a consuming repository through `ProjectReference` (a client application) compiles with no `CS9057` and no
  restore error coming from the library.

No `10.0.1xx` SDK is installed on the machine: the exact floor was not exercised locally.
CI derives it through `global-json-file` and is authoritative on it.

## Consequences

Positive:

- Every `10.0` workstation from the floor upwards builds the repository, with no override of the shared rules.
- The locked restore stays reproducible, whatever band is resolved.

Accepted:

- Raising the target runtime is a deliberate commit: raise `LyraImplicitSdkPackVersion` with the
  `Microsoft.AspNetCore.*` packages, then regenerate the locks with a Release restore. The alignment
  guard is the reminder.
- An SDK older than `10.0.12` compiles the WebAssembly hosts with `10.0.12` packs; proved
  under `10.0.202` by the browser probes above, to be checked again if a discrepancy appears.

## Note of 2026-11-11: floor raised to `11.0.100`

By decision of the user on 2026-11-11, the repository moves to .NET 11 (GA of 2026-11-10): `global.json`
now declares `version: 11.0.100` in `rollForward: latestFeature`, all projects target `net11.0`
(the MAUI host `net11.0-windows10.0.19041.0`) and `LyraImplicitSdkPackVersion` is `11.0.0`, aligned with the
`Microsoft.AspNetCore.*` packages. The mechanism described above is unchanged; only its values move.
The text of this ADR remains that of 2026-09-25 and describes the `10.0` band. The locks were regenerated and
the Release `--locked-mode` restore passes again under `11.0.100` (the only SDK 11 available on the machine:
the `11.0.2xx` bands and later are not yet exercised).

## Note of 2026-12-09: floor raised to `11.0.101`

The ASP.NET Core packages and `LyraImplicitSdkPackVersion` move to `11.0.1` (24 high vulnerabilities of
the `aspnet:11.0.0` image). The `Microsoft.NET.ILLink.Tasks` `11.0.1` pack runs on the `11.0.1` runtime:
under SDK `11.0.100`, which ships only the `11.0.0` runtime, every trimmed publish of the showcase
failed (`MSB6006`, code 150) in the Docker image. The floor of `global.json` and the default value of
`DOTNET_SDK_VERSION` in the Dockerfiles therefore move to `11.0.101`. Resulting rule: the pinning of the implicit
packs never exceeds the runtime of the floor SDK.
