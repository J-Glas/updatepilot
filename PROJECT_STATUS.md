## Activity and settings · #4

Windows simulated tests passed for live queue timing, phase order, settings selections, German and English compact layouts, and both themes. A delayed fake WinGet operation exercised the clock without installing anything.

## LocalSend machine scope · #6

Machine LocalSend 1.19.0 to 1.19.1 passed fake WinGet tests. The public manifest matched simulated show output. An altered machine hash failed the check. Live installation and elevation remain NOT VERIFIED.

## #4 · Validate private packaging and improve Windows controls

Issue #4 adds guarded Windows CI, archive checks, a dependency report, settings import and export, tray settings, local diagnostics, outcome export and a separate read-only migration preview.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. Private alpha remains BLOCKED. Hosted CI has no zero-cost authorization. Startup registration, task backup and restore, signing, VM installation, screen reader review and full DPI checks remain open.

## #3 · Reject ambiguous provider results and protect installation scope

Issue #3 validates WinGet detail records before changing inventory. It classifies provider support and detects standard local Chocolatey and Scoop markers. Only machine WordCraft MSI profiles can request ALLUSERS.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. WinGet COM and full SYSTEM inventory remain NOT VERIFIED. No WordCraft production profile or verified rollback exists. Manager detection does not prove ownership of other packages.

## #2 · Persist queue state and application policies

Issue #2 adds an exclusive queue lease, atomic job records, retry delays, pins, exclusions, policy controls and five mode decisions. Interrupted handoffs require review.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. Automatic dispatch has simulated evidence only. No package has automatic approval. Scheduled scans record decisions only. Live dependency, idle and active-hours probes and notification actions remain open.

## #6 · Review manual LocalSend and OpenCode CLI updates

Issue #6 adds user x64 profiles for LocalSend.LocalSend and Anomaly.OpenCode. Each update requires confirmation. WinGet checks the hash. UpdatePilot checks the registration and target version again.

Windows build and simulated tests PASS with isolated output. Live updates NOT VERIFIED. OpenCode Desktop can terminate processes. Teams Store identity and Chrome user versus machine registration need separate reviews. All three remain blocked. Manifest format changes block installation.

### Section 22 evidence by area

The local specification refers to the owner brief. This table covers the available issue criteria. Full acceptance remains open.

| Area | Implementation | Automated test | Live evidence |
| --- | --- | --- | --- |
| Local inventory and providers | Registry, MSIX, Store, portable and CLI fallback | PASS synthetic scope and identity tests | NOT VERIFIED for this stack |
| Manual updates | Two user profiles with confirmation | PASS fake WinGet and target checks | NOT VERIFIED |
| Automatic modes | Policy decisions and local queue | PASS synthetic dispatch and interruption | BLOCKED pending unattended review |
| Interface | German and English, filters, history, tray and settings | PASS off-screen layout at 660 × 520 and preference validation | NOT VERIFIED for interactive use |
| Scheduling and migration | Read-only preview and separate monitor scheduler | PASS preview value filtering and simulated scheduler | BLOCKED for migration |
| Packaging | Unsigned archive, setup, SBOM, checksums | PASS isolated setup and archive comparisons | NOT VERIFIED in VM |
| Privacy | Local records, redacted outcome export | PASS redaction tests | NOT VERIFIED for external traffic |
| Performance | Local diagnostics | One synthetic test measured 69 ms for a warm WPF window and 33 ms to display 500 cached rows. Test process used 93 MiB. | NOT VERIFIED for standalone startup or idle CPU |
| CI | Private workflow with a cost guard | PASS local equivalent | BLOCKED for hosted execution |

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
