# Local sign-in only through the SWA emulator

- **Context:** `DisableAuthentication=true` skips `SwaAuthenticationMiddleware`, so roles and multiple users (#60) could not be tried locally.
- **Decision:** the local stack and Playwright run with `DisableAuthentication=false` behind the SWA CLI emulator (`:4280`). Playwright signs in as `test-user-id` via `app/ui/e2e/auth.ts`. `DisableAuthentication` stays only for direct API calls.
- **Consequence:** the emulator is slow with the Vite dev bundle (#71). Speed that up without bypassing the real auth path.
