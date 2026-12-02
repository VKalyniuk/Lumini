#!/usr/bin/env bash
# /implement, Pull request: wait for an Azure DevOps PR's build policies and print each one's
# final status. It votes, completes, queues and cancels nothing. Run it in the background; the
# policy evaluations, not the lagging runs list, are what it reads.
# Usage: track-pr.sh <pr id> [timeout minutes, default 60]
# PAT (AzureDevOps:Pat user secret or AZURE_DEVOPS_EXT_PAT): scope Code (Read).
set -uo pipefail
id=$1
minutes=${2:-60}
org=https://dev.azure.com/KMGroup

if [ -z "${AZURE_DEVOPS_EXT_PAT:-}" ]; then
  AZURE_DEVOPS_EXT_PAT=$(dotnet user-secrets list --project src/Host/Kmg.Lumini.AppHost | sed -n 's/^AzureDevOps:Pat = //p')
  export AZURE_DEVOPS_EXT_PAT
fi

query="[?configuration.type.displayName=='Build'].[configuration.settings.displayName,status,context.buildId]"
deadline=$(( $(date +%s) + minutes * 60 ))
while :; do
  rows=$(az repos pr policy list --id "$id" --org "$org" --query "$query" -o tsv 2>/dev/null)
  if [ -n "$rows" ] && ! printf '%s\n' "$rows" | awk -F'\t' '$2=="queued" || $2=="running"' | grep -q .; then
    break
  fi
  if [ "$(date +%s)" -ge "$deadline" ]; then
    echo "track-pr: still pending after $minutes min"
    break
  fi
  sleep 30
done

printf '%s\n' "$rows" | awk -F'\t' '{ printf "%-50s %-10s build %s\n", $1, $2, $3 }'
if printf '%s\n' "$rows" | awk -F'\t' '$2=="rejected"' | grep -q .; then
  echo "track-pr: rejected - read the failing build's timeline and log before fixing"
  exit 1
fi
printf '%s\n' "$rows" | awk -F'\t' '$2!="approved" && $2!="notApplicable"' | grep -q . && exit 1
exit 0
