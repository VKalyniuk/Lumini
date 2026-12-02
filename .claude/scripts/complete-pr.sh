#!/usr/bin/env bash
# /implement, Pull request: approve and complete an Azure DevOps PR with a merge commit, keeping
# the source branch - but only when every build policy is approved. A queued, running or rejected
# policy refuses the PR before any vote. Run it after track-pr.sh has exited 0.
# Usage: complete-pr.sh <pr id>
# PAT (AzureDevOps:Pat user secret or AZURE_DEVOPS_EXT_PAT): scope Code (Read & write).
set -uo pipefail
id=${1:?usage: complete-pr.sh <pr id>}
case $id in *[!0-9]*) echo "complete-pr: pr id must be a number" >&2; exit 2 ;; esac
org=https://dev.azure.com/KMGroup

if [ -z "${AZURE_DEVOPS_EXT_PAT:-}" ]; then
  AZURE_DEVOPS_EXT_PAT=$(dotnet user-secrets list --project src/Host/Kmg.Lumini.AppHost | sed -n 's/^AzureDevOps:Pat = //p')
  export AZURE_DEVOPS_EXT_PAT
fi

query="[?configuration.type.displayName=='Build'].[configuration.settings.displayName,status]"
rows=$(az repos pr policy list --id "$id" --org "$org" --query "$query" -o tsv) || exit 1
if [ -z "$rows" ]; then
  echo "complete-pr: no build policy found on PR $id - refusing" >&2
  exit 1
fi
if printf '%s\n' "$rows" | awk -F'\t' '$2!="approved" && $2!="notApplicable"' | grep -q .; then
  echo "complete-pr: not every build policy is approved - refusing" >&2
  printf '%s\n' "$rows" >&2
  exit 1
fi

az repos pr set-vote --id "$id" --vote approve --org "$org" -o none || exit 1
az repos pr update --id "$id" --status completed --squash false --delete-source-branch false \
  --org "$org" -o none || exit 1

# Completion is queued; wait up to two minutes for the merge.
for _ in $(seq 1 24); do
  state=$(az repos pr show --id "$id" --org "$org" --query "[status,mergeStatus,lastMergeCommit.commitId]" -o tsv)
  case $state in completed*) break ;; esac
  sleep 5
done
echo "complete-pr: $state"
case $state in completed*succeeded*) exit 0 ;; *) exit 1 ;; esac
