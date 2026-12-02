# Quant — Product Specification

Version 1.1 · 22 November 2026 · Status: Learning Lab (stage 1) in implementation; B2B direction set (DEC-592).

This folder is the English rewrite of the Ukrainian draft v0.3 in `dosc/`. It supersedes that draft. The draft is kept unchanged for history.

## What Quant is

Quant is a B2B product in the Lumini infrastructure for organizations that work with quantitative models: probability, statistics and quantitative finance. Users change model parameters with direct controls and the visualizations respond immediately, so the user *sees* the mathematics react. Customers are Lumini organizations; their people sign in with Lumini accounts and work under Lumini roles and permissions. Quant has no account system of its own.

The open part, the Learning Lab, is public: no account, no paywall. It exists to get people interested in the product, and every open page offers a path to it (PRD-09).

Work is staged:

1. **Learning Lab (open part)** — fifteen interactive labs on synthetic random data. No market data, no account. Built first.
2. **Portfolio Lab (first B2B module)** — backtesting, simulation and optimization on market history, behind sign-in, for members of customer organizations. Next stage.
3. Further B2B modules and the commercial model — later; open items O-12 and O-14 to O-16 cover them, not this specification.

## Documents

| # | Document | Content |
| --- | --- | --- |
| 1 | [Product and scope](01-product-and-scope.md) | Vision, audience, principles, stages, scope, success criteria |
| 2 | [Experience and visual design](02-experience-and-design.md) | Live interaction model, page structure, themes, design direction, accessibility |
| 3 | [Lab engine](03-lab-engine.md) | Shared rules: state model, live recomputation, randomness, reproducibility, numerics, limits, verification |
| 4 | [Labs: probability and statistics](04-labs-probability-statistics.md) | LAB01–LAB07, LAB13–LAB14 |
| 5 | [Labs: quantitative finance](05-labs-quant-finance.md) | LAB08–LAB12, LAB15 |
| 6 | [Portfolio Lab](06-portfolio-lab.md) | Stage 2 outline |
| 7 | [Decisions](07-decisions.md) | Decision log |
| 8 | [Open questions](08-open-questions.md) | Open items, what blocks what; Portfolio Lab questions |
| 9 | [Translation glossary](09-translation-glossary.md) | Conventions and shared terms of the Spanish and Ukrainian text; formula words |

Read documents 1–3 once; 4 and 5 are per-lab references. How draft v0.3 was resolved is history, in [history/v0.3-drafting.md](history/v0.3-drafting.md), not read by default.

## Status convention

Statuses are set per section or per table row, not per sentence.

- **Decided** — stated by the product owner. Changing it needs the owner.
- **Default** — specified by this document. Implement as written unless the owner changes it. Every number not marked otherwise is a Default.
- **Open** — must be resolved before the affected item is built. All Open items are listed in [document 8](08-open-questions.md).

A Default is not a suggestion to wait on. The spec is meant to be buildable without further rounds of approval; owners correct Defaults by editing them.

## Requirement IDs

| Prefix | Area | Document |
| --- | --- | --- |
| `PRD-` | Product principles and scope | 1 |
| `UX-`, `DS-`, `A11Y-` | Interaction, design system, accessibility | 2 |
| `ENG-` | Lab engine rules | 3 |
| `LABxx-` | Acceptance criteria of a single lab | 4, 5 |
| `PF-` | Portfolio Lab | 6 |

## Out of scope for this specification

- Technology stack and system architecture. **Decided:** a stack exists and will be documented when implementation starts. Nothing here prescribes frameworks or libraries; algorithm choices (for example, how random variates are generated) are specified because they determine results.
- Visual mockups. Document 2 defines the design direction and requirements; mockups are a design deliverable.
