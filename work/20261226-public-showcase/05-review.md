# Review: Repository ready for public showcase

**Verdict:** passes verify, no blockers. T4 re-checked on 2026-12-27.

## Runs
| Suite | Command | Result |
|---|---|---|
| Backend, 4 test projects | `dotnet test WaAccount.Api.sln` | passed, 0 skipped incl. `Category=Db`: Invoices 148, Investments 85, Degiro 55, Mortgage 151 |
| Frontend | n/a | not run: no change in `app/ui/` |
| Secrets | gitleaks 8.28.0 on the 12 branch commits (after T4) and the exported tree (before T4) | no leaks |
| Private values | `git grep` for the old template's details, emails, account and tax numbers | none in the tree |
| Workflows | YAML parse; settings of both deploys compared | all `contents: read`; the same 33 settings in both |
| Check step of both deploys | run in bash with all values, no signatory, no values | passes; names the signatory; names all 14 |
| Deploys, local stack | n/a | not verified: deploys run only from `main`, no `dev-up` in the cloud |

## Click-through
- Invoice PDF from the old and the new template, rendered by `FileGenerator` with the app's fonts → same layout, `&` in the buyer name prints correctly; the six images embedded in the SVG are only the logo and backgrounds.
- README → all 8 local link and image targets exist; the four screenshots show seed data only. Look on github.com: not verified, checklist step 3.

## Findings
- minor `owner-checklist.md` step 4: names one public security note, but `docs/deferred/local-stack-isolation.md` (Postgres with a default password open to the local network) becomes public too. Low risk, local machine only.
- fixed: the stale branch `copilot/validate-build-process` is now in checklist step 14.
- Plan, decisions and edge cases: all covered, nothing extra. No existing assertion was changed.
- T4: the signatory comes only from `Invoices__Seller__Signatory`, and `Resend__FromName` is only the email sender name; no findings. The PDF was not rendered again: T4 changes only where the value comes from.

## Deferred candidates
- none new
