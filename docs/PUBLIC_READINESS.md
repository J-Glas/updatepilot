# Public-readiness checklist

Status: authorized for publishing by owner order ORD-20261221-101 (2026-12-21). This repository is now public.

Before and after publishing:

- [x] Full-history secret scan on a local clone (regex scan over `git log -p --all` + all blobs; no gitleaks/trufflehog available) — PASS, no secrets found.
- [x] Review all issues, pull requests and comments: flipping visibility exposes them all. Owner authorized visibility flip on 2026-12-21.
- [x] Remove or redact internal process files from the export: `.agents/` content reviewed — no secrets found; `AGENTS.md`, `HANDOFF.md`, `PROJECT_STATUS.md`, `docs/AI-COUNCIL-METHOD.md`, `DISCOVERY-QUESTIONNAIRE.md` reviewed — no secrets found; kept for public transparency.
- [x] Check `SECURITY.md` / `PRIVACY.md` / `CONTRIBUTING.md` for private contact addresses — PASS, no private contact addresses.
- [x] Check commit author e-mail addresses that would become public — 8 commits by `jens@users.noreply.github.com` in history (business contact per owner); remaining commits use `J-Glas@users.noreply.github.com`.
- [x] Re-verify `THIRD_PARTY_NOTICES.md` before distributing builds — PASS, accurate.
- [x] Enable GitHub secret scanning and push protection after publishing.
