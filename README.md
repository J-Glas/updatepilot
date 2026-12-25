# UpdatePilot

UpdatePilot is a Windows 11 x64 update monitor with a fail-closed manual-update path. It inventories local registrations, shows advisory WinGet candidates, explains protection decisions, and can hand off only an independently reviewed package profile to WinGet.

> **Private alpha — acceptance is blocked.** The reviewed-profile catalog is empty, so no production package is currently eligible for installation. The setup is unsigned. Build and mock-test evidence is not live runtime evidence. See [project status](PROJECT_STATUS.md) and [known issues](KNOWN_ISSUES.md).

## What it is — and is not

- **Monitor:** local inventory, advisory update checks, process-protection explanations, optional schedules, tray controls, and local check history.
- **Fail-closed manual updates:** a reviewed profile, exact package identity, fresh safety checks, scoped WinGet handoff, and post-install version verification. The shipped catalog is empty.
- **Not an automatic updater:** no third-party installer runs automatically or during setup.
- **Not production-ready:** live WinGet execution, disposable-VM setup/removal, real task changes, interactive accessibility, signing, and commercial review remain unverified.
- **Not a migration tool for existing update jobs:** schedule changes are opt-in and require separate verification.

## Windows prerequisites

- Windows 11 x64
- .NET Framework 4.8 with WPF
- Visual Studio 2022 Build Tools with MSBuild and Roslyn
- PowerShell 7 (`pwsh`)
- Git

The build uses the locally installed Roslyn compiler and .NET Framework reference assemblies; it does not restore NuGet packages.

## Build and test

From a fresh clone:

```powershell
git clone https://github.com/J-Glas/updatepilot.git
cd updatepilot
pwsh -NoProfile -File build.ps1 -Test
```

The command builds `UpdatePilot.exe`, `UpdatePilotSetup.exe`, `Tests.exe`, and `SetupTest.exe` under `out/preview3/`, runs the offline tests, and writes `SHA256SUMS.txt`.

The default suite uses fake WinGet and isolated temporary files. It does not query live WinGet, install third-party software, create a real Start menu entry, or change scheduled tasks. Optional live harnesses are documented in [TESTING.md](TESTING.md) and are not a substitute for disposable-VM verification.

## Run the portable build

Run as a standard user:

```powershell
.\out\preview3\UpdatePilot.exe
```

The portable copy needs no setup. Close any running preview before starting another version.

## Install and remove

For a Start menu shortcut, run:

```powershell
.\out\preview3\UpdatePilotSetup.exe
```

Keep the matching setup file. Before removal, remove the optional daily check from the app. Run the same setup again to remove the matching application. Setup rejects changed files and elevated sessions. The setup is unsigned and has not passed VM installation or commercial review.

## Basic use

1. Inspect local registrations and select a row to read its protection decision.
2. Select **Check updates** for an online WinGet check. A local scan clears update data.
3. Open **Updates** to review advisory candidates by name, ID, publisher, or source.
4. Use **Portable folder** to inspect top-level executables in one local directory for the current session.
5. Use **Schedules** to inspect existing tasks. Cancel to leave schedules unchanged. **Check every 6 h** applies only while the window remains open.
6. Use **History** to inspect, export, or delete local check counts.
7. **Settings** stores language, theme, warning and optional-source preferences. Import/export contains settings only. **Delete local data** removes check history, update outcomes and pause markers while keeping settings.

**More sources** optionally queries public GitHub releases for GitHub CLI and PowerShell and the Node.js version manifest. Results are same-major suggestions; existing WinGet candidates take priority. Review channel and architecture before any manual action.

For a candidate, open **How to update** and read the protection reason first. The external update is manual. Because no reviewed profiles ship, the in-app manual queue remains ineligible for production packages.

## Data, privacy, and security

UpdatePilot has no account or analytics. Registry, package, and process observations stay in memory; aggregate check history and manual-update results are stored locally under `%LOCALAPPDATA%\UpdatePilot\`. Online checks contact WinGet and, only when requested, fixed public metadata endpoints. See [PRIVACY.md](PRIVACY.md) for the complete data-flow summary.

Treat inventory and installer output as untrusted. Do not run elevated. A reviewed package still requires exact identity, scope, version, publisher, and artifact verification immediately before handoff. See [SECURITY.md](SECURITY.md) for the threat model.

## Project documentation

- [Contributing](CONTRIBUTING.md)
- [Architecture](ARCHITECTURE.md)
- [Testing](TESTING.md)
- [Known issues](KNOWN_ISSUES.md)
- [Roadmap](ROADMAP.md)
- [Decisions](DECISIONS.md)
- [Public-readiness and publication decision pack](docs/PUBLIC_READINESS.md)
- [Third-party notices](THIRD_PARTY_NOTICES.md)

## License

MIT — see [LICENSE](LICENSE).
Manual-update history is searchable. **Export outcomes only** writes state/detail/decision/verification fields without package IDs, versions, timestamps or local paths.
