# Public-readiness and publication decision pack

**Current verdict: NO-GO.** The repository remains private. This document prepares an owner decision; it does not authorize publication, merging, releases, visibility changes, or history rewriting.

## 1. Documentation and hygiene status

Documentation and repository hygiene are ready for review:

- README describes the private alpha, Windows prerequisites, exact build/test command, portable and setup paths, unsigned setup, empty reviewed-profile catalog, privacy/security links, and MIT license.
- Contributor guidance, Code of Conduct, issue forms, and PR template are present.
- Internal lifecycle and agent-operations files have been removed from the proposed tree; contributor-useful architecture, testing, migration, decision, status, and requirements documents remain.
- `.gitattributes` normalizes text to LF; `.gitignore` covers build output, logs, local environment files, and signing material; `.editorconfig` defines consistent text handling.
- No app code, tests, workflows, `SECURITY.md`, or `PRIVACY.md` content is changed by the hygiene branch.

This is a documentation verdict only. It does not clear the history blocker below.

## 2. Publication audit blocker

PR #12 reported a **BLOCKED** publication audit:

- Personal author e-mail data was present in eight commits on `main` and inherited by descendant branches.
- PR #12 listed affected SHAs `1e658ba`, `60b15c5`, `a2e7401`, `0359c1e`, `fe476c2`, `7909350`, `3bdc5ab`, and `13b9b2a` against its audited tip `ce96f3c`.
- PR #12 reported no secrets, tokens, credentials, private paths, or IP addresses in the scanned files, blobs, or diffs.
- This hygiene pass did not rerun or replace the full security audit.

The current `main` tip used for this branch is `9de2856`. A read-only author scan at that tip finds eight affected commits with current SHAs `228cb37`, `cae9111`, `44da4db`, `930700b`, `f4c958c`, `08ed40c`, `bdb32cc`, and `c0d09bf`. The SHA difference shows why any remediation must rescan all refs rather than reuse PR #12's stale list.

The personal address is intentionally not reproduced in this document.

## 3. Affected pull requests and branches

All of the following are open and contain affected ancestors:

| PR | Head branch | Base | State | Consequence of history rewrite |
| --- | --- | --- | --- | --- |
| #7 | `codex/manual-profiles` | `main` | Draft | Rebase or recreate on rewritten base; old review/comment links may no longer resolve to the same commits. |
| #8 | `codex/safe-queue` | `codex/manual-profiles` | Draft | Rebase after #7; the stacked relationship must be rebuilt. |
| #9 | `codex/providers` | `codex/safe-queue` | Draft | Rebase after #8; the stacked relationship must be rebuilt. |
| #10 | `codex/private-alpha` | `codex/providers` | Draft | Rebase after #9; the stacked relationship must be rebuilt. |
| #12 | `agent/1271` | `main` | Open, audit BLOCKED | Recreate or update after the audit is rerun; do not treat the old audit as clearance. |
| #13 | `agent/1351` | `main` | Open | Recreate or update because its base history changes. |

Remote branches requiring coordinated treatment include `main`, `agent/1271`, `agent/1351`, `cleanup/public-readiness-mit`, `codex/manual-profiles`, `codex/safe-queue`, `codex/providers`, `codex/private-alpha`, and `devin/1797099872-winget-execution-engine`.

## 4. Owner options

### Option A — rewrite the private repository in place

Use `git filter-repo --mailmap` (or an equivalent reviewed rewrite) to replace the personal author address with the maintainer-approved GitHub noreply address, then force-push every affected ref with `--force-with-lease`.

**Consequences**

- Every affected commit and descendant SHA changes.
- PRs #7–#10 must be rebased or recreated in stack order.
- PRs #12 and #13 must be updated or recreated against the rewritten base.
- Reviews, comments, links, local clones, and any external references to old SHAs may become stale.
- Old objects can remain accessible through direct SHA URLs until GitHub garbage-collects them; a rewrite is not a guarantee of immediate erasure.
- All branches and tags must be inventoried before any force-push.
- This option requires explicit owner authorization and a coordinated maintenance window.

### Option B — create a fresh public repository from a sanitized snapshot

Keep the private repository and its history unchanged. Create a new repository from a sanitized snapshot with no legacy history, or from a newly created sanitized history. Reapply only approved changes and migrate only content the owner wants public.

**Consequences**

- Commit history, stars, issues, PRs, reviews, and automation are not carried over automatically.
- Existing PRs #7–#10, #12, and #13 cannot be merged as-is into the new history; approved changes must be reapplied or the old PRs archived.
- Links and CI checks must be re-established.
- This avoids force-pushing shared private branches and best matches the owner rule, at the cost of losing continuity.

### Option C — remain private

Take no publication action. This is the default until the owner explicitly chooses another option.

## 5. Recommendation and sequence

Recommend **Option B** for this small repository because it preserves the private record, avoids a coordinated force-push, and gives the cleanest public starting point.

1. Keep the repository private and do not merge or release anything.
2. Obtain the owner's explicit choice of Option A, B, or C.
3. For Option B, create a private staging repository from a sanitized snapshot and reapply only approved changes.
4. Rerun the full history, blob, diff, issue, PR, comment, and metadata audit on the exact publication candidate.
5. Resolve any finding and record a new CLEAN verdict with the audited refs and revision.
6. Obtain the owner's explicit GO for visibility. Publication is a separate action; merging and releases still require their own authorization.

If the owner chooses Option A, first create protected backups of every ref, rewrite all affected branches and tags, rebuild the stacked PRs, rerun the full audit, and only then request GO.

## 6. Repository-size report

Measured on `main@9de2856` before this branch:

- Git object database pack: approximately **178.26 KiB**; 372 packed objects.
- Working-tree tracked files: approximately **225,869 bytes**.
- Largest current tracked file: `src/Desktop.cs`, **22,350 bytes**.
- Largest blob reachable from any ref: historical `src/Desktop.cs`, **29,335 bytes**.
- No large binary fixture, screenshot, or generated build output is tracked.

These figures describe the private repository, not a future sanitized snapshot.

## 7. Flags for the security/documentation owners

- `SECURITY.md` and `PRIVACY.md` were not modified, per scope. `SECURITY.md` asks for private reports but does not name a concrete private channel.
- GitHub private vulnerability reporting was not enabled at the time of this check (API returned 404). Establish a private contact route before public release.
- Verify the security contact link in `.github/ISSUE_TEMPLATE/config.yml` after repository settings are finalized.
- PR #12 must be rerun against the exact final publication candidate; this document is not a security clearance.
