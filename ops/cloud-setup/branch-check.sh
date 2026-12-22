#!/usr/bin/env bash
# Called by session-start.sh in a cloud session: compares the checked-out branch with GitHub.
# Why: a cached environment can check out a local branch from its snapshot that is behind GitHub
# (seen 2026-12-21: GitHub at 27bb57f, the session at 09288d3, three commits of rules missing).
# At session start a branch that is only behind and has no uncommitted changes is fast-forwarded,
# the same as `git pull --ff-only` (always allowed, .agents/rules/git.md). Anything else is only
# reported. Never fails the session.
# Usage: branch-check.sh <repo dir> <hook source: startup|resume|clear|compact>
set -uo pipefail

repo=${1:?usage: branch-check.sh <repo dir> <hook source>}
source=${2:-unknown}

say() { echo "Branch check: $*"; }
g() { git -C "$repo" "$@"; }
short() { g rev-parse --short "$1"; }

if ! g rev-parse --git-dir >/dev/null 2>&1; then
  say "$repo is not a git repository, not compared with GitHub."
  exit 0
fi
if ! branch=$(g symbolic-ref --short -q HEAD); then
  say "detached HEAD at $(short HEAD), not compared with GitHub."
  exit 0
fi

if ! remote_line=$(timeout 30 git -C "$repo" ls-remote origin "refs/heads/$branch" 2>/dev/null); then
  say "GitHub not reachable; whether '$branch' is current is NOT verified. Run 'git fetch' and compare before relying on the files."
  exit 0
fi
remote_sha=${remote_line%%[[:space:]]*}
if [ -z "$remote_sha" ]; then
  say "'$branch' is not on GitHub yet (a new branch); nothing to compare."
  exit 0
fi
if [ "$(g rev-parse HEAD)" = "$remote_sha" ]; then
  say "'$branch' matches GitHub ($(short HEAD))."
  exit 0
fi

if ! timeout 60 git -C "$repo" fetch -q origin "+refs/heads/$branch:refs/remotes/origin/$branch" 2>/dev/null; then
  say "WARNING: '$branch' differs from GitHub ($(short HEAD) here, ${remote_sha:0:7} there) and the fetch failed. Tell the user before working."
  exit 0
fi
upstream="origin/$branch"
behind=$(g rev-list --count "HEAD..$upstream")
ahead=$(g rev-list --count "$upstream..HEAD")

if [ "$behind" -eq 0 ]; then
  say "'$branch' is $ahead commit(s) ahead of GitHub (not pushed yet)."
  exit 0
fi
if [ "$ahead" -gt 0 ]; then
  say "WARNING: '$branch' and GitHub have diverged ($ahead local, $behind remote commits); nothing changed. Tell the user before working."
  exit 0
fi
if [ "$source" != "startup" ]; then
  say "WARNING: '$branch' is $behind commit(s) behind GitHub; not updated mid-session. Run 'git pull --ff-only' before relying on the files."
  exit 0
fi
if [ -n "$(g status --porcelain --untracked-files=no)" ]; then
  say "WARNING: '$branch' is $behind commit(s) behind GitHub, but has uncommitted changes; nothing changed. Tell the user before working."
  exit 0
fi

old=$(short HEAD)
if ! g merge --ff-only -q "$upstream" >/dev/null 2>&1; then
  say "WARNING: '$branch' is $behind commit(s) behind GitHub and the fast-forward failed (untracked files in the way?); nothing changed. Tell the user before working."
  exit 0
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
exit 0
