# 8. Open questions

## 8.1 Open questions

| ID | Question | Default until decided | Blocks |
| --- | --- | --- | --- |
| O-03 | Product name, domain and logo. "Quant" is a working name. | Quant | Public launch |
| O-04 | Confirm the release split 1.0 / 1.1 / 1.2. | As in 1.4 | Release planning |
| O-05 | Analytics: none, or anonymous aggregate usage counts? Which tool, and is a consent banner needed? | No analytics | Launch |
| O-06 | Add Merton jump-diffusion to LAB12? | Not included | LAB12 scope |
| O-07 | Confirm numerical tolerances for LAB12 after a prototype (LAB11 decided, DEC-341; measurements in Q-037). Answered for LAB12 too: the tolerances hold, measurements in Q-039. | Values in document 5 | LAB12 acceptance |
| O-09 | How to validate learning value with real users (number of testers, method)? | Informal sessions with 5 testers after release 1.0 | Product signal in 1.5 |
| O-10 | Stack and architecture document. | — (DEC-07) | Start of implementation |
| O-11 | Ownership, contact and legal notice: who is named as owner or publisher, a contact address, any imprint or copyright line, on About and in the footer. | None shown | Public launch |
| O-12 | Buyer segment: which organizations Quant is sold to first (banks, asset managers, corporates, consultancies, universities, public sector, ...). | None chosen - deferred by the owner (2026-11-22) until the first conversations with prospects; the open part is unchanged and `/for-organizations` stays generic | Stage 2 audience and scope (D01, D02); the wording of `/for-organizations` |
| O-14 | Commercial model and terms: plans, pricing, trial, contract or self-service payment, terms of service and data processing for customer data. | No payment in the product; access is granted by onboarding (O-16) | A paid stage 2 launch |
| O-15 | Route from the open labs to the product: the contact channel (mailto, form, demo booking), where inquiries go (LeadGen or elsewhere), and the privacy notice if personal data is collected. | A mailto link on `/for-organizations` to the address from O-11; no form, nothing stored | Public launch |
| O-16 | Customer onboarding and administration: who creates a customer organization under Quant Platform and its users and memberships; whether a customer gets its own admin role over its subtree; whether self sign-up exists. | Platform Admin onboards each customer by hand (DEC-11); no customer self-admin, no self sign-up | Onboarding the first customer |

## 8.2 Portfolio Lab questions (stage 2)

Closed before stage 2 starts; they do not block the Learning Lab.

| ID | Question | Initial proposal |
| --- | --- | --- |
| D01 | Target users and buyer of stage 2, and how to validate value | Users inside customer organizations (analysts, risk and portfolio staff); the buyer comes from O-12. Validate the main scenario with representatives of one or two prospect organizations |
| D02 | Release content | Document 6 scope; end-to-end scenario first, optimiser after |
| D03 | Assets, currencies, frequency | Limited ETF catalogue, USD, daily, long only, no leverage |
| D04 | Data source and semantics | Versioned dividend- and split-adjusted data; gap thresholds; licensing terms |
| D05 | Portfolio rules | Buy-and-hold and month-end rebalancing, fractional shares, no flows; weight tolerance, costs, simulation calendar |
| D06 | Models and calibration | Minimum history, degenerate covariance handling |
| D07 | Formulas and accuracy | Quantile method, reference examples, tolerances; criteria for adding Sharpe, Sortino, VaR, CVaR |
| D08 | Limits and timing | Assets, steps, paths, hardware, time, storage — from measurement |
| D09 | Commercial features of stage 2 | Accounts, organizations and access are Lumini's (DEC-593, DEC-594), not open. Open: export; saved experiments (Default: owned by an organization); how plans or limits are applied (O-14); whether the seeded administrator gets a Quant membership (left out by Q-001); whether existing Quant memberships carry over |
