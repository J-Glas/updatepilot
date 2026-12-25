# Agent guidance

This file contains repository-specific guidance for human and AI contributors.

## Read first

- [README.md](README.md) — product scope and current alpha limits
- [CONTRIBUTING.md](CONTRIBUTING.md) — development and PR rules
- [ARCHITECTURE.md](ARCHITECTURE.md) — component and safety boundaries
- [KNOWN_ISSUES.md](KNOWN_ISSUES.md) — verified limits
- [PROJECT_STATUS.md](PROJECT_STATUS.md) — evidence and release blockers
- [docs/SPEC.json](docs/SPEC.json) — requirements catalog
- [docs/ADR/](docs/ADR/) — accepted architecture decisions

## Non-negotiables

- Nothing becomes public, merged, or released without explicit maintainer authorization.
- Do not rewrite shared history or force-push.
- Do not change app or safety behavior unless the task explicitly authorizes it.
- A build is not runtime evidence; a mock is not a live integration; a local commit is not a deployment.
- Use fake WinGet during development. Live installation requires a disposable Windows VM and authorization.
- Keep ambiguous package identities, scopes, versions, and installer variants blocked.
- Use fictional fixtures only; never commit real machine records, credentials, private paths, or personal data.
- A blocked task blocks only itself and its dependents; continue unrelated work and document the blocker.

## Verification

Run `pwsh -NoProfile -File build.ps1 -Test` on Windows. For documentation-only changes, also run `git diff --check`, parse changed JSON, and verify relative links and referenced paths. Report skipped Windows checks explicitly.
