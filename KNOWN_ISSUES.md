## Activity and settings · #4

The app reports the last observed stage and actual elapsed time. WinGet does not expose a reliable remaining time or separate download progress through this integration. The queue activity log lasts until the window closes.

## LocalSend machine scope · #6

Machine LocalSend can request administrator approval through the installer. A running process or conflicting user registration blocks the update. Live installer behavior remains NOT VERIFIED.

## #4 · Validate private packaging and improve Windows controls

Private alpha remains BLOCKED. Hosted CI has no zero-cost authorization. Startup registration, task backup and restore, signing, VM installation, screen reader review and full DPI checks remain open.

## #3 · Reject ambiguous provider results and protect installation scope

WinGet COM and full SYSTEM inventory remain NOT VERIFIED. No WordCraft production profile or verified rollback exists. Manager detection does not prove ownership of other packages.

## #2 · Persist queue state and application policies

Automatic dispatch has simulated evidence only. No package has automatic approval. Scheduled scans record decisions only. Live dependency, idle and active-hours probes and notification actions remain open.

## #6 · Review manual LocalSend and OpenCode CLI updates

OpenCode Desktop can terminate processes. Teams Store identity and Chrome user versus machine registration need separate reviews. All three remain blocked. Manifest format changes block installation.

# Open limits

- WinGet must support English detailed output. Source failure gives an incomplete scan. Some registrations lack version, path or scope. A candidate is advisory. Local-only scans have no update data.
- The current user and machine registry do not provide full SYSTEM context. The app has no verified COM update provider, general vendor discovery or installed manager integrations beyond WinGet.
- The manual queue requires an independently reviewed profile and artifact verification. Issue #1 shipped no profiles. The Windows build, fake WinGet and unit tests, and off-screen WPF layout check passed at `fe476c2`. Real WinGet, live inventory and feeds, and visual/manual UI review remain unverified for issue #1.
- The owner reported a false restart warning that persisted after a restart and Windows Update. Pending file renames no longer block updates; CBS `RebootPending` and Windows Update `RebootRequired` still defer and are named in the UI. The Windows build, automated regressions (including simulated registry-read failures), and off-screen banner check passed at `60b15c5`. A real registry-read failure and interactive visuals remain unverified.
- Process and service inspection can be incomplete, and aliases and shared folders can affect results. The evidence can age between the last check and handoff. There is no rollback, Restart Manager inspection or live workload probe. WinGet download and install phases can be opaque after handoff; the queue does not invent percentages or interrupt the installer.
- Daily task writes need VM verification. The task skips a busy session and needs a stable path. Remove it before moving the executable. Session preferences reset at exit.
- Some provider fields use original English text. Full DPI, screen reader and keyboard coverage remain open. Tray actions and warning delivery still need interactive verification. A repair workflow remains open.
- The setup is unsigned. Keep the matching setup for removal. No VM installation or commercial review has passed.
