# Public-readiness and publication decision pack

**Current verdict: NO-GO pending final integration verification and native Windows/VM evidence.** The repository remains private. This document does not authorize publication, merging, releases, visibility changes, or history rewriting; explicit owner GO is required for each outward-facing action.

## 1. Documentation and hygiene

- README describes the private alpha, Windows prerequisites, build/test command, portable/setup paths, unsigned setup, empty reviewed-profile catalog, privacy/security links, and MIT license.
- Contributor guidance, Code of Conduct, issue forms, and PR template are present.
- Internal lifecycle and agent-operations files are removed from the proposed tree; contributor-useful architecture, testing, migration, decision, status, and requirements documents remain.
- `.gitattributes` normalizes text to LF; `.gitignore` covers build output, logs, environment files, and signing material; `.editorconfig` defines consistent text handling.
- The hygiene change does not itself modify app behavior. Security fixes from the audit are merged separately and preserve fail-closed behavior.

## 2. Corrected e-mail audit

The owner clarified the publication policy:

- **Allowed:** `jens@j-glas.dev` and GitHub noreply addresses.
- **Denied:** only the owner-designated `mailbox.org` address. Its exact value is intentionally not reproduced here.
- Only an exact denied-address match blocks publication; a broad "personal e-mail" heuristic is invalid.

PR #12 incorrectly classified an allowed GitHub noreply address as personal. PR #17's broader pre-rewrite e-mail blocker does not distinguish the owner's allowed addresses and is superseded by this policy. No history rewrite, force-push, branch rebuild, or sanitized snapshot is required for that finding. The final candidate still requires a full-history scan using the exact owner rule.

## 3. Cross-AI and pull-request impact

- PRs #7–#10, #12, and #13 do not need e-mail-driven rebases or recreation.
- Existing stacked branches can continue independently.
- PR #12 and PR #13 should be corrected or superseded so future audits do not reuse their stale findings.
- If the exact denied address is discovered later, remediate only refs that actually contain it.

## 4. Release gates and owner decisions

### Superseded historical PR-body verdicts

The historical `PUBLIC_RELEASE_VERDICT: GO` lines in the remote PR bodies for #18 and #19 are superseded by this final **NO-GO / BLOCKED** status. They are historical PR text, not current release authorization. Remote PR bodies are intentionally unchanged in this local remediation; correcting them remains an owner action. Every outward-facing publication, merge, release, or visibility change still requires separate explicit owner approval.

1. Full-history secret scan on all reachable refs and the exact integration candidate.
2. Complete local build/test/package verification and fresh-clone reproduction.
3. Native Windows or disposable-VM verification remains NOT VERIFIED: setup/removal, task identity, tray, accessibility, live WinGet and real approved updates.
4. GitHub-hosted Windows CI is externally blocked by billing/spending limits; skipped or never-started jobs are not PASS evidence.
5. Establish the private vulnerability-reporting route and verify repository settings.
6. Obtain explicit owner GO for visibility, merging, and releases separately.

## 5. Repository-size report

Measured on `main@9de2856` before integration:

- Git object database pack: approximately **178.26 KiB**; 372 packed objects.
- Tracked working tree: approximately **225,869 bytes**.
- Largest tracked file: `src/Desktop.cs`, **22,350 bytes**.
- Largest reachable historical blob: `src/Desktop.cs`, **29,335 bytes**.
- No large binary fixture, screenshot, or generated build output was tracked.
