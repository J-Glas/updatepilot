# UpdatePilot

Windows 11 x64 update monitor, preview 0.1.0-preview.3. Licensed under the MIT License (see `LICENSE`).

Run `pwsh -NoProfile -File build.ps1 -Test` from the repository root. Use Visual Studio Build Tools with Roslyn, .NET Framework 4.8 and PowerShell 7. Start `out/preview3/UpdatePilot.exe` as a standard user. The portable copy needs no setup.

For a Start menu entry, run `out/preview3/UpdatePilotSetup.exe`. Keep that setup file. Remove the optional daily check before removal. Run the same setup again to remove the matching application. Setup rejects changed files and elevated sessions.

1. Inspect local registrations. Select a row to read the protection decision.
2. Select **Check updates** for an online WinGet check. A local scan clears update data.
3. Select **Updates** to see candidates. Search by name, ID, publisher or source. Select a column heading to sort.
4. Use **Portable folder** to inspect top-level executables in one local directory for this session.
5. **Schedules** displays existing tasks and selected WAU settings. Cancel to leave all schedules unchanged. **Check every 6 h** applies only while the window stays open.
6. **History** shows check counts. Export or delete them there.
7. **Settings** stores language, theme, warning and optional-source preferences. Import/export contains settings only. **Delete local data** removes check history, update outcomes and pause markers while keeping settings.

No third-party installer runs. No task is created during setup. Read [limitations](KNOWN_ISSUES.md) before use.

Select **More sources** for an optional WinGet scan plus public GitHub releases for GitHub CLI and PowerShell and the Node.js version manifest. Results are same-major suggestions. Existing WinGet candidates take priority. Review channel and architecture before any manual action.

Select **Hide to tray** to keep the monitor open. Right-click the tray icon for checks, deferred records, pauses or exit. Pauses cover both automatic schedules. Manual checks remain available. Resume from the tray. A hidden monitor can show one warning for consecutive incomplete scans. Close the app for the separate daily task to run.

Select **Theme → System** to follow the Windows app mode. Light and Dark override it. Windows high contrast takes priority.

Select **Check updates → Updates**. Select a row and then **How to update**. Read the protection reason first. Resolve pending restarts when work permits. The external update is manual. Check again afterwards. Close a running preview before opening another version.

Manual-update history is searchable. **Export outcomes only** writes state/detail/decision/verification fields without package IDs, versions, timestamps or local paths.
