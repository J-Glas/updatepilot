# Unreleased

Harden WinGet detail parsing transactionally (4 MiB limit, control-character, duplicate-field and ambiguity rejection), add read-only local Chocolatey/Scoop manager detection and provider trust labels (`Providers.cs`), restrict `ALLUSERS=1` to machine `ArtCraft.WordCraft` MSI profiles, block OpenCode Desktop CLI guide output, and expand simulated regressions A–F (rebased from PR #9 onto `main`, decoupled from PR #7). Windows `build.ps1 -Test` execution, WinGet COM, and SYSTEM inventory remain unverified on this Linux environment.

Add a bilingual manual WinGet update queue with per-package confirmation, a fresh safety check, exact scoped handoff, post-install inventory verification, and local results. Fix case-insensitive Teams registration matching and avoid marking process inspection incomplete solely because an unrelated process has no path. The Windows build and automated tests passed with fake WinGet at `fe476c2`. The catalog ships no independently reviewed profiles: production updates remain blocked and live WinGet is unverified.

Fix the owner-reported false restart deferral: pending file renames no longer block manual updates. The UI identifies the CBS or Windows Update signal that triggered a deferral and retains a confirmed signal if the other key is unreadable. The Windows build, automated regressions, and off-screen banner check passed at `60b15c5`; real registry-read failures and interactive visuals remain unverified.

# 0.1.0-preview.3

Show the reason for a pending restart. Exclude registrations without an available version from the deferred count.

# 0.1.0-preview.2

Follow Windows app mode by default. Keep manual theme choices. Show manual update steps for Chrome, Teams and OpenCode Desktop.

# 0.1.0-preview.1

First private monitor build. Adds local discovery, advisory WinGet candidates, process protection explanations, English and German views, search, filters, sorting, check history, optional scan schedules and per-user setup. Third-party installation remains disabled.
The monitor also supports opt-in vendor metadata, a tray menu, timed pauses and a warning for incomplete background checks.
