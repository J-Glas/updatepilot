# Continuation

Branch main. Verified provider baseline dcca473. Read PROJECT_STATUS.md, KNOWN_ISSUES.md and ROADMAP.md. The monitor is operational. Live installation stays disabled.

Run `pwsh -NoProfile -File build.ps1 -Test`. Use `out/preview2/Tests.exe --live --feeds` for the live provider and shipped-window checks. Both passed on Windows 11. Use `pwsh -File package.ps1` for the local archive.

Next, verify task changes in a disposable Windows VM. None was established during development. Do not repurpose active virtual machines. Check every item in the original owner brief before alpha. Keep WAU and SafeUpdates unchanged without explicit migration approval.
