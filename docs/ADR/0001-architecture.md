# ADR 1 — Windows monitor

Accepted 2026-12-12 for the private preview.

The owner needs real inventory without interrupting work. The development machine has Roslyn, WPF and .NET Framework. It has no .NET SDK. Use the installed tools. Evaluate migration to .NET LTS when an SDK is available. WinUI and Avalonia introduce dependencies that this build cannot restore locally.

The provider review found that WinGet source names can change. Check the URL, source type and identifier. The safety review found that process visibility can be partial. Keep all decisions advisory. The packaging review selected a user directory and a matching payload check for removal. A hostile process with the same user rights can still race file checks.

A silent installer can close a process after inspection. This rules out a generic automatic installer. Require independent artifact verification, an exact safety profile and a second check before execution. Retain the monitor until isolated tests pass.
