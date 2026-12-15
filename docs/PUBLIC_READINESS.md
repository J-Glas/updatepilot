# Public-readiness checklist

Status: preparation only. This repository stays private until the owner
explicitly decides otherwise. Merging the MIT-licence cleanup does not
publish anything.

Before any public release:

- [ ] Full-history secret scan on a local clone (gitleaks/trufflehog),
      including deleted files and other branches. Rotate anything found.
- [ ] Review all issues, pull requests and comments: flipping visibility
      exposes them all. Prefer a fresh public export without
      history/issues over flipping this repository.
- [ ] Remove or redact internal process files from the export:
      `.agents/`, `AGENTS.md`, `HANDOFF.md`, `PROJECT_STATUS.md`,
      `docs/AI-COUNCIL-METHOD.md`, `DISCOVERY-QUESTIONNAIRE.md`.
- [ ] Check `SECURITY.md` / `PRIVACY.md` / `CONTRIBUTING.md` for private
      contact addresses.
- [ ] Check commit author e-mail addresses that would become public.
- [ ] Re-verify `THIRD_PARTY_NOTICES.md` before distributing builds
      (platform/provider terms, signing, trademark).
- [ ] Enable GitHub secret scanning and push protection after publishing.
