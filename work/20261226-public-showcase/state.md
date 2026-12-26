---
thread: 20261226-public-showcase
track: Lite
branch: claude/jolly-davinci-1joxaa
stage: implement
status: ready
updated: 2026-12-26
---

# State

Source: GitHub issue #65 (README, privacy review, repository protection).

**Next step:** Developer implements T2 (workflows and private leftovers) after an explicit go on the opening leaflet; the settings the deploys must pass are listed in `04-task-01.md`.

| Task | Status |
|---|---|
| T1 Invoice details from settings | done |
| T2 Workflows and private leftovers | pending |
| T3 README and owner checklist | pending |

## Findings so far (no values here on purpose)
- `app/api/WaAccount.Invoices/Resources/Invoice_template.svg` hardcodes the seller's address, tax id and bank account and the client's company data; on `main` until this branch merges and in 15 commits of its history (also under older paths). Fixed on this branch in T1.
- PRs #10-#14 (`refs/pull/*`) carry three mortgage CSVs with amounts ("reference data"; whether real is for the owner to confirm); `main` never had them. A force-push cannot remove `refs/pull/*`, and they become public with the repo.
- `work/` notes: 49 commits, reachable only from PR refs, none on `main`.
- gitleaks 8.28.0 over all commits and PR refs: 2 hits, both placeholders in old Google setup guides (657c855, ec55786). No real secret found; nothing to rotate so far.
- `app/email-templates/*.html` link a private Gmail address; commit authors include a Gmail and an employer address.
- No `pull_request_target`; PR workflows use no secrets. `pr-backend/frontend/e2e` and `deploy-schedules` set no `permissions`; `deploy-swa` has `contents: write`.
- `.gitignore` covers only `.env.local`, tool `.env`, `.local/`, `work/` at root (nested ignore files not checked yet).
- Not reachable from the cloud: collaborators, deploy keys, Actions settings, environments; rulesets need a public repo or Pro.
- Deploy run logs (20 + 17 runs) print `vars.*` values in plain text; run logs become public with the repo.
- The purchase number in both `local.settings.example.json` files and `dev-up.ps1` looked real; replaced in T1.
- Issue #74 lists open security gaps of the Azure tenant.
