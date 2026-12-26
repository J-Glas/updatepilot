# Verification

Run `pwsh -NoProfile -File build.ps1 -Test`. This compiles with warnings as errors, opens an off-screen test window, tests provider records and safety scenarios, then installs and removes the embedded payload and shortcut in a unique temporary directory. Setup tests reject a changed file, duplicate install, locked file and conflicting shortcut. No real Start menu entry or task is created.

From a fresh Windows clone, the reproducible CI command is `pwsh -NoProfile -File build.ps1 -Test`. GitHub Actions runs the same command on `windows-latest` for pushes to `main` and pull requests targeting `main`, then builds the unsigned archive and dependency/license reports. The workflow uploads logs, test binaries and SHA-256 checksums; it does not use `pull_request_target` or grant write permissions. Linux can inspect the source and workflow but cannot execute this WPF/.NET Framework suite.

On the prepared CachyOS CI host, `./scripts/ci-local.sh` runs the same build/tests and packaging under Wine 10 with .NET Framework 4.8, then runs Gitleaks against the tree and full Git history, Actionlint and all SHA-256 checks. Evidence is written under `~/.local/share/updatenheimer-ci/evidence/`. This is local Windows-compatible execution, not a disposable Windows VM or interactive accessibility verification.

Run `out/preview3/Tests.exe --live` from the root to load the packaged WPF window, inspect local registrations, read scheduler state and query WinGet. This adds a local check to history. The harness reports only counts. The layout PNG uses fictional fixtures.

The renamed build emits `Updatenheimer.exe`, `UpdatenheimerSetup.exe` and `Updatenheimer-0.1.0-preview.3-win-x64.zip`. Build overrides use `UPDATENHEIMER_CSC`, `UPDATENHEIMER_WPF` and `UPDATENHEIMER_TEST_RUNNER`; local CI additionally uses `UPDATENHEIMER_CI_ROOT` and `UPDATENHEIMER_CI_EVIDENCE`. Previous product-prefixed variables are intentionally ignored.

After a rename, run `git diff --check`, parse changed JSON/YAML, verify relative links and referenced paths, and scan tracked and untracked non-ignored content and filenames for the retired product name. The only permitted occurrence is the single historical README line.

The settings tests cover strict settings parsing, redacted outcome export, scoped local-data deletion and off-screen settings accessibility names. They do not replace interactive Narrator, high-contrast, DPI, keyboard or live registry verification.

Before alpha, use a disposable Windows VM. Verify standard-user setup and removal, task identity, pause, recovery and no elevated execution. Check English and German at 100–200% scaling with Narrator and high contrast. Test a real approved update with post-install scope and version verification. Preserve process activity and files on all failures.
Use `out/preview3/Tests.exe --live --feeds` to include all three public metadata feeds. A feed error fails this check.
