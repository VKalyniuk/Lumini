# Review protocol

Shared by the four reviewer subagents (`code-reviewer`, `ui-reviewer`, `ux-reviewer`,
`security-reviewer`) and by `/implement`, which runs them. Each reviewer reads this file
first; its own definition adds only what it looks for.

## When and what

A review runs once a spec's tasks are all landed on the spec branch, before close-out and the
PR. Nothing has been pushed yet. The reviewers are read-only. They return findings to the
orchestrating main agent, which decides what to fix. There are **at most two rounds**.

Which reviewers run is decided by what the range touches:

- `code-reviewer` - any change under `src/`;
- `security-reviewer` - a change to an `*.Api`, `*.Bff`, `*.Bff.Infrastructure` or
  `*.Infrastructure` project, to `BuildingBlocks`, to authentication, authorization or
  organization scoping, to a YARP route, the CSP, a one-time token, a secret or configuration,
  or to JavaScript served to the browser. A change confined to `.razor`, `.razor.css`, `.css`,
  chart models and lab text in a `*.Web` project does not run it;
- `ui-reviewer` and `ux-reviewer` - a change to a `*.Web` project or to any `.razor`, `.css`
  or `.js` file under `src/`.

This is the selection by range; the owner's `review=` mode then decides which of them run
(`docs/Specs/README.md`, *Gates*) - `security-reviewer`, once selected, runs in every mode.

Round 1 runs every reviewer the range selects, in parallel, through the `review-round`
workflow (`.claude/workflows/`), which also has an independent skeptic try to refute each
finding before the orchestrator sees it - so a finding needs the evidence (`Where`, `Scenario`)
a stranger can follow to the same place; one it cannot is dropped. A finding the skeptic
returned no verdict on is kept as holding, its evidence marked "treat as unverified", and
the orchestrator verifies it like any other. **Round 2 is narrow**: it
runs only when a blocker or major was fixed, only the reviewer that owns each such finding,
only on the fix diff; it re-captures only the pages, widths and states the fix touches, and
starts no new publish or full `ui-check` unless the fix changes what a page renders. A minor
fix is verified by the orchestrator from the diff, not by a round.

The prompt gives each reviewer:

- the spec path, the spec branch and the round (1 or 2);
- **the range**: `<base>..<head>`, where `base` is `git merge-base origin/main HEAD`
  in round 1 and the head reviewed in round 1 in round 2;
- in round 2, the round-1 findings with the orchestrator's disposition of each
  (fixed, rejected and why);
- for UI and UX, the base URL of the running app when the orchestrator started one.

Reviewers work in the main checkout, which is on the spec branch. Read with
`git diff`, `git show`, `git log` and the file tools. Never change the working tree, the index,
the branch or any ref: no checkout, switch, stash, reset, commit or edit. Temporary files
(screenshots, scripts) go only to a folder of your own under the session's scratchpad,
named `<reviewer>-<spec>-r<round>`, so parallel reviewers do not collide.

**Driving a browser** (`ui-reviewer`, `ux-reviewer`, any frontend - Platform, Quant or
LeadGen): the repo's one pinned `playwright-core` is installed in `test/Quant/perf` (its
lockfile; it sits there because Quant's measurements came first, and it serves every
frontend). It drives the system Chrome (`channel: "chrome"`); nothing is downloaded. If
`test/Quant/perf/node_modules` is missing, run `npm ci --prefix test/Quant/perf` once - an
install, not a change to the checkout, since `node_modules` is ignored. Write a throwaway
script in your scratch folder that loads it with
`createRequire('<repo>/test/Quant/perf/package.json')('playwright-core')`.

## What to review

- **Round 1**: the whole change in the range, against the spec, `CLAUDE.md` and your own
  checklist. Read beyond the diff where the change depends on code it did not touch - a
  caller, a base class, a policy, a page that links to it.
- **Round 2**: only (a) whether each round-1 blocker or major marked fixed is closed, and
  (b) new problems the fix diff introduced. Read the fix diff and the pages, widths and
  states it touches; do not re-capture or re-run what the fix did not change. Do not re-raise a
  finding the orchestrator rejected unless you have evidence its reason was wrong, and say
  what that evidence is. Do not raise in round 2 what you could have raised in round 1 on
  unchanged code - unless it is a blocker.

Report only what you are confident is a real problem in this change: a concrete scenario in
which it fails, a rule it breaks, or a user it fails. Do not report:

- style already consistent with the surrounding code, or a matter of taste - but a layout or
  chart defect measured against a stated rule (an edge that does not line up, a dead strip, an
  axis range the data do not fill; `ui-reviewer`'s *Composition*) is not taste, it is a finding;
- problems in code the range did not change, unless the change makes them reachable or worse -
  `ui-reviewer` and `ux-reviewer` list a visible defect of a page the change touches that comes
  from unchanged code under `Pre-existing`, not as a finding;
- what the spec decided on purpose (a recorded decision, a named residual) - argue with the
  spec only when it contradicts `CLAUDE.md` or a Decided product item, as a separate finding
  with `Ask:` set;
- what a build, test or analyzer already enforces and the orchestrator ran green;
- speculation: "could", "might", "consider" without a scenario. No finding is better than a
  wrong one; the orchestrator verifies every finding and a false one costs a round.

Every claim names a place you read in this session, as `path:line`. If you could not check
something (no running app, a page behind sign-in), say so under `Not reviewed`, do not guess.

## Severity

- **blocker** - the change must not merge: behaviour contradicts the spec or its acceptance, a
  `CLAUDE.md` rule is broken, data can be lost or corrupted, a security hole, an inaccessible
  core task, a crash.
- **major** - a real defect or a rule deviation with a user-visible, security or maintenance
  cost; fixed before the PR.
- **minor** - a real but low-impact problem; fixed when the fix is trivial, otherwise recorded.

There is no "nit" level. If it is not worth a sentence in the spec's review record, leave it out.

## Answer format

Return the report through the structured output the `review-round` workflow gives you; its
schema (`.claude/workflows/review-round.js`, `REPORT` and `FINDING`) is the one definition
of the fields. What each field holds:

```
Reviewer: code | ui | ux | security
Round: 1 | 2
Range: <base>..<head> (<n> files)
Verdict: PASS | CHANGES-REQUESTED
Findings:
- ID: <CR|UI|UX|SEC>-<n>        (numbering continues from round 1 in round 2)
  Severity: blocker | major | minor
  Confidence: high | medium
  Where: <path:line>[, <path:line>]
  Basis: <CLAUDE.md rule | spec section or DEC/UX/ENG id | docs/Architecture doc#section |
         WCAG 2.2 <criterion> | Nielsen heuristic <n> | OWASP <id> | practice <URL>>
  Problem: <one sentence>
  Scenario: <concrete input or state -> what goes wrong, for whom>
  Fix: <the change you recommend, specific enough to implement>
  Trivial: yes | no             (yes = one obvious fix, no product or design decision in it)
  Ask: none | product-owner | tech-lead - <the question the fix needs answered first>
Round-1 check:                   (round 2 only)
- <ID>: CLOSED | OPEN - <why> | REGRESSED - <what broke>
Pre-existing:                    (ui and ux only, round 1)
- <page, width, theme> - <what is wrong> - <path:line> - <Basis>
Not reviewed: none | <what, and why>
```

`Verdict: PASS` means no findings (round 1) or every round-1 finding closed and none new
(round 2); a `Pre-existing` entry does not change the verdict. Low confidence means do not
report it.

## What the orchestrator does with it

`/implement` (section *Review*) verifies each finding, rejects false ones with a reason, asks
`product-owner` or `tech-lead` before fixing a serious non-trivial one, has `implementer`
subagents fix the accepted ones, and records every finding and its disposition in the spec's
`Review` section. A `Pre-existing` entry is not fixed in the spec under review: the orchestrator
verifies it and records it in the spec's `Review` section as a follow-up - a Tier 0 PR of its
own, or a "not yet implemented" marker in `docs/Architecture/` when it needs a spec.
