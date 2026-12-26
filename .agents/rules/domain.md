# Domain rules

Checklist for the Architect (plan) and QA/Reviewer (verify). Module context: `../../docs/architecture.md`.

- **Money:** amounts are `decimal`, never `double`/`float`; round to 2 places only when showing or saving a value, always with `MidpointRounding.AwayFromZero`.
- **Tax constants:** tax rates and limits are named constants in one place in the module, and a test with a hand-computed example covers each of them. Do not repeat them as literals in exports or formulas.
- **Currency:** convert with the NBP table A mid rate (`INbpExchangeRateClient`). The plan names the rate date. Tax amounts use the last rate published before the transaction day (PIT rule). Valuations use the latest rate.
- **Dates:** store timestamps as UTC. Decide "today", month end, year end and the tax year in `Europe/Warsaw`, and parse imported local times in the zone they were recorded in.
- **User isolation:** without row-level security, every query on user-owned data filters by `UserContext.UserId` (or `MortgageUsers` membership) in the repository. Shared reference data (exchange rates, products, currencies) is the only exception.
- **Idempotency:** a schedule, import or accrual must be safe to run twice. Enforce dedupe with a DB unique constraint or an external marker, and write the "done" marker after the last side effect (email, upload) so that a retry finishes the job.
- **Migrations:** CI applies them to prod before the new code deploys, so each one must work with the code already running. Add and backfill first; rename or drop only in a later release. Data-moving SQL also gets a working `Down()`.
