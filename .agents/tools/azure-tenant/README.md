# azure-tenant

Reads who can sign in where, to analyse login and access problems: tenant users and guests, role assignments on `rg-waaccount` and the subscription, directory roles, Conditional Access or security defaults, the sign-in methods of admins, and the users the Static Web App has given roles to. It signs in as the owner, delegated: `az` for Azure RBAC and the Static Web App, Microsoft Graph PowerShell for the directory. Shared rules for every tool: [../README.md](../README.md).

**Which login is failing?**
- **The app** (`waaccount-ui`): users sign in with GitHub or Google through Static Web Apps, not with a tenant account. Look at the SWA users and roles below, then at the `/auth/roles` function's logs ([azure-app](../azure-app/README.md)).
- **Azure itself** (the portal, `az`, the tenant): tenant users, admins' sign-in methods, the lockout check and the policies below.

## Setup (owner, once)
1. Install `az` (`winget install -e --id Microsoft.AzureCLI`) and the Graph sign-in module: `Install-Module Microsoft.Graph.Authentication -Scope CurrentUser`. That one module is enough: every Graph recipe goes through `Invoke-MgGraphRequest`, wrapped as `Get-TenantGraph`.
2. Copy `.env.example` to `.env` and fill in the tenant and subscription ids (the same as `azure-app`'s). There is no secret.
3. In your own terminal (an agent can't show you the code): `./.agents/tools/azure-tenant/connect.ps1 -Login`. It asks for two device codes, first `az`, then Graph: open `https://microsoft.com/devicelogin`, enter the code, sign in with MFA. The first Graph sign-in asks you to consent to the six read permissions listed under Why.
4. It ends with `Azure (azure-tenant): az=<you> graph=<you> … read scopes`. From then on, agents reuse the cached sign-ins.

**Expired sign-in:** cached sign-ins last until about 90 days without use, or until a password or MFA change. `connect.ps1` then exits with code 2 and asks you to repeat step 3; it never waits for a device code unless you pass `-Login`.

**Sign out** (the owner's tokens stay cached until you do): `$env:AZURE_CONFIG_DIR = '.local/az-tenant'; az logout; Disconnect-MgGraph`.

## Cloud setup
Not available in a cloud session (`CLAUDE_CODE_REMOTE=true`). The tool signs in as the owner, and the tokens stay cached on disk until sign-out. On a cloud VM, the owner's tenant rights would sit on a machine that is not theirs. A device-code login from the phone is therefore not offered. Tenant checks run in a local session ([ops/cloud-setup/](../../../ops/cloud-setup/README.md)).

## Use
Run `connect.ps1` and the recipe **in the same shell call**, joined by `&&`, so a failed connect skips the recipe. The script sets `AZURE_CONFIG_DIR` to `.local/az-tenant` for that PowerShell process and defines `Get-TenantGraph` and `Test-TenantLockout` in it.
```
./.agents/tools/azure-tenant/connect.ps1 && Test-TenantLockout
```
From bash: `pwsh -NoProfile -Command "./.agents/tools/azure-tenant/connect.ps1 && …"`.

`Get-TenantGraph '<path>' [-MaxRows 500] [-Beta] [-Count]` sends a GET to `https://graph.microsoft.com/v1.0/<path>`, follows paging and stops at 500 rows with a truncation warning. Write paths in single quotes, so PowerShell leaves `$select` alone; double a quote inside (`''Guest''`).

### Directory (Graph)
```
# Can the owner get locked out? Global admins, their sign-in methods, security defaults, warnings
Test-TenantLockout

# Users
Get-TenantGraph 'users?$select=displayName,userPrincipalName,userType,accountEnabled,createdDateTime' | Format-Table displayName, userPrincipalName, userType, accountEnabled, createdDateTime

# Guests and their invitation state
Get-TenantGraph 'users?$filter=userType eq ''Guest''&$select=displayName,mail,externalUserState,externalUserStateChangeDateTime,createdDateTime' | Format-Table displayName, mail, externalUserState, externalUserStateChangeDateTime, createdDateTime

# One user's account state
Get-TenantGraph 'users/<upn>?$select=displayName,accountEnabled,userType,createdDateTime,lastPasswordChangeDateTime,passwordPolicies,onPremisesSyncEnabled'

# One user's sign-in methods
Get-TenantGraph 'users/<upn>/authentication/methods' | Select-Object '@odata.type', displayName, createdDateTime | Format-Table

# Directory roles and their members
Get-TenantGraph 'directoryRoles?$expand=members($select=displayName,userPrincipalName)' | ForEach-Object { [pscustomobject]@{ role = $_.displayName; members = ($_.members | ForEach-Object { $_.userPrincipalName ?? $_.displayName }) -join ', ' } } | Format-Table -Wrap

# Security defaults
Get-TenantGraph 'policies/identitySecurityDefaultsEnforcementPolicy' | Select-Object displayName, isEnabled

# Licences: is there Entra ID P1?
Get-TenantGraph 'subscribedSkus' | ForEach-Object { [pscustomobject]@{ sku = $_.skuPartNumber; status = $_.capabilityStatus; p1 = [bool]($_.servicePlans.servicePlanName -match '^AAD_PREMIUM') } }

# Directory changes, last 100: who changed users, roles, apps
Get-TenantGraph 'auditLogs/directoryAudits?$top=100' -MaxRows 100 | Select-Object activityDateTime, activityDisplayName, result, @{n='by'; e={ $_.initiatedBy.user.userPrincipalName ?? $_.initiatedBy.app.displayName }} | Format-Table
```

These need Entra ID P1. A free tenant answers 403, and `Get-TenantGraph` says "needs Microsoft Entra ID P1": report the data as unavailable, and point the owner to the portal's sign-in log, which a free tenant keeps for 7 days. Conditional Access is the exception: on a free tenant it returns an empty list, so check the licence recipe before reading "no policies" as a finding.
```
# Conditional Access policies (empty without P1)
Get-TenantGraph 'identity/conditionalAccess/policies' | Select-Object displayName, state, modifiedDateTime

# Sign-ins of one user, last 50
Get-TenantGraph 'auditLogs/signIns?$filter=userPrincipalName eq ''<upn>''&$top=50' -MaxRows 50 | Select-Object createdDateTime, appDisplayName, ipAddress, @{n='error'; e={ $_.status.errorCode }}, @{n='reason'; e={ $_.status.failureReason }} | Format-Table

# Last sign-in per user
Get-TenantGraph 'users?$select=userPrincipalName,signInActivity' | Select-Object userPrincipalName, @{n='last'; e={ $_.signInActivity.lastSignInDateTime }}
```

### Azure RBAC and the Static Web App (az)
| Need | Command |
|---|---|
| Who holds which role on `rg-waaccount`, incl. inherited | `az role assignment list -g rg-waaccount --include-inherited --query "[].{principal:principalName, kind:principalType, role:roleDefinitionName, scope:scope}" -o table` |
| Every role assignment in the subscription | `az role assignment list --all --query "[].{principal:principalName, kind:principalType, role:roleDefinitionName, scope:scope}" -o table` |
| App users with roles (accepted invitations) | `az staticwebapp users list -n waaccount-ui -g rg-waaccount --query "[].{user:displayName, provider:provider, roles:roles}" -o table` |

- Service principals show as their app id: `Get-TenantGraph 'servicePrincipals(appId=''<id>'')?$select=displayName,servicePrincipalType'` names one.
- An empty principal is an assignment whose user or app was deleted. List those with `az role assignment list --all --query "[?principalName=='' || principalName==null].{principalId:principalId, role:roleDefinitionName, scope:scope, created:createdOn}" -o table` (table output drops a column named `id`).
- `User Access Administrator` at scope `/` is the Global Administrator's "Access management for Azure resources" switch (Entra ID, Properties). It is meant to be on only while it's used.

**SWA invitations:** Azure lists only users who accepted their invitation; pending invitations can't be listed. Roles given by the app's `/auth/roles` function don't show here either: they live in the module databases.

## Limits
- **Read-only.** Graph runs with read scopes only, so a Graph write fails with 403. `az` runs with the owner's own rights, which can change anything: `.claude/settings.json` makes Claude Code ask before `az` verbs that change things (`create`, `delete`, `update`, `set`, `add`, `remove`, `reset`, `invite`, `start`, `stop`, `restart`, `purge`, `deploy`, `config-zip`, `swap`, `tag`, `grant`, `assign`, `regenerate`, `upload`, `import`, `sync`, `scale`), any `az rest`, `New-`, `Update-`, `Set-` and `Remove-Mg*` cmdlets, and any direct `Invoke-MgGraphRequest` (recipes use `Get-TenantGraph`). Agents don't run these on this tool's login at all; a fix in the tenant is the owner's to make.
- **No secrets:** the owner's `az` can also read production secrets: app settings, keys, connection strings, publishing profiles, the SWA deployment token. Claude Code asks before `appsettings list`, `keys list`, `secret show`, `secrets list`, `show-connection-string`, `connection-string list` and `list-publishing`; agents don't run them (`AGENTS.md` hard rule 4). The list is a guard against accidents, not a complete one: stay with the recipes here.
- **P1 data** (Conditional Access, sign-in logs, last sign-in) is unavailable on a free tenant: say so, don't guess.
- **Personal data:** users' names and sign-in methods stay in chat. They never go into repo files (`AGENTS.md` hard rule 4).

## Why
- **Delegated device code, no stored secret:** reading the directory needs rights that a service principal would keep forever. The owner's sign-in with MFA expires on its own, and nothing in `.env` is worth stealing.
- **Graph scopes:** `User.Read.All`, `Directory.Read.All`, `Policy.Read.All`, `RoleManagement.Read.Directory`, `UserAuthenticationMethod.Read.All`, `AuditLog.Read.All`. Reads only, nothing that can write.
- **Own `az` config dir (`.local/az-tenant`):** the owner's login never leaks into `azure-app`, whose recipes must run as the Reader service principal.
- **Only `Microsoft.Graph.Authentication`:** the full Graph SDK is about 40 modules and slow to load. `Get-TenantGraph` adds paging, the row cap, GET only and the P1 message on top of `Invoke-MgGraphRequest`.
- **No hang:** without `-Login`, `connect.ps1` gives a Graph sign-in 15 seconds, then exits with code 2. An agent can't show a device code to the owner, so waiting would only block it.
