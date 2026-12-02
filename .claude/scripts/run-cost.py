"""Cost of a Claude Code session: per-call input (fresh + cache), summed for the main thread,
each subagent and workflow; deduplicated by message id. Prints one table.

Usage: python -I .claude/scripts/run-cost.py <session id or path to the .jsonl> [--projects DIR]
A bare session id is looked up in Claude Code's projects folder of this checkout, derived from
the repository path as Claude Code names it (every character other than a letter or a digit
becomes "-"); --projects DIR overrides it. The session's subagents are read from
<session>/subagents/**.jsonl next to the transcript.
"""
import json
import re
import sys
from pathlib import Path

TOP = 12
REPO = Path(__file__).resolve().parents[2]
DEFAULT_PROJECTS = Path.home() / ".claude" / "projects" / re.sub(r"[^A-Za-z0-9]", "-", str(REPO))


def tally(path):
    seen, total, peak, calls, out = set(), 0, 0, 0, 0
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        try:
            entry = json.loads(line)
        except ValueError:
            continue
        message = entry.get("message")
        if not isinstance(message, dict) or "usage" not in message:
            continue
        key = message.get("id") or entry.get("uuid")
        if key in seen:
            continue
        seen.add(key)
        usage = message["usage"]
        call = (usage.get("input_tokens", 0) + usage.get("cache_creation_input_tokens", 0)
                + usage.get("cache_read_input_tokens", 0))
        total += call
        peak = max(peak, call)
        calls += 1
        out += usage.get("output_tokens", 0)
    return total, peak, calls, out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if not args:
        sys.exit(__doc__)
    projects = DEFAULT_PROJECTS
    if "--projects" in sys.argv:
        projects = Path(sys.argv[sys.argv.index("--projects") + 1])
    target = Path(args[0])
    if not target.suffix:
        target = projects / (args[0] + ".jsonl")
    if not target.is_file():
        sys.exit(f"run-cost: no transcript at {target}; pass the .jsonl path or --projects DIR")
    files = [("main", target)]
    sub_dir = target.with_suffix("")
    if sub_dir.is_dir():
        files += [(str(p.relative_to(sub_dir)), p) for p in sorted(sub_dir.rglob("*.jsonl"))]
    rows = []
    for name, path in files:
        rows.append((name,) + tally(path))
    grand = sum(r[1] for r in rows)
    rows = rows[:1] + sorted(rows[1:], key=lambda r: -r[1])
    shown, rest = rows[:TOP], rows[TOP:]
    print(f"{'thread':60} {'calls':>6} {'input M':>9} {'peak k':>8} {'output k':>9}")
    for name, total, peak, calls, out in shown:
        print(f"{name[:60]:60} {calls:6} {total / 1e6:9.2f} {peak / 1e3:8.0f} {out / 1e3:9.1f}")
    if rest:
        print(f"{'(' + str(len(rest)) + ' smaller threads)':60} {sum(r[3] for r in rest):6} "
              f"{sum(r[1] for r in rest) / 1e6:9.2f}")
    print(f"{'TOTAL':60} {'':6} {grand / 1e6:9.2f}")


main()
