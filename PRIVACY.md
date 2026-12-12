# Local data

Registry, package and process observations remain in memory. WinGet can contact https://cdn.winget.microsoft.com/cache and Microsoft infrastructure according to App Installer configuration. Online checks are explicit or scheduled. Windows can maintain separate provider logs. UpdatePilot has no analytics or account.

Checks store UTC time, registration count, candidate count, completion state and local or online mode in `%LOCALAPPDATA%\UpdatePilot\checks.tsv`. The app clears the file on the next write after 64 KiB. History supports manual deletion and text export. Exported files remain under user control. Removal preserves history. The optional task contains the executable path and user identity.
