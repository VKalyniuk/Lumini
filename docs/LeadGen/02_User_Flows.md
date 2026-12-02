# 02 — User Flows & Use Cases

> **Project:** LeadGen · **Version:** 0.1 (draft) · **Status:** under review · **Related documents:** 01, 03–05

## 1. Purpose and conventions
This document describes user actions and the product's reaction, independent of any UI framework. The **main path** is the expected sequence, **alternatives** are valid deviations, **errors** are failures and recovery.

## 2. User roles
For the MVP we assume a `User` role that runs searches and manages their own leads. The split into `Admin/Member`, team roles and access rights is **not defined**.

## 3. MVP navigation map
```text
Home / Search
 ├─ Search form
 ├─ Search results
 │   └─ Business card → Save to leads
 ├─ Search history [Should]
 └─ Saved leads
     └─ Lead card → Status / Note / Delete
```

## 4. UF-01 — Creating a search
**Goal:** find companies by topic and geography. **Precondition:** the user has access to the product.

1. The user opens `New search`.
2. They enter a location (city/region; precision depends on the agreed UX) and a keyword or business category.
3. The system validates the form and shows the range/limits, if there are any.
4. The user runs the search; the system creates a task and shows its status.
5. If there are results, it shows the list of companies and the number of records found.

**Alternatives:** the user can go back to the parameters and change the query. **Errors:** empty query, ambiguous location, limit exceeded, source unavailable. **Result:** a Search record and an available search state.

**1.0 scope (LG-DEC-02, LG-DEC-20, LG-DEC-29, LG-DEC-04):** the location and the topic are free text, with no category and no clarification of an ambiguous location. The search runs within the user's request: the page shows it in progress and it ends `completed`, `partial` or `failed`; there is no queued state and no cancel. Timing: target under 30 s, hard stop at 2 min (`partial` if anything arrived, else `failed`).

## 5. UF-02 — Viewing and filtering results
1. The user opens the result list of a specific Search.
2. They see a short description of each business, the available contact fields and the enrichment state.
3. They apply a `has website` / `no website`, `has phone`, `has social networks` filter and other supported conditions.
4. They sort the list; open a business card or select businesses for a bulk action.

**Alternatives:** the filter matches nothing — show an empty state and a way to reset the filters. **Rule:** a missing/unchecked field must not be treated as `none` without grounds.

## 6. UF-03 — Viewing a business and enriching data
1. The user opens a business card from the list.
2. They see the name, address, category, phone, website, Google Maps URL, rating and reviews when available.
3. They see the available social profiles and the status of their discovery/verification.
4. They can follow an external link; the source and the time of the data update are available in the details.

**Alternatives:** no website, social networks not checked, incomplete data. **Errors:** enrichment failed — the card and the save button still work.

## 7. UF-04 — Saving one or several leads
1. The user clicks `Save` on a card or marks several results.
2. The system checks whether the business is already saved in the same data space.
3. New businesses are saved as Lead; already saved ones are marked accordingly.
4. The user sees a summary: `added`, `already saved`, `errors`.

**Rule:** do not create a second active Lead for the same Business within a workspace. **Error:** a partial failure of a bulk save does not roll back the successful records.

## 8. UF-05 — Working with saved leads
1. The user goes to `Saved leads`.
2. They view and filter the list; open a lead card.
3. They add a note and change the status (proposal: `new`, `reviewing`, `qualified`, `not_interested`).
4. If needed, they remove the lead from their list, confirming the action.

**Result:** status/note changes are saved; the historical Business may remain independently of the lead list. **Open decision:** whether archiving is needed instead of deletion.

## 9. UF-06 — Repeat search and history
**Priority: Should.** The user opens the history, sees the date/parameters/status of a search, goes to the saved results or repeats the query with the same parameters. A rerun is a new Search, not an overwrite of the old one; identical Business records are reused if the source and storage rules allow it.

## 10. Non-standard scenarios and states
| Situation | Expected behavior |
|---|---|
| Zero results | A clear message + a chance to refine the geography/topic |
| Partial results | A `partial` marker, access to the businesses received |
| External service unavailable | Error status and a rerun (if permissible) |
| Duplicate from another search | One Business, different SearchResult occurrences |
| No social profile | `not_found` only after a check was performed; otherwise `not_checked` |
| Outdated record | Time of last check; do not give the impression of current data |
| User left the page | The state of the search task must not be lost without a trace |

## 11. UX requirements and accessibility
- Visible loading / partial / completed / failed search states.
- Labeled fields, text explanations of errors; keyboard operation for the main scenarios.
- A clear distinction between the `Select` action and `Save as lead`.
- For incomplete data a neutral `Not specified` / `Not checked` is used, not a zero score.

## 12. Open questions
1. Can long-running searches be paused/cancelled?
2. Will enrichment run automatically for all businesses or only for selected ones?
3. Which filters are really available before enrichment completes?
4. Does the user see progress as a percentage, or only a status?
5. Is a separate onboarding needed for the first search?
