# Project status

**Private alpha — acceptance remains BLOCKED.**

Updatenheimer currently provides local inventory, advisory update checks, process-protection explanations, optional schedules, packaging, and a fail-closed manual-update path. The production reviewed-profile catalog is empty, so no live package is eligible for installation.

## Verified evidence

Issue #26 renames the product to Updatenheimer without changing update or fail-closed behavior. The full local pipeline passed under the prepared Wine 10/.NET Framework 4.8 environment: `build.ps1 -Test`, application and setup tests, packaging, Gitleaks against the tree and full Git history, Actionlint, and all SHA-256 checks. The suite includes renamed identity assertions and a setup sentinel proving a side-by-side previous installation and shortcut remain untouched. Native Windows and disposable-VM migration/task verification remain **NOT VERIFIED**.

Issue #3 hardens WinGet detail parsing transactionally, adds provider trust classification and fixed-path Chocolatey/Scoop detection (`Providers.cs`), restricts `ALLUSERS=1` to machine `ArtCraft.WordCraft` MSI profiles, blocks OpenCode Desktop CLI guidance, and maps simulated regressions A–F in `docs/ADR/providers.md`. Windows `build.ps1 -Test` verification, WinGet COM, and SYSTEM inventory remain NOT VERIFIED.

Issue #2 adds persistent local queue and per-application policy state (`PolicyQueue.cs`, `PolicyWindow.cs`, `docs/ADR/safe-queue.md`) with single-writer file locking, crash-recovery review state, deferral backoff, and simulated automatic dispatch tests (`QueueTests.cs`). The built-in reviewed profile catalog remains empty, no package has automatic approval, scheduled tasks remain monitor-only, and Windows `build.ps1 -Test` execution remains NOT VERIFIED on this Linux environment.

### Issue #1 Windows build and automated tests

The following results were recorded on Windows before this documentation pass. They were not re-run on the Linux documentation host.

- At `fe476c2`, `powershell -NoProfile -File build.ps1 -Test` built all four binaries. `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. Manual-update tests used fake WinGet.
- At `60b15c5`, the same command built all four binaries. `Tests.exe` and `SetupTest.exe` passed, including restart-detection and simulated registry-read failure regressions. The off-screen WPF check confirmed that the banner names the restart signals.

These results do not verify live WinGet, real inventory and feeds, a real registry-read failure, interactive visuals, or installer execution.

## Release gates and blockers

- Publication still requires explicit owner GO. The corrected e-mail audit allows `jens@j-glas.dev` and GitHub noreply addresses, finds no occurrence of the owner-denied address, and requires no history rewrite.
- No independently reviewed production package profile ships.
- The setup is unsigned.
- Disposable-Windows-VM setup, removal, task identity, pause/resume, recovery, accessibility, and one authorized real update remain unverified.
- Live third-party updates, rollback/restore, signing, and commercial review remain unverified.

See [KNOWN_ISSUES.md](KNOWN_ISSUES.md), [ROADMAP.md](ROADMAP.md), and the [publication decision pack](docs/PUBLIC_READINESS.md).
Historical simulated installer outcomes and isolated file setup PASS. Live third-party updates, real task changes, VM integration, complete accessibility and commercial readiness remain NOT VERIFIED. No host migration occurred.
The optional GitHub and Node.js metadata checks passed live. Tray pause parsing passed offline tests. Interactive tray and task changes remain NOT VERIFIED.
Preview 2 adds automatic Windows theme selection and per-package instructions. Live installer execution stays disabled.
Preview 3 displays a pending Windows restart and counts deferred candidates only. A restart does not start an installation.

## Section 22 private-alpha checklist — 2026-12-25

Evidence labels are deliberate: **implemented** is not **tested**, and **tested** is not **live-verified**.

| Area | Implemented | Tested / evidence | Verified / open limit |
| --- | --- | --- | --- |
| CI and reproducible build | `windows-latest` workflow in PR #18; one-command build in `TESTING.md` | Local `git diff --check`, YAML parse and `actionlint 1.7.12` passed | **NOT VERIFIED:** GitHub blocked run [51817516416](https://github.com/J-Glas/updatenheimer/actions/runs/51817516416) before any step because of account billing/spending limits |
| Overview, inventory, details, queue, history | Existing WPF sections plus settings, searchable update history and redacted outcome export in this branch | Existing off-screen suite plus new settings/parser/redaction/local-deletion tests | Interactive keyboard, Narrator, high contrast, 100–200% DPI and reduced motion **NOT VERIFIED** |
| Settings and privacy | DE/EN, System/Light/Dark, tray warnings, optional feeds, diagnostics, import/export/reset, local-data deletion; startup explicitly labeled unavailable | Strict settings round-trip/corrupt-input tests; off-screen settings accessibility-name test | Registry persistence and interactive behavior **NOT VERIFIED**; startup integration remains open |
| Tray and automation | Existing tray actions, pauses, six-hour checks and optional daily task | Existing fake/injected tests; no host task changes in this work | Interactive tray, task identity, pause/recovery and standard-user VM behavior **NOT VERIFIED** |
| Existing-updater handling | Read-only WAU/SafeUpdates task and settings preview | Existing preview code reviewed; no migration executed | Config backup, reversible migration and restore implementation **NOT IMPLEMENTED**; requires owner-approved design and disposable Windows VM |
| Packaging | Portable ZIP and per-user setup; dependency/license/SBOM/checksum reports added in PR #18 | Historical isolated `SetupTest` evidence; package checks added but not executed on this head | Unsigned status unchanged; VM install/removal, signing and commercial review **NOT VERIFIED** |
| Performance | Existing virtualized inventory; diagnostics show process memory | Historical synthetic WPF timings only | Standalone idle CPU/memory/startup and cached-inventory targets **NOT VERIFIED** |
| Privacy | Local-first storage, no account/telemetry, documented endpoints, settings-only import, scoped local-data deletion | New redaction and deletion-scope tests | Live network/endpoint review and interactive deletion **NOT VERIFIED** |

No host migration, task change, real installer, real update, merge, public change or release was performed. Private-alpha acceptance remains **BLOCKED** by the CI runner/billing blocker and the explicitly unverified VM, accessibility, migration and signing items above.
