# Threat model

Treat registrations, process paths, update metadata and installer output as untrusted. A malicious entry can mislead a reviewer. Updatenheimer queries the Store-signed App Installer package (`Microsoft.DesktopAppInstaller_8wekyb3d8bbwe`) and validates the default `winget` source identity before fixed read or upgrade commands. Local source changes between inspection and execution (same-user TOCTOU) remain possible.

The daily task `Updatenheimer-Check-<SID>` uses the signed-in user (`RunLevel=0`, `LogonType=3`) and a fixed `--scheduled` argument, which only scans and never installs. A different process under the same account could replace a writable binary in `%LOCALAPPDATA%\Programs\Updatenheimer` or race a task check. Use a protected local profile. No privileged service exists. Do not run Updatenheimer or its setup elevated.

The setup manages only the new per-user installation path and shortcut. A previous side-by-side installation and task are not migrated or removed automatically. Remove the previous task in the previous version before uninstalling or moving its executable; see [docs/MIGRATION.md](docs/MIGRATION.md).

An installer can close a process after inspection. Manual execution requires an independently reviewed profile matching exact package ID, target version, technology, scope, publisher and SHA-256 digest, with safety rechecks immediately before handoff. The shipped reviewed-profile catalog is empty, so production execution stays fail-closed until reviewed profiles pass isolated Windows verification.

Binaries and `UpdatenheimerSetup.exe` are unsigned. Verify SHA-256 digests against `SHA256SUMS.txt` before running a build. Report security defects privately through GitHub private vulnerability reporting (or a private channel with the repository owner) without including personal machine inventories or logs.
