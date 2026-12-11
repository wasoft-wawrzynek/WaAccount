# ADR-0003: One Supabase Postgres, one schema per module

- **Date:** 2026-10-18
- **Status:** Accepted

## Context
Each module had its own database, which Supabase's free plan limits. The modules must still stay separable (ADR-0002).

## Decision
All modules share one Supabase Postgres, used as plain Postgres through EF Core and Npgsql. Each module with a database has its own schema (`degiro`, `investments`, `mortgage`), connection string, `__EFMigrationsHistory` and users table. Introduced in #43.

## Consequences
A new module with data gets its own schema, `.Database` project and migrations. A module never reads or joins another module's schema, so it can still move to its own database. Backup and migration cover one server.
