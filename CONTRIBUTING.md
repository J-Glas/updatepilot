# Contributing

Thanks for contributing to Updatenheimer. Please read [README.md](README.md), [ARCHITECTURE.md](ARCHITECTURE.md), [KNOWN_ISSUES.md](KNOWN_ISSUES.md), and this guide before opening a pull request. Participation is covered by the [Code of Conduct](CODE_OF_CONDUCT.md).

## Development setup

Use Windows 11 x64 with:

- .NET Framework 4.8 and WPF
- Visual Studio 2022 Build Tools with MSBuild and Roslyn
- PowerShell 7 (`pwsh`)
- Git

No NuGet restore is required for the current preview build.

## Build and test

```powershell
pwsh -NoProfile -File build.ps1 -Test
```

The default suite is offline and uses fake WinGet plus isolated temporary files. It builds all four binaries and runs the application and setup tests. It does not install third-party software or change real scheduled tasks.

Build overrides use `UPDATENHEIMER_CSC`, `UPDATENHEIMER_WPF` and `UPDATENHEIMER_TEST_RUNNER`. The local CI script also uses `UPDATENHEIMER_CI_ROOT` and `UPDATENHEIMER_CI_EVIDENCE`. Previous product-prefixed variable names are not supported.

Before proposing an installer, scheduler, package-profile, or safety change, add disposable-Windows-VM evidence. A build is not a runtime check, and a mock is not a live integration. Record exactly what was executed, on which revision, and what remains unverified; see [TESTING.md](TESTING.md).

## Fixtures and privacy

Use invented application records only. Never commit real inventories, local logs, machine paths, credentials, signing material, or personal data. Keep exported fixtures minimal and fictional.

## Safety-change policy

Updatenheimer is fail-closed. Do not weaken these rules:

- No automatic third-party installation.
- No package execution without an independently reviewed profile and artifact verification.
- Keep ambiguous package identities, scopes, versions, and installer variants blocked.
- Repeat safety and identity checks immediately before handoff.
- Do not run elevated or change host update policy.
- Use fake WinGet for development unless a disposable Windows VM and explicit authorization permit a live check.

Changes to app or safety behavior require a focused test, a clear risk note, and reviewer approval. Documentation-only changes must not alter runtime behavior.

## Pull requests

1. Branch from current `main`; use a descriptive branch name.
2. Keep the change focused and preserve unrelated work.
3. Run `pwsh -NoProfile -File build.ps1 -Test` on Windows and report the exact result.
4. Run `git diff --check` and verify documentation links and referenced paths.
5. In the PR body, summarize the change, evidence, limitations, and any blockers. Reference the issue with `Refs #N`; do not auto-close issues unless the issue explicitly requests it.
6. Do not rewrite shared history, force-push, merge, publish a release, or change repository visibility without explicit maintainer authorization.

## Security reports

Do not open a public issue containing a vulnerability, credential, real machine record, or exploit detail. Follow [SECURITY.md](SECURITY.md) and report privately to the maintainer.

## License

By contributing, you agree that your contributions are licensed under the repository's [MIT License](LICENSE).
