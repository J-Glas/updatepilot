# Project status

**Private alpha — acceptance remains BLOCKED.**

UpdatePilot currently provides local inventory, advisory update checks, process-protection explanations, optional schedules, packaging, and a fail-closed manual-update path. The production reviewed-profile catalog is empty, so no live package is eligible for installation.

## Verified evidence
Issue #3 hardens WinGet detail parsing transactionally, adds provider trust classification and fixed-path Chocolatey/Scoop detection (`Providers.cs`), restricts `ALLUSERS=1` to machine `ArtCraft.WordCraft` MSI profiles, blocks OpenCode Desktop CLI guidance, and maps simulated regressions A–F in `docs/ADR/providers.md`. Windows `build.ps1 -Test` verification, WinGet COM, and SYSTEM inventory remain NOT VERIFIED.

### Issue #1 Windows build and automated tests

The following results were recorded on Windows before this documentation pass. They were not re-run on the Linux documentation host.

- At `fe476c2`, `powershell -NoProfile -File build.ps1 -Test` built all four binaries. `Tests.exe`, `SetupTest.exe`, and the off-screen WPF layout check passed. Manual-update tests used fake WinGet.
- At `60b15c5`, the same command built all four binaries. `Tests.exe` and `SetupTest.exe` passed, including restart-detection and simulated registry-read failure regressions. The off-screen WPF check confirmed that the banner names the restart signals.

These results do not verify live WinGet, real inventory and feeds, a real registry-read failure, interactive visuals, or installer execution.

## Release gates and blockers

- Publication still requires explicit owner GO. The corrected e-mail audit allows `jens@j-glas.dev` and GitHub noreply addresses, finds no occurrence of the owner-denied address, and requires no history rewrite.
- No independently reviewed production package profile ships.
- The setup is unsigned.
- Disposable-Windows-VM setup, removal, task identity, pause/resume, recovery, accessibility, and one authorized real update remain unverified.
- Live third-party updates, rollback/restore, signing, and commercial review remain unverified.

See [KNOWN_ISSUES.md](KNOWN_ISSUES.md), [ROADMAP.md](ROADMAP.md), and the [publication decision pack](docs/PUBLIC_READINESS.md).
