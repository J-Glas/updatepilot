# Local data

Registry, package and process observations remain in memory. WinGet can contact `https://cdn.winget.microsoft.com/cache` and Microsoft infrastructure according to App Installer configuration. Online checks run on explicit user action, on the optional in-window 6-hour timer (while the window stays open and automation is not paused), or via the optional daily scheduled task. Windows can maintain separate provider logs. Updatenheimer has no analytics, telemetry or account.

Checks store UTC time, registration count, candidate count, completion state and local or online mode in `%LOCALAPPDATA%\Updatenheimer\checks.tsv`. The app clears the file on the next write after 64 KiB. History supports manual deletion and text export. Exported files remain under user control. Removal preserves history. The optional task contains the executable path and user SID.

Manual update results use `%LOCALAPPDATA%\Updatenheimer\updates.tsv` for UTC time, validated package ID, old, requested and observed versions, outcome, detail, decision, exit code, duration, verification state and an optional reboot-signal flag when deferred for a pending restart. Like `checks.tsv`, the file clears on the next write after 64 KiB. No process names, paths or raw installer output are stored by Updatenheimer. The manual update history can be cleared separately and has a redacted outcome export; that export is not a complete migration backup. WinGet and third-party installers may maintain their own logs.

More sources uses fixed public HTTPS requests (TLS 1.2, no redirects, no cookies, no credentials) to `https://api.github.com/repos/cli/cli/releases/latest`, `https://api.github.com/repos/PowerShell/PowerShell/releases/latest` and `https://nodejs.org/dist/index.json`. Each request discloses a network address and the fixed product user agent (`Updatenheimer/0.1`). It contains no local application identifiers. Scheduled checks and the 6-hour timer exclude these feeds.

The tray writes a UTC pause deadline to `%LOCALAPPDATA%\Updatenheimer\paused`. Resume deletes the marker. Expired deadlines have no effect.

The theme preference is stored in `HKCU\Software\Updatenheimer` as `Theme`. The System option reads the Windows app theme (`AppsUseLightTheme`). No Windows appearance setting is changed.

The rename does not automatically migrate previous local data or registry settings. Previous files and values remain untouched, while Updatenheimer uses the new paths above. [docs/MIGRATION.md](docs/MIGRATION.md) documents settings import and an optional verified history copy. The optional task is named `Updatenheimer-Check-<SID>` and contains the current executable path and user SID; a previous task is not adopted or deleted automatically.
