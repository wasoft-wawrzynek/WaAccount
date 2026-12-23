# Empty login header counts as signed in

- **Why:** an `x-ms-client-principal` header containing `{}` passes authentication with no user id. Low risk, because Azure sets the header.
- **Where:** `app/api/WaAccount.Common/Middleware/SwaAuthenticationMiddleware.cs`, `app/api/WaAccount.Common/Extensions/AuthenticationExtensions.cs`
- **Size:** S · **Track:** Fix
- **Source:** 20261223-common-tests-project
