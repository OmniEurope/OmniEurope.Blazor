<!-- SPDX-License-Identifier: EUPL-1.2 -->
# ADR-001: `global.json` keeps `rollForward: latestPatch`

## Status

Superseded by [ADR-002](ADR-002-sdk-floor-latestfeature-pinned-implicit-packs.md) on 2026-09-25: its exit condition is met, the implicit SDK packages are pinned in `Directory.Build.targets`.

## Date

2026-09-20

## Shared rule overridden

Shared rules, the rule **"One SDK floor, derived everywhere,
guarded not enforced"**, detection recipe, point 8: *a repository guard that imposes an
exact pin, `rollForward: feature` or `rollForward: latestPatch`, without a repository ADR that says
why, is a finding*. The form the rule expects is
`"rollForward": "latestFeature"` on a single floor.

Override mechanism: shared rules, `docs/adr/ADR-003-override-by-adr.md` (every shared rule can be
overridden, and only by an ADR of the repository).

## Context

The repository's `global.json` declares `version: 10.0.401`, `rollForward: latestPatch`,
`allowPrerelease: false`. Four mechanisms of the repository impose this form, and not `latestFeature`:

- `tests/LyraEuropa.Blazor.Tests/ConventionGuardTests.cs`,
  `GlobalJson_PinsTheFeatureBandWithoutAWorkloadVersion`: `Assert.Equal("latestPatch", sdk.rollForward)`
  and absence of `workloadVersion`;
- `eng/Test-SdkBand.ps1`: fails if the resolved SDK leaves the feature band of the floor
  (`10.0.4xx`); called by both jobs of `.github/workflows/ci.yml`;
- `eng/dependency-policy.json`, `toolchain` block: `sdk: 10.0.401`, `rollForward: latestPatch`;
- `eng/Test-DependencyPolicy.ps1`: fails when `global.json` and this policy diverge.

The technical reason is documented in `docs/dependencies.md` and `docs/reproducibility.md`, and
recorded in the log of [PLAN-004](../plans/archive/serie-1/PLAN-004-execution-log.md) (lot 3): the
WebAssembly hosts of the repository (the showcase and the samples) receive from the SDK implicit packages at the
version of its runtime (`Microsoft.NET.ILLink.Tasks`, `Microsoft.NET.Sdk.WebAssembly.Pack`,
`Microsoft.AspNetCore.App.Internal.Assets`). Their `packages.lock.json` restore in
`--locked-mode` only with the band that produced them: under `10.0.202` or `10.0.303`, the locked
restore fails with **NU1004**. `latestFeature` would therefore let an up-to-date machine resolve
another band and break the locked restore, or would require regenerating the lock
files at each new band.

The published library and its analyzers, the only parts a consumer loads, do not depend on the
band: `Microsoft.CodeAnalysis.CSharp` targets the compiler of the first .NET 10 SDK (`5.0.0`, SDK
`10.0.100`), which is guarded by `ConventionGuardTests.Analyzers_ReferenceTheCompilerOfTheFirstDotNet10Sdk`.
The constraint applies only to building the full solution in this repository.

## Decision

`global.json` keeps `rollForward: latestPatch` and the four guards stay in place, unchanged.
The deviation from the one-SDK-floor rule is carried by this ADR.

The rest of that rule continues to apply without adjustment: a single floor in
`global.json`, a CI that derives it through `global-json-file` with no literal version, implicit SDK packages
pinned explicitly, a non-blocking guard that reports a newer version.

## Consequences

Accepted:

- A workstation that has only `10.0.2xx` or `10.0.3xx` does not build this repository; it must
  install a `10.0.4xx` SDK. The message is explicit (`eng/Test-SdkBand.ps1`).
- Moving to the next band is a deliberate commit: change `global.json` and
  `eng/dependency-policy.json`, regenerate the lock files with a Release restore,
  realign `Microsoft.CodeAnalysis` if the compiler moved.

Positive:

- The locked restore is reproducible: no silent NU1004 and no differing resolution
  between two machines.
- A single source of truth for the SDK band, checked mechanically in both CI jobs.

## Exit condition

This ADR lapses the day the WebAssembly hosts no longer have an implicit package tied to the SDK runtime,
or if the repository stops restoring in `--locked-mode`. `global.json` then goes back to `latestFeature`
and the four guards are rewritten on that form.

## Mechanical enforcement

The corresponding exclusion is declared in the local configuration of the rules check
(one-SDK-floor rule, path `global.json`), with this ADR as the reason.

## Note of 2026-11-11

This ADR is already superseded by ADR-002. The SDK floor moved to `11.0.100` by decision of
the user on 2026-11-11 (see the note of ADR-002); the `10.0.x` values above describe the state of
2026-09 and are not updated.
