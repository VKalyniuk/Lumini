# Q-062 - LAB13-LAB15 product rules

- **Status:** Implemented
- **Tier:** 1
- **Services:** docs/Quant/spec only (no code)
- **Architecture docs:** docs/Architecture/quant/status.md

Tier 1: documentation of product rules only - no code, contract, link format or persistence; the
link formats it states become binding in the Tier 2 model specs that implement them (tech-lead).

### Set plan

DEC-456 (listing by product-owner; numbering, split, order and ranges by tech-lead), as Q-030's:

| Spec | Branch | Content | DEC range |
|---|---|---|---|
| Q-062 | `spec/Q-062-new-labs-scope` | this spec | 447..460 |
| Q-063 | `spec/Q-063-lab13-model` | LAB13 model, computation and link | 461..475 |
| Q-064 | `spec/Q-064-lab13-page` | the LAB13 page | 476..495 |
| Q-065 | `spec/Q-065-lab14-model` | LAB14 model, computation and link | 496..510 |
| Q-066 | `spec/Q-066-lab14-page` | the LAB14 page | 511..530 |
| Q-067 | `spec/Q-067-lab15-model-pricer-and-smile` | LAB15 definition and link (both tabs, as Q-033), semi-closed form, implied volatility, smile | 531..545 |
| Q-068 | `spec/Q-068-lab15-model-paths` | LAB15 Monte Carlo paths of S and v, the check | 546..560 |
| Q-069 | `spec/Q-069-lab15-page-smile` | the LAB15 page with the Smile tab (the default tab), unlisted | 561..580 |
| Q-070 | `spec/Q-070-lab15-page-paths` | the Paths tab, second; lists LAB15 | 581..600 |

- Q-062 merges before any of Q-063..Q-070 goes to spec review; those branch from Q-062's branch and
  rebase onto main when it merges. Each may amend its own lab's section.
- Code merges lab by lab, LAB13, LAB14, LAB15, with DEC-236's gates: a model's code after its page
  spec passed review, a page's code after its model merged, a lab listed when its last page merges.
  LAB15: Q-067 code after Q-069's review; Q-068 after Q-070's review and Q-067's merge; Q-069 after
  Q-067's merge; Q-070 after Q-068 and Q-069 merge.
- An unused number stays unused; a later split-out spec (LAB15 timings) takes the next free Q
  number and DEC numbers above 600.

## Problem

The owner asked on 2026-10-29 for three more labs: joint
distributions, linear regression and Heston. `docs/Quant/spec/01-product-and-scope.md` section 1.4
lists LAB01-LAB12 only; docs 04 and 05 hold no product section for a thirteenth lab, so no model or
page spec has rules to implement: no question, parameters, link keys, views, readouts, presets, Try
this or acceptance criteria.

## Outcome

1. Doc 01 section 1.4 has the Release 1.3 row for LAB13-LAB15 and its sentence (copy file).
2. Doc 04 is titled for LAB01-LAB07 and LAB13-LAB14, its works table lists Galton 1888 and Legendre
   1805, and it holds the sections *LAB13 — Joint Distributions, Covariance and Correlation* and
   *LAB14 — Linear Regression and Least Squares*, after LAB07, as the copy file states.
3. Doc 05 is titled for LAB08-LAB12 and LAB15, its intro table lists LAB15 between LAB11 and LAB12
   with its sentences, and it holds *LAB15 — Heston and Stochastic Volatility* after LAB12.
4. `docs/Quant/spec/07-decisions.md` holds DEC-447..DEC-456 (written with this draft).
5. Every new section of docs 04 and 05 is under 8 KB (RepoLint `check`); the docs index is
   regenerated.
6. `docs/Architecture/quant/status.md`, *Not yet implemented*, lists LAB13, LAB14, LAB15 (specs
   Q-063..Q-070) and LAB12's Heston model selector (DEC-453).

## Out of scope

- **Any code**: engines Q-063, Q-065, Q-067, Q-068; pages Q-064, Q-066, Q-069, Q-070.
- **Spanish and Ukrainian page text**: by the Tier 0 recipe after each page merges (DEC-455).
- **LAB12's GBM/Heston selector**: a later spec after Q-067 merges (DEC-453).
- **LAB15 timings**: a spec only if measurement misses ENG-61/ENG-62 (DEC-456).
- **About's references**: stay the five papers (DEC-420, DEC-454).
- **Robust (HC) standard errors, copulas, 3D surfaces**: not in these labs (DEC-450, DEC-451, DEC-331).

## Contracts

None in code. The product contracts the model specs inherit, all in the copy file:

- LAB13: link keys `family`, `rho`, `sx`, `sy`, `n`, `x0`, `z`, `ellipse`; the four families.
- LAB14: link keys `b0`, `b1`, `noise`, `h`, `n`, `c0`, `c1`, `extra`, `xo`, `yo`, `squares`, `reverse`.
- LAB15: link keys `tab`, `s0`, `rate`, `v0`, `theta`, `kappa`, `xi`, `rho`, `maturity`, `kstar`,
  `paths`, `steps`; Q only; semi-closed-form pricing, Monte Carlo as the check.

A model spec that needs a different range, default or key changes the copy text here first (a spec
commit on this spec's branch, or, after merge, on doc 04/05 in the model spec's own branch).

## Domain

None: no aggregate, persistence or migration.

## Acceptance

No unit test: the change is documentation. Its checks are:

- RepoLint `check` passes (section budget, spec budget, `Lumini.slnx` mirroring, index current).
- Each new section in docs 04 and 05 equals the copy file's block for it, every DEC it cites exists in
  `07-decisions.md`.
- Not checked here, since Q-063..Q-070 are reviewed after this merges: each of them names in its own
  Acceptance every criterion LAB13-1..6, LAB14-1..6, LAB15-1..6 it implements, checked at its review.

## Architecture docs at merge

- `quant/status.md`, *Not yet implemented*: LAB13-LAB15 with their specs, and LAB12's Heston
  selector (DEC-453).

## Tasks

Wave 1: 1

- [x] 1. Apply the copy file to docs 01 (1.4 row), 04 (header, LAB13, LAB14 after LAB07) and 05
  (header, LAB15 after LAB12), list LAB13-LAB15 and LAB12's Heston selector in `status.md` *Not yet
  implemented*, regenerate the index; RepoLint `check` green. No tests (Acceptance). Mechanical: yes -
  Depends on: none

## Review

Not reviewed: review=none (owner's default); the range changes nothing under `src/`.

## Open questions

- In Stage 1? All three, Release 1.3, in docs 04 and 05; regression not folded into LAB09 - decided by product-owner (owner's request).
- IDs? LAB13, LAB14, LAB15, no renumbering; slugs as the proposal - decided by product-owner (IDs are internal, catalogue order is separate).
- Catalogue order? LAB13, LAB14 after LAB05; LAB15 between LAB11 and LAB12 - default proposed by product-owner (local vol, stochastic vol, transform pricing).
- LAB15's pricer? Heston's own semi-closed form, so LAB15 does not depend on LAB12 - default proposed by product-owner (the 1993 paper's method).
- LAB14 against LAB09? Generic regression by hand: trial line, SSE map, residuals, one extra point, heteroskedasticity, slope inference, reverse regression - default proposed by product-owner (LAB09 keeps the finance).
- LAB13 scope? Joint and marginal, conditional slice, covariance vs correlation, Σ and L, four families; PSD as Theory only - default proposed by product-owner (PSD has nothing to show in 2D).
- LAB15 shape? Two tabs, Smile (default) then Paths; variances as inputs; Feller readout, never clamped; defaults satisfy Feller (xi 0.3); smile strikes K/S0 in [0.7, 1.4] - default proposed by product-owner (LAB10 precedent; open on the page's question; far wings worth about 1e-6 S0).
- LAB12 Heston selector? Later, after Q-067 - default proposed by product-owner (new scope for a built lab).
- Works? Galton 1888, Legendre 1805 (book, French), Heston 1993 - default proposed by product-owner (DEC-421's rule); citations verified verbatim in the page specs' copy files.
- LAB14 noise key? `noise`, since `s` is the seed (ENG-40) - fixed by this spec, found by the Q-065 draft.
- Languages? English first, catalogue copy in all three - decided by product-owner (DEC-437, DEC-442); each page spec adds `CatalogueText` members with their `CatalogueTextEs`/`CatalogueTextUk` overrides, which the Tier 0 recipe cannot - decided by tech-lead (`QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`).
- Set plan, tiers, branches, DEC ranges? As *Set plan*; Q-063..Q-070 Tier 2, Q-062 Tier 1 - decided by tech-lead (Q-030 precedent; DEC-236).
- Engine placement? Each lab's code in its own folder; LAB15 uses the root `BlackScholes.TryImpliedVolatility` - decided by tech-lead (no second user yet, as `Lab12Fft`).
- Ranges, defaults, presets, Try this and criteria in the copy file? Proposed by this spec, confirmed by product-owner in round 2 with its changes: LAB14's extra point draggable and counted in n, LAB15's defaults, tab order and strikes above.
- LAB13 mixture at ρ = 0? The cluster distance d grows with |ρ| and is 0 at ρ = 0, where the mixture is the independent normal pair - default proposed by product-owner (only the cluster creates correlation; continuous morph, UX-13).
- LAB15-3's SE? The SE of the 200-seed mean (3.8 protocol), and the bias at steps 252 bounded by it - decided by tech-lead (03-lab-engine.md 3.8, LAB10-4).
