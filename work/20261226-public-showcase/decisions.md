# Decisions (append-only)

- 2026-12-26 Track Lite approved: clear intent in #65, no new UX.
- 2026-12-26 Branch `claude/jolly-davinci-1joxaa` approved: the cloud session may push only there and it carries no other work.
- 2026-12-26 Skipped ux: no UI change; discovery and plan share one session.
- 2026-12-26 This repo goes public with its history as it is, no fresh repo and no rewrite: the owner wants visible history (no history looks copied) and accepts non-secret leftovers in it.
- 2026-12-26 Bar for the review: the current tree holds nothing private; history only has to be free of serious secrets (gitleaks: none found). Old `work/` notes may stay in history.
- 2026-12-26 Invoice template: seller, buyer, bank account and contract date move from the SVG to settings (PROD variables, fake values locally and in tests): the current tree must hold no private data.
- 2026-12-26 No license, a personal-project note in the README instead: the code is there to be read, not reused.
- 2026-12-26 Private deploy values become GitHub secrets, not variables: run logs go public with the repo and variables are not masked.
- 2026-12-26 Drive folder ids, spreadsheet id, purchase number and contract date stay variables (narrows the secrets decision above): access is restricted on Google's side, so the owner sees no value in hiding them.
- 2026-12-26 `Seller__Signatory` dropped, the invoice signatory is `Resend__FromName`: the owner confirmed both hold the same name; accepted that changing the sender name changes the signature.
- 2026-12-27 README screenshots made in the cloud from the real UI on the synthetic seed, not by the owner on a computer: approved with the T3 go, narrows the edge case in the brief.
- 2026-12-27 The signatory decision of 2026-12-26 falls: the owner found that `RESEND_FROM_NAME` is "WaAccount", so it cannot sign the invoice; T4 replaces it.
- 2026-12-27 The signatory gets its own secret `INVOICES_SELLER_SIGNATORY`, not `INVOICES_DEFAULT_RECIPIENT_NAME`: that names the email recipient, so changing it would silently change who signs the invoice.
- 2026-12-27 Deferred item `local-stack-isolation` deleted without a fix: the owner considers it extremely minor and does not plan to do it.
