# 01 — MVP Scope

> **Project:** LeadGen · **Version:** 0.1 (draft) · **Status:** under review · **Related documents:** 02–05

## 1. Purpose of this document
Record the product value, the boundaries of the first version, and the criteria by which the team knows the MVP is ready. This is a product specification, not a technology choice.

## 2. MVP vision
LeadGen helps a user find companies by topic and geography, review the public business information available about them, including the website and social networks, and save selected companies as leads for preparing commercial proposals later.

**Main value:** cut the manual work between finding companies on a map and having an organized list of promising leads.

**Main user outcome:** a list of saved leads with a clear source and completeness of data.

## 3. Target audience and tasks
| Audience (hypothesis) | Task | Outcome |
|---|---|---|
| Sales specialist / lead researcher | Find businesses in a given niche and city | A relevant selection |
| Agency owner / freelancer | Find businesses that can be offered services | A list for manual outreach |
| Business development manager | Select companies by availability of a website, social networks, etc. | Prioritized leads |

The primary persona is the agency or freelancer prospecting local businesses (LG-DEC-08); the other two are secondary.

## 4. MVP boundaries (In Scope)
| ID | Feature | Expected behavior | Priority |
|---|---|---|---|
| MVP-01 | New search | Enter a location and a topic/category, run the search | Must |
| MVP-02 | Result list | Show the companies found, the search state and key fields | Must |
| MVP-03 | Business card | View name, address, category, phone, website, map link, rating/reviews when available | Must |
| MVP-04 | Online profile discovery | Identify available public links to social networks, showing the verification status | Must* |
| MVP-05 | Filters and sorting | By name, location, presence of website/phone/social networks, rating when available | Must |
| MVP-06 | Saving | Save one or several businesses to the user's own lead list | Must |
| MVP-07 | Lead management | View, notes, status, removal from the list | Must |
| MVP-08 | Duplicate prevention | Saving a business again does not create an extra lead within one workspace | Must |
| MVP-09 | Search history | View previous searches and results, if they are stored | Should |
| MVP-10 | Lead tags | Add free-form labels (after 1.0, LG-DEC-03) | Should |

\* The mechanism and completeness of social network discovery depend on the chosen sources and their permissions; the absence of a link **does not mean** the absence of a profile.

**1.0 scope:**
- MVP-01: the topic and the location are free text; there is no category, radius, area or language parameter and no disambiguation of the location (LG-DEC-02, LG-DEC-20).
- MVP-04: links observed on the business's website homepage are shown unverified and are not stored (LG-DEC-06, LG-DEC-19).
- MVP-09: history keeps each search's parameters, run metadata and the place reference per result, not the place details (LG-DEC-09, LG-DEC-10).

## 5. Out of MVP scope
- Automatic creation and sending of personalized commercial proposals.
- A full CRM, sales funnels, email campaigns and automated contacting.
- Bulk collection of personal data of employees or private contacts.
- Automatic AI-based lead scoring.
- Support for many external business directories as equal sources.
- Mandatory integration with external CRMs, export to CSV/XLSX (a separate decision).

## 6. Product principles and assumptions
1. **Business ≠ Lead.** A Business is a business that was found; a Lead is a business deliberately saved for work.
2. We cannot promise "all businesses" in a region: we show the number actually found and the coverage limits.
3. Fields may be empty; the interface distinguishes `not found`, `not checked` and `error`.
4. Saving a lead must not depend on enrichment succeeding.
5. We store the origin and the retrieval date of key data.
6. We use only permitted sources and ways of obtaining/storing data; access and licensing rules are checked before implementation.

## 7. Core entities
`Search` (a user's query) → `SearchResult` (a business's participation in a search) → `Business` (a unique catalog record) → `Lead` (a chosen business in the user's list). Additional entities: `BusinessSocialProfile`, `LeadNote`, `Tag`.

**1.0 scope (LG-DEC-09, LG-DEC-13, LG-DEC-06, LG-DEC-19, LG-DEC-03, LG-DEC-14, LG-DEC-27):** no `Business` catalog record, `BusinessSocialProfile`, provenance record or `Tag` is stored; a search result and a Lead keep only the provider's place reference, and social links are transient. A Lead holds one note of up to 4000 characters.

## 8. MVP success criteria
| Metric | How it is measured | Target |
|---|---|---|
| Search → viewing results | Share of valid searches for which a completed result or an explicit failure reason is available | Set after the pilot |
| Result → saving | Share of sessions with at least one saved lead | Set after the pilot |
| Identification quality | Share of verified repeat appearances of one business without a duplicate | Set after the test set |
| Transparency | Every search has a status, a count of records received and a partial-result message | 100% |
| Manageability | The user can reopen a saved lead and add a note | 100% in acceptance tests |

## 9. Risks, dependencies and constraints
- Availability, terms of use, quotas, cost and data storage restrictions of Google Maps/Places and other sources.
- Uneven coverage by country, city, category and query language.
- Difficulty telling branches, duplicates and chain businesses apart.
- Uncertainty in "find social networks": matches may be false; a source and a confidence level are needed.
- Privacy, data protection and legal requirements for information about natural persons.

## 10. Open decisions
- **Resolved**, with the answers in `06_Decisions.md`: LG-DEC-01 to LG-DEC-05, LG-DEC-07 (data source) and LG-DEC-08 (persona).
- **LG-DEC-06: Resolved for reference-only saving**, in `06_Decisions.md`: social-link discovery or verification is not a prerequisite; future enrichment remains separate.
- **Pilot country:** open, escalated to the owner; the product-owner recommends the Netherlands. It blocks only the pilot test set.



## 11. Readiness criteria for development
- [ ] In Scope / Out of Scope agreed.
- [ ] Primary user and launch geography chosen.
- [ ] Search behavior and error scenarios agreed (docs 02, 05).
- [ ] Required fields and business identity rules defined (doc 04).
- [ ] Availability and permitted uses of external sources verified.
- [ ] Must-priority requirements have verifiable acceptance criteria (doc 03).
