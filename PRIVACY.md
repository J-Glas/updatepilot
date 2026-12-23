# Local data

Registry, package and process observations remain in memory. WinGet can contact https://cdn.winget.microsoft.com/cache and Microsoft infrastructure according to App Installer configuration. Online checks are explicit or scheduled. Windows can maintain separate provider logs. UpdatePilot has no analytics or account.

Checks store UTC time, registration count, candidate count, completion state and local or online mode in `%LOCALAPPDATA%\UpdatePilot\checks.tsv`. The app clears the file on the next write after 64 KiB. History supports manual deletion and text export. Exported files remain under user control. Removal preserves history. The optional task contains the executable path and user identity.

Manual update results use `%LOCALAPPDATA%\UpdatePilot\updates.tsv` for package ID, old, requested and observed versions, outcome, exit code and duration. No process names, paths or raw installer output are stored by UpdatePilot. The manual update history can be cleared separately. Export outcomes only omits identifiers, times and versions. WinGet and third-party installers may maintain their own logs.

More sources uses fixed public requests to https://api.github.com/repos/cli/cli/releases/latest, https://api.github.com/repos/PowerShell/PowerShell/releases/latest and https://nodejs.org/dist/index.json. Each request discloses a network address and a product user agent. It contains no local application identifiers. Scheduled checks exclude these feeds.
The tray writes a UTC pause deadline to `%LOCALAPPDATA%\UpdatePilot\paused`. Resume deletes the marker. Expired deadlines have no effect.
The theme preference is stored in HKCU\Software\UpdatePilot as Theme. The System option reads the Windows app theme. No Windows appearance setting is changed.

Manual profile checks send the public package ID and target version to raw.githubusercontent.com for the official WinGet manifest. The service can see the network address. No inventory file is sent.

The local queue keeps reviewed package identifiers, targets, policy choices, retry times and job states in queue.json. The lock prevents a second writer. Do not remove the queue during an installation. Resolve interrupted installations before deleting the queue and its lock with UpdatePilot closed. Deletion also removes exclusions. Settings stores language, warning and optional feed choices in the same user key as the theme. Reset restores preferences only. Exported preferences exclude queue records and update permissions.
