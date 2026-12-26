# Unreleased

Rename the product to Updatenheimer across documentation, UI, assembly/executable/setup/archive names, local data and registry identities, scheduled-task identity, user agent and build environment variables. This is rename-only: update and fail-closed behavior are unchanged. Previous data, settings, side-by-side installations and tasks are left untouched; [docs/MIGRATION.md](docs/MIGRATION.md) documents manual cutover. Build environment variable changes are a documented breaking change with no legacy fallback.

Refresh public-facing documentation, contributor guidance, issue and PR templates, licensing notes, and repository hygiene. Remove stale internal lifecycle and agent-operations files. No app or safety behavior changes.

Correct the publication e-mail audit: `jens@j-glas.dev` and GitHub noreply addresses are allowed; only the owner-designated denied address blocks. The scan found no denied address and no history rewrite is required.

Add a read-only issue #6 profile review for LocalSend and OpenCode. The review keeps LocalSend, OpenCode CLI, OpenCode Desktop, Teams, and Chrome blocked pending the documented evidence and approvals. No app or safety behavior changes.
Harden WinGet detail parsing transactionally (4 MiB limit, control-character, duplicate-field and ambiguity rejection), add read-only local Chocolatey/Scoop manager detection and provider trust labels (`Providers.cs`), restrict `ALLUSERS=1` to machine `ArtCraft.WordCraft` MSI profiles, block OpenCode Desktop CLI guide output, and expand simulated regressions A–F (rebased from PR #9 onto `main`, decoupled from PR #7). Windows `build.ps1 -Test` execution, WinGet COM, and SYSTEM inventory remain unverified on this Linux environment.
Add a single-writer local policy and queue store (`PolicyQueue.cs`) and bilingual policy window (`PolicyWindow.cs`) with five operating modes, per-application rules, exclusive file locking, crash-recovery review state, exponential deferral backoff (5/10 min, review after 3 deferrals), and atomic temp-file saves with reparse-point checks (rebased from PR #8 onto `main`, decoupled from PR #7). The built-in reviewed profile catalog remains empty and fail-closed; scheduled runs remain monitor-only; Windows `build.ps1 -Test` execution remains unverified on this Linux environment.

Add a bilingual manual WinGet update queue with per-package confirmation, a fresh safety check, exact scoped handoff, post-install inventory verification, and local results. Fix case-insensitive Teams registration matching and avoid marking process inspection incomplete solely because an unrelated process has no path. The Windows build and automated tests passed with fake WinGet at `fe476c2`. The catalog ships no independently reviewed profiles: production updates remain blocked and live WinGet is unverified.

Fix a reported false restart deferral: pending file renames no longer block manual updates. The UI identifies the CBS or Windows Update signal that triggered a deferral and retains a confirmed signal if the other key is unreadable. The Windows build, automated regressions, and off-screen banner check passed at `60b15c5`; real registry-read failures and interactive visuals remain unverified.

Add persisted DE/EN settings for appearance, warnings and optional sources, strict settings import/export, local diagnostics, scoped local-data deletion, searchable manual-update history and redacted outcome export. Add accessible names to settings controls and regression tests. Windows execution and interactive accessibility remain unverified; startup integration and automated WAU/SafeUpdates migration remain open.

# 0.1.0-preview.3

Show the reason for a pending restart. Exclude registrations without an available version from the deferred count.

# 0.1.0-preview.2

Follow Windows app mode by default. Keep manual theme choices. Show manual update steps for Chrome, Teams and OpenCode Desktop.

# 0.1.0-preview.1

First private monitor build. Adds local discovery, advisory WinGet candidates, process protection explanations, English and German views, search, filters, sorting, check history, optional scan schedules and per-user setup. Third-party installation remains disabled.
The monitor also supports opt-in vendor metadata, a tray menu, timed pauses and a warning for incomplete background checks.
