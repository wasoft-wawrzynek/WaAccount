# azure-app

Reads the status of the deployed app and its App Insights logs in `rg-waaccount`, to analyse deploy and runtime errors. It uses `az`, signed in as a service principal that is only a Reader. Shared rules for every tool: [../README.md](../README.md).

| Resource | Name |
|---|---|
| Resource group | `rg-waaccount` |
| Static Web App: UI and `WaAccount.Api` as its managed API | `waaccount-ui` |
<<<<<<< HEAD
| Function App: `WaAccount.Schedules` (Flex Consumption, .NET 9 isolated) | `waaccount-api` |
| App Insights (same name as the Function App), receives from both apps | `waaccount-api` |
| Its Log Analytics workspace | `log-waaccount` |
=======
| Function App: `WaAccount.Schedules` (Flex Consumption, .NET 10 isolated) | `waaccount-api` |
| App Insights (same name as the Function App) | `waaccount-api` |

**Known state (2026-12-18):** the App Insights component has `IngestionMode: Disabled` and points to a Log Analytics workspace whose resource group (`DefaultResourceGroup-PLC`) was deleted. It collects nothing: every table is empty over 90 days. Until that is fixed, the log recipes return no rows, and an empty result means "no telemetry", not "no errors".
>>>>>>> origin/main

## Setup (owner, once)
1. Install `az`: `winget install -e --id Microsoft.AzureCLI`, then open a new shell.
2. Sign in as yourself, in your normal `az` profile (not the tool's), and pick the subscription that holds `rg-waaccount`. Azure requires MFA for any change made through `az`, and a plain `az login` token can lack the MFA claim (`AADSTS50076` on the first write). Sign in with the claim requested up front; the claims value is generic, it only asks for MFA:
   ```
   az login --tenant <tenant-id> --scope "https://management.core.windows.net//.default" --claims-challenge "eyJhY2Nlc3NfdG9rZW4iOnsiYWNycyI6eyJlc3NlbnRpYWwiOnRydWUsInZhbHVlcyI6WyJwMSJdfX19"
   ```
3. Create the service principal with Reader on the resource group:
   ```
   $rg = az group show -n rg-waaccount --query id -o tsv
   $appId = az ad sp create-for-rbac --name waaccount-agent-reader --role Reader --scopes $rg --query appId -o tsv
   ```
   If this failed only at `Role assignment creation failed`, the service principal already exists: get `$appId = az ad sp list --display-name waaccount-agent-reader --query "[0].appId" -o tsv` and run `az role assignment create --assignee $appId --role Reader --scope $rg`.
4. Give it Log Analytics Reader on the App Insights workspace. If `$ai` is empty, App Insights is not in `rg-waaccount`: tell the agent. If `$ws` is empty, the component is classic and needs no workspace role. If the role assignment fails with `ResourceGroupNotFound`, the workspace was deleted: the health recipe below shows it, and the component needs a new workspace in `rg-waaccount` first.
   ```
   $ai = az resource list -g rg-waaccount --resource-type microsoft.insights/components --query "[0].id" -o tsv
   $ws = az resource show --ids $ai --query properties.WorkspaceResourceId -o tsv
   az role assignment create --assignee $appId --role "Log Analytics Reader" --scope $ws
   ```
5. Make a 6-month secret (it replaces the 1-year secret from step 3) and write `.env` in one go, so the secret never shows on screen:
   ```
   $end = (Get-Date).AddMonths(6).ToString('yyyy-MM-dd')
   $secret = az ad app credential reset --id $appId --end-date $end --query password -o tsv
   $acc = az account show | ConvertFrom-Json
   @"
   AZURE_APP_TENANT_ID=$($acc.tenantId)
   AZURE_APP_SUBSCRIPTION_ID=$($acc.id)
   AZURE_APP_CLIENT_ID=$appId
   AZURE_APP_CLIENT_SECRET=$secret
   AZURE_APP_SECRET_EXPIRES=$end
   "@ | Set-Content .agents/tools/azure-app/.env
   ```
6. Sign out of your own profile (`az logout`), so that an `az` call made without the tool's config dir can't act as you.
7. Check it: `./.agents/tools/azure-app/connect.ps1` prints `Azure (azure-app): sp=… read-only`.

**Renew the secret** (`connect.ps1` warns 14 days before the end date and refuses to run after it): sign in as yourself (step 2), set `$appId` to `AZURE_APP_CLIENT_ID` from `.env`, run step 5, then `az logout`.

## Cloud setup
Not available in a cloud session (`CLAUDE_CODE_REMOTE=true`). The tool signs in with a service principal secret. The cloud environment holds no secret, because the repo will be public and environment variables are not masked ([ops/cloud-setup/](../../../ops/cloud-setup/README.md)). Deploy and runtime errors are analysed in a local session. From the cloud, the `gh` recipes still show the deploy runs and their logs ([gh in the cloud](../README.md#gh-in-the-cloud)).

## Use
Run `connect.ps1` and the recipe **in the same shell call**, joined by `&&`. With `;` a failed connect would still run the recipe, in the default `az` profile instead of the tool's. The script sets `AZURE_CONFIG_DIR` to `.local/az-app` for that PowerShell process only. A sign-in that is still cached is reused.
```
./.agents/tools/azure-app/connect.ps1 && az staticwebapp show -n waaccount-ui -g rg-waaccount -o table
```
From bash, run `connect.ps1` once, then prefix each call: `AZURE_CONFIG_DIR=.local/az-app az …`.

### Status
| Need | Command |
|---|---|
| Resources in the group, incl. the App Insights name | `az resource list -g rg-waaccount --query "[].{name:name, resourceType:type, location:location}" -o table` |
| Static Web App | `az staticwebapp show -n waaccount-ui -g rg-waaccount --query "{host:defaultHostname, sku:sku.name, branch:branch, provider:provider}" -o table` |
| Its environments (production and PR previews) | `az staticwebapp environment list -n waaccount-ui -g rg-waaccount --query "[].{name:name, status:status, updated:lastUpdatedOn, branch:sourceBranch}" -o table` |
| Functions of its managed API | `az staticwebapp environment functions -n waaccount-ui -g rg-waaccount -o table` |
| Function App | `az functionapp show -n waaccount-api -g rg-waaccount --query "properties.{state:state, host:defaultHostName, modified:lastModifiedTimeUtc, sku:sku, runtime:functionAppConfig.runtime.name, version:functionAppConfig.runtime.version}" -o table` |
| Its functions | `az functionapp function list -n waaccount-api -g rg-waaccount --query "[].{name:name, disabled:isDisabled}" -o table` |
| App Insights health: ingestion and workspace | `az resource show -g rg-waaccount -n waaccount-api --resource-type microsoft.insights/components --query "{ingestion:properties.IngestionMode, workspace:properties.WorkspaceResourceId, retention:properties.RetentionInDays}" -o json` |
| Failed operations in the group (24 h) | `az monitor activity-log list -g rg-waaccount --offset 1d --status Failed --query "[].{time:eventTimestamp, op:operationName.localizedValue, by:caller}" -o table` |

### App Insights logs
Default window: the last 24 h, and at most 100 rows. Pass `--offset 24h` every time, because without it `az` queries only the last hour. Columns come in the order of the `project`.
```
$ai = 'waaccount-api'
az monitor app-insights query -a $ai -g rg-waaccount --offset 24h --query "tables[0].rows" -o tsv --analytics-query "exceptions | top 100 by timestamp desc | project timestamp, cloud_RoleName, operation_Name, type, outerMessage, problemId"
az monitor app-insights query -a $ai -g rg-waaccount --offset 24h --query "tables[0].rows" -o tsv --analytics-query "requests | where success == false | top 100 by timestamp desc | project timestamp, cloud_RoleName, name, resultCode, duration, operation_Id"
az monitor app-insights query -a $ai -g rg-waaccount --offset 24h --query "tables[0].rows" -o tsv --analytics-query "traces | where severityLevel >= 2 | top 100 by timestamp desc | project timestamp, cloud_RoleName, severityLevel, message, operation_Id"
```
- **One failing call end to end:** `union requests, dependencies, traces, exceptions | where operation_Id == '<id>' | order by timestamp asc | take 100`.
- **Is there any telemetry** (run this first when a log looks empty): the health recipe above, then `--offset 7d` with `union requests, traces, exceptions | count`. Then split it by app: `union requests, traces, exceptions | summarize items=count(), latest=max(timestamp) by cloud_RoleName, itemType`. The SWA managed API shows up as `swa-<id>`, the Schedules app as `waaccount-api`. Keep the alias `latest`: `last` is a KQL keyword and fails with `BadArgumentError`.
- Table output drops columns named `type`: alias them (`resourceType:type`).
- **Stack trace of one exception:** `exceptions | where problemId == '<problemId>' | take 1 | project details`, with `-o json`.
- Write KQL string literals in single quotes. A double quote inside the query breaks when PowerShell passes it to `az.cmd`.

## Limits
- **Read-only:** any change fails with `AuthorizationFailed` (checked live with a tag write on `rg-waaccount`). Report that to the user, and don't look for a way around it.
- **App settings are out of reach:** listing them is a write-level action (`list` on `config/appsettings`), so a Reader is refused.
- **Retention:** App Insights keeps data for 90 days by default. Older errors are gone, so don't guess what they were.

## Why
- **A Reader service principal, not the owner's login:** the agent can't change or restart anything, and the tool's sign-in lives in its own config dir, apart from the owner's.
- **`az` recipes, not own code:** `az` is maintained and agents know it well. The `application-insights` extension adds KQL queries; `connect.ps1` installs it into the tool's config dir.
- **6-month secret with an end date in `.env`:** a leaked secret stops working on its own. `connect.ps1` checks the date before signing in, so an expired secret gives a clear message, not an AADSTS error.
