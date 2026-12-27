# Owner checklist: going public

Do the steps in order. Closing the thread deletes this file before the merge, so **copy it to your own notes first**. No step has been done or checked by an agent; the cloud session cannot open these settings.

## A. Before the merge
1. **Add 12 secrets** (repo → Settings → Environments → `PROD` → Environment secrets). Seller and buyer values: the agent listed them in the chat on request, ready to paste; they are deliberately not in this file, because it is committed. They are also printed on any earlier invoice. Recipient: copy from the two existing variables of the same name (an agent cannot read them).
   - `INVOICES_SELLER_NAME`, `INVOICES_SELLER_ADDRESS_LINE1`, `INVOICES_SELLER_ADDRESS_LINE2`, `INVOICES_SELLER_TAX_ID`, `INVOICES_SELLER_BANK_ACCOUNT` (with the bank name, as on the invoice)
   - `INVOICES_BUYER_NAME`, `INVOICES_BUYER_ADDRESS_LINE1`, `INVOICES_BUYER_ADDRESS_LINE2`, `INVOICES_BUYER_TAX_ID`, `INVOICES_BUYER_COMPANY_NUMBER`
   - `INVOICES_DEFAULT_RECIPIENT_EMAIL`, `INVOICES_DEFAULT_RECIPIENT_NAME`
   - Tax ids and the company number are digits only: the template already prints `NIP:` and `KRS:`.
   - No value may contain `"`, `\`, `$` or a backtick.
2. **Add 1 variable** there: `INVOICES_CONTRACT_DATE`, printed exactly as written (`dd.MM.yyyy` so far). Check that `RESEND_FROM_NAME` is your full name: it is now also the invoice signature.
3. **Read the README** on GitHub on the branch, on a computer and a phone.
4. **Recommended:** fix `docs/deferred/empty-login-header.md` as its own Fix; it describes a low-risk login gap that becomes public.

## B. Merge and check
5. Close the thread (`continue`), open the PR, wait for green checks and **squash-merge**.
6. Both deploys are green: "Release core app" and "Release schedules worker app". If one stops at "Check that the invoice settings are set", it names what is missing.
7. Open Invoices in the app, download one invoice PDF and compare it with an earlier one: seller, buyer, bank account, contract date, signature.
8. Delete the old variables `INVOICES_DEFAULT_RECIPIENT_EMAIL` and `INVOICES_DEFAULT_RECIPIENT_NAME` (the secrets stay). If the Azure app setting `Invoices__Seller__Signatory` exists, delete it too.
9. Paste the email templates from `app/email-templates/` into Resend only if you want them in sync, and replace `CONTACT_EMAIL` with the real address there.

## C. Clean up what becomes public
10. **Delete old run logs:** they print variables, the old recipient included. On 2026-12-27: 17 schedules, 19 core and 1 backup run. In PowerShell, with `gh` logged in:
    ```powershell
    foreach ($w in 'deploy-schedules.yml', 'deploy-swa.yml', 'db-backup.yml') {
      gh run list -R wasoft-wawrzynek/WaAccount --workflow $w --limit 200 --json databaseId --jq '.[].databaseId' |
        ForEach-Object { gh run delete $_ -R wasoft-wawrzynek/WaAccount }
    }
    ```
    This also deletes the runs from step 6. The Deploy badge then shows "no status" until the next deploy.
11. **Issue #74** lists open gaps of the Azure tenant and names another project's service principal. Fix the gaps, or move the text to private notes and delete the issue (closing is not enough; its link in `docs/deferred/README.md` goes too).
12. **PR #30** has two UI screenshots: check them for real data. If they show any, remove them from the PR text, delete the earlier version from its edit history, and ask GitHub Support to remove the files themselves (their links may keep working).
13. **PRs #10–#14** carry three mortgage CSVs with amounts. If they are your real figures and you mind, stop here: only GitHub Support can remove PR refs, and that must happen before going public.
14. **History, a reminder:** the old invoice template, with your and the client's data and the bank account, stays readable in old commits. You accepted this on 2026-12-26; this is the last moment to change it.

    Also delete the stale branch `copilot/validate-build-process` (one empty commit from March).

## D. Access (repo → Settings)
15. **Collaborators:** nobody but you has write access. **Deploy keys:** none you don't recognise. **GitHub Apps** (Integrations): only those you use.
16. **Actions → General:** require approval for all external contributors (if shown only for public repos, do it right after step 18); workflow permissions "Read repository contents"; don't allow Actions to approve pull requests.
17. **Repo page → About:** new description, e.g. "Personal finance app: invoicing, brokerage taxes, net worth and mortgage planning. .NET 9, React, Postgres, Azure."

## E. Go public
18. **General → Danger Zone → Change visibility → Public.**
19. **Rules → Rulesets → New branch ruleset** for the default branch, enforcement Active, empty bypass list:
    - restrict deletions, block force pushes;
    - require a pull request, 0 approvals (you cannot approve your own);
    - require the status check `check` (from "No Thread Files"). Don't require the backend, frontend and E2E checks: they run only when their files change, so a docs-only PR would wait for them forever. Look at them before merging.
20. **Environments → `PROD`:** limit deployment branches to `main`.
21. **Advanced Security:** turn on secret scanning and push protection.
22. **Look at it logged out** (private window): README, images, diagram, issues, Actions logs.
23. Close issue #65. In `docs/sdlc.md`, "Branches and pull requests", the Enforcement line says GitHub does not enforce the rules: ask an agent to update it.
