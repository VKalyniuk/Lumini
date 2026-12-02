---
description: Work a spec's task list, review the whole change, then close the spec out
argument-hint: <path to the spec> [task number] [review=none|code|full]
---

Implement the spec at: $ARGUMENTS

If a task number is given, do only that task. Otherwise work the whole task list.

`review=` picks the final review; **the default is `none`**. What each mode runs is in
`docs/Specs/README.md`, *Gates*, and which reviewers a range selects in
`.claude/review-protocol.md`, *When and what*. With `none` and no `security-reviewer`
selected, go straight to *Close-out* and write in the spec's `Review` section one line:
"Not reviewed: review=none (owner's default)".

The rest of *Review* applies to whichever reviewers ran. Your review of every task diff
(*Integration*), RepoLint `check` (`CLAUDE.md`, *Documentation*) and green build and tests apply in every mode
(`docs/Specs/README.md`, *Gates*).

You are the integrator, not the implementer: each task is written by a subagent, and you
review its diff before it lands. Work on the spec's branch in the main checkout; it must be
clean before every integration. Everything still lands as one spec branch and one PR.

Two saved workflows in `.claude/workflows/` do the fan-outs for you: `implement-units` runs
the implementers of a wave or of a fix round, `review-round` runs the reviewers of a round and
has each finding refuted by a skeptic before you see it. They return structured reports; the
judgement - every diff review, every triage, every decision - stays with you. Keep your own
context for that: do not read an implementer's worktree, a reviewer's screenshots or a full
test log when the report already says what you need.

Your context is re-read on every turn, so it is the largest single cost of a run:

- **One spec per session.** Start `/implement` in a fresh session (`/clear` first) and do not
  carry a second spec into it; finish one spec's PR before the next spec's `/implement`.
- **No `fork`, no polling agent.** A fork inherits your whole context, which is the cost this
  list exists to avoid. Anything you delegate besides the workflows - the docs close-out, a
  lookup - goes to a fresh `general-purpose` or `Explore` agent with a brief of the spec path,
  the sections and files, and the result wanted. PR checks are `track-pr.sh`, never an agent.
- **Hand over at a wave boundary at the orchestrator context limit** (`docs/Specs/README.md`,
  *Limits*). When your context passes it, say so and continue in a fresh session: the spec's
  ticked tasks and the branch are the whole state, so nothing needs carrying over. A run is
  several short sessions, not one long one - every turn re-reads the whole session.
- **Read the spec by section.** Read `Tasks` and the sections a decision needs, by heading,
  not the whole file again for each wave.
- **Review a diff by file.** `git diff --stat HEAD...<branch>` first, then the files that
  carry the logic; a generated, mirrored or test-data file needs only its stat line. A test
  file you read by its test names and the asserts a doubt needs, not whole.
- **Do not re-read what an implementer read.** For a diff you need the task's line and the
  spec sections it is judged against, read once for the run; the precedent files the
  implementer followed (an earlier lab's run, its tests) you open only to settle a doubt.
- **Never grep `docs/Specs/archive/`, `docs/Quant/spec/07-decisions.md` or a whole
  `docs/Architecture/` file for a topic.** Look the ID or heading up in `docs/.index/` and read
  that range (`CLAUDE.md`, *Documentation*).
- **Batch the mechanics.** Every call re-reads your whole context, so the mechanical steps
  are one call each: `.claude/scripts/integrate-task.sh` lands a unit, `wave-gates.sh` runs a
  wave's gates, `track-pr.sh` waits for the PR's checks. Read their summary, not their logs.

## Waves

A task is **ready** when it is unticked and every task in its `Depends on:` is ticked. Take
the ready tasks and the current spec-branch commit (`git rev-parse HEAD`) as the base - note
it as the **wave base**: the wave's gates test the zones changed since it - and run the
`implement-units` workflow once for the wave, with `args`:

```
{ spec: "<spec path>", base: "<sha>",
  units: [ { kind: "task", id: "3", branch: "task/<spec number>-3",
             brief: "<the task's line from Tasks, verbatim>", mechanical: false }, ... ] }
```

`mechanical: true` for a task marked `Mechanical: yes` in the spec - the workflow runs it on
Sonnet; everything else runs on the implementer's own model. The `implementer` definition
carries the rest: its own worktree, restore, the `CLAUDE.md` rules, the tests `Acceptance`
assigns, green build and the touched zones' tests, one commit on its branch, nothing under
`docs/Specs/`, no push - and to stop and report when the code contradicts the spec.

A contradiction (`stopped` not `no` in the report) is yours to settle: decide it (asking
`product-owner` or `tech-lead` as `/spec` does), record it in a spec commit on the spec
branch, and restart the task from the new base. A spec that was silently diverged from taught
nobody anything.

## Integration

Integrate the wave's tasks **in task-number order**, one at a time:

1. Review the diff, `git diff HEAD...task/<spec number>-<task number>`, against the task,
   the spec and `CLAUDE.md`: scope, layering, the tests `Acceptance` assigned, nothing
   unrelated. Anything wrong goes back to the same task as a new `implement-units` run
   with **all** the wave's findings for that task in `brief` at once - never one round trip
   per finding, and never a round trip for a fix of a few lines you can see (below) and the task's branch head as `base`; it fixes and
   re-commits on its branch. **One exception:** a wording-only fix in documentation, or a fix of at most five lines in
   code or tests that needs no judgement (a typo in a name, a missing `using`, an off-by-one the
   diff makes plain) - not a spec's design - you make yourself, after step 4, by amending the
   task's own commit (local, never pushed) and naming the fix in its message; a round trip
   to the implementer costs more than the fix.
2. `git merge --squash task/<spec number>-<task number>` onto the spec branch. A conflict
   confined to entry lists in `Lumini.slnx` you resolve by keeping both sides, and one in
   the generated `docs/.index/` by re-running RepoLint `index`. Any other
   conflict: `git reset --merge`, and send the task back to rebase its branch onto the
   current spec-branch head and re-run its build and tests.
3. Tick the task's checkbox in the spec.
4. Commit the task's code, tests and checkbox, nothing else - one task, one commit, its
   message naming the spec and the task (`feat(web): ... (spec 029, task 9)`).

Steps 2-4 are one call, `.claude/scripts/integrate-task.sh <spec> <task number> <branch>
"<subject>" -m "<trailer>"` (`-` for the task number of a review-fix group): it
squash-merges, ticks the task, regenerates `docs/.index/` when `docs/` changed (an index
conflict included) and commits. Its exit 2 is *any other conflict*, the merge already reset;
a `Lumini.slnx` entry-list conflict also stops it, and you resolve that one by hand as step 2
says.

When the wave's last task is committed, run `dotnet build Lumini.slnx --no-restore -m:1`,
then the tests of the zones the wave touched and RepoLint `check` **once for the wave** -
one call, `.claude/scripts/wave-gates.sh --base <wave base>`, which restores first when a
project has no assets yet (a spec worktree that was never built) and says so, and selects the
tests with RepoLint `tests --changed-from <wave base> --run --no-build`
(`pipelines/test-zones.json`); a wave that touched no zone prints `tests: none selected`. The
whole solution's tests run once, before the final review (`implement-finish.md`). Each implementer
already built the solution and ran its zones' tests from the same base, so a red wave means
two tasks that are green alone are red together: bisect by resetting the wave's commits one
by one (`git reset --hard <sha>` to the last green one, re-apply the rest with
`git cherry-pick`), send the task that broke it back with the output, and re-run the wave's
build and tests after its fix lands. A one-task wave needs no bisection.

Then remove the wave's worktrees and task branches, and start the next wave from the new
head. Task branches are local scaffolding; they are never pushed.

## Review, close-out and pull request

When every task is ticked and the wave gates are green, read `.claude/process/implement-finish.md`
and follow it: *Review*, *Triage*, *Fixes*, *Close-out* and *Pull request*. Do not read it
earlier - its 9 KB would be re-read on every turn of the waves.
