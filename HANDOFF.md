## Activity and settings · #4

Use Settings for language and theme. Find scans, schedules and migration preview under More. Check the activity log during a manual update. Keep live verification separate.

## LocalSend machine scope · #6

LocalSend supports x64 user and machine registrations. Finish transfers and exit LocalSend from the tray before a fresh scan. Use a standard user session. Verify elevation and the final registration in a disposable VM before release.

## #4 · Validate private packaging and improve Windows controls

Issue #4 adds guarded Windows CI, archive checks, a dependency report, settings import and export, tray settings, local diagnostics, outcome export and a separate read-only migration preview. Review the four stacked drafts in order. Preserve existing schedules. Do not start migration or enable hosted jobs.

## #3 · Reject ambiguous provider results and protect installation scope

Issue #3 validates WinGet detail records before changing inventory. It classifies provider support and detects standard local Chocolatey and Scoop markers. Only machine WordCraft MSI profiles can request ALLUSERS. Check structured WinGet bindings and user versus SYSTEM registrations in a disposable Windows VM.

## #2 · Persist queue state and application policies

Issue #2 adds an exclusive queue lease, atomic job records, retry delays, pins, exclusions, policy controls and five mode decisions. Interrupted handoffs require review. Review queue recovery in a disposable Windows session. Never replay an interrupted handoff.

## #6 · Review manual LocalSend and OpenCode CLI updates

Issue #6 adds user x64 profiles for LocalSend.LocalSend and Anomaly.OpenCode. Each update requires confirmation. WinGet checks the hash. UpdatePilot checks the registration and target version again. Test both packages in a disposable Windows VM with approval. Keep the existing preview open if it is in use.

# Continuation

Read PROJECT_STATUS.md, KNOWN_ISSUES.md and ROADMAP.md. Issue #1 adds a manual WinGet queue and a fail-closed execution path. At the issue #1 baseline the profile catalog was empty; there is no eligible live package. Do not approve a profile based on WinGet inventory hints or fake test results.

Windows verification before the restart-signal fix, at `fe476c2`: `powershell -NoProfile -File build.ps1 -Test` passed on Windows PowerShell 5.1 with Visual Studio Build Tools (MSBuild and Roslyn). All four binaries built; `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. The earlier `7909350` run failed in `GuiAndScheduled` because its owner window had not been shown; `fe476c2` fixes only the test fixture.

The owner reported that the pending file-rename list was still non-empty after restarting and running Windows Update, leaving manual updates deferred. The fix excludes that list, preserves confirmed CBS or Windows Update signals when the other registry read fails, and names the signals in the UI. At `60b15c5`, the same Windows command built all four binaries; `Tests.exe` and `SetupTest.exe` passed, including the restart-detection and simulated registry-read failures. The off-screen WPF test confirmed the banner names the signals.

Re-run the suite without `--live` or `--feeds`: the manual engine uses injected fake WinGet and setup tests use isolated temporary files. Real WinGet, live inventory and feeds, real registry-read failures, and interactive visual review remain unverified for this change. No real updater, host migration or restart is authorized for issue #1. The historical preview provider baseline (dcca473) does not cover the manual engine.

Next, verify task changes in a disposable Windows VM. None was established during development. Do not repurpose active virtual machines. Check every item in the original owner brief before alpha. Keep WAU and SafeUpdates unchanged without explicit migration approval.
