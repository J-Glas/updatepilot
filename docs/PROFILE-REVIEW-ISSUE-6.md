# Issue #6 profile review — LocalSend and OpenCode

**Review date:** 2026-12-25

**Reviewed PR:** #7 at `72b9c5b4a5d837ec7a21a533d54c43ec4bb5ac28`

**Base reviewed:** `main@9de2856`

**Verdict:** **BLOCKED** — no production profile is approved by this review.

This is a read-only documentation review. It does not change app behavior, safety policy, package profiles, tests, or WinGet execution. No live installation was attempted. Development evidence remains fake-WinGet-only unless a disposable Windows VM and explicit authorization are established.

## 1. Confirmed package facts

### LocalSend 1.19.1

- WinGet ID: `LocalSend.LocalSend`.
- Publisher: `Tien Do Nam`.
- Installer: Inno Setup, x64, with separate user and machine manifest entries.
- Product code: `{00809252-FEC6-448E-83B4-E7F55AE7E47D}_is1`.
- The manifest's default upgrade switch is `/FORCECLOSEAPPLICATIONS`.
- The vendor Inno script contains an uninstall-time process termination step. An upgrade must not request uninstall behavior.
- PR #7's proposed override removes forced closure and restart behavior and selects `/CURRENTUSER`.

Sources:

- https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/LocalSend/LocalSend/1.19.1
- https://github.com/localsend/localsend/blob/v1.19.1/support/scripts/compile_windows_exe-inno.iss
- https://jrsoftware.org/inno-setup/documentation/topic_setupcmdline.htm

### OpenCode CLI 2.4.3

- WinGet ID: `Anomaly.OpenCode`.
- Publisher: `OpenCode`.
- Installer: ZIP with nested portable installer.
- The manifest contains both x64 and arm64 installers.
- The portable package is user-scoped by WinGet behavior, but the manifest does not encode an architecture in the registry identity used by PR #7.
- PR #7 hardcodes `x64`; the current inventory model has no positive installed-architecture evidence.

Source:

- https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode/2.4.3

### OpenCode Desktop

- The Desktop installer can terminate processes after a grace period.
- Desktop remains **BLOCKED**. Only the portable CLI is potentially eligible, and only after the blockers below are resolved.

Source:

- https://github.com/anomalyco/opencode/blob/v2.5.1/packages/desktop/resources/windows/installer.nsh

### Teams and Chrome exclusions

- **Teams:** Store identity and update behavior need a separate review; remains blocked.
- **Chrome:** user versus machine registration and installer behavior need a separate review; remains blocked.
- Neither package is approved by this review.

## 2. What PR #7 does well

- Uses exact registry keys, publisher, installer kind, user scope, package ID, and WinGet candidate state instead of name matching.
- Keeps OpenCode Desktop out of the eligible catalog.
- Pins the expected WinGet manifest structure with a normalized fingerprint and compares version, publisher, installer URL, installer type, and SHA-256.
- Requires confirmation, fresh safety checks, exact scoped arguments, and post-install version verification.
- Adds fake-WinGet tests for consent, exact arguments, downgrade rejection, and publisher drift.
- The normalized manifest fingerprints computed during this review match PR #7's constants:
  - LocalSend: `a316963bdb92b035aef0033cbebb4b421e7363fae7a7de0156b3253edc3f7b96`
  - OpenCode CLI: `1cf02682d970138aa1b2410b06fed8d56f872eac98e66efb4987165c06efe1e3`

A fingerprint match proves only that the reviewed manifest shape is pinned. It does not prove installer safety or live behavior.

## 3. Blocking findings

### B1 — OpenCode CLI architecture is ambiguous

PR #7 resolves `Anomaly.OpenCode` to a hardcoded `x64` profile using the portable registry key. The reviewed manifest offers both x64 and arm64 artifacts, while the inventory record used by `Resolve` has no architecture field. An arm64 installation could therefore be treated as x64.

**Required before eligibility:** positive installed-architecture evidence bound to the exact registration and artifact. Until then, OpenCode CLI remains blocked.

### B2 — PR #7 changes the safety evidence rule

PR #7 adds `WinGetHashRequired` and allows `Review.Assess` to accept it instead of independent `ArtifactVerified`. This changes the meaning of the existing fail-closed safety gate and conflicts with the comment that only an independent verifier can supply positive evidence.

**Required before eligibility:** explicit owner/security approval of the revised trust model, or retention of independent artifact verification. This documentation branch does not approve that change.

### B3 — Fake tests do not exercise manifest inspection or real hash enforcement

The new fake-WinGet test sets `ManifestHash` directly in `FakeWinGet.Verify`. It does not execute `ReviewedPackages.Inspect`, `ManifestDigest`, the HTTP fetch, or WinGet's actual hash enforcement.

**Required before eligibility:** focused tests for manifest drift, hash mismatch, source mismatch, wrong scope, wrong architecture, duplicate registrations, and post-install ambiguity, followed by disposable-VM evidence.

### B4 — No disposable-Windows-VM evidence

The owner requires a disposable Windows VM and authorization for live installation. No such evidence exists for these profiles.

**Required before eligibility:** authorized VM runs for LocalSend and OpenCode CLI that confirm:

- WinGet selects the intended installer and scope.
- LocalSend does not force-close, restart, or launch applications.
- OpenCode CLI upgrades the intended architecture without ambiguous registration.
- The target version is observed after installation.
- Failure and rollback behavior remain fail-closed.

### B5 — PR #7 includes non-profile changes

PR #7 also changes `build.ps1` and `PRIVACY.md`. Those changes need their own review and should not be smuggled into a profile approval.

## 4. Target verdicts

| Target | Verdict | Reason |
| --- | --- | --- |
| LocalSend user x64 | **BLOCKED pending VM and safety approval** | Identity and override direction are plausible; live behavior and revised evidence rule are unapproved. |
| OpenCode CLI portable | **BLOCKED** | Installed architecture is ambiguous; VM and safety approval are also missing. |
| OpenCode Desktop | **BLOCKED** | Installer can terminate processes. |
| Microsoft Teams | **BLOCKED** | Store identity and behavior require separate review. |
| Google Chrome | **BLOCKED** | User/machine registration ambiguity requires separate review. |

## 5. Unblock checklist

1. Resolve B1 with positive architecture evidence or keep OpenCode CLI blocked.
2. Resolve B2 through explicit owner/security decision; do not silently weaken the evidence gate.
3. Add focused fake-WinGet and manifest-level tests for every ambiguity and drift case.
4. Run authorized disposable-Windows-VM installation and verification for each target.
5. Record exact revisions, commands, outputs, and limitations.
6. Obtain explicit owner approval for each profile separately.

Until all applicable items are complete, ambiguity remains blocked and no profile may be treated as production-approved.
