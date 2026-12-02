# NNN - Title

- **Status:** Draft
- **Tier:** 1 | 2
- **Services:** Customer, Platform.Bff
- **Architecture docs:** docs/Architecture/NN-....md

## Problem

What is wrong or missing today, in terms of the code that exists now. Name the real files
and types. No solution here.

## Outcome

The end state, written as something an observer could check. Not a task list.

## Out of scope

What this change deliberately does not do, and where it goes instead: a later spec, an
architecture doc, or nowhere.

## Contracts

The `*.Sdk` surface this change adds or changes - commands, queries, DTOs - and the
endpoint routes that expose them. Contracts are the integration boundary in this repo, so
they are decided here, not discovered halfway through the implementation.

## Domain

Aggregates and invariants touched. New domain events. Whether a migration is needed, and
whether it is reversible.

## Acceptance

The unit tests this change must ship, by name, grouped by test project, following
`Method_Scenario_ExpectedOutcome`. This is the acceptance criteria and the test plan at
once: if a behaviour rule stated above cannot be written as a test name here, it is not
specified sharply enough yet.

```
Kmg.Lumini.Customer.Domain.UnitTests
- Aggregate_Scenario_ExpectedOutcome

Kmg.Lumini.Customer.Application.UnitTests
- Handler_Scenario_ExpectedOutcome
```

## Architecture docs at merge

Which `docs/Architecture/` files the close-out changes, and what goes into each - one line
per file. For one Quant lab, its `quant/labs/labNN-*.md` (a new lab creates it); shared
facts go to `quant/lab-framework.md` or `quant/frontend.md`, shared open items to
`quant/status.md`.

## Plan

*Tier 2, or a Tier 1 needing more than one commit. Otherwise delete this section.*

Ordered slices, each one independently buildable and green.

## Tasks

- [ ] 1.
- [ ] 2.

## Review

*Filled by `/implement` after the last task: one table row per finding of each round - ID,
severity, place, the problem in a clause, and what became of it (fixed in a commit, rejected
with the reason, or decided by an advisor). At most two rounds. Measurements and long
results go in one block under the table, never repeated in the rows.*

## Open questions

Everything that must be answered before `Status: Accepted`. Answered ones stay here, one
line each: the question, the answer, who decided it, the reason in a clause.
