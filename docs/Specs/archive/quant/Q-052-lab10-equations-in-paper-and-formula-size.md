# Q-052 - LAB10 equations in the paper section, and one formula size

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: `Text/Formulas.cs`, `Text/Lab10Text.cs`, `Labs/LabPaper.razor`,
  `Labs/Lab10BlackScholesAndReplication/Lab10Lab.razor`, `Lab10TheoryBlock.razor`, `Styles/app.css`)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md,
  docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md

Tier 1: one frontend zone and its tests; no SDK contract, persistence, auth, CSP or deployment change.
Page copy is in [Q-052-lab10-equations-in-paper-and-formula-size.copy.md](Q-052-lab10-equations-in-paper-and-formula-size.copy.md).

## Problem

- Spec Q-051 put `Lab10Text.TheoryModel`, `Formulas.Lab10Model` and `Formulas.Lab10Pde` into LAB10's
  Theory block; the owner wants the equations in the paper section ("About the paper") instead.
- Formulas do not render at one size. `BlockTwoLines` (`Formulas.cs:939`) and the cases tables
  (`UniformDensity`, `Lab06Step`) wrap their content in an `mtable`, which MathML Core's UA
  stylesheet makes compact, and `app.css`'s floor rule `mtable mfrac > *` sets every fraction part
  inside it to `max(0.75rem, 0.71em)`. Measured on LAB10 in Chromium: the PDE's fraction parts are
  12 px against 16 px in `Lab10D1`. `Lab05Power`, `StudentTQuantile`, `Lab11Forward` and every other
  table formula with a fraction shrink the same way.

## Outcome

LAB10's Theory is as before Q-051. Its paper section, after the essay and before the citation, holds
a lead paragraph and the model and the PDE. Every fraction part of a block formula renders at the
formula's own size, in a table or not; the 0.75rem floor still holds for scripts and nested
fractions.

## Out of scope

- The essay (`Lab10Text.PaperParagraphs`, DEC-419) and the citation: unchanged.
- The paper section of every other lab: unchanged (no equations).
- A pointer from Theory to the paper section: none (product-owner, Q3).

## Contracts

No `*.Sdk` surface. Rules, each named by its ID in tests and commits.

### One size (S)

- DEC-424 (owner), in `07-decisions.md`.
- **S1.** Every `mtable` that `Formulas` emits carries `displaystyle="true"`: `BlockTwoLines`'s
  `quant-formula-lines` table and both `quant-formula-cases` tables.
- **S2.** In `app.css`'s script-floor rule, `mtable mfrac > *` becomes
  `mtable:not([displaystyle="true" i]) mfrac > *`; the other selectors stay. The comment above it says
  why (a table in display style is not compact).

### Theory (T)

- **T1.** `Formulas.Lab10Theory` is `Lab10D1` ... `Lab10StandardError` as before Q-051;
  `Lab10Text.TheoryModel` and its paragraph in `Lab10TheoryBlock.razor` are removed; their comments
  return to the pre-Q-051 wording.

### Paper (P)

- **P1.** `LabPaper` gets `[Parameter] public string? EquationsLead` and
  `[Parameter] public IReadOnlyList<MarkupString>? Equations`, both default null. When `Equations` is
  not null, both views render, after the essay and before the citation line, a `<div data-paper-equations>`
  holding a `<p class="max-w-[75ch] text-body text-text">` with `EquationsLead` (when not null), then
  each formula in its own `<div class="quant-formula">`. In the wide view the block is a sibling after
  `.quant-lab-paper-prose`, never inside it, so it spans the frame outside the columns. Otherwise the
  component is unchanged. The block is not an address under DEC-418: the MathML namespace URI on
  each `<math>` is markup, not a link (DEC-425).
- **P2.** `Lab10Text.PaperEquations` is a `public const string`, the copy file's text verbatim;
  `Formulas.Lab10Paper` is `[Lab10Model, Lab10Pde]` (both unchanged, still in `All`).
- **P3.** `Lab10Lab.razor` passes `EquationsLead="Lab10Text.PaperEquations"` and
  `Equations="Formulas.Lab10Paper"`; no other lab passes either.

## Domain

None. No engine change, no migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- FormulasTests.AllFormulas_EveryTable_IsDisplayStyle                       (S1)
- FormulasTests.Lab10Pde_HasNoMu                                            (T1: every Lab10Theory formula, no Skip)
- FormulasTests.Lab10Pde_IsTwoLineTable_SecondLineIsTerminalCondition       (S1 via TwoLines, extended)
- FormulasTests.UniformDensity_CasesTable_HasCasesClass, Lab06Step_...      (S1 via CasesTable, extended)
- Lab05TextTests (the exact two-line strings, updated for S1)
- Lab10TextTests.Explanation_StatesPriceDoesNotDependOnMu                   (T1: pre-Q-051 order, no TheoryModel)
- Lab10TextTests.Paper_EquationsAreLeadModelAndPde                          (P2: PaperEquations verbatim, Lab10Paper)
- Lab10TextTests.Copy_HasNoSpacedHyphenDash                                 (P2, as a literal const)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantBffHostTests.Get_Lab10_RendersTitlePaperExplanationAndFormulasOnTheServer
  (T1: Theory without TheoryModel; P1, P3: each paper view holds data-paper-equations after the
  essay and before the citation, with PaperEquations and the two formulas' MathML; the island's
  MathML count is Lab10Theory + Lab10HedgeTheory + 2 x Lab10Paper)
- QuantBffHostTests.Get_EveryLab_PaperEquationsOnlyOnLab10 (new, in QuantBffHostTests.Paper.cs, over
  LabRoutes; P3: data-paper-equations twice on lab10, nowhere else)
- QuantBffHostTests.Get_EveryLab_PaperHeaderHasNoLink (P1: the address check runs on the paper root
  with its <math> elements removed; still no <a>, href or DOI, DEC-418)
```

S2 is CSS, checked by hand: on LAB10 in Chromium every `mfrac > *` inside a `.quant-formula`'s
block `math` computes the same font size as the `math` (16 px), the PDE and `Lab11Forward` included.

## Architecture docs at merge

- `docs/Architecture/quant/lab-framework.md`, *Formulas and text*: tables are in display style (S1,
  S2); the paper area's optional equations block (P1).
- `docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md`, *Page*: the Q-051 entry
  becomes the paper section's equations (P2, P3); *Current state* likewise.
- `docs/Quant/spec/05-labs-quant-finance.md`, line 13: LAB10's section also shows the model and the
  PDE after the essay (DEC-425).

## Tasks

Wave 1: 1. One commit, so no *Plan*; no migration, no SDK contract, no deployment order.

- [x] 1. One formula size and LAB10's equations in the paper section: `displaystyle` on every table and
  the `app.css` floor exception (S1, S2), Theory back to pre-Q-051 (T1), `LabPaper`'s `EquationsLead`
  and `Equations`, `Lab10Text.PaperEquations`, `Formulas.Lab10Paper` and `Lab10Lab.razor` (P1-P3, copy
  file); the tests in *Acceptance*. Mechanical: no - Depends on: none

## Review

Not reviewed: review=none (owner's default); the range selects no `security-reviewer`. Checked by
hand in Chromium at 1536 px: every block formula's fraction parts compute 16 px, the PDE's
included; Theory holds no model; the paper's equations block shows after the essay, outside the columns.

## Open questions

- Q1. Where in the paper section? After the essay, before the citation, outside the columns, both
  views - product-owner.
- Q2. Which text? `PaperEquations`, the copy file - product-owner, defines the symbols.
- Q3. Does Theory keep anything? No, back to pre-Q-051 - product-owner, the owner said "move".
- Q4. Does the essay change? No - product-owner, DEC-419.
- How do the equations reach `LabPaper`? Two optional parameters, as `Language` and `IsBook`
  (spec Q-049) - decided by the main agent from that precedent.
- A DEC refining DEC-417? Yes, DEC-425 - spec-reviewer's question, answered from product-owner's Q1.
