# Public-readiness checklist

Status: **PRIVATE — BLOCKED for public release** until owner review and explicit GO (see Issue #14 security & privacy audit).

Before flipping visibility:

- [x] Full-history secret scan across all `refs/heads/*` commits and blobs — PASS, no secrets, keys, tokens, private IPs or local user paths found.
- [ ] Purge or isolate pre-rewrite PR ref `refs/pull/5/head` — **BLOCKED**: `refs/heads/*` (30 commits) now uses `@users.noreply.github.com`, but GitHub's immutable `refs/pull/5/head` still exposes 8 pre-rewrite commits with a non-noreply domain e-mail in author and committer metadata. Owner decision required (GitHub Support purge, fresh public repository from rewritten `main`, or explicit acceptance).
- [x] Review all issues, pull requests and comments — scanned via GitHub GraphQL; no secrets, e-mail addresses, local paths or private IPs in issue/PR text or comments. Flipping visibility still exposes all issues and PRs publicly.
- [x] Review internal process files (`.agents/`, `AGENTS.md`, `HANDOFF.md`, `PROJECT_STATUS.md`, `docs/`) — no secrets found; owner decision whether to keep or strip internal governance references (`~/.agents/...`) before publishing.
- [x] Check `SECURITY.md` / `PRIVACY.md` / `CONTRIBUTING.md` for accuracy and private contact addresses — PASS.
- [x] Re-verify `LICENSE` and `THIRD_PARTY_NOTICES.md` — PASS, accurate (MIT, zero NuGet/third-party binaries bundled).
- [ ] Enable GitHub secret scanning and push protection if/when published.
