# Verification

Run `pwsh -NoProfile -File build.ps1 -Test`. This compiles with warnings as errors, opens an off-screen test window, tests provider records and safety scenarios, then installs and removes the embedded payload and shortcut in a unique temporary directory. Setup tests reject a changed file, duplicate install, locked file and conflicting shortcut. No real Start menu entry or task is created.

Run `out/preview3/Tests.exe --live` from the root to load the packaged WPF window, inspect local registrations, read scheduler state and query WinGet. This adds a local check to history. The harness reports only counts. The layout PNG uses fictional fixtures.

The settings tests cover strict settings parsing, redacted outcome export, scoped local-data deletion and off-screen settings accessibility names. They do not replace interactive Narrator, high-contrast, DPI, keyboard or live registry verification.

Before alpha, use a disposable Windows VM. Verify standard-user setup and removal, task identity, pause, recovery and no elevated execution. Check English and German at 100–200% scaling with Narrator and high contrast. Test a real approved update with post-install scope and version verification. Preserve process activity and files on all failures.
Use `out/preview3/Tests.exe --live --feeds` to include all three public metadata feeds. A feed error fails this check.
