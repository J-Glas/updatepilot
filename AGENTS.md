# UpdatePilot

Global governance applies: ~/.agents/lifecycle/rules/global-rules.md (rendered into this
harness) and the organization model in lifecycle/organization.json.

## Project state (read this first)

- Lifecycle state: .agents/state.json — `elc state show`
- Product specification: docs/SPEC.json — `elc spec show` (locked once APPROVED)
- Requirements traceability: .agents/requirements.json — `elc rtm validate`
- Task ledger: .agents/tasks.json — `elc tasks next` (every task references a requirement)
- Discovery questionnaire: docs/DISCOVERY-QUESTIONNAIRE.md
- Baselines: docs/ENGINEERING-BASELINE.md · docs/SECURITY-PRIVACY-BASELINE.md · docs/TESTING-RELEASE-BASELINE.md
- Decisions: docs/ADR/ (AI Council method: docs/AI-COUNCIL-METHOD.md)

## Non-negotiables

- No purchase, subscription, billing change or financial commitment — Category C, enforced
  by the pre-tool hook; fail closed on unknown financial implications.
- Implementation starts only after the specification is approved (state machine guard).
- Evidence statuses are never interchangeable: a build is not runtime, a local commit is
  not a deployment, a mock is not a live integration.
- A blocked task blocks only itself and its dependents; continue unrelated work.
- The owner authorized private pushes to main. Check the lifecycle gates first.
