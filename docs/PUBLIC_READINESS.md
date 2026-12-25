# Public-readiness and publication decision pack

**Current verdict: GO for documentation and hygiene.** The repository remains private. This verdict does not authorize publication, merging, releases, visibility changes, or history rewriting; explicit owner GO is still required for each outward-facing action.

## 1. Documentation and hygiene status

Documentation and repository hygiene are ready for review:

- README describes the private alpha, Windows prerequisites, exact build/test command, portable and setup paths, unsigned setup, empty reviewed-profile catalog, privacy/security links, and MIT license.
- Contributor guidance, Code of Conduct, issue forms, and PR template are present.
- Internal lifecycle and agent-operations files have been removed from the proposed tree; contributor-useful architecture, testing, migration, decision, status, and requirements documents remain.
- `.gitattributes` normalizes text to LF; `.gitignore` covers build output, logs, local environment files, and signing material; `.editorconfig` defines consistent text handling.
- No app code, tests, workflows, `SECURITY.md`, or `PRIVACY.md` content is changed by the hygiene branch.

## 2. Corrected e-mail audit

The owner clarified the publication policy:

- **Allowed:** `jens@j-glas.dev` and GitHub noreply addresses, including `jens@users.noreply.github.com` and `177459291+J-Glas@users.noreply.github.com`.
- **Denied:** the owner-designated `mailbox.org` address. Its exact value is intentionally not reproduced in this document.
- **Rule:** only an exact match to the denied address blocks publication. Do not use a broad "personal e-mail" heuristic that blocks allowed business addresses, GitHub noreply addresses, or unrelated AI branches.

PR #12 incorrectly classified `jens@users.noreply.github.com` as a personal business contact. That address is a GitHub noreply address and is allowed.

A read-only scan of all local Git objects on 2026-12-25 found:

- **0** occurrences of the denied address.
- **0** occurrences of `jens@j-glas.dev`; its presence would be allowed.
- **19** occurrences of `jens@users.noreply.github.com` across commit and blob objects, including eight commit objects.

The e-mail finding in PR #12 is therefore **cleared as a false positive**. No history rewrite, force-push, branch rebuild, or sanitized snapshot is required for this finding.

## 3. Cross-AI and pull-request impact

This correction does **not** block or invalidate other AI branches:

- PRs #7–#10, #12, and #13 do not need e-mail-driven rebases or recreation.
- Existing stacked branches can continue independently.
- PR #12 should be corrected or superseded so future audits do not reuse the false-positive list.
- If the exact denied address is discovered later, remediate only the refs that actually contain it. Do not automatically rewrite or block unrelated branches.

No new cross-AI dependency, required rebase, or repository-wide history gate is introduced by this document.

## 4. Publication sequence

1. Keep the repository private; do not merge or release anything without explicit authorization.
2. Correct or supersede PR #12's e-mail finding with the owner-approved allow/deny rule.
3. Rerun the exact denied-address scan together with the full security audit on the exact publication candidate.
4. Resolve any separate security finding on its own evidence.
5. Obtain the owner's explicit GO for visibility. Publication, merging, and releases remain separate authorized actions.

## 5. Repository-size report

Measured on `main@9de2856` before this branch:

- Git object database pack: approximately **178.26 KiB**; 372 packed objects.
- Working-tree tracked files: approximately **225,869 bytes**.
- Largest current tracked file: `src/Desktop.cs`, **22,350 bytes**.
- Largest reachable historical blob: `src/Desktop.cs`, **29,335 bytes**.
- No large binary fixture, screenshot, or generated build output is tracked.

## 6. Flags for the security/documentation owners

- `SECURITY.md` and `PRIVACY.md` were not modified, per scope. `SECURITY.md` asks for private reports but does not name a concrete private channel.
- GitHub private vulnerability reporting was not enabled at the time of this check (API returned 404). Establish a private contact route before public release.
- Verify the security contact link in `.github/ISSUE_TEMPLATE/config.yml` after repository settings are finalized.
- PR #12's e-mail finding must be corrected; its other audit statements were not independently revalidated by this hygiene pass.
- This document is not a security clearance and does not replace the final publication audit.
