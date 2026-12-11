# ADR-0002: Modular monolith: self-contained modules, thin hosts

- **Date:** 2026-03-24
- **Status:** Accepted

## Context
Each module solves an unrelated money task. Separate apps would multiply Azure resources and pipelines; one shared project would tie the modules together and force you, or an agent, to load all of it to change one.

## Decision
Each module (`WaAccount.<Module>` + `.Database`, `app/ui/src/modules/<module>`) owns its HTTP functions, logic, DTOs and persistence and references only `WaAccount.Common`. Modules never reference each other; cross-module reactions go through MediatR notifications defined in Common. `WaAccount.Api` and `WaAccount.Schedules` are hosts that only compose modules. Introduced in #15.

## Consequences
Few Azure resources and one deploy, yet a module can be removed or extracted into its own app with little work. Work on a module loads only its code. Shared code must earn its place in Common.
