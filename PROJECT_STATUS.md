# Monitor preview

Phase 1 with partial work on safety, scheduling and packaging. Private alpha acceptance remains BLOCKED.

Issue #1 implements a confirm-and-recheck manual queue, exact scoped WinGet handoff, post-install verification and local result history. No independently reviewed profiles are shipped, so all production packages remain ineligible for installation.

### Issue #1 Windows build and automated tests

At `fe476c2`, `powershell -NoProfile -File build.ps1 -Test` on Windows PowerShell 5.1 with Visual Studio Build Tools (MSBuild and Roslyn) built all four binaries. `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. The manual-update tests use fake WinGet. Real WinGet, live inventory and feeds, and visual/manual UI review are NOT VERIFIED for this change.

### Restart-signal fix Windows verification

At `60b15c5`, `powershell -NoProfile -File build.ps1 -Test` built all four binaries. `Tests.exe` and `SetupTest.exe` passed, including the restart-detection and simulated registry-read failure regressions. The off-screen WPF check passed and confirmed that the banner names the restart signals. Live WinGet, a real registry-read failure, and interactive visuals are NOT VERIFIED.

Historical monitor baseline: build and automated tests PASS. Live local window, online candidate detection and read-only migration preview PASS. The packaged window loaded 244 local records in 2.1 seconds in one warm test. The test process used 118 MiB. This is not a standalone memory benchmark.

Historical simulated installer outcomes and isolated file setup PASS. Live third-party updates, real task changes, VM integration, complete accessibility and commercial readiness remain NOT VERIFIED. No host migration occurred.
The optional GitHub and Node.js metadata checks passed live. Tray pause parsing passed offline tests. Interactive tray and task changes remain NOT VERIFIED.
Preview 2 adds automatic Windows theme selection and per-package instructions. Live installer execution stays disabled.
Preview 3 displays a pending Windows restart and counts deferred candidates only. A restart does not start an installation.

## Section 22 private-alpha checklist — 2026-12-25

Evidence labels are deliberate: **implemented** is not **tested**, and **tested** is not **live-verified**.

| Area | Implemented | Tested / evidence | Verified / open limit |
| --- | --- | --- | --- |
| CI and reproducible build | `windows-latest` workflow in PR #18; one-command build in `TESTING.md` | Local `git diff --check`, YAML parse and `actionlint 1.7.12` passed | **NOT VERIFIED:** GitHub blocked run [51817516416](https://github.com/J-Glas/updatepilot/actions/runs/51817516416) before any step because of account billing/spending limits |
| Overview, inventory, details, queue, history | Existing WPF sections plus settings, searchable update history and redacted outcome export in this branch | Existing off-screen suite plus new settings/parser/redaction/local-deletion tests | Interactive keyboard, Narrator, high contrast, 100–200% DPI and reduced motion **NOT VERIFIED** |
| Settings and privacy | DE/EN, System/Light/Dark, tray warnings, optional feeds, diagnostics, import/export/reset, local-data deletion; startup explicitly labeled unavailable | Strict settings round-trip/corrupt-input tests; off-screen settings accessibility-name test | Registry persistence and interactive behavior **NOT VERIFIED**; startup integration remains open |
| Tray and automation | Existing tray actions, pauses, six-hour checks and optional daily task | Existing fake/injected tests; no host task changes in this work | Interactive tray, task identity, pause/recovery and standard-user VM behavior **NOT VERIFIED** |
| Existing-updater handling | Read-only WAU/SafeUpdates task and settings preview | Existing preview code reviewed; no migration executed | Config backup, reversible migration and restore implementation **NOT IMPLEMENTED**; requires owner-approved design and disposable Windows VM |
| Packaging | Portable ZIP and per-user setup; dependency/license/SBOM/checksum reports added in PR #18 | Historical isolated `SetupTest` evidence; package checks added but not executed on this head | Unsigned status unchanged; VM install/removal, signing and commercial review **NOT VERIFIED** |
| Performance | Existing virtualized inventory; diagnostics show process memory | Historical synthetic WPF timings only | Standalone idle CPU/memory/startup and cached-inventory targets **NOT VERIFIED** |
| Privacy | Local-first storage, no account/telemetry, documented endpoints, settings-only import, scoped local-data deletion | New redaction and deletion-scope tests | Live network/endpoint review and interactive deletion **NOT VERIFIED** |

No host migration, task change, real installer, real update, merge, public change or release was performed. Private-alpha acceptance remains **BLOCKED** by the CI runner/billing blocker and the explicitly unverified VM, accessibility, migration and signing items above.
