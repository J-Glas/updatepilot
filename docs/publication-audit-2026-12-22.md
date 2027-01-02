# Publication Audit — 2026-12-22

**Order:** ORD-20261221-101 (heal of blocked ORD-20261221-121 for ORD-20261221-101)  
**Auditor:** automated scan (StepCode agent, no external gitleaks/trufflehog available)  
**Date:** 2026-12-22  
**Branch audited:** `main` (tip `ce96f3c`), all remote branches  
**Repo state at audit time:** private (GitHub API unauthenticated read returns 404)

---

## 1. Scope

| Item | Coverage |
|---|---|
| Local branches | `agent/1256`, `agent/1271`, `main` |
| Remote branches | `origin/main`, `origin/codex/manual-profiles`, `origin/codex/private-alpha`, `origin/codex/providers`, `origin/codex/safe-queue`, `origin/devin/1797099872-winget-execution-engine`, `origin/cleanup/public-readiness-mit` |
| Full commit history | All 27 commits reachable from any ref |
| File tree | Every blob reachable from any ref |
| Blobs | All tree objects (includes deleted-file history) |
| Issues / PRs | Not accessible via unauthenticated API (repo is private); audited via commit-message and diff content reachable from local refs |

---

## 2. Methods

| # | Method | Command pattern |
|---|---|---|
| M1 | Regex scan over full patch history | `git log --all -p \| grep -iE '<patterns>'` |
| M2 | Regex scan over all current blobs | `git grep -I -n -e '<patterns>' --all` |
| M3 | Author e-mail enumeration | `git log --all --format="%ae %an"` |
| M4 | IP-address scan in diffs | `git log --all -p \| grep -E '<IPv4 pattern>'` |
| M5 | Private-path scan | `git log --all -p \| grep -iE '(<path patterns>)'` |
| M6 | Token / key pattern scan | `git log --all -p \| grep -iE '<token patterns>'` |

Patterns included (non-exhaustive list): `api_key`, `apikey`, `api-key`, `token`, `secret`, `password`, `passwd`, `BEGIN [A-Z ]*PRIVATE KEY`, `AWS_SECRET`, `GOOGLE_API`, `NPM_TOKEN`, `GITHUB_TOKEN`, `access_key`, `client_secret`, `ghp_`, `gho_`, `ghu_`, `ghs_`, `ghr_`, `github_pat_`, `glpat-`, `sk_live`, `sk_test`, `xox[baprs]-`, `ya29.`, `AIza`, `AKIA`, `ASIA`, `eyJhbGci`, `eyJrZXk`, `authorization:`, `bearer `.

---

## 3. Findings

### Finding 1 — Personal e-mail address in commit objects

| Attribute | Value |
|---|---|
| Severity | MEDIUM |
| Type | Personal data (e-mail address) |
| Affected commits | 8 commits across `main` and its ancestors |
| Affected branches | `agent/1256`, `agent/1271`, `main`, `origin/main`, plus all descendant remote branches (`codex/*`, `devin/*`, `cleanup/*`) |
| Finding | Author e-mail `jens@users.noreply.github.com` is recorded in 8 commit objects: `1e658ba`, `60b15c5`, `a2e7401`, `0359c1e`, `fe476c2`, `7909350`, `3bdc5ab`, `13b9b2a` |
| Context | These are early commits by the repository owner; the address is the owner's business contact e-mail. Owner acknowledged this in `docs/PUBLIC_READINESS.md` line 12. |
| Exposure risk | The address becomes visible to anyone browsing the public repository's commit history. |

### Finding 2 — `.agents/` directory tracked in Git

| Attribute | Value |
|---|---|
| Severity | LOW |
| Type | Internal process metadata |
| Affected files | `.agents/requirements.json`, `.agents/spec-snapshot.json`, `.agents/state.json`, `.agents/tasks.json` |
| Finding | These files contain project management metadata (task states, requirement IDs, spec snapshots). No secrets or credentials found inside. The previous readiness checklist (`docs/PUBLIC_READINESS.md`) explicitly reviewed and cleared them. Owner has chosen to keep them for public transparency. |

### Finding 3 — Local app data paths in source and docs

| Attribute | Value |
|---|---|
| Severity | NONE |
| Type | Informational |
| Finding | Source code and `docs/PUBLIC_READINESS.md` reference `%LOCALAPPDATA%\UpdatePilot\*` paths. These are the application's own data directory and do not disclose any user-specific or host-specific information. |

### No findings for:

- API keys, tokens, passwords, private keys, or other secrets (M1, M2, M6 — zero matches)
- Private / home-directory paths in diffs (M5 — zero matches beyond the app's own data dir)
- IP addresses (M4 — only loopback `127.0.0.1` / `0.0.0.0` found)
- Sensitive content in commit messages (only "one key is unreadable" referring to a restart-signal dictionary key, not a credential)

---

## 4. Verdict: **BLOCKED**

Publishing **must not proceed** until the personal e-mail address finding is remediated.

### Remediation steps (exact)

1. **Rewrite commit author e-mails** for the 8 affected commits using `git filter-repo` (preferred) or `git filter-branch --env-filter`:
   ```bash
   git filter-repo --mailmap <mailmap-replacing-jens@users.noreply.github.com-with-noreply>
   ```
   Replacement target: `177459291+J-Glas@users.noreply.github.com` (or the owner's preferred public GitHub noreply address).

2. **Force-push the rewritten history** to all branches that contain the affected commits:
   ```bash
   git push --force-with-lease origin main
   git push --force-with-lease origin agent/1271
   # repeat for agent/1256, codex/*, devin/* if those branches are still needed
   ```

3. **Verify** by re-running this audit (M1–M4) after the rewrite and confirming zero e-mail matches.

4. **Re-audit** `docs/PUBLIC_READINESS.md` to update the e-mail-check line once remediation is confirmed.

### Post-remediation gate

After the history rewrite is complete and verified:
- Re-run the full secret-scan (M1–M6).
- If the e-mail scan returns zero matches and all other checks remain clean, update this document's verdict to **CLEAN** and proceed with the GitHub visibility flip.

---

## 5. What was NOT blocked on

- No secrets, tokens, or credentials were found anywhere in the codebase or history.
- The `.agents/` directory is acknowledged and accepted by the owner.
- No issues, PR comments, or external content could be audited (repo is private at audit time); these should be reviewed manually after flipping visibility.
