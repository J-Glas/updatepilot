## Activity and settings · #4

Simplified the main toolbar and settings. Added scan and queue timers, step labels, processed item counts and an activity log. App open identifies a process found during the last scan.

## LocalSend machine scope · #6

Added confirmed LocalSend machine updates. Check the installer hash for the selected scope. Show tray instructions when LocalSend is running. OpenCode CLI remains user only.

## #4 · Validate private packaging and improve Windows controls

Issue #4 adds guarded Windows CI, archive checks, a dependency report, settings import and export, tray settings, local diagnostics, outcome export and a separate read-only migration preview. Private alpha remains BLOCKED. Hosted CI has no zero-cost authorization. Startup registration, task backup and restore, signing, VM installation, screen reader review and full DPI checks remain open.

## #3 · Reject ambiguous provider results and protect installation scope

Issue #3 validates WinGet detail records before changing inventory. It classifies provider support and detects standard local Chocolatey and Scoop markers. Only machine WordCraft MSI profiles can request ALLUSERS. WinGet COM and full SYSTEM inventory remain NOT VERIFIED. No WordCraft production profile or verified rollback exists. Manager detection does not prove ownership of other packages.

## #2 · Persist queue state and application policies

Issue #2 adds an exclusive queue lease, atomic job records, retry delays, pins, exclusions, policy controls and five mode decisions. Interrupted handoffs require review. Automatic dispatch has simulated evidence only. No package has automatic approval. Scheduled scans record decisions only. Live dependency, idle and active-hours probes and notification actions remain open.

## #6 · Review manual LocalSend and OpenCode CLI updates

Issue #6 adds user x64 profiles for LocalSend.LocalSend and Anomaly.OpenCode. Each update requires confirmation. WinGet checks the hash. UpdatePilot checks the registration and target version again. OpenCode Desktop can terminate processes. Teams Store identity and Chrome user versus machine registration need separate reviews. All three remain blocked. Manifest format changes block installation.

# Unreleased

Add a bilingual manual WinGet update queue with per-package confirmation, a fresh safety check, exact scoped handoff, post-install inventory verification, and local results. Fix case-insensitive Teams registration matching and avoid marking process inspection incomplete solely because an unrelated process has no path. The Windows build and automated tests passed with fake WinGet at `fe476c2`. The catalog ships no independently reviewed profiles: production updates remain blocked and live WinGet is unverified.

Fix the owner-reported false restart deferral: pending file renames no longer block manual updates. The UI identifies the CBS or Windows Update signal that triggered a deferral and retains a confirmed signal if the other key is unreadable. The Windows build, automated regressions, and off-screen banner check passed at `60b15c5`; real registry-read failures and interactive visuals remain unverified.

# 0.1.0-preview.3

Show the reason for a pending restart. Exclude registrations without an available version from the deferred count.

# 0.1.0-preview.2

Follow Windows app mode by default. Keep manual theme choices. Show manual update steps for Chrome, Teams and OpenCode Desktop.

# 0.1.0-preview.1

First private monitor build. Adds local discovery, advisory WinGet candidates, process protection explanations, English and German views, search, filters, sorting, check history, optional scan schedules and per-user setup. Third-party installation remains disabled.
The monitor also supports opt-in vendor metadata, a tray menu, timed pauses and a warning for incomplete background checks.
