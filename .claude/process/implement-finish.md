# /implement - review, close-out and pull request

Read by `/implement` only when every task is ticked and the wave gates are green; not before.
The waves and integration are in `.claude/commands/implement.md`.

## Review

When every task is ticked and the spec branch builds and tests green, review the whole change
before the close-out. The reviewers are read-only subagents that follow
`.claude/review-protocol.md`; they report to you, and you decide. **At most two rounds, and
the second is narrow.**

### Round 1

Before the round, run `.claude/scripts/wave-gates.sh` without `--base`: the build, RepoLint
`check` and the one whole-solution test run of the spec (`dotnet test Lumini.slnx`), which
the waves, testing only their zones, did not do. A red run is fixed like a red wave before
any reviewer starts.

1. **Pick the reviewers** by what the range (`git merge-base origin/main HEAD` to `HEAD`)
   touches, as the protocol's *When and what* says, then keep those the `review=` mode
   allows (above). A range with no change under `src/` needs no review; say so in the
   spec's `Review` section.
2. **Start the app for UI and UX** - `dotnet run --project src/Host/Kmg.Lumini.AppHost` in the
   background, built from the spec branch - and note the base URL of the BFF that serves the
   changed pages. If it does not start, run the round anyway from the code and record why.
   Stop it after the round.
3. **Run the `review-round` workflow** with `args`:

   ```
   { spec: "<spec path>", branch: "<spec branch>", round: 1, range: "<base>..<head>",
     reviewers: ["code", "ui", "ux"], baseUrl: "<url or null>" }
   ```

   It runs the reviewers in parallel and then a Sonnet skeptic per finding, which reads the
   cited place and follows the scenario; a finding comes back with `verified: { holds,
   evidence }`. A refuted finding is still listed - you decide, the skeptic only reports.

### Triage

Every finding is a claim, not an order. For each one:

1. **Verify it** - a finding the skeptic confirmed you spot-check at the place it cites; one it
   refuted you read in full before accepting. Reject a false one, one about code the change
   did not touch, or one that argues with a recorded decision, with a one-line reason. A
   reviewer that argues with the spec is a decision for its advisor, not a fix.
2. **Ask before fixing what is serious and not trivial** - a blocker or major whose fix is not
   obvious (`trivial: false`), carries `ask`, or would change behaviour the spec states, an SDK
   contract, a persistence shape or the security posture. Product, UX and UI questions go to
   `product-owner`; code, architecture and security questions to `tech-lead`; independent
   questions in parallel. Only an `ESCALATE` goes to the user. A decision that changes the
   spec is a spec commit placed before the fix.
3. **Fix every finding you accepted**, minor ones included.
4. **Record the round** in the spec's `Review` section, in a spec commit: one table row per
   finding - ID, severity, place, the problem in a clause and the disposition: fixed (commit),
   rejected (reason) or decided by an advisor (the decision). A decision that outlives the
   spec also goes into `docs/Quant/spec/07-decisions.md` (for LeadGen, `docs/LeadGen/06_Decisions.md`), one row (`docs/Specs/README.md`, *Who
   does what*).
5. **Pre-existing entries** (UI and UX, `.claude/review-protocol.md`) are verified like a
   finding but not fixed on the spec branch: list each in the `Review` section with its
   follow-up - a Tier 0 PR of its own off `main`, run in parallel, or, when it needs a spec, a
   "not yet implemented" marker in `docs/Architecture/` at close-out.

### Fixes

Group the accepted findings so that no two groups touch the same file, and run one
`implement-units` workflow for the round, one unit per group, from the current spec-branch
head, on branches `review/<spec number>-r<round>-<group>`:

```
{ kind: "fix", id: "r1-a", branch: "review/<spec number>-r1-a",
  brief: "<each finding: ID, Where, Problem, the fix you decided, any advisor decision>",
  mechanical: <true when every finding in the group is trivial: true> }
```

Integrate them as tasks are integrated - review the diff, squash-merge, one commit per group
(`fix(web): review round 1, UX-2 UX-5 (spec Q-022)`), build and test once after the last
group - except that no checkbox is ticked.

### Round 2 and the stop

Round 2 runs only if a **blocker or major** was fixed in round 1, and only the reviewers that
own such a finding, on the range from the head round 1 reviewed to `HEAD`:

```
{ spec, branch, round: 2, range: "<r1 head>..<head>", reviewers: ["ui"],
  baseUrl: "<url or null>", round1: "<the round-1 findings and your disposition of each>" }
```

Restart the app for it only when a UI or UX fix changed what a page renders. A round whose
fixes were all minor has no round 2: you verify those fixes from their diffs and record
that. After round 2, fix what you accept once more and review those diffs yourself - **there
is no third round**. A finding that cannot be fixed within this spec is recorded in the spec
as a residual and, at close-out, as a "not yet implemented" marker in `docs/Architecture/`;
an open blocker is never left for the PR - fix it, or take it to the user.

## Close-out

When the review is done, close the spec out:

- Move any durable rule the spec established into the right `docs/Architecture/` document,
  and clear any "not yet implemented" marker this change resolved. For Quant: a lab's page,
  engine tests, manual checks and open items go into its own file under
  `docs/Architecture/quant/labs/` (a new lab creates one and adds its row to
  `quant/README.md`); only what every lab now shares goes into `quant/lab-framework.md` or
  `quant/frontend.md`; what is shared and still open goes into `quant/status.md`. Write
  what the next change needs to know - the rule, the type, the file - not the spec's
  history: measurements, review rounds and reasoning stay in the archived spec and are
  cited. A "not yet implemented" marker is one or two sentences citing the spec for its
  detail. A section that would pass 8 KB gets subheadings.
- Set `Status: Implemented`.
- Move the spec into its stream's archive - `docs/Specs/archive/quant/` for a `Q-NNN`
  spec, `docs/Specs/archive/leadgen/` for an `LG-NNN` spec, `docs/Specs/archive/platform/`
  otherwise - and update its path in `Lumini.slnx` under the matching
  `/docs/Specs/archive/quant/`, `/docs/Specs/archive/leadgen/` or
  `/docs/Specs/archive/platform/` folder; the first archived spec of a stream adds the
  folder (empty folders are not kept).
- Regenerate the docs index (RepoLint `index`) and run RepoLint `check`; commit
  the index with the close-out.
- Collect the spec's **defaults**: every `Open questions` entry answered "default proposed
  by product-owner" or "default proposed by tech-lead", and every `DEC-NN` this spec added
  with a Default status. They go under a `Defaults you may override` heading in the PR
  description and in your final summary to the user, one line each: the question, the
  default, the advisor. A Decided item is not listed. This is the owner's only regular view
  of the product decisions the advisors made in their place; without it the product drifts
  one reasonable default at a time.

## Pull request

Push the spec branch and open its one PR into `main`, its description carrying the
`Defaults you may override` list. Track it with `.claude/scripts/track-pr.sh <pr id>` run in
the background: it polls the PR's policy evaluations (not the runs list, which lags) until
no build policy is queued or running, prints each one's status and build id, and exits
non-zero when one is not approved. It neither votes nor completes. A rejected build's
timeline and log are read then, not before.

Approving is your decision. Review the PR's whole diff; approve only when every check
passed, then complete it with `.claude/scripts/complete-pr.sh <pr id>` (a merge commit,
the source branch kept) and clean up as `docs/Specs/README.md`, *Pull request and merge*,
says. A failing check is fixed like any other defect - a task subagent's fix reviewed by
you, or a spec commit - and the PR is never completed with a failing or pending check.
