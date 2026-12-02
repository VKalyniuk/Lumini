# 03 — Functional Requirements

> **Project:** LeadGen · **Version:** 0.1 (draft) · **Status:** under review · **Related documents:** 01, 02, 04, 05

## 1. Purpose and format of requirements
Each requirement has an ID, a priority and a verifiable behavior. This is a list of product requirements, not an implementation plan. The **Draft** mark means a product proposal, not an approved decision.

## 2. Priorities and statuses
**Must:** required for the first release. **Should:** important, but can be deferred. **Could:** optional. All requirements currently have the status **Draft**.

## 3. FR-SEARCH — Search
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-SEARCH-01 | Must | The user can specify a geography and a search topic (phrase or category). An empty topic/geography is not accepted. |
| FR-SEARCH-02 | Must | Running creates a separate Search with a unique ID, parameters, time and status. |
| FR-SEARCH-03 | Must | The system shows `queued`, `running`, `completed`, `partial` or `failed`; the state is never left undetermined. |
| FR-SEARCH-04 | Must | For a finished search the number of unique businesses actually received is visible, not a promise of full coverage. |
| FR-SEARCH-05 | Must | Invalid parameters and exceeded limits return a human-readable message without creating uncontrolled tasks. |
| FR-SEARCH-06 | Should | A search can be repeated with the same parameters, creating a new record. |

**1.0 scope:** FR-SEARCH-01 takes a free-text topic and location, with no category (LG-DEC-02, LG-DEC-20). For FR-SEARCH-03 a search runs within the user's request and is shown in progress; only `completed`, `partial` and `failed` are stored, with a stop reason, and there is no `queued` state and no cancel (LG-DEC-29). Timing: target under 30 s, hard stop at 2 min (`partial` if anything arrived, else `failed`) (LG-DEC-04).

## 4. FR-RESULTS — Search results
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-RESULTS-01 | Must | Results are bound to a specific Search; one company is not duplicated within one result list. |
| FR-RESULTS-02 | Must | A row shows the name, category, location and other available fields; missing values are not invented. |
| FR-RESULTS-03 | Must | There are filters by presence of website/phone/social networks and relevant available fields. The `not_checked` status is not treated as `not_found`. |
| FR-RESULTS-04 | Must | There is sorting by at least name; sorting by rating/reviews only if the data exists. |
| FR-RESULTS-05 | Must | One or several rows can be selected for saving. |
| FR-RESULTS-06 | Should | For a large set there is pagination or incremental loading. |

## 5. FR-BUSINESS — Business card
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-BUSINESS-01 | Must | The card shows the name, categories, address, phone, website, map link, rating, review count — if the fields were received. |
| FR-BUSINESS-02 | Must | Links have clear external navigation; invalid URLs are not displayed as working. |
| FR-BUSINESS-03 | Must | The card marks missing and not yet checked data separately, and shows the enrichment status. |
| FR-BUSINESS-04 | Should | The card shows the source and the time of the last retrieval/verification of key fields. |

## 6. FR-ENRICH — Additional data
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-ENRICH-01 | Must | From permitted sources the system tries to discover the company's public profiles (Instagram, Facebook, LinkedIn, etc.). |
| FR-ENRICH-02 | Must | A check result has a status of `not_checked`, `pending`, `found`, `not_found` or `failed`. |
| FR-ENRICH-03 | Must | A link must be tied to the company itself; a doubtful match must not be automatically marked as verified. |
| FR-ENRICH-04 | Must | An enrichment failure does not block viewing a Business or creating a Lead. |
| FR-ENRICH-05 | Should | For each link the source, check time and (where possible) confidence level are stored. |

## 7. FR-LEADS — Saving and managing leads
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-LEADS-01 | Must | The user can save an individual Business as a Lead. |
| FR-LEADS-02 | Must | Saving again an already active Lead for the same Business in the same space does not create a duplicate. |
| FR-LEADS-03 | Must | A bulk save returns a summary of new, existing and failed records. |
| FR-LEADS-04 | Must | There is a view of the list of saved leads and their cards. |
| FR-LEADS-05 | Must | A note and a status of a lead can be added/edited. Proposed statuses: `new`, `reviewing`, `qualified`, `not_interested`. |
| FR-LEADS-06 | Must | The user can remove a lead from the list; the consequences of deletion are clearly explained. |
| FR-LEADS-07 | Should | Tags can be assigned and filtered by tags/status. |

**1.0 scope:** FR-LEADS-05's note is one note per Lead of up to 4000 characters (LG-DEC-14, LG-DEC-27). FR-LEADS-07's tags are not in 1.0 (LG-DEC-03; MVP-10 stays future).

## 8. FR-HISTORY — Search history
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-HISTORY-01 | Should | There is a list of searches with date, parameters, status and number of results. |
| FR-HISTORY-02 | Should | The user can reopen the results of a previously run search if their retention period has not expired. |

## 9. FR-UX — Interface state and messages
| ID | Priority | Requirement / acceptance criterion |
|---|---|---|
| FR-UX-01 | Must | For any long-running process clear statuses and possible errors are shown. |
| FR-UX-02 | Must | Empty lists have clear text and a next action. |
| FR-UX-03 | Must | After saving a lead the user gets a confirmation and the button state is updated. |
| FR-UX-04 | Must | A partial result is distinguished from a fully completed one. |

## 10. FR-EXPORT — Export (outside the MVP)
**FR-EXPORT-01 — Could:** export of selected leads to CSV with a safe set of fields. Do not build it in as a mandatory feature without separate agreement.

## 11. General business rules
1. `SearchResult` is a link between a Search and a Business, not a copy of the business itself.
2. A `Lead` is created only after an explicit user action.
3. Deleting a Lead is not the same as deleting the Business and the whole search history.
4. Duplication is determined primarily by a stable external ID, if it is allowed to be used; fallback rules need verification.
5. The `not_found` value is possible only after a check was carried out, not by default.
6. Whether data may be shown/cached/stored depends on the source's terms.

## 12. Traceability to scenarios
| User Flow | Main requirements |
|---|---|
| UF-01 | FR-SEARCH-01…06, FR-UX-01 |
| UF-02 | FR-RESULTS-01…06, FR-UX-02 |
| UF-03 | FR-BUSINESS-01…04, FR-ENRICH-01…05 |
| UF-04 | FR-LEADS-01…03, FR-UX-03 |
| UF-05 | FR-LEADS-04…07 |
| UF-06 | FR-HISTORY-01…02, FR-SEARCH-06 |

## 13. Open questions and acceptance criteria
**To be decided:** authorization/team model, result limits, enrichment launch strategy, categories and filters, fate of historical data on deletion, lead statuses.

**End-to-end MVP acceptance test:** the user creates a search → gets results or a clear error → opens a business → sees the available social links/verification status → saves the business → saves it again without a duplicate → finds the lead in the list → adds a note and changes the status.
