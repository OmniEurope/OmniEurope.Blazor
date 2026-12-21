<!-- SPDX-License-Identifier: EUPL-1.2 -->
# Audit of the veil branch, 2026-10-30

Branch `work/veil-k3m9`, commit `80ddc8c8c98048949eabe4bd14e6c9bf6d321f7d`, compared with `76daf06203bc285a4431823360b113633abd3a18`. One commit of 30 October at 08:58:55 +01:00, 14 files, 148 lines added and 42 removed. This summary is intended for the public repository; the report with names and the raw logs stay in the local evidence of the session.

## Scope and result

Full diff and immediate callers reread along three strands: correctness/security/authenticity, architecture/performance/quality and tests/conventions/documentation. The `LyraPageVeil.Opacity` parameter is an integer, default 85 %, rounded to steps of 5 and bounded from 0 to 100. `Opacity="100"` restores the previous opaque backdrop. The demo presents the two existing scopes first and adds the slider.

Only the backdrop is mixed with transparent, the logo keeps its opacity. The 21 finished classes preserve the CSP without a style attribute; the notification to the container, the delay, the ARIA attributes and the existing assertions remain present. No new layer or dependency. The API baseline receives the parameter; the coverage baselines, thresholds and exceptions stay unchanged.

No additional functional defect retained within this scope; two low documentation gaps. This review closes none of the fifteen findings of the initial audit of 30 October and does not replace a new 360 audit.

## Findings

| Identifier | Severity | Source and evidence | Proposed fix |
|---|---|---|---|
| VEIL-DOC-001 | Low | `eng/scripts-probe/veil.mjs:108` announces "opaque" whereas the real probe checks and records `color(srgb 1 1 1 / 0.85)`. The assertions remain correct. | Describe the backdrop at 85 % and keep the record after a new run. |
| VEIL-DOC-002 | Low | `CHANGELOG.md:13` classifies the default that went from 100 to 85 under Added; `docs/versioning.md:6` requires Changed or Breaking changes. The `Opacity="100"` migration is indeed present. | Classify the change of default and its migration under Changed, without choosing a new version. |

These two findings are followed in lot 6 of [PLAN-009](../plans/archive/serie-2/PLAN-009-remediation-audit-360-2026-10-30.md). They were not fixed during the audit.

## Evidence on the branch commit

| Check run | Result |
|---|---|
| Locked restore and Release build of the solution | Successful, zero warnings and zero errors. |
| Release suite of the library with TRX and coverage | 10,905 passed, zero failed and zero skipped. |
| Coverage guard | Failure already present: six files, one line and twenty branches missing; A360-007 remains open. |
| CRAP guard | Accepted, 3,825 methods, 13 existing exceptions kept. |
| API and CSP guards | Accepted, respectively 4,490 signatures and 1,056 source files. |
| Local 1.10.0 nupkg and symbols | Guards accepted: 118 entries, 60 assets, 23 satellite cultures and neutral resources; five symbol entries. |
| Budgets | Accepted: assembly 2,546,176 bytes, nupkg 2,177,274 bytes, each under 3,145,728. |
| Fresh Release publish, veil part of Scripts, real Chromium under CSP | Successful in 27 seconds, zero console errors and zero CSP violations. |
| Analyzer tests through the local launcher | Ten analyzer tests passed, zero failed and zero skipped. |
| Launch of develop after the merge with the local launcher in silent mode | Debug build without warnings or errors, hosts ready; real Content click: backdrop at 85 %, then end of wait and buttons re-enabled, clean console. |

The Release probe measures the 85 %, 100 % and 50 % backdrops, both scopes, the centering of logos in markup, as a loaded image, animated or absent, the delay of about 100 ms and dark mode. The 50 ms wait has no visible image. The CSS opacity property stays at 1. The slider setting of this probe uses synthetic events; a separate check of the Debug build uses the real Home key, observes the value zero and the transparent backdrop after the Content click, then restores 85 with End and three left arrows.

Merge explicitly authorized after the audit and performed by `git merge --ff-only work/veil-k3m9`: develop moves from `76daf062` to `80ddc8c8`, with no new merge commit and no push. The resulting tree is compared with the audited commit, with no difference. The later fixes of PLAN-009 are recorded separately.

## Limits

The evidence is attached to the commit above and kept locally, with no personal paths in the public repository. bUnit tests do not prove pixels; fixtures do not prove a browser. No new external consumer of the nupkg, full interactive Hybrid/Auto/Server path, global dependency audit, SAST, pentest or accessibility certification is claimed. The failing coverage is not presented as successful. The generic check of the shared rules and the version alerts of the launcher remain signals to qualify, not new findings validated by mere counting.
