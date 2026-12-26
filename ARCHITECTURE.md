# Components

Program coordinates one monitor per session. Desktop uses native WPF controls. Inventory reads both registry views for the machine and current user, MSI location metadata and WinRT packages. The portable adapter reads file metadata. The CLI fallback reads English detail records. A matching product code or package family and version can add a candidate to a registration. Distinct evidence can increase the row count.

Safety takes a fresh WMI snapshot of processes and services. It checks paths, aliases, parent IDs, conflicts and restart indicators. ManualUpdates matches an independently reviewed profile, previews one upgrade, and requires Review to authorize it again after consent and final inspection. WindowsManualWinGet only accepts arguments generated from a reviewed profile; a second local inventory verifies the target identity, scope and version. The production profile catalog is empty, so there is no live approval or positive artifact evidence.

Automation reads existing schedules. Its optional daily check runs at 10 AM local time from tomorrow when signed in. MonitorJob shares the same scan. Exit 0 means the check returned without provider warnings. Exit 1 indicates failure, 2 a busy monitor, 3 unsupported input, 4 a local pause marker and 5 a partial scan. No code indicates installation success.

History stores aggregate check counts and a separate local manual result log. Setup embeds one executable. Policy and queue state persist in a locked local JSON file with recovery and deferral handling. The queue does not automatically dispatch installations: scheduled runs remain monitor-only, and the production profile catalog stays empty.

Product identity uses `Updatenheimer` for the window title, tray, assembly metadata, executable, setup, archive, user agent, settings files, `%LOCALAPPDATA%\Updatenheimer`, `HKCU\Software\Updatenheimer`, `Local\Updatenheimer.Monitor.1` and `Updatenheimer-Check-<SID>`. The rename adds no data, registry, installation or task migration logic; the explicit manual cutover is documented in [docs/MIGRATION.md](docs/MIGRATION.md).
