# Brief: Repository ready for public showcase

- **Goal:** `wasoft-wawrzynek/WaAccount` can be switched to public as a portfolio piece: it has a landing README, its current tree holds nothing private, and `main` is protected.
- **Feeling:** "Chcę, żeby repo było profesjonalne i bezpieczne, ale to też nie jest serwer CIA - nie musi być wszystko idealnie." "Wystarczy mi jak aktualny stan repo nie zawiera rzeczy, które tam być nie powinny." About a fresh repo: "brak historii będzie wyglądał jakbym to skądś skopiował".
- **Audience:** recruiters and engineers opening the repo on GitHub, on desktop or phone.
- **Non-goals:** new repo, history rewrite, removing old `work/` notes or PR refs from history; outside contributions; hiding `ops/`, `.agents/` or `docs/`; fixing the backlog items the review comes across.
- **Source:** GitHub issue #65.

## Decided
- **History:** stays as it is; only serious secrets would matter and gitleaks (all commits and PR refs) found none.
- **Invoice template:** private data moves from the SVG to settings.
- **License:** none; the README says it is a personal project that takes no outside contributions.
- **README:** English, short, architecture diagram, CI badges, screenshots of the four modules on synthetic data.
- **Email templates:** the private Gmail address becomes a placeholder to fill in Resend.
- **Issues and PRs:** stay; texts worth changing are listed for the owner.
- **GitHub settings:** the owner clicks them through from a checklist.

## Edge cases (AI-proposed, user-confirmed)
- Invoice details missing in settings → a clear error naming the missing settings; nothing is uploaded or emailed.
- The local stack does not start in the cloud → the owner runs the Playwright smoke test on a computer and hands over its screenshots.

## Improvement assessment
`.gitignore` gaps (`app/.env`, `ops/db-backup/.env`, `ops/google-oauth/client_secret.json`) and missing workflow `permissions` are small and in scope. Nothing else found.
