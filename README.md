# UpdatePilot

Private Windows 11 x64 monitor preview 0.1.0-preview.3. All rights reserved.

Run `pwsh -NoProfile -File build.ps1 -Test` from the repository root. Use Visual Studio Build Tools with Roslyn, .NET Framework 4.8 and PowerShell 7. Start `out/preview3/UpdatePilot.exe` as a standard user. The portable copy needs no setup.

For a Start menu entry, run `out/preview3/UpdatePilotSetup.exe`. Keep that setup file. Remove the optional daily check before removal. Run the same setup again to remove the matching application. Setup rejects changed files and elevated sessions.

1. Inspect local registrations. Select a row to read the protection decision.
2. Select **Check updates** for an online WinGet check. A local scan clears update data.
3. Select **Updates** to see candidates. Search by name, ID, publisher or source. Select a column heading to sort.
4. Use **More → Portable folder** to inspect top-level executables in one local directory for this session.
5. **More → Schedules** displays existing tasks and selected WAU settings. Cancel to leave all schedules unchanged. **More → Check every 6 h while open** applies only while the window stays open.
6. **History** shows check counts. Export or delete them there.

Scans never install software. Update now can start a confirmed x64 update for LocalSend (user or machine) or OpenCode CLI (user only) after all safety checks pass. No task is created during setup. Read [limitations](KNOWN_ISSUES.md) before use.

Select **More → More sources** for an optional WinGet scan plus public GitHub releases for GitHub CLI and PowerShell and the Node.js version manifest. Results are same-major suggestions. Existing WinGet candidates take priority. Review channel and architecture before any manual action.

Select **More → Hide to tray** to keep the monitor open. Right-click the tray icon for checks, deferred records, pauses or exit. Pauses cover both automatic schedules. Manual checks remain available. Resume from the tray. A hidden monitor can show one warning for consecutive incomplete scans. Close the app for the separate daily task to run.

Select **Settings → Theme → System** to follow the Windows app mode. Light and Dark override it. Windows high contrast takes priority.

Select **Check updates → Updates**. Select a row and then **How to update**. Read the protection reason first. Resolve pending restarts when work permits. Use **Queue** to inspect policy and interrupted jobs. Automatic installation is unavailable. Check again afterwards. Close a running preview before opening another version.

## Activity

**App open** means the last scan found a matching process. Finish work and exit the app normally. Check for updates again.

During a scan, the header shows the current step, total elapsed time and time in the step. The manual queue also shows the current package and an activity log. The progress bar counts processed items, including blocked items. Check the verified count for the result. Elapsed time includes confirmation waits. WinGet can combine download and installation. There is no reliable estimate for the remaining time.

## Private validation

Use Settings to save the language, theme, tray warnings and optional feed permission. Import accepts only the settings format. Use **More → Migration preview** for a read-only check. No restore or migration runs.

Run `pwsh -NoProfile -File package.ps1` for the unsigned portable archive, setup, checksums, dependency report and CycloneDX inventory. Set `$env:UPDATEPILOT_ISOLATED_BUILD='1'` to use out/validation while the preview is open. The package script checks archived files against the build. Archive timestamps can vary.

The private workflow skips hosted jobs unless UPDATEPILOT_NO_COST_CI equals approved. Leave it unset without verified zero-cost execution and artifact storage. No deployment step exists.
