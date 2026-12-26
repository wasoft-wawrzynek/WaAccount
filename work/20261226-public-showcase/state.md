---
thread: 20261226-public-showcase
track: Lite
branch: claude/jolly-davinci-1joxaa
stage: discovery
status: in-progress
updated: 2026-12-26
---

# State

Source: GitHub issue #65 (README, privacy review, repository protection).

**Next step:** Analyst continues the grill (open decisions below), then writes `01-brief.md` and, as Architect, `03-plan.md`.

## Findings so far (no values here on purpose)
- `app/api/WaAccount.Invoices/Resources/Invoice_template.svg` hardcodes the seller's address, tax id and bank account and the client's company data; on `main` today and in 15 commits of its history (also under older paths).
- PRs #10-#14 (`refs/pull/*`) carry three mortgage CSVs with amounts ("reference data"; whether real is for the owner to confirm); `main` never had them. A force-push cannot remove `refs/pull/*`, and they become public with the repo.
- `work/` notes: 49 commits, reachable only from PR refs, none on `main`.
- gitleaks 8.28.0 over all commits and PR refs: 2 hits, both placeholders in old Google setup guides (657c855, ec55786). No real secret found; nothing to rotate so far.
- `app/email-templates/*.html` link a private Gmail address; commit authors include a Gmail and an employer address.
- No `pull_request_target`; PR workflows use no secrets. `pr-backend/frontend/e2e` and `deploy-schedules` set no `permissions`; `deploy-swa` has `contents: write`.
- `.gitignore` covers only `.env.local`, tool `.env`, `.local/`, `work/` at root (nested ignore files not checked yet).
- Not reachable from the cloud: collaborators, deploy keys, Actions settings, environments; rulesets need a public repo or Pro.

## Open decisions
1. Publication route: new repo with one clean commit (recommended) / new repo with filtered history / make this repo public.
2. Invoice template: how the private data gets out of the SVG (config placeholders vs fake data).
3. Which issues, PR texts, `ops/` and `.agents/` content go public; commit author identity.
4. README: language, screenshots source (no `dev-up` in the cloud), license, contributions note.
