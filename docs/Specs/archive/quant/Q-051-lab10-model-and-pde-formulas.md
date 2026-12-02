# Q-051 - LAB10 model and PDE formulas

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: `Text/Formulas.cs`, `Text/Lab10Text.cs`,
  `Labs/Lab10BlackScholesAndReplication/Lab10TheoryBlock.razor`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md

Tier 1: one lab's text, formulas and one component in one frontend zone, with its tests; no SDK
contract, persistence, auth, CSP or deployment change. Page copy is in
[Q-051-lab10-model-and-pde-formulas.copy.md](Q-051-lab10-model-and-pde-formulas.copy.md).

## Problem

LAB10's Theory block (`Lab10TheoryBlock.razor`) renders `Lab10Text.TheoryLead`, then
`Formulas.Lab10Theory` - d₁, d₂, C, P, parity, S_T, the Monte Carlo estimate and its standard
error (`Formulas.cs:688`) - then `Lab10Text.Theory`. The page shows the closed-form solution but
never the model it solves: neither the stock's SDE nor the Black–Scholes PDE appears in any
formula, and doc 05's LAB10 *Formulas* line (`05-labs-quant-finance.md:228`) names neither.

## Outcome

LAB10's Theory block reads: the lead, a short paragraph introducing the model, then the formulas
in the order model, PDE, solution (d₁, d₂, C, P), then the rest as today.

## Out of scope

- Methodology (`BlackScholesPricing`, `DeltaHedging`), the paper area, Try this, the Hedging
  Theory and its formulas, the catalogue card: unchanged (product-owner, Q4).
- `TheoryLead` and `TheoryMu`: unchanged (decided copy, DEC-296..315).
- A label after the SDE such as `Lab08Gbm`'s "(GBM)": none (product-owner, Q1).

## Contracts

No `*.Sdk` surface. Rules, each named by its ID in tests and commits.

### Formulas (F)

- **F1.** `Formulas.Lab10Model` is one `Block`: dS_t = μS_t dt + σS_t dW_t. S and W carry the
  subscript t as `Lab08Price` writes them (`SSubT`, `WSubT`); each differential is `<mi>d</mi>`
  followed by its variable; σ is `Sigma`; no label.
- **F2.** `Formulas.Lab10Pde` is a `BlockTwoLines`, as `Lab11Forward`. Line 1:
  ∂V/∂t + ½σ²S² ∂²V/∂S² + rS ∂V/∂S − rV = 0 followed by `<mo separator="true">,</mo>`; line 2:
  V(T, S) = payoff(S), with payoff as `<mtext>payoff</mtext>` (as `Lab10HedgeError`). The
  derivatives are private constants beside `DCdT` and `D2CdK2`, built the same way (`<mi>∂</mi>`,
  `<msup><mi>∂</mi><mn>2</mn></msup>`, `<mn>½</mn>`); V and S carry no subscript.
- **F3.** Neither `Lab10Pde` nor any solution formula contains `<mi>μ</mi>`; `Lab10Model` does.
- **F4.** `Formulas.Lab10Theory` is `Lab10Model, Lab10Pde, Lab10D1, Lab10D2, Lab10Call, Lab10Put,
  Lab10Parity, Lab10TerminalPrice, Lab10Estimate, Lab10StandardError`; `Formulas.All` contains
  `Lab10Model` and `Lab10Pde`. Both pass the existing MathML Core checks in
  `FormulasTests` (well-formed, Core elements only, display root, no script inside a script
  argument).

### Text and markup (T)

- **T1.** `Lab10Text.TheoryModel` is a `public const string`, the copy file's text verbatim,
  declared between `TheoryLead` and `TheoryMu`.
- **T2.** `Lab10TheoryBlock.razor` renders `<p class="mt-3 text-body text-text">` with
  `Lab10Text.TheoryModel` between the lead's paragraph and the `Formulas.Lab10Theory` loop; the
  rest of the block is unchanged. `Lab10Text.Theory` stays `[TheoryMu]`.

## Domain

None. No engine change, no migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- FormulasTests.Lab10Model_IsOneBlock_WithMuAndSubscriptT                  (F1, F3)
- FormulasTests.Lab10Pde_IsTwoLineTable_SecondLineIsTerminalCondition      (F2)
- FormulasTests.Lab10Pde_HasNoMu                                           (F3)
- FormulasTests.Formulas_Each_* and AllFormulas_NoScriptInsideAScriptArgument, over All (F4)
- FormulasTests.All_CoversEveryDistributionsFormulas                       (F4, every property in All)
- Lab10TextTests.Explanation_StatesPriceDoesNotDependOnMu                  (F4: the new order; T1: TheoryModel verbatim)
- Lab10TextTests.Copy_HasNoSpacedHyphenDash                                (T1, as a literal const)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantBffHostTests.Get_Lab10_RendersTitlePaperExplanationAndFormulasOnTheServer
  (T2: in the island TheoryLead precedes TheoryModel, which precedes the first Lab10Theory
  formula's MathML and TheoryMu, by IndexOf as LAB07; the MathML count follows Lab10Theory)
```

The first three are new; the others are extended or hold as they stand.

## Architecture docs at merge

- `docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md`, *Page*: the Theory block
  opens with `Lab10Text.TheoryModel`, `Formulas.Lab10Model` and `Formulas.Lab10Pde` (spec Q-051);
  *Current state*: one line for it.
- `docs/Quant/spec/05-labs-quant-finance.md`, LAB10's *Formulas* line: starts with the model
  dS_t = μS_t dt + σS_t dW_t and the PDE with V(T, S) = payoff(S) (product-owner, with Q3; closes
  the gap named in *Problem*).

## Tasks

Wave 1: 1. One commit, so no *Plan*; no migration, no SDK contract, no deployment order.

- [x] 1. LAB10 Theory opens with the model and the PDE: `Formulas.Lab10Model`, `Lab10Pde` and their
  constants, `Lab10Theory` and `All` (F1-F4), `Lab10Text.TheoryModel` (T1, copy file) and its paragraph
  in `Lab10TheoryBlock.razor` (T2); the three new `FormulasTests`, the extended
  `Explanation_StatesPriceDoesNotDependOnMu` and the host test's order check, as *Acceptance*.
  Mechanical: yes - Depends on: none

## Review

Not reviewed: review=none (owner's default). The range touches only Quant.Web text, formulas and
one `.razor` component, so it selects no `security-reviewer`.

## Open questions

- Q1. SDE notation? dS_t = μS_t dt + σS_t dW_t, no label - product-owner, as LAB08's S_t, W_t.
- Q2. PDE notation? Two lines as `Lab11Forward`, V(T, S) = payoff(S) - product-owner, calls and puts.
- Q3. Where does the copy go? `TheoryModel` between the lead and the formulas - product-owner.
- Q4. Anything else on the page? No - product-owner, nothing claims the model is missing.
- A DEC row? None - LAB10-only decisions (`docs/Specs/README.md`, *Who does what*).
