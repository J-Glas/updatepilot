# Monitor preview

Phase 1 with partial work on safety, scheduling and packaging. Private alpha acceptance remains BLOCKED.

Issue #1 implements a confirm-and-recheck manual queue, exact scoped WinGet handoff, post-install verification and local result history. No independently reviewed profiles are shipped, so all production packages remain ineligible for installation.

Issue #2 adds persistent local queue and per-application policy state (`PolicyQueue.cs`, `PolicyWindow.cs`, `docs/ADR/safe-queue.md`) with single-writer file locking, crash-recovery review state, deferral backoff, and simulated automatic dispatch tests (`QueueTests.cs`). The built-in reviewed profile catalog remains empty, no package has automatic approval, scheduled tasks remain monitor-only, and Windows `build.ps1 -Test` execution remains NOT VERIFIED on this Linux environment.

### Issue #1 Windows build and automated tests

At `fe476c2`, `powershell -NoProfile -File build.ps1 -Test` on Windows PowerShell 5.1 with Visual Studio Build Tools (MSBuild and Roslyn) built all four binaries. `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. The manual-update tests use fake WinGet. Real WinGet, live inventory and feeds, and visual/manual UI review are NOT VERIFIED for this change.

### Restart-signal fix Windows verification

At `60b15c5`, `powershell -NoProfile -File build.ps1 -Test` built all four binaries. `Tests.exe` and `SetupTest.exe` passed, including the restart-detection and simulated registry-read failure regressions. The off-screen WPF check passed and confirmed that the banner names the restart signals. Live WinGet, a real registry-read failure, and interactive visuals are NOT VERIFIED.

Historical monitor baseline: build and automated tests PASS. Live local window, online candidate detection and read-only migration preview PASS. The packaged window loaded 244 local records in 2.1 seconds in one warm test. The test process used 118 MiB. This is not a standalone memory benchmark.

Historical simulated installer outcomes and isolated file setup PASS. Live third-party updates, real task changes, VM integration, complete accessibility and commercial readiness remain NOT VERIFIED. No host migration occurred.
The optional GitHub and Node.js metadata checks passed live. Tray pause parsing passed offline tests. Interactive tray and task changes remain NOT VERIFIED.
Preview 2 adds automatic Windows theme selection and per-package instructions. Live installer execution stays disabled.
Preview 3 displays a pending Windows restart and counts deferred candidates only. A restart does not start an installation.
