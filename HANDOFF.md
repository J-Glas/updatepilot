# Continuation

Read PROJECT_STATUS.md, KNOWN_ISSUES.md and ROADMAP.md. Issue #1 adds a manual WinGet queue and a fail-closed execution path. The built-in reviewed profile catalog is empty; there is no eligible live package. Do not approve a profile based on WinGet inventory hints or fake test results.

For this change, run `pwsh -NoProfile -File build.ps1 -Test` on Windows with Visual Studio MSBuild/Roslyn and .NET Framework WPF available. Run the test harness without `--live` or `--feeds`: the manual engine uses an injected fake WinGet; setup tests use isolated temporary files. No real updater, host migration or restart is authorized for issue #1. The historical preview provider baseline (dcca473) was checked on Windows 11; that evidence does not cover the manual engine.

Next, verify task changes in a disposable Windows VM. None was established during development. Do not repurpose active virtual machines. Check every item in the original owner brief before alpha. Keep WAU and SafeUpdates unchanged without explicit migration approval.
