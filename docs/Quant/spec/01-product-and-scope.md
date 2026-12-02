# 1. Product and Scope

## 1.1 Vision

Quant is a B2B product for organizations that need to understand, test and apply quantitative models. It runs in the Lumini infrastructure. Its open part, the Learning Lab, is public: it lets anyone experiment with the mathematics, and its purpose is to get people interested in the product.

The original brief (**Decided**) asked for:

- probability theory and mathematical statistics as the foundation;
- modelling of financial problems: long-term portfolios, stock markets, crypto, short positions;
- several models with visualizations of how they work;
- exploring monetization.

On 8 October 2026 the owner set the order (**Decided**): start with a standalone Learning Lab on synthetic random data with dynamic interactive visualization, and include the five topics from Roman Paolucci's video *"The 5 papers that built modern quant finance"* — Bachelier, Sharpe/CAPM, Black–Scholes, Dupire, Carr–Madan. The Portfolio Lab follows.

On 14 October 2026 the owner added (**Decided**):

- models depend on parameters the user controls, and redrawing must feel alive: the visualization morphs continuously as parameters change;
- all Learning Lab pages are publicly accessible, without authorization;
- at least two themes, dark and light; the look is modern, slightly futuristic.

On 22 November 2026 the owner set the product's direction (**Decided**, DEC-592, DEC-593):

- from the start Quant is a B2B product in the Lumini infrastructure; the models in open access only serve to get users interested in it;
- B2B users are Lumini accounts in Lumini organizations with Lumini roles and permissions; Quant builds no account or organization system of its own;
- the open part stays public without an account (DEC-04).

The earlier decisions stand: the Learning Lab is the open part, and the Portfolio Lab is the next stage and the first part of the B2B product.

## 1.2 Audience

**Buyer (Open, [O-12](08-open-questions.md)).** The customer is an organization. Which kinds of organization Quant is sold to first - for example banks, asset managers, corporates, consultancies, universities, the public sector - is not decided; the owner deferred it until the first conversations with prospects (2026-11-22).

**Users inside a customer (Default).** People in a customer organization who build, check or explain quantitative models: analysts, risk and portfolio staff, researchers. They sign in with a Lumini account and work in their organization's scope; what each one may do follows the roles on their Quant membership (DEC-593, DEC-594).

**Open-lab visitors (Default).** Primary: self-directed learners of probability, statistics and quant finance — students, developers and analysts who prefer to learn by playing with a model. Secondary: teachers who project a lab in class or share a link with a preset. Visitors need no account. Some of them work for possible customers, and the open labs give them a way to reach the product (PRD-09).

Assumed knowledge: high-school algebra for LAB01–LAB07; first-year calculus and basic probability for LAB08–LAB12. Each lab states its prerequisites.

## 1.3 Product principles

| ID | Principle | Status |
| --- | --- | --- |
| PRD-01 | **Live by default.** Every model parameter is a direct control. Changing it updates the visualization within one frame where feasible and morphs from the old state to the new one instead of clearing and redrawing. Details: [ENG-10…ENG-16](03-lab-engine.md#32-live-parameters), [UX-10…UX-16](02-experience-and-design.md#22-live-interaction). | Decided |
| PRD-02 | **Open part is public and free.** All Learning Lab pages, features and presets are available without an account, login, paywall or usage quota. Signing in never changes what a Learning Lab page shows. | Decided |
| PRD-03 | **Honest numbers.** Empirical and theoretical values are always labelled and shown separately. Undefined values are shown as undefined, never as zero. A finite random sample is never presented as if it must match theory exactly. | Default |
| PRD-04 | **Reproducible.** Every visible state is reproducible from its link: parameters + seed + progress. Playback speed and pauses never change results. | Default |
| PRD-05 | **No market data in the Learning Lab.** It runs without quotes, market APIs or API keys. A failure anywhere in the Portfolio Lab never blocks it. | Decided |
| PRD-06 | **Modern, slightly futuristic, two themes.** See [document 2](02-experience-and-design.md#24-visual-design-direction). | Decided |
| PRD-07 | **Shareable.** Every lab state has a URL that reproduces it. Opening the URL on another device shows the same picture within numerical tolerance. | Default |
| PRD-08 | **Private.** The open part collects no personal data. Preferences (theme, reduced motion) are stored only on the device. Analytics, if any, are anonymous and aggregate ([Open O-05](08-open-questions.md)). A route from the open part to the product that would collect personal data is governed by O-15; data held by customer organizations is a matter of their terms (O-14). | Default |
| PRD-09 | **Open labs lead to the product.** Every open page carries a persistent "For organizations" link in the top bar or the footer to one public page, `/for-organizations`, that says what Quant offers organizations and how to get in touch; each lab page has one short invitation to it after the explanation. The open part is never gated: no modal, interstitial, pop-up or sign-up wall, and nothing interrupts live interaction (PRD-01). No third-party script or embed, no cookie beyond DEC-16, no tracking parameters on the links. A "Sign in" link appears only once stage 2 has a signed-in feature. The contact channel is Open (O-15). | Default |

## 1.4 Stages and scope

### Stage 1 — Learning Lab (open part)

| Group | Labs | Release |
| --- | --- | --- |
| Probability and statistics | LAB01 Distributions · LAB02 Law of large numbers · LAB03 Central limit theorem · LAB04 Estimation and confidence intervals · LAB05 Hypothesis tests · LAB06 Random walks · LAB07 Monte Carlo | Release 1.0 |
| Quantitative finance | LAB08 Bachelier · LAB09 Sharpe/CAPM · LAB10 Black–Scholes | Release 1.1 |
| Quantitative finance | LAB11 Dupire · LAB12 Carr–Madan FFT | Release 1.2 |
| Probability and statistics, Quantitative finance | LAB13 Joint distributions, covariance and correlation · LAB14 Linear regression and least squares · LAB15 Heston and stochastic volatility | Release 1.3 |

LAB13-LAB15 were added at the owner's request of 2026-10-29 (DEC-447); release 1.3 is done when all three pages exist in every language.

The five finance topics are **Decided** to be in the Learning Lab. The release split is a **Default**.

**First vertical slice (Default):** LAB01 with the full shell — home, lab catalogue, lab page layout, both themes, live parameters, playback, seed, shareable URL. Every later lab reuses this shell. Build it end to end before starting LAB02.

Also in stage 1: home page, lab catalogue, a methodology page (randomness, reproducibility, numerical methods), an about page, and the `/for-organizations` page with its links (PRD-09), required before the public launch.

Not in stage 1: signed-in features, server-side storage of user state, comments, progress tracking, quizzes, export of data files, payments.

### Stage 2 — Portfolio Lab (first B2B module)

Outline in [document 6](06-portfolio-lab.md). Its open questions (D01–D09) must be closed before it is built. It is behind sign-in and used by members of customer organizations under Quant Platform: it needs a Lumini account with a Quant membership (DEC-593, DEC-594). Saved work belongs to an organization, and a create defaults to the active organization. The Portfolio Lab is the first B2B core (**Decided**, DEC-595); a model platform comes later, if at all. The Learning Lab stays public regardless.

### Later

Stress tests, goal probability, factor models, strategy builder, walk-forward validation, crypto, regime models, API, alternative data, a model platform (idea paper [`docs/Quant/ideas/model-platform.md`](../ideas/model-platform.md); not the first core, DEC-595). No dates. The commercial model - plans, pricing, contracts, payment - is Open (O-14). The open part is never charged for (PRD-02).

## 1.5 Success criteria for stage 1

A release is done when:

1. Every lab in the release meets its acceptance criteria (documents 4–5) and the engine rules (document 3).
2. All labs work with no network access after the page has loaded, apart from fetching static assets.
3. Both themes pass the contrast and legibility requirements of document 2 on every lab.
4. On the reference devices ([ENG-60](03-lab-engine.md#37-performance-and-limits)), dragging any live parameter with default sizes keeps the view responsive within the stated budgets.
5. Opening any shared lab URL in a fresh browser reproduces the same state.
6. Product signal (**Default**, to be measured after launch, not a release gate): a tester from the audience, after using a lab, can explain in their own words the difference between the empirical estimate and the theoretical value shown.
7. B2B interest signal (**Default**, measured after the public launch, not a release gate): the number of inquiries from organizations that arrive through the PRD-09 route, counted from the contact channel (O-15) without analytics (O-05).

Checked before the public launch, not a release gate of 1.0: the `/for-organizations` page exists and every open page links to it (PRD-09).
