# Cloud setup

Prepares a Claude Code cloud environment (claude.ai/code, also from the phone) so an agent can run a thread of any track on this repo, over several sessions: code, `dotnet test` incl. `Category=Db`, `npm test`, `npm run lint`, `npm run build`, push to a branch, PR. It is an operator tool for you: you create the environment and paste the script by hand.

The repo is public. Nothing here or in the environment settings is a secret: the cloud runs on synthetic data only, and the tools that need credentials (`supabase`, `azure-app`, `azure-tenant`, `google-sheets`) are not available there. `gh` works through the platform's GitHub proxy without a token.

## What is installed and why
| Part | Source | Why |
|---|---|---|
| .NET 10 SDK | `setup.sh`, Microsoft's `dotnet-install.sh` into `/usr/share/dotnet` | the image has no .NET; the backend and its tests need it |
| PowerShell 7.6 | `setup.sh`, `dotnet tool install PowerShell` (NuGet) | repo scripts (`dev-up`, agent tools) are `pwsh`; pinned to 7.6 because it runs on .NET 10, like the SDK above |
| `postgres` password `postgres` | `setup.sh` | `Category=Db` tests log in over TCP, as in CI; a throwaway VM with synthetic data, so not a secret |
| Postgres running | `session-start.sh`, a `SessionStart` hook in `.claude/settings.json` | the environment snapshot keeps files, not running processes |
| Branch matches GitHub, open threads listed | `branch-check.sh`, called by the same hook | the snapshot can hold an old copy of the branch, and the platform can start on a branch of its own (see "Stale checkout") |
| Node 22, Postgres 16, `gh` | the cloud image | `setup.sh` only checks Node and Postgres are there |
| Docker CLI only | the cloud image | the daemon is not running, so `dev-up` stops at its Docker check (see "Limits") |

`session-start.sh` does nothing unless `CLAUDE_CODE_REMOTE=true`, so local sessions are unaffected.

## Create the environment
Works the same in a desktop browser and in the phone app; on a computer it is easier to paste the script.
1. claude.ai/code → the **Cloud** ▾ menu under the prompt box → add an environment (an existing one has a settings icon in the same menu). The environment belongs to your account; the repo is picked per session in the menu next to it.
2. **Network access:** Limited (the default). If `setup.sh` fails at the .NET step, add the domains the error points to (`dot.net`, `builds.dotnet.microsoft.com`) and run it again.
3. **Environment variables** (none is a secret; they are not masked):
   ```
   WAACCOUNT_TEST_DB=Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres
   WAACCOUNT_TEST_DB_REQUIRED=true
   ```
   The second one makes `Category=Db` tests fail, not skip, when Postgres is down, as in CI.
4. **Setup script:** paste the whole of `setup.sh`. Never add a secret to it or to the variables.

## Re-paste after a change
`setup.sh` carries `SETUP_VERSION=<date>`; bump it with every change. The script writes it to `/etc/waaccount-cloud-setup-version`, and at session start the hook compares it with the repo copy. On a mismatch the agent sees a "Cloud setup MISMATCH" line and asks you to paste the current file again.

## Stale checkout
The environment snapshot is taken after setup and reused for about two days, and it can hold a local copy of the branch. Seen on 2026-12-21: GitHub had `27bb57f`, but the session checked out the snapshot's `feature/agentic-workspace` at `09288d3` and worked with rules three commits old. Seen on 2026-12-23: the platform started a session on its own `claude/<name>` branch, made from such an old copy and not on GitHub, so the plain comparison had nothing to compare.
- **What the hook does:** at session start (`source: startup`) `branch-check.sh` fetches all branches. It compares the current branch with GitHub. A branch that is only behind and has no uncommitted changes is fast-forwarded, the same as `git pull --ff-only`, which agents may always run (`.agents/rules/git.md`). The hook names the instruction files that changed, so the agent re-reads them. Ahead, diverged, uncommitted changes, an unreachable GitHub, or a resumed or compacted session: it only reports, with a `WARNING` where the agent must tell you. A branch not on GitHub: it says whether the branch has commits of its own or uncommitted changes, which GitHub branch it was made from (the closest one that carries no open cloud thread, not even a copy, so a `start` never pulls in another thread) and how far behind that is. Last it lists the open cloud threads on GitHub: branches with a `work/<slug>/state.md` whose `status` is not `closed` (no umbrella threads, no copies on a branch other than the thread's own `branch:`).
- **What the agent does:** the hook runs before your first message, so it cannot tell `continue` from `start` and switches nothing. The agent acts on its lines first (`.agents/orchestrator.md`, Right branch in the cloud). On `continue` with exactly one open thread on another branch and nothing of its own on the current one, it switches to the thread's branch and pulls without asking. With commits of its own or several threads, it asks. On `start` from a branch that is behind, it fast-forwards first.
- **Limit:** `CLAUDE.md` and `.claude/settings.json` load before the hook runs. After a fast-forward or switch the agent re-reads the instruction files, but the hooks and permissions stay those of the old copy for that session.
- **After adding or changing `branch-check.sh`:** the hook runs from the snapshot's copy of the repo, so the snapshot must be rebuilt: bump `SETUP_VERSION` in `setup.sh` with the change. The next session then shows "Cloud setup MISMATCH", and re-pasting the script rebuilds the snapshot with the new hook.
- **By hand:** ask the agent for `git log --oneline -1` and `git ls-remote origin <branch>`; if they differ, `git pull --ff-only`, then re-read `AGENTS.md` and `.agents/`.

## In a session
- **`psql`:** `WAACCOUNT_TEST_DB` is a .NET connection string that `psql` cannot read; use `psql "host=localhost port=5432 dbname=postgres user=postgres password=postgres"`.
- **Branch and PR:** the session starts on the branch you pick in the menu; the platform may put it on its own `claude/<name>` branch. At `start` the agent suggests where the thread's work goes (from `main`: a new branch; from any other branch: this one for a Fix, a new one from it for Lite or Full) and asks; your answer becomes the thread's `branch:` (`.agents/orchestrator.md`, Start). Seen in the 2026-12-20 acceptance run: the platform pushed to its own `claude/<name>` branch, not to a branch named in the chat, and opened the PR itself. Seen on 2026-12-22: session commits pushed to another branch (`feature/<slug>`) reached GitHub; if a push is refused, the agent says so, and you start a new session on the thread's branch. The test workflows (`pr-*-tests.yml`) run only on PRs into `main`, so a PR into a feature branch shows only `pr-no-thread-files.yml`; the cloud test results are the evidence there.

## Continue a thread
A thread started in the cloud is carried by its branch (`branch:` in its `state.md`): each session commits `work/<slug>/` with its work and pushes it there (why: `.agents/workflow.md`, Thread folder). A Fix that starts and closes in one session commits no thread files.
1. Nothing to do at session end: the agent commits and pushes every turn's changes, thread folder included, to the thread's branch on its own (`.agents/rules/git.md`, Cloud sessions), and the closing leaflet names the commit. If it reports a refused push, the thread files exist only in that VM: follow its suggestion before you leave.
2. Start the next session on that branch: pick it in the branch menu next to the repo, then say `continue`. If the session lands elsewhere (a platform `claude/<name>` branch, or you picked another one), the agent switches to the thread's branch on its own when it is the only open cloud thread and the current branch has nothing of its own. Otherwise it lists what it found and asks (Stale checkout, above).
3. The PR stays red on `pr-no-thread-files.yml` while the thread is open, with a notice that its commits touched `work/`. Close deletes `work/<slug>/` in its commit; then the check turns green and you squash-merge (`.agents/rules/git.md`). With "Automatically delete head branches" on in the repo settings, the branch and the thread files on it go away after the merge.
4. A thread on an existing branch that carries other work (e.g. `feature/*`) leaves its files in that branch's history: that branch's own PR must be squash-merged as well.

Not verified yet: whether the branch menu offers `claude/<name>` branches, and whether a session started on one pushes back to it or to a new `claude/...` branch. If it is a new one, its PR carries the earlier sessions' commits too; close the older PR and continue from the newest branch.

## Limits
- **No `dev-up`:** the image has the Docker CLI but no running daemon. `service docker start` fails (`ulimit: Operation not permitted`); `dockerd` started in the background runs, but dies when the command that started it ends. `dev-up` also needs `func` (Azure Functions Core Tools), which is not installed. Tracked in [docs/deferred/cloud-dev-up.md](../../docs/deferred/cloud-dev-up.md).

## When it fails
- Setup fails and names the part (`[waaccount-setup] FAILED: ...`); nothing half-built is cached. Fix the cause (usually a domain in the network allowlist) and run it again.
- "Postgres did NOT start" at session start: the `Category=Db` tests will fail; ask the agent to run `service postgresql status`.
