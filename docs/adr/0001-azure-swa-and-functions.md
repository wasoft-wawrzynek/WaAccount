# ADR-0001: Host on Azure Static Web Apps with a .NET Functions API, login by SWA

- **Date:** 2026-02-01
- **Status:** Accepted

## Context
A personal app with a few users needs hosting, an API and sign-in at near-zero cost, built with a stack the owner already knows (Azure, .NET).

## Decision
The UI and `WaAccount.Api` (.NET isolated Azure Functions, HTTP only) run as one Azure Static Web App. Sign-in is SWA's built-in login (GitHub, Google); the API trusts the `x-ms-client-principal` header (`SwaAuthenticationMiddleware`) and adds module roles itself (`/auth/roles`). Timer functions run in a separate Function App (`WaAccount.Schedules`), because the SWA API build failed with a timer trigger in it.

## Consequences
No own auth code, password store or servers to run. Local runs need the SWA CLI emulator for sign-in. A function that is not HTTP goes into `WaAccount.Schedules`, not into the SWA API.
