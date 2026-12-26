# Plan: Repository ready for public showcase

Brief: `01-brief.md`. UX: skipped.

## Decisions
- `InvoicesOptions` gets `Seller` (name, two address lines, tax id, bank account; the signatory is `Resend.FromName`), `Buyer` (name, two address lines, tax id, company number) and `ContractDate`; `FileGenerator` fills them like `purchase_number` – the placeholder mechanism exists already.
- Check them in `FileGenerator`, before rendering – the PDF comes before upload and email, so a failure sends nothing, and the UI and Schedules still start without them.
- XML-escape every replaced value – company names may contain `&`.
- In the SVG, fields with one `x` per letter become one text run with a single `x` – otherwise text of another length is laid out wrong. Remove the `inkscape:export-filename` paths.
- Personal and client data are GitHub **secrets**, not variables – run logs become public with the repo and print variables in plain text. Applies to the 10 seller and buyer values and the existing recipient email and name. Spreadsheet and folder ids, the purchase number and the contract date are variables: an id gives no access to a restricted file, and the numbers reveal nothing.
- `az staticwebapp appsettings set` gets `--output none` – its JSON output can escape Polish letters and so slip past log masking.
- Both deploy workflows first fail when a required secret is empty – otherwise a merge before the owner adds them breaks invoicing silently.

## Contracts
- API, DTO, DB: none. Settings: new `Invoices__Seller__*`, `Invoices__Buyer__*`, `Invoices__ContractDate`; new `PROD` secrets and the variable `INVOICES_CONTRACT_DATE`, needed **before the merge**.

## Tasks
### T1 Invoice details from settings
- **Goal:** the template holds no private data and the PDF looks as before with real values.
- **Files:** `app/api/WaAccount.Invoices/{Configuration/*,Services/FileGenerator.cs,Resources/Invoice_template.svg}`, `app/api/WaAccount.{Api,Schedules}/local.settings.example.json`, `app/local-stack/dev-up.ps1` (fake values, also for the purchase number), `docs/local-development.md`.
- **Test scope:** `WaAccount.Invoices.Tests`: values filled in, `&` escaped, each missing setting named, no placeholder left in the real template, delivery stops before upload. Existing `FileGenerator` tests may need the new constructor argument only; assertions untouched. Evidence: PDF rendered before and after, compared by eye.

### T2 Workflows and private leftovers
- **Goal:** deploys leak nothing in public logs and the current tree is clean.
- **Files:** `.github/workflows/*.yml` (secrets, check step, `--output none`, least `permissions`), `.gitignore`, `app/email-templates/*.html`, `docs/{sdlc,architecture}.md`; a last pass over the whole tree, issue and PR texts.
- **Test scope:** YAML parses, `git check-ignore` on the gaps, gitleaks on the tree. The deploys themselves cannot be run before the merge: not verified.

### T3 README and owner checklist
- **Goal:** a landing page, and a list the owner can follow to go public.
- **Files:** `README.md`, `docs/images/*`, thread file `owner-checklist.md`.
- **Test scope:** links and image paths resolve; README checked in GitHub's rendering; screenshots show synthetic data only.
- **Checklist, in order:** add the secrets → merge → check the deploy and one invoice → delete old deploy and backup run logs → settle issue #74 (lists open Azure tenant gaps: fix them or delete the issue) → check collaborators, deploy keys, GitHub Apps → fork-PR approval and read-only token → make public → `main` ruleset, secret scanning with push protection.

## Tidy-first
- none

## Module health / improvements
Invoices: healthy; delivery already generates the PDF before any side effect. `docs/deferred/empty-login-header.md` describes a low-risk auth gap that becomes public: best fixed before going public, as its own Fix thread. `deploy-swa` repeats settings that `deploy-schedules` also lists: known duplication, left alone.
