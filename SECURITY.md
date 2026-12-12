# Threat model

Treat registrations, process paths, update metadata and installer output as untrusted. A malicious entry can mislead a reviewer. The monitor renders text and has no installer command input. It queries the Store-signed App Installer package and checks the WinGet source identity before a fixed read command. Local source changes between checks remain possible.

The daily task uses the signed-in user and a fixed argument. A different process under the same account could replace a writable binary or race a task check. Use a protected local profile. No privileged service exists. Do not run elevated.

An installer can close a process after inspection. Require a reviewed package, version, technology, scope, verified publisher and digest. Repeat checks at execution. Keep execution disabled until isolated tests pass. Report defects privately to the owner. Exclude machine records.
