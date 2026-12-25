# Migration plan

Open Schedules to read selected WAU settings and known task states. No task change occurs until a separate schedule choice. Treat missing data as unknown. Do not enable a second installer.

Before migration, verify replacement acceptance in isolation. Back up the WAU registry key, custom files and exact task XML and enabled states in protected local storage. Include the SafeUpdates script and task. Test restoration on a disposable copy. Obtain explicit maintainer approval for the exact changes.

During approved cutover, pause competing jobs and verify that no installer is active. Enable monitoring first. Compare results by package and scope. On failure, stop new scheduling and restore only the saved settings and task states. Keep previously disabled jobs disabled. The preview does not automate backup or restoration.
