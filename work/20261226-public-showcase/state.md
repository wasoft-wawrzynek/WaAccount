---
thread: 20261226-public-showcase
track: Lite
branch: claude/jolly-davinci-1joxaa
stage: implement
status: ready
updated: 2026-12-27
---

# State

Source: GitHub issue #65 (README, privacy review, repository protection).

**Next step:** implement T4 after a go: the invoice signatory gets its own setting `Invoices__Seller__Signatory` (secret `INVOICES_SELLER_SIGNATORY`), because `RESEND_FROM_NAME` is "WaAccount", not the owner's name. Until then the invoice would be signed "WaAccount": don't merge or close. After T4: re-check the change, then Close.

| Task | Status |
|---|---|
| T1 Invoice details from settings | done |
| T2 Workflows and private leftovers | done |
| T3 README and owner checklist | done |
| Verify | invalidated |
| T4 Own setting for the invoice signatory | pending |

## Findings so far (no values here on purpose)
- `app/api/WaAccount.Invoices/Resources/Invoice_template.svg` hardcodes the seller's address, tax id and bank account and the client's company data; on `main` until this branch merges and in 15 commits of its history (also under older paths). Fixed on this branch in T1.
- PRs #10-#14 (`refs/pull/*`) carry three mortgage CSVs with amounts ("reference data"; whether real is for the owner to confirm); `main` never had them. A force-push cannot remove `refs/pull/*`, and they become public with the repo.
- `work/` notes: 49 commits, reachable only from PR refs, none on `main`.
- gitleaks 8.28.0 over all commits and PR refs: 2 hits, both placeholders in old Google setup guides (657c855, ec55786). No real secret found; nothing to rotate so far.
- `app/email-templates/*.html` linked a private Gmail address (fixed in T2); commit authors include a Gmail and an employer address.
- No `pull_request_target`; PR workflows use no secrets. All workflows have `contents: read` since T2.
- Not reachable from the cloud: collaborators, deploy keys, Actions settings, environments; rulesets need a public repo or Pro.
- Deploy run logs (20 + 17 runs) print `vars.*` values in plain text; run logs become public with the repo.
- The purchase number in both `local.settings.example.json` files and `dev-up.ps1` looked real; replaced in T1.
- Issue #74 lists open security gaps of the Azure tenant.
