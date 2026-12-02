# Specs

This folder is the home for **specifications**: what a change is supposed to do, written
before the change is made.

## How this differs from docs/Architecture

`docs/Architecture/` is **descriptive**. It documents the system as it is actually
implemented, and its own rule is that when the code and one of those documents disagree,
the code wins. Speculative material does not belong there. That rule covers
`docs/Architecture/` only - `CLAUDE.md` is prescriptive and the code yields to it. The
authority table in `CLAUDE.md` places all three homes.

A spec is the opposite: **prescriptive**, and speculative by definition, because it is
written before the code exists.

Keeping the two apart is what makes both usable:

| | `docs/Architecture/` | `docs/Specs/` |
|---|---|---|
| Mood | describes what is | prescribes what will be |
| Authority | the code wins | the spec wins, until merge |
| Lifetime | permanent | one change |
| Audience | anyone reading the system | whoever implements this change |

## Lifecycle

1. **Draft** - written, not yet agreed. Created by `/spec`.
2. **Accepted** - reviewed, plan and tasks filled in. `/spec-review`, then `/plan`.
3. **Implemented** - the change is merged. `/implement` closes it out.

**At merge a spec stops being authoritative.** Whatever durable rule it established moves
into `docs/Architecture/`; the spec itself moves to its stream's archive (see below) with
`Status: Implemented`. A spec is never left in place claiming to describe the system -
that is `docs/Architecture/`'s job, and a stale spec pretending otherwise is worse than no
spec at all.

## When a spec is required

Specs cost time, so they are scoped by how much of the system a change moves. Judge by
blast radius, not by line count. The tiers are defined in `CLAUDE.md`, *Spec-driven
development*; what each one fills and an example (its size budget is in *Limits*):

| Tier | Fills | Example |
|---|---|---|
| 0 | nothing - the PR description is the record | PR 67, one csproj line for a patched `Microsoft.OpenApi` |
| 1 | `Problem` through `Acceptance`; `Plan` only for more than one commit | PR 63, the `Role` aggregate with its contracts and endpoints |
| 2 | every section | cookie authentication: Domain, BFF, proxy, every endpoint |

When the tier is unclear, take the higher one. An unnecessary spec costs an hour; a
missing one costs a rewrite.

## Limits

The one home of the process's numbers. Commands, agents and the review protocol cite this
section by name and never repeat a value, so a limit changes here and nowhere else - except
the spec budget's hard limits, which RepoLint's `spec-budget` rule also holds
(`tools/Kmg.Lumini.Tools.RepoLint/Rules.cs`, `Tier1ByteBudget` and `Tier2ByteBudget`) and
which change in both places together. The `/simple` gate is the command's own
(`.claude/commands/simple.md`, *Scope gate*), as `CLAUDE.md` says.

| Limit | Value | Applied by |
|---|---|---|
| Spec budget, Tier 1 | about 10 500 bytes; hard limit 17 500 | `/spec` writes to it, `spec-reviewer` reports past it (`major` past the hard limit), RepoLint `check` fails past the hard limit |
| Spec budget, Tier 2 | about 21 000 bytes; hard limit 28 000 | the same |
| Tasks per spec | Tier 1 at most 4 tasks in 2 waves; Tier 2 at most 8 tasks in 3 waves | `/plan` |
| Task size | about 12 files or 1500 changed lines | `/plan` cuts a bigger task along a seam; `implementer` stops on one |
| Implementer context | about 250k tokens | `/plan` sizes tasks under it; `implementer` stops rather than grow past it |
| Orchestrator context | about 150k tokens, then hand over at a wave boundary | `/implement` |
| Final review rounds | at most two, the second narrow | `/implement`, `.claude/review-protocol.md` |

A spec is measured in bytes with LF line endings, not in lines, so rewrapping neither helps
nor hurts; at the usual wrap the budgets are about 150 and 300 lines. The budget is the
spec's design: `Plan`, `Tasks` and `Review`, which `/plan` and `/implement` add later, are
not counted (RepoLint `check --only spec-budget` measures exactly that), and page copy in
`<spec>.copy.md` beside the spec does not count either. Past the hard limit the spec is two
specs. The budget is chosen by the spec's `- **Tier:** 1|2` header; an active spec without
one is a `spec-budget` violation. Why the context limits are where they are is in *Cost of a run*.

## Branching and commits

**One spec, one working branch, one pull request.** The spec and everything it plans travel
together and merge together: half a spec merged is a spec nobody can trust, and a plan that
merged without its code is a plan that quietly becomes fiction.

Branch names: a spec's working branch is `spec/<spec id>-<kebab-title>` (`spec/032-...`,
`spec/Q-072-...`, `spec/LG-0NN-...`), off up-to-date `main`; a task branch of `/implement`
is `task/<spec number>-<n>`; a `/simple` change is `simple/<kebab-title>`.

Inside that branch, commits are separated by kind:

- A **spec commit** changes `docs/Specs/`. It records a decision - an answer to an open
  question, a correction, the plan itself.
- A **task commit** is one entry from `Tasks`: the code, its tests, and the tick on that
  task's checkbox. Nothing else under `docs/Specs/` moves in it.
- A **review-fix commit** carries the fixes of one group of accepted review findings, with
  their tests. Like a task commit, it touches nothing under `docs/Specs/`; the findings and
  their disposition are recorded in the spec's `Review` section by a spec commit.

A decision discovered while implementing gets a spec commit of its own, placed **before** the
task commit that relies on it. `git log` then reads the way the work actually went - decided,
then built, rather than built, then justified.

The docs index under `docs/.index/` is generated. A merge or rebase conflict in it is never
resolved by hand: take either side, run RepoLint `index`, and stage the result. A conflict
confined to entry lists in `Lumini.slnx` is resolved by keeping both sides.

## Naming and registration

Specs come in three streams, each numbered on its own:

| Stream | File | Archived to |
|---|---|---|
| Platform | `NNN-kebab-title.md` | `archive/platform/` |
| Quant | `Q-NNN-kebab-title.md` | `archive/quant/` |
| LeadGen | `LG-NNN-kebab-title.md` | `archive/leadgen/` |

Active Platform and Quant specs live directly in `docs/Specs/`. By the owner's instruction
of 2026-11-01, new active LeadGen specs live in `docs/LeadGen/specs/`; existing archives
stay where they are. A new spec takes the next free number in its stream, counting active
and archived specs of that stream alike. For LeadGen, count the new folder, legacy active
`docs/Specs/LG-*.md` and `archive/leadgen/`. An archived
spec keeps its number. Quant has its own stream by DEC-10 in
`docs/Quant/spec/07-decisions.md`.

Every spec file is registered in `Lumini.slnx` under the solution folder that mirrors its
folder on disk (`/docs/Specs/`, `/docs/LeadGen/specs/`, `/docs/Specs/archive/platform/`,
`/docs/Specs/archive/quant/` or `/docs/Specs/archive/leadgen/`), like any other tracked file - see the solution-folder rule in
`CLAUDE.md`. `/spec` and `/implement` do this for you.

The section index and RepoLint's `spec-budget` rule both cover the new LeadGen folder, as
well as legacy active `docs/Specs/LG-*.md`.

A spec whose page text is long keeps it in a sibling `<spec file name>.copy.md`, registered
and archived with the spec, so only the task and the reviewers that use the copy read it.
Size budgets and the cite-don't-restate rule are in `/spec` (`.claude/commands/spec.md`).

## Who does what

- **The main agent** designs the spec, verifies its review, reviews every task's diff and
  decides every PR approval. It writes no production code; a wording-only fix in a task's
  documentation it makes itself while landing the task. Its mechanical steps - landing a
  unit, a wave's gates, waiting for the PR's checks - are the scripts in `.claude/scripts/`.
- **Advisors** answer what the sources do not: a business, UX or design question goes to
  `product-owner`, an architecture, performance or code-organisation question to
  `tech-lead`, independent questions in parallel; only an advisor's `ESCALATE` goes to the
  user. A product decision that outlives the spec - Quant scope, or a rule every lab
  follows - also gets one row of one or two sentences in `docs/Quant/spec/07-decisions.md`,
  citing the spec; a decision about one lab only stays in the spec and, at merge, in the
  lab's architecture file. A LeadGen product decision that outlives its spec gets one row in
  `docs/LeadGen/06_Decisions.md` (`LG-DEC-NN`), citing the spec.
- **`spec-reviewer`**, which did not write the spec, reviews it before any production code,
  with `tech-lead` in parallel for a Tier 2 spec or a risky technical design.
- **`implementer` subagents** write the code. Tasks with no unmet `Depends on:` run in
  parallel, each in its own git worktree on a local task branch off the spec branch; the
  main agent lands them in task order after reviewing each diff, and completes the PR only
  when every check passed.
- The fan-outs run as the saved workflows in `.claude/workflows/`. Mechanical work - a
  `Mechanical: yes` task, a fix group of trivial findings, refuting a finding - runs on a
  cheaper model than judgement does; waiting for checks runs no model at all.

## Gates

Speed never removes a gate: the testing rules, the spec review before code, the main
agent's review of every task diff, RepoLint `check` (`CLAUDE.md`, *Documentation*) and green build and tests on
every task commit apply to every task, parallel or not.

The **final review** of the whole change before the PR is the one gate the owner opts into
per spec, with `/implement <spec> review=none|code|full` (default `none`):

- `none` - no reviewer subagents, **except `security-reviewer`**, which runs whenever the
  range selects it (`.claude/review-protocol.md`, *When and what*, the one home of the
  selection by range);
- `code` - `code-reviewer`, plus `security-reviewer` on the same condition;
- `full` - every reviewer the change selects: `code-reviewer`, `security-reviewer`,
  `ui-reviewer` and `ux-reviewer`.

At most two rounds, the second narrow. The main agent verifies every finding, asks an
advisor before fixing a serious non-trivial one, has implementers fix every accepted one,
and records each finding and its disposition in the spec's `Review` section.

## Cost of a run

Measured on Q-045..Q-064 (2026-10-26..30; tokens are every call's input and cache read, per
session with its subagents): a spec's `/implement` costs 30-190M, against 310-370M before
the cost rules of PR 158. What still inflates it:

- **A `fork` inherits the whole orchestrator context** (300-400k tokens): six forks cost 81M
  in one session and five 39M in another. Work is delegated only to a named subagent, or a
  fresh `general-purpose` agent, with a brief: the spec path, the sections to read, the
  files to change, the result wanted - never "continue from here".
- **An implementer past its context limit (*Limits*) costs more than the restart it saves**:
  Q-060's five implementers cost 165M, one reached 566k. A task is cut before it grows that
  big (`/plan`, rule 2).
- **The orchestrator's context is re-read on every call**: its peak reached 380-490k in the
  sessions that carried two or three specs. One spec per session.
- **A poll is a script, not an agent**: `.claude/scripts/track-pr.sh`.
- **A session is short**: the orchestrator hands over at a wave boundary at its context
  limit (*Limits*). The
  spec's ticked tasks and its branch are the whole state, so a fresh session loses nothing.
- **The finish is read late**: review, close-out and the PR are in
  `.claude/process/implement-finish.md`, opened only when the tasks are done.
- **Measure, do not guess**: `python -I .claude/scripts/run-cost.py <session id>` prints the
  input tokens of the main thread and of every subagent, with each one's peak; put its TOTAL
  in the PR description of every spec.

## Close-out

At merge, any durable rule the spec established moves into `docs/Architecture/` - for one
Quant lab, into that lab's file - as the rules and facts the next change needs, not as the
spec's history: measurements, review rounds and reasoning stay in the archived spec, which
is cited. The spec moves to its stream's archive.

## Pull request and merge

The same for every flow, `/simple` and `/sdd-full` alike:

- **Track** the PR with `.claude/scripts/track-pr.sh <pr id>`, run in the background. It
  only waits and reports; it never votes or completes. It exits non-zero when a policy is
  rejected, or is not approved when it stops - including one still pending at its timeout
  (default 60 minutes, the optional second argument).
- **Approve and complete it yourself**, only when every build policy is approved: review
  the PR's whole diff, then run `.claude/scripts/complete-pr.sh <pr id>`, which refuses
  while any policy is queued, running or rejected, and otherwise votes approve and completes
  with a merge commit, keeping the source branch. A failing check is fixed like any other
  defect; a PR is never completed with a failing or pending check.
- **The token** both scripts use is a PAT from the AppHost user secret `AzureDevOps:Pat`
  (or `AZURE_DEVOPS_EXT_PAT`): `track-pr.sh` needs scope Code (Read), `complete-pr.sh`
  Code (Read & write). Grant no other scope.
- **Clean up after the merge**, in the main checkout: `git switch main`, `git pull`,
  delete the merged local branch (`git branch -d <branch>`) and any task or review-fix
  branches and worktrees still left (`git worktree prune`), then `git fetch --prune`.
  Changes already in the working tree that were not part of the PR stay as they are.

## Commands

| Command | Does |
|---|---|
| `/spec <description>` | Creates a numbered spec from the template, proposes a tier, fills what it can from the code and the architecture docs. Writes no production code. |
| `/spec-review <path>` | Attacks the spec through the `spec-reviewer` subagent, which did not write it (and `tech-lead` for Tier 2): contradictions with the architecture docs, invented requirements, claims the code does not support, gaps, uncovered acceptance, size. The main agent verifies the findings and gives the verdict. |
| `/plan <path>` | Fills `Plan` and `Tasks` - commit-sized steps, each one implementer's coherent unit, each carrying the tests it must ship, within *Limits*. Sets `Status: Accepted`. |
| `/implement <path>` | Works the task list in waves through the `implement-units` workflow (`implementer` subagents), runs the final review through the `review-round` workflow as *Gates* sets it (a skeptic per finding; at most two rounds, the second narrow, `.claude/review-protocol.md`), then closes the spec out: folds durable rules into `docs/Architecture/`, lists the defaults the owner may override, archives the spec. |

Two entry points choose the flow, by tier:

| Command | Does |
|---|---|
| `/sdd-full <description or spec path>` | The whole flow above in one run: `/spec`, `/spec-review`, `/plan`, `/implement`, then the PR. For Tier 2 and for Tier 1 beyond the limits of `/simple`. |
| `/simple <description>` | The light flow for Tier 0 and small Tier 1 within its scope gate (`.claude/commands/simple.md`): no spec file, one branch, one agent, tests and RepoLint, one self-review, a PR. It refuses and points to `/sdd-full` past that gate. |

`/spec-review` is not optional decoration. The entire return on writing a spec first is
that somebody argues with it before the code exists. With one developer and an agent there
is no second reader, so that argument has to be scheduled on purpose.
