# Threat model

Treat registrations, process paths, update metadata and installer output as untrusted. A malicious entry can mislead a reviewer. UpdatePilot queries the Store-signed App Installer package (`Microsoft.DesktopAppInstaller_8wekyb3d8bbwe`) and validates the default `winget` source identity before fixed read or upgrade commands. Local source changes between inspection and execution (same-user TOCTOU) remain possible.

The daily task uses the signed-in user (`RunLevel=0`, `LogonType=3`) and a fixed `--scheduled` argument, which only scans and never installs. A different process under the same account could replace a writable binary in `%LOCALAPPDATA%\Programs\UpdatePilot` or race a task check. Use a protected local profile. No privileged service exists. Do not run UpdatePilot or its setup elevated.

An installer can close a process after inspection. Manual execution requires an independently reviewed profile matching exact package ID, target version, technology, scope, publisher and SHA-256 digest, with safety rechecks immediately before handoff. The shipped reviewed-profile catalog is empty, so production execution stays fail-closed until reviewed profiles pass isolated Windows verification.

Binaries and `UpdatePilotSetup.exe` are unsigned. Verify SHA-256 digests against `SHA256SUMS.txt` before running a build. Report security defects privately through GitHub private vulnerability reporting (or a private channel with the repository owner) without including personal machine inventories or logs.
