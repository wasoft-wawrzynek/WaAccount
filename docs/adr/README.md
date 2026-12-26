# Architecture decision records

Fundamental decisions about the whole application, one file each, numbered in time order: `NNNN-<slug>.md` (template: `.agents/templates/adr.md`). The date is when the decision was made.

## When to write one
Only when the decision does both of these:
- **shapes the whole app**, not one module, tool or workflow: architecture style and module boundaries, hosting and runtime, data storage and ownership, the auth model, repo structure, a technology every module depends on;
- **is costly to reverse**: undoing it touches most of the app or needs a migration.

Most threads write none. Everything else that is worth keeping (local setup, config switches, test tooling, one module's design, an ops procedure, a coding rule) goes into the document that describes that thing, as a short "why" next to the rule: `docs/local-development.md`, `.agents/rules/*.md`, a module or `ops/` README.

## Rules
- A new ADR takes the next number. Numbers are never reused or reordered.
- An accepted ADR is not rewritten. To change the decision, write a new ADR and set the old one's status to `Superseded by ADR-NNNN`; that is the only edit an old ADR gets.
- One screen at most; usually about 10 lines.

| ADR | Title | Date | Status |
|---|---|---|---|
| [0001](0001-azure-swa-and-functions.md) | Host on Azure Static Web Apps with a .NET Functions API, login by SWA | 2026-02-01 | Accepted |
| [0002](0002-modular-monolith.md) | Modular monolith: self-contained modules, thin hosts | 2026-03-24 | Accepted |
| [0003](0003-one-postgres-schema-per-module.md) | One Supabase Postgres, one schema per module | 2026-10-18 | Accepted |
| [0004](0004-repo-layout.md) | Repo layout: app code under app/, agent tooling under .agents/ | 2026-12-10 | Accepted |
