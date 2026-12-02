---
description: Light flow for Tier 0 and small Tier 1 - no spec file, one branch, one agent, one self-review
argument-hint: <what to change>
---

Make this change in the light flow: $ARGUMENTS

No spec file, no worktrees, no subagents for the work itself. The testing rules, RepoLint and
green build and tests of `CLAUDE.md` apply in full; only the ceremony is dropped.

## Scope gate

Decide first, in one line. `/simple` fits only when the change is Tier 0, or Tier 1 that is
**all** of:

- inside one service (one `src/` zone and its tests);
- at most about 3 production files, not counting tests and docs;
- no published SDK contract broken, no auth, no persistence shape (migrations, schema), no
  deployment, no new service or project.

Otherwise stop and tell the user to run `/sdd-full`; do not start the work. When it is unclear,
take the higher tier. If the work grows past the gate midway, stop, report what is done and
hand over to `/sdd-full` rather than finishing as a bigger change in a light flow.

## Steps

1. Read nearby code and the architecture docs the change touches, by section
   (`CLAUDE.md`, *Documentation*). A question you cannot answer from them goes to the
   `product-owner` or `tech-lead` subagent, and only their `ESCALATE` to the user.
2. Branch off the up-to-date `main` in the main checkout (`simple/<kebab-title>`); keep the
   changes already in the working tree out of your commits.
3. Make the change and its tests in the same commit: a feature or behaviour change in
   `*.Domain`/`*.Application`/BuildingBlocks ships unit tests, a bug fix ships a test that
   fails without the fix. Update `Lumini.slnx` for any new tracked file and the docs the change
   makes stale; regenerate the docs index if `docs/` changed.
4. Gates: build and test the affected projects only (`--no-restore -m:1`), small data, no long
   runs; RepoLint `check`. All green before the commit.
5. Self-review once: `/code-review` on the branch diff, fix what is real. Add `security-reviewer`
   only if the diff touches authentication, authorization, sessions or input handling.
6. Commit with a message saying what and why; open the PR with the PR description as the record
   (Tier 0) or a short Problem / Change / Tests description (Tier 1). Track, approve,
   complete and clean up after it as `docs/Specs/README.md`, *Pull request and merge*, says.
