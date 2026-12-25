## #3 · Reject ambiguous provider results and protect installation scope

Issue #3 validates WinGet detail records before changing inventory. It classifies provider support and detects standard local Chocolatey and Scoop markers. Only machine WordCraft MSI profiles can request ALLUSERS.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. WinGet COM and full SYSTEM inventory remain NOT VERIFIED. No WordCraft production profile or verified rollback exists. Manager detection does not prove ownership of other packages.

## #2 · Persist queue state and application policies

Issue #2 adds an exclusive queue lease, atomic job records, retry delays, pins, exclusions, policy controls and five mode decisions. Interrupted handoffs require review.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. Automatic dispatch has simulated evidence only. No package has automatic approval. Scheduled scans record decisions only. Live dependency, idle and active-hours probes and notification actions remain open.

## #6 · Review manual LocalSend and OpenCode CLI updates

Issue #6 adds user x64 profiles for LocalSend.LocalSend and Anomaly.OpenCode. Each update requires confirmation. WinGet checks the hash. UpdatePilot checks the registration and target version again.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. OpenCode Desktop can terminate processes. Teams Store identity and Chrome user versus machine registration need separate reviews. All three remain blocked. Manifest format changes block installation.

# Monitor preview

Phase 1 with partial work on safety, scheduling and packaging. Private alpha acceptance remains BLOCKED.

Issue #1 implements a confirm-and-recheck manual queue, exact scoped WinGet handoff, post-install verification and local result history. At the issue #1 baseline no independently reviewed profiles were shipped, so all production packages remain ineligible for installation.

### Issue #1 Windows build and automated tests

At `fe476c2`, `powershell -NoProfile -File build.ps1 -Test` on Windows PowerShell 5.1 with Visual Studio Build Tools (MSBuild and Roslyn) built all four binaries. `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. The manual-update tests use fake WinGet. Real WinGet, live inventory and feeds, and visual/manual UI review are NOT VERIFIED for this change.

### Restart-signal fix Windows verification

At `60b15c5`, `powershell -NoProfile -File build.ps1 -Test` built all four binaries. `Tests.exe` and `SetupTest.exe` passed, including the restart-detection and simulated registry-read failure regressions. The off-screen WPF check passed and confirmed that the banner names the restart signals. Live WinGet, a real registry-read failure, and interactive visuals are NOT VERIFIED.

Historical monitor baseline: build and automated tests PASS. Live local window, online candidate detection and read-only migration preview PASS. The packaged window loaded 244 local records in 2.1 seconds in one warm test. The test process used 118 MiB. This is not a standalone memory benchmark.

Historical simulated installer outcomes and isolated file setup PASS. Live third-party updates, real task changes, VM integration, complete accessibility and commercial readiness remain NOT VERIFIED. No host migration occurred.
The optional GitHub and Node.js metadata checks passed live. Tray pause parsing passed offline tests. Interactive tray and task changes remain NOT VERIFIED.
Preview 2 adds automatic Windows theme selection and per-package instructions. Live installer execution stays disabled.
Preview 3 displays a pending Windows restart and counts deferred candidates only. A restart does not start an installation.
