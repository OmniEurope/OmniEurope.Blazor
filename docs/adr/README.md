<!-- SPDX-License-Identifier: EUPL-1.2 -->
# Architecture Decision Records

This directory records the durable architecture decisions of the repository, those that have alternatives
and long-term consequences. A decision already recorded in a canonical document (`docs/`,
`CHANGELOG.md`) does not need a duplicate ADR. An exception to a shared rule is
valid only if an ADR of this repository carries it.

## Naming

- Mandatory format: `ADR-NNN-titre-court.md`.
- `NNN` is dense, on three digits, assigned in the order of the index below.
- Each ADR carries a status (`Proposed`, `Accepted`, `Superseded by ADR-NNN`), a date, the context,
  the decision and its consequences.

## Index

| ADR | Title | Status |
|---|---|---|
| [ADR-001](ADR-001-global-json-rollforward-latestpatch.md) | `global.json` keeps `rollForward: latestPatch` (override of the shared one-SDK-floor rule) | Superseded by ADR-002 |
| [ADR-002](ADR-002-sdk-floor-latestfeature-pinned-implicit-packs.md) | SDK floor `10.0.100` in `latestFeature`, implicit SDK packages pinned (floor raised to `11.0.100` on 2026-11-11, then to `11.0.101` on 2026-12-09) | Accepted |

Next free number: `ADR-003`.
