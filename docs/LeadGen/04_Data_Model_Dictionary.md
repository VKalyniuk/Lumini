# 04 — Data Model & Data Dictionary

> **Project:** LeadGen · **Version:** 0.1 (draft) · **Status:** conceptual model, not a SQL schema · **Related documents:** 01–03, 05

## 1. Purpose, status and conventions
Define the meaning of fields, entity relationships, missing values and duplicate rules. The types below are logical (`text`, `date-time`, `number`, `enum`, `boolean`, `URL`, `ID`), not tied to a database. `Required` means required for **our record**, not a guarantee of presence in the external source.

## 2. Conceptual model
```mermaid
erDiagram
  SEARCH ||--o{ SEARCH_RESULT : returns
  BUSINESS ||--o{ SEARCH_RESULT : appears_in
  BUSINESS ||--o{ BUSINESS_SOCIAL_PROFILE : has
  BUSINESS ||--o{ LEAD : saved_as
  LEAD ||--o{ LEAD_NOTE : has
  LEAD }o--o{ TAG : tagged_with
```
The Lead model allows different workspaces in the future; the uniqueness rule is `(workspace_id, business_id)` for active leads. If the MVP is single-user, `workspace_id` may be implicit.

## 3. Entity: Business
| Field | Type | Required | Meaning / notes |
|---|---|---|---|
| business_id | ID | Yes | Internal immutable ID |
| source_place_id | text | Conditional | External ID, if storing it is allowed |
| name | text | Yes | Business name |
| categories | text[] | No | Normalized or original categories |
| address | text | No | Displayed address |
| city / region / country | text | No | Geographic attributes |
| latitude / longitude | number | No | Coordinates, if allowed and received |
| phone | text | No | Phone in a normalized format where possible |
| website_url | URL | No | Canonicalized website |
| maps_url | URL | No | Link to the source record |
| rating | number | No | Rating, not "0" if unknown |
| review_count | integer | No | Number of reviews at the time of retrieval |
| first_seen_at | date-time | Yes | First discovery of the business |
| last_observed_at | date-time | Yes | Last permitted check |

**Do not equate** `business_id` with `source_place_id`: external identifiers may be absent or change.

**1.0 scope (LG-DEC-09, LG-DEC-13):** no Business record is stored; a search result and a Lead keep only the provider's place reference, and place details come from the live response.

## 4. Entity: Search
| Field | Type | Required | Meaning |
|---|---|---|---|
| search_id | ID | Yes | Search ID |
| user_id / workspace_id | ID | Conditional | Owner/access context; depends on the auth model |
| query_text | text | Conditional | Key phrase |
| category | text | Conditional | Category; at least one of query_text/category is set |
| location_input | text | Yes | What the user entered |
| resolved_area | object | No | Normalized search area |
| status | enum | Yes | queued / running / completed / partial / failed |
| result_count | integer | Yes | Number of unique Business records received by this search |
| created_at / finished_at | date-time | Yes / No | Start/finish time |
| error_code | text | No | Failure reason code |

## 5. Entity: SearchResult
| Field | Type | Required | Meaning |
|---|---|---|---|
| search_result_id | ID | Yes | Link ID |
| search_id | ID | Yes | The corresponding search |
| business_id | ID | Yes | The business |
| result_position | integer | No | Order in the output, if defined |
| discovered_at | date-time | Yes | Time of appearance in the results |

**Uniqueness:** one `(search_id, business_id)` pair in the current result list.

## 6. Entity: Lead
| Field | Type | Required | Meaning |
|---|---|---|---|
| lead_id | ID | Yes | Lead ID |
| workspace_id / user_id | ID | Conditional | Ownership space |
| business_id | ID | Yes | Reference to Business |
| source_search_id | ID | No | The search it was saved from |
| status | enum | Yes | Proposal: new / reviewing / qualified / not_interested |
| created_at / updated_at | date-time | Yes | Creation/change time |
| archived_at | date-time | No | If soft-delete/archiving is chosen |

**Business data is not automatically duplicated into Lead.** If commercial processes need an immutable "snapshot", add `lead_snapshot` as a separate decision.

## 7. Entity: LeadNote / Tag
| Entity | Field | Type | Meaning |
|---|---|---|---|
| LeadNote | note_id, lead_id | ID | Link of a note to a lead |
| LeadNote | content | text | Content |
| LeadNote | created_at, author_id | date-time, ID | Audit; author_id when users exist |
| Tag | tag_id, name | ID, text | Label |
| LeadTag | lead_id, tag_id | ID, ID | Many-to-many link |

**1.0 scope (LG-DEC-14, LG-DEC-27, LG-DEC-03):** a Lead holds one note of up to 4000 characters; there is no Tag or LeadTag.

## 8. Entity: BusinessSocialProfile
| Field | Type | Required | Meaning |
|---|---|---|---|
| profile_id / business_id | ID | Yes | The profile and its business |
| platform | enum/text | Yes | instagram / facebook / linkedin / youtube / other |
| profile_url | URL | Conditional | URL only when the status is found |
| verification_status | enum | Yes | not_checked / pending / found / not_found / failed |
| confidence | enum | No | high / medium / low; do not hide doubt |
| source_type | text | No | website / provider / manual, etc. |
| checked_at | date-time | No | Last check |

`not_found` is best represented as the check status of a specific platform, even when there is no URL.

**1.0 scope (LG-DEC-06, LG-DEC-19):** no BusinessSocialProfile is stored; observed social links are shown unverified and are transient. The same holds for the provenance records of section 9.

## 9. Data provenance and quality
For key fields the metadata `source`, `observed_at`, `verification_status` is desirable. This may be a separate `DataObservation` entity in the technical model. Do not merge "we did not receive it because of an error" with "the source confirmed the absence".

## 10. Normalization, duplicates, updates
- Identification priority: a permitted stable source ID → verified combinations of name, address, website/phone.
- Name similarity **alone** does not prove it is the same business.
- Chain branches with different physical addresses may be separate Business records.
- A repeat Search may reference a previously known Business.
- Do not overwrite quality data with empty fields from a new source without a separate rule.
- For source conflicts record the origin, priority and observation date.

## 11. Lifecycle and retention
`Search` created → running → completes/partially completes/fails. `Business` discovered → (if needed) updated. `Lead` created → edited → deleted/archived according to policy. **Retention periods and the permissibility of caching external fields must be agreed according to provider rules and privacy requirements.**

**Implemented retention (LeadGenSearch, spec LG-005, `LG-DEC-09`).** A stored `Search` keeps only run metadata (query, location, status, counts, timestamps) and, per result, the provider's place id and rank; never the place content (name, address, phone, website, rating). Results are shown from the live response of the run. A search is kept until its organization is deleted, then removed with its results. The usage counters hold no content and stay. Storing more waits for Google's Places terms on storage to be verified.

## 12. Sample records
```json
{
  "business_id": "biz_001",
  "name": "Example Coffee",
  "city": "Lviv",
  "website_url": null,
  "last_observed_at": "2026-10-25T10:00:00Z"
}
```
```json
{
  "lead_id": "lead_001",
  "business_id": "biz_001",
  "source_search_id": "search_001",
  "status": "new",
  "created_at": "2026-10-25T10:05:00Z"
}
```
*Synthetic examples, not real business data.*

## 13. Open decisions
1. Separate users, workspaces and access between them.
2. Snapshot or live data in Lead (or both approaches).
3. A granular provenance table for each field or business-level metadata.
4. Merge/split policy for wrongly merged businesses.
5. Archiving, deletion and retention policy.
6. The list of fields allowed to be stored for a specific source.
