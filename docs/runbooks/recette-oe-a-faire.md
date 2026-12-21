<!-- SPDX-License-Identifier: EUPL-1.2 -->
# Acceptance review of LyraEuropa.Blazor, items to do

> Status: opened on 2026-10-09, R1-24 archived on 2026-11-12; new pass on 2026-11-12, numbering restarted at 1 after the archive; R1-1 to R1-4 of this pass done, proved and archived on 2026-11-12 in `recette-oe-fait.md`. New series of feedback on 2026-11-12, numbered from 1 (R1-1 to R1-7), done, proved and archived on 2026-11-12. No open item. Next number: **R1-1** (numbering restarted at 1 after the archive).

## State

The repository is the package itself: each item is of package (OE) origin. The requests come from the
owner or from the acceptance review of a client application, whose number is recalled in the origin.
Direct handling requested by the owner on 2026-10-09.

History of the previous pass (former R1-1 to R1-29, cleanup of 2026-10-29 and lots of 2026-10-29): see `recette-oe-fait.md` and the Git history of this file.

### Lots of 2026-11-12 (R1-1 to R1-3)

Branch `develop`, four agents at most in parallel.

| Lot | Lines | Model | Wave | State |
| --- | --- | --- | --- | --- |
| A, Backdrop setting | R1-2 (backdrop model, defaults per theme, persistence, Backdrop and Animation rows, Givre and Trou noir reworked) | opus medium | 1 | Done, proved (8430a58e) |
| B, compact window | R1-1 | sonnet high | 2 | Done, proved (da0b14e0, 5cbe4cec) |
| C1, backdrops Ardoise to Octet | R1-3 (Ardoise, Galet, Halo, Néon, Papier, Rétro, Octet) | sonnet high | 2 | Done, proved (5006db7a, 39f89d03) |
| C2, backdrops Nénuphar to Épure | R1-3 (Nénuphar, Velours, Relief, Aplat, Épure) | sonnet high | 2 | Done, proved (6ca60e28) |

### Lots of 2026-11-12, feedback on the window (second series R1-1 to R1-7)

Branch `develop`, two agents in parallel, each in its own worktree.

| Lot | Lines | Model | Wave | State |
| --- | --- | --- | --- | --- |
| D, appearance window of the package | R1-1, R1-3, R1-4, R1-5, R1-6, R1-7 | sonnet high | 1 | Done, proved (ac6f5d72, 697073b0) |
| E, main window of the showcase | R1-2 | sonnet medium | 1 | Done, proved (64d29d6f) |

## Legend

- Type: Bug, Ugly, Error, Other.
- State: Open, Open decided, Question, Done (proved), Dismissed, Waiting.

## Items

| No. | Page / component | Type | Finding | Origin | Justification | State |
| --- | --- | --- | --- | --- | --- | --- |

## Closing criterion

The acceptance review closes when each line is done and proved by an observation (measurement, screenshot,
test that failed before), archived in `recette-oe-fait.md`, and the build, the test suite
and the architecture guards really pass.
