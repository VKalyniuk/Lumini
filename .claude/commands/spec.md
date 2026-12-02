---
description: Create a spec in its stream's active folder from the template, before any code is written
argument-hint: <what the change should do>
---

Create a specification for: $ARGUMENTS

You design the spec yourself. Questions you cannot answer from the code, `CLAUDE.md` or the
architecture docs go to the advisor subagents, not straight to the user - see rule 6.

Rules for this command:

1. Write **no production code**. The only files you may create or change are the new spec
   file and its `.copy.md`, `Lumini.slnx`, and - for a product decision on Quant scope -
   `docs/Quant/spec/07-decisions.md`; for a LeadGen product decision,
   `docs/LeadGen/06_Decisions.md` and the "Resolved" mark of the item in
   `docs/LeadGen/01_MVP_Scope.md` section 10.
2. Read before you write: `CLAUDE.md`, `docs/Specs/README.md`, `docs/Specs/_template.md`,
   and the `docs/Architecture/*.md` documents covering the area this change touches - for
   Quant, `docs/Architecture/quant/README.md`, then only the files it maps to your change;
   a new lab reads the newest lab file of the same kind as its template. Then read the code
   the spec will actually change - the spec must name real types, members and files, not
   plausible ones. For a Quant change, also read the sections of `docs/Quant/spec/` the
   change touches, by heading, and look decisions up by ID. For a LeadGen change, read the
   sections of `docs/LeadGen/*.md` the change touches. Read by section, not whole
   (`CLAUDE.md`, *Documentation*).
3. Decide the tier using the rules in `docs/Specs/README.md` and state your reasoning in
   one line. If it is Tier 0, say so and stop without creating a file.
4. Pick the stream and number the spec:
   - **Quant** - the change is for the Quant application. `Q-NNN` is one above the highest
     Q number across `docs/Specs/Q-*.md` and `docs/Specs/archive/quant/`. Filename
     `Q-NNN-kebab-title.md`, heading `# Q-NNN - Title`.
   - **LeadGen** - the change is for the LeadGen application. Create it in
     `docs/LeadGen/specs/` (owner, 2026-11-01). `LG-NNN` is one above the highest LG
     number across that folder, legacy `docs/Specs/LG-*.md` and
     `docs/Specs/archive/leadgen/`. Filename `LG-NNN-kebab-title.md`, heading
     `# LG-NNN - Title`. Archive behavior is unchanged.
   - **Platform** - everything else. `NNN` is one above the highest number across
     `docs/Specs/NNN-*.md` and `docs/Specs/archive/platform/`. Filename
     `NNN-kebab-title.md`.
5. Fill every section of the template except `Plan` and `Tasks`, which `/plan` owns. Write
   rules, not prose: every behaviour is one numbered rule a test name can point at. The size
   budget per tier is in `docs/Specs/README.md`, *Limits*; RepoLint `check` fails past the
   hard limit, and such a spec is two specs - say how you split it. Every
   line of a spec is read by every advisor, implementer and reviewer the spec spawns -
   fifteen or more readers, each paying for it again on every turn - so a sentence that
   decides nothing costs more than it looks. To stay inside the budget:
   - **Cite, do not restate.** What an existing lab, type or rule already does is written
     as "as `Lab08Session`, except:" followed by the differences, never copied out. A hook
     table, layout entry or test list repeats only the rows that differ.
   - **Copy lives beside the spec.** Page text - a lab's explanation, captions, Methodology
     entries - goes into `<spec file name>.copy.md` next to the spec, registered in
     `Lumini.slnx` beside it and archived with it. The spec says which task and which rules
     use it; only those readers open it.
   - **One line per answered question** under `Open questions`: the question, the answer,
     who decided, the reason in a clause. The longer reasoning is the advisor's, not the
     spec's.
6. Do not invent an answer. An invented requirement is the one failure mode that makes a
   spec worse than no spec. Route each question you cannot settle from the sources:
   - business, functionality, UX and design -> the `product-owner` subagent;
   - architecture, performance, code organisation, technical design -> the `tech-lead`
     subagent.

   Give the advisor the question, the options you see, and the spec path - never a `fork` of
   this session, which would carry its whole context into every question. Ask independent
   questions in parallel, in one message. An advisor answers `Decision`, `Status`
   (`DECIDED`, `DEFAULT-PROPOSED` or `ESCALATE`), `Rationale` and `Consequences`:
   - `DECIDED` or `DEFAULT-PROPOSED` - write the decision into the spec and record it under
     `Open questions` as answered, citing the advisor ("decided by tech-lead",
     "default proposed by product-owner") and the rationale in one line;
   - `ESCALATE` - ask the user with `AskUserQuestion`, offering the options the advisor gave;
     until answered, the question stays open under `Open questions`.

   A decision that outlives the spec - Quant scope, or a rule every lab follows - is also
   added to the decision log in `docs/Quant/spec/07-decisions.md` (next `DEC-NN`,
   `By: product-owner`; `By: Owner` for one the user answered), one row of one or two
   sentences citing the spec. A LeadGen product decision that outlives its spec is one row in
   `docs/LeadGen/06_Decisions.md` (`LG-DEC-NN`), citing the spec. A decision about this lab only - its copy, a default, a chart
   detail - stays in the spec and gets no row (`docs/Specs/README.md`, *Who does what*).
   Batch the questions: one message per advisor round, every independent question in it.
7. `Acceptance` is a list of unit-test names in this repo's `Method_Scenario_ExpectedOutcome`
   convention, grouped by test project. Every behaviour rule stated above it must appear
   there.
8. Register the file (and its `.copy.md`) in `Lumini.slnx` under its matching folder
   (`/docs/Specs/`, or `/docs/LeadGen/specs/` for LeadGen), regenerate the docs index
   (RepoLint `index`) and run RepoLint `check` (`CLAUDE.md`, *Documentation*).
9. Leave `Status: Draft`.

Finish by printing the path, the decisions the advisors made, and the questions still open,
and recommend `/spec-review` on it.
