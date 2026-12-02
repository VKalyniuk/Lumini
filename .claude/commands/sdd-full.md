---
description: Full spec-driven flow - spec, spec review, plan, multi-agent implement, final review, close-out
argument-hint: <what the change should do, or the path of an existing spec> [review=none|code|full]
---

Run the full spec-driven flow for: $ARGUMENTS

This command only orchestrates; it adds no rules of its own. Each step is the command of the
same name, and where this file and one of them disagree, that command wins
(`docs/Specs/README.md`, *Commands*).

Use it for Tier 1 beyond the `/simple` limits and for Tier 2. When the tier is unclear, take
the higher one (`CLAUDE.md`, *Spec-driven development*). Tier 0 is not run here: use `/simple`.

Steps, without check-ins between them; stop only on an advisor's `ESCALATE` or a contradiction
you cannot settle from the spec, `CLAUDE.md` and the architecture docs:

1. If the argument is an existing spec path, start at the step its `Status` says: `Draft` at
   step 2, `Accepted` at step 4. Otherwise run `/spec <description>`. If it decides Tier 0,
   stop and say so: the change belongs to `/simple`.
   The spec's working branch is `spec/<spec id>-<kebab-title>` (`docs/Specs/README.md`,
   *Branching and commits*), off up-to-date `main`.
2. `/spec-review <spec path>`; fix the spec until the verdict is clean.
3. `/plan <spec path>`.
4. `/implement <spec path>`, passing `review=` through when the user gave it (default `none`).
   It lands the tasks, runs the final review, opens the PR and closes the spec out.
5. Track, approve, complete and clean up after the PR as `docs/Specs/README.md`, *Pull
   request and merge*, says.

One spec per session: start `/sdd-full` in a fresh session (`/clear` first). Delegate only to
named subagents or fresh agents with a brief, never a `fork` (`docs/Specs/README.md`, *Cost of
a run*).
