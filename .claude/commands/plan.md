---
description: Turn a reviewed spec into commit-sized tasks
argument-hint: <path to the spec>
---

Fill the `Plan` and `Tasks` sections of the spec at: $ARGUMENTS

Read the spec, `CLAUDE.md`, and the code each task will touch. Write no production code in
this command.

Rules:

1. If `Open questions` still holds an unanswered entry, stop and resolve it the way `/spec`
   does - `product-owner` or `tech-lead`, the user only on `ESCALATE`. A plan built over an
   open question is a guess with a checkbox next to it.
2. A task is **one commit**: it builds, its tests pass, and it stands on its own in
   `git log`. A task that cannot be described in one line is two tasks. But a task is also
   **one implementer's coherent unit of work**: a chain of changes to the same files
   (`A -> B -> C`, each needing the previous) is one task, never three, because every task
   costs a fresh implementer start (worktree, restore, reading the spec and the code) and
   every wave adds that cost to the wall clock. Split only where the halves can run in
   parallel, or sit in different zones. The tasks and waves per tier stay within
   `docs/Specs/README.md`, *Limits* - beyond them it is two specs. List the waves under
   `Tasks` (`Wave 1: 1, 2 - Wave 2: 3, 4`).
   But a task also stays **small enough to finish inside the implementer context limit**
   (*Limits*): an implementer's context grows with the code it writes, and one past that
   costs more than a restart (*Cost of a run*). A task expected to exceed the task size
   there is cut along a seam that lets the parts run in parallel - one lab, one page, one
   service per task - even inside one zone.
   Verification is not a task: a "verify the branch", "ui-check" or "measure" entry belongs
   to the review round, which `/implement` runs on the finished branch.
   A task that is **mechanical** - a rename, markup that mirrors a decided design, tests
   only, a doc or file move - ends with `Mechanical: yes`; `/implement` runs it on a
   cheaper model.
3. Order by dependency, inside out: `*.Domain` -> `*.Application` -> `*.Sdk` contracts ->
   `*.Api` endpoints -> `*.Infrastructure` and migrations -> UI. Follow the layering in
   `CLAUDE.md`; no task may need a later task in order to compile.
4. Mark what can run in parallel. Every task ends with `Depends on:` and the numbers of the
   earlier tasks it needs, or `none`:

   ```
   - [ ] 3. `Order.Cancel` with its domain event - Depends on: 1
   ```

   A task depends on another when it needs that task's code to compile or to pass its
   tests, or when both change the same file - apart from `Lumini.slnx`, whose
   registration-only conflicts are resolved at integration. Tasks whose dependencies are
   all met run in parallel in `/implement`, so do not invent a dependency to keep an order,
   and do not omit one to gain speed: a missed dependency is a broken build on the spec
   branch.
5. Every task changing behaviour in `*.Domain`, `*.Application` or BuildingBlocks
   Domain/Application names the tests it ships, taken from `Acceptance`. Every name in
   `Acceptance` lands on exactly one task.
6. Flag explicitly any task that needs a migration, changes a published SDK contract, or
   must be deployed in a particular order. Two tasks that each add a migration to the same
   service always depend on one another.
7. Set `Status: Accepted`.
