#!/usr/bin/env bash
# /implement, the wave gates in one call: restore when a project has no assets yet, then build
# the solution, test, and RepoLint check; prints only the summary lines, the full log to a file.
# With --base <sha> the tests are those of the zones changed since <sha> (RepoLint
# `tests --changed-from`, read from pipelines/test-zones.json); without it, the whole solution.
# Usage: wave-gates.sh [--base <sha>] [log file]. Exit 1 when any gate fails.
set -uo pipefail
base=
if [ "${1:-}" = "--base" ]; then
  [ -n "${2:-}" ] || { echo "usage: wave-gates.sh [--base <sha>] [log file]"; exit 2; }
  base=$2
  shift 2
fi
log=${1:-$(mktemp -t wave-gates.XXXXXX.log)}
status=0

missing=0
for project in $(git ls-files '*.csproj'); do
  [ -f "$(dirname "$project")/obj/project.assets.json" ] || missing=1
done
if [ $missing -eq 1 ]; then
  echo "restore: a project has no assets; running dotnet restore (may use the network)"
  dotnet restore Lumini.slnx -v q >>"$log" 2>&1 || { echo "restore: failed"; status=1; }
fi

if dotnet build Lumini.slnx --no-restore -m:1 -v q -nologo >>"$log" 2>&1; then
  echo "build: passed"
else
  echo "build: failed"
  grep -E ': error ' "$log" | sort -u | head -20
  echo "log: $log"
  exit 1
fi

if [ -n "$base" ]; then
  dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests --changed-from "$base" --run --no-build \
    >"$log.test" 2>&1 || status=1
else
  dotnet test Lumini.slnx --no-restore -m:1 --nologo >"$log.test" 2>&1 || status=1
fi
cat "$log.test" >>"$log"
if grep -q '^tests: none selected' "$log.test"; then
  echo "tests: none selected"
else
  # One line when green; the failing projects and tests otherwise.
  grep -E '^(Passed|Failed)!' "$log.test" | awk '
    { projects++; for (i = 1; i <= NF; i++) if ($i == "Total:") total += $(i + 1) + 0 }
    /^Failed!/ { failed = failed "\n" $0 }
    END { if (failed == "") printf "tests: passed (%d projects, %d tests)\n", projects, total
          else printf "tests: failed%s\n", failed }'
  grep -E '^\s+Failed ' "$log.test" | head -20
fi

dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- check 2>&1 | tail -5 || status=1
[ $status -eq 0 ] && echo "gates: passed" || echo "gates: failed (log: $log)"
exit $status
