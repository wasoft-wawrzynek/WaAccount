#!/usr/bin/env bash
# Called by session-start.sh in a cloud session: compares the checked-out branch with GitHub and, at
# startup, lists the open cloud threads on GitHub so the agent can get onto the right branch.
# Why: a cached environment can check out a local branch from its snapshot that is behind GitHub
# (seen 2026-12-21: GitHub at 27bb57f, the session at 09288d3, three commits of rules missing), and
# the platform can start a session on a branch of its own made from such an old copy (2026-12-23).
# At session start a branch that is only behind and has no uncommitted changes is fast-forwarded,
# the same as `git pull --ff-only` (always allowed, .agents/rules/git.md). Anything else is only
# reported: the hook runs before the user's first message, so it cannot tell `continue` from `start`;
# the agent acts on these lines (.agents/orchestrator.md, Session open). Never fails the session.
# Usage: branch-check.sh <repo dir> <hook source: startup|resume|clear|compact>
set -uo pipefail

repo=${1:?usage: branch-check.sh <repo dir> <hook source>}
source=${2:-unknown}

say() { echo "Branch check: $*"; }
g() { git -C "$repo" "$@"; }
short() { g rev-parse --short "$1"; }
dirty() { [ -n "$(g status --porcelain --untracked-files=no)" ]; }

# Remote branch names from the last fetch, without origin/HEAD.
remote_branches() {
  g for-each-ref --format='%(refname)' refs/remotes/origin | sed -n 's|^refs/remotes/origin/||p' | grep -vx HEAD
}

# A branch that is not on GitHub: does it have commits of its own, and which GitHub branch is it
# made from? Taken as the GitHub branch with the fewest commits not in it, then the fewest ahead.
# Branches that carry an open cloud thread, a copy included, are left out: on `start` the agent
# pulls the "made from" branch, which would bring that thread's commits and work/ folder along.
report_local_branch() {
  local branch=$1 best="" best_own=0 best_behind=0 name own behind changes="" skipped=0
  dirty && changes=", has uncommitted changes"
  while IFS= read -r name; do
    if [ -n "$(thread_lines "$name" copies)" ]; then skipped=$((skipped + 1)); continue; fi
    own=$(g rev-list --count "origin/$name..HEAD" 2>/dev/null) || continue
    behind=$(g rev-list --count "HEAD..origin/$name" 2>/dev/null) || continue
    if [ -z "$best" ] || [ "$own" -lt "$best_own" ] || { [ "$own" -eq "$best_own" ] && [ "$behind" -lt "$best_behind" ]; }; then
      best=$name best_own=$own best_behind=$behind
    fi
  done < <(remote_branches)
  if [ -z "$best" ] && [ "$skipped" -gt 0 ]; then
    say "'$branch' is not on GitHub$changes; made from: no base found ($skipped GitHub branch(es) with an open cloud thread left out)."
  elif [ -z "$best" ]; then
    say "'$branch' is not on GitHub (a new branch)$changes; no GitHub branch to compare it with."
  elif [ "$best_own" -eq 0 ]; then
    say "'$branch' is not on GitHub: no commits of its own$changes; made from 'origin/$best', $best_behind commit(s) behind it."
  else
    say "'$branch' is not on GitHub: $best_own commit(s) of its own$changes; made from 'origin/$best', $best_behind commit(s) behind it."
  fi
}

compare_branch() {
  local branch=$1 remote_line remote_sha upstream behind ahead old changed
  if ! remote_line=$(timeout 30 git -C "$repo" ls-remote origin "refs/heads/$branch" 2>/dev/null); then
    say "GitHub not reachable; whether '$branch' is current is NOT verified. Run 'git fetch' and compare before relying on the files."
    return
  fi
  remote_sha=${remote_line%%[[:space:]]*}
  if [ -z "$remote_sha" ]; then
    if [ "$fetched" = yes ]; then report_local_branch "$branch"; else say "'$branch' is not on GitHub yet (a new branch); nothing to compare."; fi
    return
  fi
  if [ "$(g rev-parse HEAD)" = "$remote_sha" ]; then
    say "'$branch' matches GitHub ($(short HEAD))."
    return
  fi

  if ! timeout 60 git -C "$repo" fetch -q origin "+refs/heads/$branch:refs/remotes/origin/$branch" 2>/dev/null; then
    say "WARNING: '$branch' differs from GitHub ($(short HEAD) here, ${remote_sha:0:7} there) and the fetch failed. Tell the user before working."
    return
  fi
  upstream="origin/$branch"
  behind=$(g rev-list --count "HEAD..$upstream")
  ahead=$(g rev-list --count "$upstream..HEAD")

  if [ "$behind" -eq 0 ]; then
    say "'$branch' is $ahead commit(s) ahead of GitHub (not pushed yet)."
    return
  fi
  if [ "$ahead" -gt 0 ]; then
    say "WARNING: '$branch' and GitHub have diverged ($ahead local, $behind remote commits); nothing changed. Tell the user before working."
    return
  fi
  if [ "$source" != "startup" ]; then
    say "WARNING: '$branch' is $behind commit(s) behind GitHub; not updated mid-session. Run 'git pull --ff-only' before relying on the files."
    return
  fi
  if dirty; then
    say "WARNING: '$branch' is $behind commit(s) behind GitHub, but has uncommitted changes; nothing changed. Tell the user before working."
    return
  fi

  old=$(short HEAD)
  if ! g merge --ff-only -q "$upstream" >/dev/null 2>&1; then
    say "WARNING: '$branch' is $behind commit(s) behind GitHub and the fast-forward failed (untracked files in the way?); nothing changed. Tell the user before working."
    return
  fi
  say "STALE CHECKOUT FIXED: '$branch' was $behind commit(s) behind GitHub (cached environment) and is fast-forwarded $old -> $(short HEAD)."
  changed=$(g diff --name-only "$old" HEAD -- AGENTS.md CLAUDE.md .agents .claude)
  if [ -n "$changed" ]; then
    say "These instruction files changed; re-read them before acting, even if their old text is already in context:"
    g diff --name-only --line-prefix='  ' "$old" HEAD -- AGENTS.md CLAUDE.md .agents .claude
    if grep -qx '.claude/settings.json' <<<"$changed"; then
      say "'.claude/settings.json' changed: this session still runs with the old hooks and permissions; tell the user."
    fi
  fi
}

# Open cloud threads on one GitHub branch, one line each: work/<slug>/state.md committed on it,
# status not closed. Umbrella threads are left out (never resolved directly). A copy on a branch
# other than its own `branch:` (e.g. a branch made from the thread's branch) is left out when the
# thread's branch is on GitHub, unless mode is `copies`. Reads origin/<branch>, so it needs the
# fetch of all branches.
thread_lines() {
  local name=$1 mode=${2:-} file slug front status stage kind own
  while IFS= read -r file; do
    [[ $file == work/*/state.md ]] || continue
    slug=${file#work/}; slug=${slug%/state.md}
    front=$(g show "origin/$name:$file" 2>/dev/null | tr -d '\r' | sed -n '1{/^---$/!q};2,/^---$/p')
    status=$(sed -n 's/^status:[[:space:]]*//p' <<<"$front" | head -n 1)
    stage=$(sed -n 's/^stage:[[:space:]]*//p' <<<"$front" | head -n 1)
    kind=$(sed -n 's/^kind:[[:space:]]*//p' <<<"$front" | head -n 1)
    own=$(sed -n 's/^branch:[[:space:]]*//p' <<<"$front" | head -n 1)
    [ "$status" = closed ] && continue
    [[ $kind == umbrella* ]] && continue
    if [ -n "$own" ] && [ "$own" != "$name" ]; then
      if g show-ref -q --verify "refs/remotes/origin/$own"; then
        [ "$mode" = copies ] && echo "  $name  $slug  (a copy; its branch: '$own')"
        continue
      fi
      echo "  $name  $slug  stage: ${stage:-?}, status: ${status:-?} (its branch: '$own' is not on GitHub)"
    else
      echo "  $name  $slug  stage: ${stage:-?}, status: ${status:-?}"
    fi
  done < <(g ls-tree -r --name-only "origin/$name" -- work 2>/dev/null)
}

list_threads() {
  local name line lines=()
  while IFS= read -r name; do
    while IFS= read -r line; do lines+=("$line"); done < <(thread_lines "$name")
  done < <(remote_branches)
  if [ "${#lines[@]}" -eq 0 ]; then
    say "no open cloud threads on GitHub."
  else
    say "open cloud threads on GitHub: ${#lines[@]} (branch, thread, stage)."
    printf '%s\n' "${lines[@]}"
  fi
}

if ! g rev-parse --git-dir >/dev/null 2>&1; then
  say "$repo is not a git repository, not compared with GitHub."
  exit 0
fi

fetched=no
if [ "$source" = "startup" ]; then
  if timeout 60 git -C "$repo" fetch -q --prune origin '+refs/heads/*:refs/remotes/origin/*' 2>/dev/null; then
    fetched=yes
  else
    say "fetching all branches from GitHub failed; open cloud threads are NOT listed."
  fi
fi

if branch=$(g symbolic-ref --short -q HEAD); then
  compare_branch "$branch"
else
  say "detached HEAD at $(short HEAD), not compared with GitHub."
fi

[ "$fetched" = yes ] && list_threads
exit 0
