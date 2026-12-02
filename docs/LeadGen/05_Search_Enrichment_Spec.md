# 05 — Search & Enrichment Specification

> **Project:** LeadGen · **Version:** 0.1 (draft) · **Status:** product specification with technical constraints · **Related documents:** 01–04

## 1. Purpose and scope
Describe the expected behavior of searching for companies by geography and topic, matching them, and supplementing them with public profiles. **This document does not approve a specific API, a scraping approach, or any way to bypass a service's limits.** Sources and permitted operations need verification before implementation.

## 2. Search input parameters
| Parameter | Must/Optional | Rule |
|---|---|---|
| location | Must | A city, region or other supported geography; ambiguous names must be clarified |
| query_text | One of two | A phrase such as `coffee shop` |
| category | One of two | A business category; the interaction with query_text must be defined |
| radius / area | Optional | Only if the source and UX support it; the maximum area is configurable |
| result_limit | Optional | An agreed limit of requests/results; do not promise completeness |
| language | Optional | Language of the search query/interface where supported |

**Validation:** location and at least one topic criterion are required; a valid range of parameters; an explicit message for an unsupported area.

**1.0 scope (LG-DEC-02, LG-DEC-20, LG-DEC-04):** a search takes a free-text query and a free-text location, both required; there is no category, radius/area or language parameter and no disambiguation. The result limit is configuration, not a user input.

## 3. Geographic area and categories

**1.0 scoped default (LG-DEC-20; LG-007, LG-010):** Location remains descriptive free
text, with country/region guidance and an explicit provider-interpretation disclaimer.
Resolved-area selection and automatic disambiguation in the target requirements below
are deferred; the 1.0 slices do not claim to implement them.

- The system must distinguish the user's text input from the geographic area actually interpreted.
- If the geography is ambiguous (`Springfield`, `Paris`), the user must be able to pick the intended area before the run.
- Large areas may need segmentation. **Do not guarantee** that this yields all businesses without gaps.
- Categories and key phrases may return different results; explicit union/intersection semantics are needed if both parameters are given.

## 4. Search task lifecycle
```text
validate → queued → running → normalize → deduplicate → completed
                              ├────────────────→ partial
                              └────────────────→ failed
```
- `queued`: the request is accepted, execution has not started yet.
- `running`: retrieval/processing is in progress.
- `completed`: the planned volume of requests finished without critical errors; **does not mean completeness of Google Maps**.
- `partial`: part of the sources/segments did not finish, but usable results exist.
- `failed`: no result is available or the task stopped critically.

Store the start/finish time, the actual number of results and, where possible, the reason for incompleteness.

**1.0 scope (LG-DEC-29, LG-DEC-04):** a search runs within the user's request; only the end states `completed`, `partial` and `failed` are stored, with a stop reason; while it runs the page shows it in progress. There is no `queued` state, no background run and no user cancel. Timing: target under 30 s, hard stop at 2 min (`partial` if anything arrived, else `failed`).

## 5. Retrieving and normalizing businesses
1. Make a permitted request to the chosen business source, respecting the provider's limits.
2. Map the data to the Business Data Dictionary: name, categories, address, website, phone, rating, review count, etc. — **only when present**.
3. Check the format of URLs, phones and numeric fields without inventing values.
4. Create or update a Business according to the uniqueness policy and storage rules.
5. Create a SearchResult link for every unique business received in the Search.
6. Display the summary of the request and the coverage limits.

## 6. Deduplication and matching
**Level A — exact match:** a permitted stable source ID. **Level B — highly probable:** an agreed normalized address + name and an additional sign (phone/website). **Level C — doubtful:** only a similar name or nearby coordinates; do not merge automatically.

**Special cases:** chains/branches, relocations, one address for different companies, rebranding, multiple categories. A merge must not lose the link to the original Search.

## 7. Business enrichment
**Goal:** find the business's available public profiles and related contact links, initially via the official website and other permitted sources.

### 7.1 Proposed order
1. Check for a valid business website.
2. Where access is permitted, fetch the website's pages/links relevant to contacts and social networks.
3. Normalize links to Instagram/Facebook/LinkedIn/YouTube and other platforms.
4. Check that the profile matches the business; if uncertain, store `low confidence` or do not mark it as confirmed.
5. Record the status separately per platform: `not_checked`, `pending`, `found`, `not_found`, `failed`.

### 7.2 Important rules
- A missing website **does not mean** there are no social networks.
- A found URL **does not guarantee** that the profile is official.
- An unavailable page ≠ the profile does not exist.
- Enrichment may finish independently of the Search and must not block Save Lead.
- Data about natural persons, personal profiles and private contacts are outside this MVP.

## 8. Statuses, errors, retries
| Cause | Expected result |
|---|---|
| Validation failed | Do not start the Search; show the correction |
| Source temporarily unavailable | `partial` or `failed`, a clear code, a controlled retry |
| Quota/limit reached | Stop new requests according to policy; do not bypass the limit |
| Website does not open | `failed` for the relevant check, the Business is available |
| No social networks found | `not_found` only after a successful check of the supported sources |
| Doubtful match | Do not confirm automatically; keep an uncertainty marker |
| Part of the segments completed | `partial` with the results received and the reason |

Retries must be bounded, must not create duplicates and must respect the source's rules.

**1.0 scope (LG-DEC-29, LG-DEC-07, LG-DEC-30, LG-DEC-19):** a stopped search stores one stop reason: the deadline passed, the source was unavailable, or the monthly source-request allowance was used up. There are no segments. Social checks are transient and nothing about them is stored.

## 9. Limits, costs and coverage transparency
Before implementation agree on: the budget per search, the maximum area/number of segments, concurrency, the maximum number of requests and stop conditions. The interface must show **N businesses received** instead of **all N businesses in the region found**. An approximate coverage percentage must not be shown without a justified denominator.

**1.0 scope (LG-DEC-04, LG-DEC-07, LG-DEC-30):** per search at most 60 results and 3 billable source requests, target under 30 s, hard stop at 2 min (`partial` if anything arrived, else `failed`); at most 50 searches per organization per day; all searches together at most 900 source requests per month by default (`Search:MonthlySourceRequests`), which keeps the $0 ceiling inside the provider's free monthly quota.

## 10. Data freshness and reuse
- Timestamps are required for Search, Business and the check of social links.
- The system may reuse a business only within the source's permitted data policy.
- A repeat search must not silently change the history of the previous search.
- A separate decision is needed: whether to enrich all Business records automatically or only those shown/selected — it affects speed and cost.

## 11. Acceptance scenarios
| ID | Input / situation | Expectation |
|---|---|---|
| SE-01 | Valid location and topic | The Search reaches a clear final state; results are available |
| SE-02 | Empty topic | A validation error before the run |
| SE-03 | One company twice in a response | One Business within one SearchResult set |
| SE-04 | The same company in two searches | One Business (with confident identification), two SearchResult links |
| SE-05 | Business without a website | The card is shown; enrichment does not claim the absence of social networks without a check |
| SE-06 | The source returned only part of the data | `partial`; the available results are accessible |
| SE-07 | Social profile not confirmed | Do not mark as a verified official profile |
| SE-08 | The user saves a business during enrichment | The Lead is created; incomplete data does not block the action |

## 12. Data sources, legal and product constraints
A separate gate before development: determine the exact Google products/endpoints, the Places/Maps terms of use, the permissibility of long-term storage and display of attributes, attribution, quotas, cost, geographic restrictions and requirements for deletion/refresh. Also check robots.txt, site terms, social platform rules, personal data legislation and anti-spam rules for future outreach. **Do not plan scraping or bypassing protection as an assumed way of obtaining access.**

## 13. Open decisions
1. Which exact permitted provider / set of APIs will be the source of business data?
2. What does a region mean: administrative boundaries, a radius or a rectangle?
3. The maximum budget, time and volume of one search.
4. Enrichment strategy: all results, the first page, or only selected businesses.
5. Whether manual verification of doubtful social links is needed.
6. Rules for refreshing, caching and deleting data under the providers' terms.
