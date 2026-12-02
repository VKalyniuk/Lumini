#!/usr/bin/env bash
# /implement, Integration steps 2-4 in one call: squash-merge a reviewed unit branch onto the
# spec branch, tick its task, regenerate the docs index when docs/ changed, and commit.
# Usage: integrate-task.sh <spec path> <task number, or - for a fix group> <branch> <subject> [git commit args...]
# Exit 2: a conflict outside docs/.index/ - the merge is reset and the branch goes back to its
# implementer (a Lumini.slnx entry-list conflict you resolve by hand instead, as /implement says).
set -euo pipefail
spec=$1 task=$2 branch=$3 subject=$4
shift 4

if [ -n "$(git status --porcelain --untracked-files=no)" ]; then
  echo "integrate-task: the working tree is not clean" >&2
  exit 1
fi

if ! git merge --squash "$branch" >/dev/null 2>&1; then
  conflicted=$(git diff --name-only --diff-filter=U)
  if [ -z "$conflicted" ] || echo "$conflicted" | grep -qv '^docs/\.index/'; then
    git reset --merge
    echo "integrate-task: conflict outside docs/.index/, merge reset:" >&2
    echo "$conflicted" >&2
    exit 2
  fi
fi

if [ "$task" != "-" ]; then
  if ! grep -q "^- \[ \] $task\. " "$spec"; then
    git reset --merge
    echo "integrate-task: no unticked task $task in $spec" >&2
    exit 1
  fi
  sed -i "s/^- \[ \] $task\. /- [x] $task. /" "$spec"
fi

# The index is generated: on any docs change it is rewritten, never merged by hand.
if git diff --name-only HEAD -- docs | grep -q . || git diff --name-only --cached HEAD -- docs | grep -q .; then
  dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- index >/dev/null
fi

git add -u
git commit -q -m "$subject" "$@"
git show --stat --format='%h %s' HEAD | tail -n +1
