# Agent tools

Tools agents use on request to look at things outside the repo: deploy runs, the test database, Azure, the tenant, Google Sheets. Existing CLIs come first (`gh`, `az`, Graph PowerShell, `psql`): they are maintained, documented and known to agents. Own code exists only where nothing fits.

## Rules for every tool
- **Read-only by default.** No tool writes to Azure, the tenant or Google. `supabase` writes only with `-Write`, which an agent passes only on the user's explicit request. `gh` writes in two named cases: a PR when the user asks for one, and the issue writes of the thread workflow at the steps `../orchestrator.md` names, with no extra request: creating the thread's issue, or reopening a closed one, after the owner's yes at Start, creating the issues the owner picks at Close, setting the Status of the thread's issue, adding `Closes #N` to the thread's PR body ([Issue status](#issue-status)).
- **No production data.** The exception is Google Sheets: agents may read sheets that have been shared with the `google-sheets` service account. Their contents go into repo files only as synthetic or anonymised data, and only on request (`AGENTS.md` hard rule 4).
- **Config:** each tool keeps its config in its own git-ignored `.env`, with variables prefixed by the tool's name. A committed `.env.example` lists them. Credential files (for example the Google key JSON) live outside the repo, and `.env` holds their path.
- **Unconfigured or expired** (a missing `.env`, or a service principal secret past its 6 months) → the tool exits with a pointer to its README. The agent reports this and never invents output (hard rule 7).
- **Output is capped:** 100 rows over the last 24 h for App Insights, 500 rows for SQL and sheets. A truncated result says so. Wider ranges only on request.

## Registry
| Tool | Use it for | Form | Auth | Status | Cloud |
|---|---|---|---|---|---|
| `gh` | workflow runs, deploy and test logs, issues and their Status, labels | existing CLI, recipes below | `gh auth login` (the owner's) | ready | yes, REST only ([gh in the cloud](#gh-in-the-cloud)) |
| [`supabase`](supabase/README.md) | SQL on the Supabase **test** project | pwsh around `psql` in Docker | connection string in `.env` | ready | no ([why](supabase/README.md#cloud-setup)) |
| [`azure-app`](azure-app/README.md) | SWA and Function App status, App Insights logs in `rg-waaccount` | `az` recipes + login script | service principal: Reader on `rg-waaccount` + Log Analytics Reader | ready | no ([why](azure-app/README.md#cloud-setup)) |
| [`azure-tenant`](azure-tenant/README.md) | users, guests, RBAC, directory roles, CA policies, admin auth methods, lockout check, SWA users with roles | `az` + Microsoft Graph PowerShell recipes + login script | the owner's delegated device code, Graph read scopes, no stored secret | ready | no ([why](azure-tenant/README.md#cloud-setup)) |
| [`google-sheets`](google-sheets/README.md) | list shared sheets, their tabs, values or formulas of a range | TypeScript CLI (Node 22, `tsx`) | service account with read-only scopes, shared only on chosen sheets | ready | no ([why](google-sheets/README.md#cloud-setup)) |

**Cloud** means a Claude Code cloud session (`CLAUDE_CODE_REMOTE=true`, [ops/cloud-setup/](../../ops/cloud-setup/README.md)). Its environment holds no secret because the repo is public, so every tool that needs a credential is missing there. When a task needs one of them, say that it is not available in the cloud, link its `Cloud setup` section, and suggest running that step from a local session. Never invent its output (hard rule 7).

Why each choice was made:
- **`gh`, not an own `github` tool:** `gh` already reads runs, full and failed job logs, issues and labels.
- **The two Azure tools never share a login:** each login script sets its own `AZURE_CONFIG_DIR` under `.local/`. This keeps the owner's delegated login out of `azure-app`.
- **`azure-tenant` signs in as the owner, by device code:** reading the directory needs rights a stored secret would keep forever. Graph gets read scopes only. `az` keeps the owner's rights, so Claude Code asks before any `az` verb that changes things (`.claude/settings.json`).
- **`azure-app` uses a Reader service principal:** it can't change anything. App settings are out of reach, because listing them needs a write-level action.
- **`google-sheets` is own code:** no CLI fits, and the app's OAuth token is far too broad. A service account sees only the sheets that are shared with it.

## gh recipes
Run from the repo root; `gh` picks the repo from the git remote. All are read-only; the issue writes are under [Issue status](#issue-status).

| Need | Command |
|---|---|
| Latest runs | `gh run list --limit 10` |
| Runs of one workflow | `gh run list --workflow deploy-swa.yml --limit 5` |
| Failed runs | `gh run list --status failure --limit 10` |
| Run summary: jobs, annotations, warnings | `gh run view <run-id>` |
| Logs of failed steps only | `gh run view <run-id> --log-failed` |
| Full log of a run or one job | `gh run view <run-id> --log` / `gh run view --job <job-id> --log` |
| Open issues, optionally by label | `gh issue list --limit 20 [--label <label>] [--state all]` |
| One issue with labels | `gh issue view <n> --json number,title,state,labels,body` |
| Labels | `gh label list --limit 100` |

Job ids of a run, for `--job`:
```
gh run view <run-id> --json jobs --jq '.jobs[] | "\(.databaseId) \(.name) \(.conclusion)"'
```

- **Log retention:** GitHub keeps run logs for 90 days. For an older run, `--log` and `--log-failed` fail with `log not found`. That is a gap at GitHub, not in `gh`: say so, and don't guess what the log contained.
- **Full logs are long:** a deploy run is about 1,500 lines. Filter them (`grep -i error`, `tail`) rather than reading the whole log into context.
- **Annotations:** `gh run view` lists deprecation warnings that never fail a run, such as outdated actions. Check them when you analyse a deploy.

## gh in the cloud
In a cloud session `gh` reaches GitHub through the platform's proxy, without a token. The proxy passes REST but blocks GraphQL (403), and many `gh` subcommands use GraphQL (`gh issue`, `gh label`, `gh pr`). So in the cloud use `gh api` with the REST recipes below; locally both work. If a plain `gh` command answers 403, switch to its recipe here. Don't retry it.

`{owner}/{repo}` is filled in from the git remote. If `gh` cannot work out the repo (the cloud remote may point at the proxy), run `export GH_REPO=wasoft-wawrzynek/WaAccount` first.

```
# Latest runs (add &branch=<branch> for one branch)
gh api 'repos/{owner}/{repo}/actions/runs?per_page=10' --jq '.workflow_runs[] | "\(.id) \(.name) \(.head_branch) \(.status) \(.conclusion) \(.created_at)"'

# Runs of one workflow
gh api 'repos/{owner}/{repo}/actions/workflows/deploy-swa.yml/runs?per_page=5' --jq '.workflow_runs[] | "\(.id) \(.head_branch) \(.conclusion) \(.created_at)"'

# Failed runs
gh api 'repos/{owner}/{repo}/actions/runs?status=failure&per_page=10' --jq '.workflow_runs[] | "\(.id) \(.name) \(.head_branch) \(.created_at)"'

# Jobs of a run, with their failed steps
gh api 'repos/{owner}/{repo}/actions/runs/<run-id>/jobs' --jq '.jobs[] | "\(.id) \(.name) \(.conclusion) [\([.steps[] | select(.conclusion == "failure") | .name] | join(", "))]"'

# Log of one job, filtered (errors and warnings)
gh api 'repos/{owner}/{repo}/actions/jobs/<job-id>/logs' --allow-escape-sequences | grep -E -m 40 '##\[(error|warning)\]|error|Failed'

# Annotations of one job
gh api 'repos/{owner}/{repo}/check-runs/<job-id>/annotations' --jq '.[] | "\(.annotation_level) \(.message)"'

# Open issues with labels (add &labels=<label> to filter)
gh api 'repos/{owner}/{repo}/issues?state=open&per_page=100' --jq '.[] | select(.pull_request | not) | "#\(.number) \(.title) [\([.labels[].name] | join(", "))]"'

# One issue
gh api 'repos/{owner}/{repo}/issues/<n>' --jq '"#\(.number) \(.state) \(.title) [\([.labels[].name] | join(", "))]\n\(.body)"'

# Labels
gh api 'repos/{owner}/{repo}/labels?per_page=100' --jq '.[].name'

# Open PRs
gh api 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | "#\(.number) \(.head.ref) -> \(.base.ref) \(.title)"'
```

- **Job logs:** REST has no "failed steps only" view. Find the failed job and its steps with the jobs recipe, then filter that job's log. `--allow-escape-sequences` is needed because the log contains colour codes. The 90-day retention above applies here too.
- **The issues endpoint also returns PRs:** the `select(.pull_request | not)` filter drops them.
- **Create a PR (a write):** only when the user asks for one, after the branch is pushed. Put the body in a file first, so quotes and newlines survive:
  ```
  gh api 'repos/{owner}/{repo}/pulls' -f head='<branch>' -f base='<target branch>' -f title='<title>' -F body=@<body-file> --jq .html_url
  ```
  If the proxy refuses this too, give the user the branch name and the PR text, and let them open the PR in the GitHub app. In a cloud session the platform usually opens the PR itself; this recipe has not been tried there yet. A thread with `issue:` puts `Closes #N` in the body.
- **Check a new PR for conflicts** (always, before reporting it as ready; what to do about them: `../rules/git.md`, Pull requests). `true` = none, `false` = conflicts, `null` = GitHub is still computing, so ask again after a few seconds:
  ```
  gh api 'repos/{owner}/{repo}/pulls/<pr>' --jq '"\(.mergeable) \(.mergeable_state)"'
  ```

## Issue status
The thread workflow moves an issue's native Status (`../workflow.md`, Backlog, Issue status). Reading works over REST everywhere. Setting it needs GraphQL (`setIssueStatus`, a Preview API), so in the cloud try it once; on a 403, name the status in the leaflet for the owner and don't retry. The Status IDs are repo-specific and opaque (`IS_…`), so the recipes look them up by name: Draft, Backlog, Todo, In progress, In review, Done, Not planned, Duplicate.

```
# Status of one issue (REST, also in the cloud)
gh api 'repos/{owner}/{repo}/issues/<n>' --jq '"#\(.number) \(.state) \(.status.name)"'

# Status names and IDs of the repo
gh api graphql -f query='query($o:String!,$r:String!){repository(owner:$o,name:$r){planningStatuses(first:20){nodes{id name}}}}' -F o='{owner}' -F r='{repo}' --jq '.data.repository.planningStatuses.nodes[] | "\(.id) \(.name)"'

# Set the Status by name (a write): look up both IDs, then set
n=<n>; s='In progress'
ids=$(gh api graphql -f query='query($o:String!,$r:String!,$n:Int!){repository(owner:$o,name:$r){issue(number:$n){id} planningStatuses(first:20){nodes{id name}}}}' -F o='{owner}' -F r='{repo}' -F n=$n --jq ".data.repository | \"\(.issue.id) \(.planningStatuses.nodes[] | select(.name == \"$s\") | .id)\"")
gh api graphql -f query='mutation($i:ID!,$s:ID!){setIssueStatus(input:{issueId:$i,statusId:$s}){issue{number status{name}}}}' -f i="${ids% *}" -f s="${ids#* }" --jq '.data.setIssueStatus.issue | "#\(.number) \(.status.name)"'

# Create an issue (a write, after the owner's yes at Start or Close; body and labels: ../templates/issue.md, repeat -f 'labels[]=...' per label)
gh api 'repos/{owner}/{repo}/issues' -f title='<title>' -F body=@<body-file> -f 'labels[]=session:<cloud|local>' --jq '"#\(.number) \(.html_url)"'

# Reopen a closed issue (a write, only after the owner's yes at Start)
gh api -X PATCH 'repos/{owner}/{repo}/issues/<n>' -f state=open --jq '"#\(.number) \(.state)"'

# The branch's PR and whether its body closes the thread's issue #<n>
gh api 'repos/{owner}/{repo}/pulls?state=open&head={owner}:<branch>' --jq '.[] | "#\(.number) closes=\(.body // "" | test("(?i)closes #<n>\\b"))"'

# Add Closes #N to the PR body (a write): save the body, append the line, send it back
gh api 'repos/{owner}/{repo}/pulls/<pr>' --jq '.body // ""' > <body-file> && printf '\n\nCloses #<n>\n' >> <body-file>
gh api -X PATCH 'repos/{owner}/{repo}/pulls/<pr>' -F body=@<body-file> --jq .html_url
```

- **A misspelt status name** leaves `ids` empty (jq prints nothing when `select` matches no status), and the mutation fails. Check the name against the list above.
- **Writes in the cloud are untried:** creating or reopening an issue and changing a PR body go over REST, which the proxy passes for reads; if it refuses a write, give the owner the text to paste in the GitHub app.
- **Done is GitHub's step:** merging a PR whose body has `Closes #N` closes the issue and sets Done (#72 went to Done when #86 merged). Agents never set Done or Not planned.
