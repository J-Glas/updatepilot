# Open limits

## Package profile review

LocalSend and OpenCode CLI remain blocked pending the findings in [issue #6 profile review](docs/PROFILE-REVIEW-ISSUE-6.md). OpenCode Desktop, Microsoft Teams, and Google Chrome also remain blocked. No production package profile is approved by that review.

- WinGet must support English detailed output. Source failure gives an incomplete scan. Some registrations lack version, path or scope. A candidate is advisory. Local-only scans have no update data.
- The current user and machine registry do not provide full SYSTEM context. The app has no verified COM update provider or general vendor discovery; fixed-path Chocolatey and Scoop detection is read-only and does not prove package ownership.
- The manual queue requires an independently reviewed profile and artifact verification. No such profile is shipped. The Windows build, fake WinGet and unit tests, and off-screen WPF layout check passed at `fe476c2`. Real WinGet, live inventory and feeds, and visual/manual UI review remain unverified for issue #1.
- A false restart warning was reported after a restart and Windows Update. Pending file renames no longer block updates; CBS `RebootPending` and Windows Update `RebootRequired` still defer and are named in the UI. The Windows build, automated regressions (including simulated registry-read failures), and off-screen banner check passed at `60b15c5`. A real registry-read failure and interactive visuals remain unverified.
- Persistent queue and policy evaluation (issue #2) are implemented in `PolicyQueue.cs` and covered by simulated unit tests (`QueueTests.cs`). There is no automatic installation dispatch: scheduled runs remain monitor-only, no package has automatic approval, and live dependency, idle, active-hours, and notification probes remain unimplemented. Windows `build.ps1 -Test` verification is NOT VERIFIED on Linux.
- Process and service inspection can be incomplete, and aliases and shared folders can affect results. The evidence can age between the last check and handoff. There is no rollback, Restart Manager inspection or live workload probe. WinGet download and install phases can be opaque after handoff; the queue does not invent percentages or interrupt the installer.
- Daily task writes need VM verification. The task skips a busy session and needs a stable path. Remove it before moving the executable. A previous side-by-side task is not migrated; remove it in the previous version before uninstalling that executable. Session preferences reset at exit.
- Some provider fields use original English text. Full DPI, screen reader and keyboard coverage remain open. Tray actions and warning delivery still need interactive verification. The persistent policy/queue file does not provide automatic installation dispatch or a repair workflow.
- The setup is unsigned. Keep the matching setup for removal. No VM installation or commercial review has passed.
- Settings are new and have no executed Windows CI evidence yet. Startup integration is explicitly unavailable; the optional daily task remains the only startup-like scheduling feature.
- Update-history export is redacted to outcomes only. Interactive screen-reader, high-contrast, DPI and keyboard review remains open.
- WAU/SafeUpdates handling is still read-only preview only. Automated config backup, reversible migration and restore are not implemented and require explicit owner approval plus a disposable Windows VM.
- The product rename does not automatically migrate previous data, settings, installations or tasks. Previous state remains untouched; settings import and optional verified history copy are documented in [docs/MIGRATION.md](docs/MIGRATION.md).
- GitHub Actions currently cannot start `windows-latest` because the account billing/spending check fails; skipped or unstarted runs are not verification.
