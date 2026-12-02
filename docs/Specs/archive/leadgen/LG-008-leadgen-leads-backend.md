# LG-008 - LeadGen Leads backend

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Draft review:** Ready for `/plan` (2026-11-03); spec-reviewer and independent technical review found no open findings.
- **Tier:** 2
- **Services:** LeadGenSearch, Access, BuildingBlocks.Sdk
- **Depends on:** Implemented LG-005
- **Follow-up:** LG-009 supplies frontend integration; it is not a prerequisite.
- **Architecture docs:** docs/Architecture/02-Service-Architecture.md, docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/04-Api-Endpoints.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: new persisted aggregates, permission catalog entries, SDK contracts and migrations
span LeadGenSearch and Access. This backend change adds no runtime service or BFF route.

## Problem

`LeadGenSearch.Sdk/ISearchApi.cs` exposes search run/history only. The service's
`IReadDb`, `LeadGenSearchWriteDbContext` and `Authorization/TargetOrganizations` know
Search/result records, but cannot save, list or triage Leads. `EntityTypeAccess` and its
SDK mirror end at Search (7). FR-LEADS-01..06 therefore have no backend contracts.

The conceptual dictionary's Business fields are not implemented. LG-DEC-09/10 retain
only place IDs in search history; copying live company data into a Lead would evade that
boundary. A Lead must also retain its own identity, organization and triage independently
of repeated searches for the same provider reference.

## Outcome

Each R number identifies one rule; Acceptance refers to these numbers.

1. **R1 - Reference-only ownership.** Save an organization-owned Lead referencing a
   content-free BusinessIdentity. Add no provider name, address, contact, rating or
   snapshot fields; do not auto-fill the user-authored triage note with provider content.
   Internal BusinessId remains distinct from SourcePlaceId (LG-DEC-13).
2. **R2 - Save target.** Save requires Lead Write over the named organization, or active
   organization when omitted, through `IOrganizationScopedRequest`. The handler resolves
   the same per-request context as the gate; no membership means refusal.
3. **R3 - Source authorization.** Before reading source proof, authorize a
   `GetSearchByIdQuery` with `IRequestAuthorizer.AuthorizeAsync`. Lead Write alone grants
   no Search Read and inaccessible/unknown sources reveal no existence.
4. **R4 - Source proof.** Resolve the submitted rank from the stored source Search. Its
   organization must equal the resolved target; derive Source/SourcePlaceId from that row,
   never from browser business data. Missing authorized proof refuses without staging.
   Live and history saves use this same proof; no provider fetch or social-link discovery/
   verification is required (LG-DEC-06).
5. **R5 - Normal duplicates.** An existing Lead for the target organization and BusinessId
   returns AlreadySaved and its ID, without changing note, status, source or timestamps.
   Another organization may have its own Lead for the same identity.
6. **R6 - Races.** Unique constraints enforce one identity per provider tuple and one Lead
   per organization/business. Concurrent losers keep the existing commit-time 409 rule;
   do not promise that racing saves both return success or replay a POST automatically.
7. **R7 - Triage.** A new Lead starts New with no note. Updates permit any transition among
   New, Reviewing, Qualified and NotInterested and one optional plain-text note of at most
   4,000 characters. Normalize whitespace-only notes to null, trim outer whitespace and
   enforce the bound after trimming. Undefined statuses are invalid.
8. **R8 - Immutable identity.** Updates change status/note only. Organization, BusinessId,
   original SourceSearchId and CreatedAt remain fixed. Equal normalized values are a no-op;
   real changes set UpdatedAt from the injected clock. Writes are last-write-wins.
9. **R9 - Removal.** Delete permanently removes the Lead and its note, leaving Search
   history and shared BusinessIdentity intact. A later save creates a new Lead with default
   triage; no archive, restore or tombstone is introduced (LG-DEC-14).
10. **R10 - Reads.** List returns only the active organization's Leads, optionally filtered
    by defined status, ordered CreatedAt descending then ID, with matching TotalCount.
    By-ID reads/updates/deletes use the ordinary membership reach gate; lists do not union
    descendants. Lead Read suffices without Search Read for existing Lead management.
11. **R11 - Permission catalog.** Add Lead with stable ID 8 to both mirrored catalogs,
    `All` and `LeadGenTypes`, and grant Write to the two existing seeded admin roles via
    migration. Existing custom roles gain nothing automatically.
12. **R12 - Organization deletion.** Extend the existing organization-deletion consumer in
    place to remove that organization's Leads before its Searches, in the inbox commit.
    Another organization's Leads and shared identities survive; the message is ungated.
13. **R13 - Transactions.** A single save commits identity and Lead together through the
    existing command pipeline. Normal duplicate saves stage no changes. There is no
    server bulk command: LG-009 submits independent single-item requests for partial success.
14. **R14 - Read contract.** Authorized Lead DTOs expose references and triage only, including
    a generated Maps link. No global BusinessIdentity browser catalog, company card,
    automatic enrichment or creator identity is implied by the response.

## Out of scope

- BFF routes and UI: LG-009. Search rerun: LG-010.
- Full Business aggregate/card, provider-content persistence, manual business entry, reference merge/split, name matching, contacts, enrichment and export.
- Archives, multiple notes, note history, authorship, tags, status-transition workflows and moving a Lead between organizations.
- Bulk endpoints, transparent commit-race recovery, new queues/releases/audiences or splitting Leads into a new service.
- Background identity garbage collection, richer provider/social retention and new retention promises; source-use enablement remains LG-011/LG-DEC-16's rollout gate.

## Contracts

All proposed types live in `LeadGenSearch.Sdk/Leads/`; `ILeadApi : ILeadGenSearchApi`
has `[RestResource("leads")]`, preserving the SDK-first and Result conventions of
`ISubscriptionApi` in Customer. No existing Search wire contract changes.

| Method/path | Request and response | Authorization |
| --- | --- | --- |
| POST `/api/leads` | `SaveLeadCommand : ICommand<SaveLeadResultDto>` -> `{ Id, Outcome }` | Lead Write, organization-scoped; secondary Search Read per R3 |
| GET `/api/leads` | `GetLeadsQuery : IPaginatedQuery<LeadSummaryDto>` -> paginated summaries | Lead Read, active-only handler |
| GET `/api/leads/{id}` | `GetLeadByIdQuery : IQuery<LeadDto?>, IScopedRequest` | Lead Read over target |
| PUT `/api/leads/{id}` | `UpdateLeadCommand : IUpdateCommand, IScopedRequest` -> Result | Lead Write over target |
| DELETE `/api/leads/{id}` | `DeleteLeadCommand : ICommand, IScopedRequest` -> Result | Lead Write over target |

`SaveLeadCommand` fields: `Guid SourceSearchId`, `int Rank`, `Guid? OrganizationId`.
Its explicit TargetOrganizationId returns OrganizationId; LeadGen forms send null.
`SaveLeadOutcome` is Added (0) or AlreadySaved (1). Save accepts no SourcePlaceId, business
content, status or note. Invalid empty source ID/rank is rejected before proof lookup.

`GetLeadsQuery` fields: Skip, Take (default 50), nullable `LeadStatus Status`; no organization
parameter. Reject negative Skip, non-positive Take, Take above 100 or an undefined status.
`UpdateLeadCommand` fields: route-bound Id, LeadStatus Status, nullable string Note.
Get/Delete take route-bound Id. Identity/organization/provenance setters are absent.

`LeadSummaryDto` fields: Id, OrganizationId, BusinessId, Source, SourcePlaceId, MapsUrl,
Status, CreatedAt, UpdatedAt. `LeadDto` adds SourceSearchId and Note. `LeadStatus` mirrors
the domain enum by stable numeric values 0..3 in R7's order; shared camel-case JSON renders
NotInterested as `notInterested`, while the UI label is "Not interested". BusinessId is
an opaque internal GUID; it is not a provider identifier or evidence of another tenant's Lead.

Generate MapsUrl from escaped place ID using the existing Maps search URL pattern, with
the ID as both query fallback and query_place_id. Do not fetch source Search fields to
populate a company label for a Lead-only caller. Do not store the generated URL.

Apply `[RequiresPermission]` to each request. Extend `TargetOrganizations` with Lead
lookup and preserve Search resolution. There are no service admissions. Source proof
reuses `IRequestAuthorizer` directly; the current gate supports one permission attribute,
so do not invent multi-attribute conjunction support or call a nested save command.

Mediated errors follow `ResponseDecorator`: outcome statuses are in the Result envelope
even when transport HTTP is 200. 400 covers malformed proof/triage/paging; 403 covers
gate refusals and readable-source/target mismatch; 404 covers authorized missing rank or
a record disappearing after authorization; 409 covers commit races; unexpected faults
remain opaque 500. Missing/invalid authentication at the edge may be a real HTTP 401.
Never answer a source existence/proof question before R3's authorization.

## Domain

Use the existing LeadGenSearch zone/schema and Clean Architecture/CQRS seams (Architecture
02 and 09); all following aggregate and port names are proposed, not existing APIs.

- **R1,R6:** `BusinessIdentity : AggregateRoot<BusinessId>` stores only internal Id,
  Source and SourcePlaceId. Reject blank source/ID, preserve case and identity values;
  compare the exact pair, not names or website heuristics. Map `business_identities` with
  unique `(source, source_place_id)`. It is shared content-free identity, not a tenant's
  Business record; do not expose global lookup/existence through SDKs.
- **R1,R7-R9:** `Lead : AggregateRoot<LeadId>` stores Id, OrganizationId, BusinessId,
  SourceSearchId, Status, Note, CreatedAt, UpdatedAt. Proposed Create/UpdateTriage/MarkDeleted
  methods enforce R7-R9. Creation sets both times from TimeProvider. Add internal
  LeadCreated/LeadTriageChanged/LeadDeleted domain events carrying IDs, organization and
  timestamp, without note/provider content; no integration messages or outbox are added.
- **R6,R8:** Map `leads` with unique `(organization_id, business_id)` and a list index
  `(organization_id, created_at DESC, id)`. No concurrency token: triage is decided from
  its own row; uniqueness uses the database, retaining UnitOfWork's race translation.
- **R4,R9,R12:** Foreign keys to BusinessIdentity and source Search are restricted on
  delete; both belong to this service. OrganizationId is held by value, with no FK into
  Access. The deletion consumer removes Leads and Searches together, so source-proof
  integrity does not prevent cleanup. Retain the existing handler's identity/inbox history.
- **R3-R6,R13:** Proposed `IBusinessIdentityRepository` supports exact-tuple lookup and
  staged addition; `ILeadRepository` supports ID/organization-business lookup and staged
  changes. Repositories never SaveChanges or open autonomous transactions. Save authorizes
  and validates stored source/rank, finds or creates the identity, then returns an existing
  Lead or stages a new one; the command commit is the only persistence boundary.
- **R10,R14:** Extend `IReadDb` and both contexts with corresponding write models/read
  projections and joins, as existing Search/Customer Subscription patterns. Add handler
  classes under Application/Leads and `Api/Endpoints/Leads.cs` using Mediate helpers.
- **R11:** Update `EntityTypeAccess`, SDK `EntityType`, mirrored tests and
  `RoleAccessConfiguration`; create an Access seed migration for Platform Admin/LeadGen
  Admin's Lead grants. ID 8 must still be free when implemented; never renumber a merged ID.

Add a LeadGenSearch migration for the two tables, indices and local FKs; existing Search
rows are not backfilled into Leads. Down removes Leads before identities and loses their
data; Access Down removes only the new seeded grants. Rollback after users create Leads
therefore requires an explicit data-preservation/deployment decision. No new runtime
configuration, database Secret or service release is needed.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Domain.UnitTests`:

- BusinessIdentity_ValidReference_KeepsInternalAndProviderIdentifiersDistinct (R1)
- BusinessIdentity_BlankReference_IsRejected (R1)
- Lead_Create_StartsNewWithoutNoteAndWithImmutableOwnership (R1,R7,R8)
- Lead_UpdateTriage_AllDefinedTransitionsAndBoundedNotes_AreAllowed (R7)
- Lead_UpdateTriage_UndefinedStatusOrOverlongTrimmedNote_IsRejected (R7)
- Lead_UpdateTriage_UnchangedNormalizedValues_PreservesTimeAndRaisesNoEvent (R8)
- Lead_UpdateTriage_ChangedValues_UpdatesTimeAndRaisesContentFreeEvent (R8)
- Lead_MarkDeleted_RaisesDeletionEventWithoutNoteContent (R9)

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- SaveLead_OmittedOrganization_UsesGateResolvedActiveTarget (R2)
- SaveLead_SearchReadRefused_DoesNotReadProofOrStageChanges (R3)
- SaveLead_SourceMismatchOrMissingRank_RefusesWithoutStaging (R4)
- SaveLead_ValidStoredRank_DerivesReferenceWithoutProviderCall (R4)
- SaveLead_NoSocialData_SavesReferenceWithoutVerification (R4)
- SaveLead_ExistingLead_ReturnsAlreadySavedWithoutChangingTriageOrSource (R5)
- SaveLead_SameIdentityInAnotherOrganization_CreatesSeparateLead (R5)
- SaveLead_NewIdentityAndLead_StageInOneCommandUnitOfWork (R6,R13)
- SaveLead_CommitConflict_IsNotCaughtOrAutomaticallyReplayed (R6)
- DeleteLead_ThenSaveAgain_CreatesNewDefaultLeadAndPreservesHistory (R9)
- GetLeads_ActiveOrganizationAndStatus_FiltersOrdersAndCountsSameSet (R10)
- GetLeads_InvalidPagingOrStatus_IsRejected (R10)
- TargetOrganizations_LeadAndSearchIds_ResolveOnlyTheirOwningOrganizations (R10)
- LeadRequests_NoSearchGrant_CanReadUpdateAndDeleteAuthorizedLeads (R10)
- UpdateLead_AuthorizedExistingLead_StagesNormalizedTriageOnly (R7,R8)
- DeleteLead_AuthorizedExistingLead_RemovesLeadWithoutRemovingIdentityOrSearch (R9)
- LeadMutation_RecordDisappearedAfterAuthorization_ReturnsNotFoundWithoutStaging (R10)
- LeadRequests_UnknownOrOutsideReach_DoNotRevealExistence (R10)
- OrganizationDeletion_LeadsBeforeSearches_PreservesOtherOrganizationsAndIdentities (R12)
- GetLead_AuthorizedReference_ReturnsNoProviderContentOrGlobalExistenceFlag (R14)
- LeadMapsLink_ProviderId_IsEscapedWithoutReadingSourceSearchMetadata (R14)

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- LeadMappings_ConstraintsAndColumns_EnforceDeclaredUniquenessAndLocalReferences (R1,R6,R8)
- LeadSchemaMigration_ExistingSearchShape_IsUnchangedWithoutLeadBackfill (R1,R12)

`Kmg.Lumini.Access.Domain.UnitTests`:

- EntityTypeAccess_Lead_IsIdEightInAllAndLeadGenTypes (R11)

`Kmg.Lumini.Access.Application.UnitTests` (existing EntityTypeMirrorTests):

- EntityTypeMirror_Lead_MatchesDomainIdAndName (R11)

`Kmg.Lumini.Access.Infrastructure.UnitTests`:

- SeededRoles_LeadWrite_AddedOnlyToPlatformAndLeadGenAdmins (R11)

At implementation, run both affected service gates and a disposable PostgreSQL migration
and concurrency check: race identity creation and organization-business insertion, verify
one surviving row and loser 409, then delete an organization with Leads (R6,R12,R13).
Also verify normal duplicate save leaves triage untouched, source FK races cannot leave
partial identity/Lead commits and migrations work on existing/empty databases. Unit mocks
do not prove unique-index behavior. No live Google call is required.

## Architecture docs at merge

- `02-Service-Architecture.md`, `03-SDK-and-Contracts.md`, `04-Api-Endpoints.md`: Leads in the existing backend and their SDK/endpoint surface.
- `09-Persistence-and-CQRS.md`: content-free identities, Leads, constraints, deletion order and migration rollback implications.
- `10-Roles-and-Access.md`: Lead catalog ID and seeded grants.
- `11-Authentication-and-Authorization.md`: Lead target resolution, secondary Search proof authorization and active-only lists.
- `08-Testing-Strategy.md`: new domain/application/mapping cases and PostgreSQL uniqueness verification.

## Plan

Extend the implemented LG-005 backend independently of LG-006/007/011. First build
the coherent domain models and Access permission catalog in parallel, then parallelize
SDK contracts and read/port surfaces, then implement persistence, save, reads and cleanup.
Task 4 owns IReadDb/read-context and target-resolution additions so later tasks do not edit them;
use separate test classes and reserve ConfigureInfrastructure for task 5.

SDK impact: additive ILeadApi and DTO/request types; verify stable catalog ID 8 is still
free at implementation. Migrations: Access seeded grants in task 2; LeadGenSearch tables
in task 5, with no Search backfill. Release Access/catalog first, then LeadGenSearch schema
and API, then LG-009 Web. Down drops user Lead data: after use, rollback requires an
explicit data-preservation decision. Do not automatically roll back the schema.

Every task builds its affected service(s), ships the assigned tests and passes RepoLint.
The implementation gate also exercises PostgreSQL uniqueness/FK/commit races, 409 losers,
organization deletion and empty/existing database migrations as Acceptance requires;
unit mocks alone do not establish those facts.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| SR-1 / TL-2 | spec-reviewer, tech-lead | Ship BusinessId and Lead together; split SDK from read surfaces and name BuildingBlocks.Sdk as the mirrored catalog owner. |
| PA-3 | plan-audit | Assign recreation and gate cases without hidden cross-handler dependencies; add direct UpdateLead/DeleteLead and disappeared-record acceptance to task 8. Correct Access migration ownership to task 2. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1, 2 - Wave 2: 3, 4 - Wave 3: 5, 6, 7, 8.

Each unchecked item is one buildable commit with its tests and registrations.
Every Acceptance name is assigned exactly once. New test projects and moved files
are registered in Lumini.slnx; regenerate the docs index with documentation changes.
Independent tasks use distinct source/test files except solution registration.

- [x] 1. **Add BusinessIdentity and Lead domain models together.**
  Add BusinessId/BusinessIdentity and LeadId/LeadStatus/Lead with immutable typed identity, injected time, note rules and content-free events. Co-locate the three small event declarations in LeadEvents.cs and related cases in two test files (about eight source/test files); target under 1,500 lines. BusinessId and its Lead consumer ship together; repository ports belong to task 4.
  Tests shipped:
  - `BusinessIdentity_ValidReference_KeepsInternalAndProviderIdentifiersDistinct`
  - `BusinessIdentity_BlankReference_IsRejected`
  - `Lead_Create_StartsNewWithoutNoteAndWithImmutableOwnership`
  - `Lead_UpdateTriage_AllDefinedTransitionsAndBoundedNotes_AreAllowed`
  - `Lead_UpdateTriage_UndefinedStatusOrOverlongTrimmedNote_IsRejected`
  - `Lead_UpdateTriage_UnchangedNormalizedValues_PreservesTimeAndRaisesNoEvent`
  - `Lead_UpdateTriage_ChangedValues_UpdatesTimeAndRaisesContentFreeEvent`
  - `Lead_MarkDeleted_RaisesDeletionEventWithoutNoteContent`
  Depends on: none

- [x] 2. **Add Lead permission and seeded admin grants.**
  Update Access.Domain/Roles/EntityTypeAccess.cs and BuildingBlocks.Sdk/Authorization/EntityType.cs, the All/LeadGenTypes catalogs and RoleAccessConfiguration. Add the Access seed migration/snapshot and mirrored/seed tests; preserve custom roles and stable IDs. Migration required; verify ID 8 remains free.
  Tests shipped:
  - `EntityTypeAccess_Lead_IsIdEightInAllAndLeadGenTypes`
  - `EntityTypeMirror_Lead_MatchesDomainIdAndName`
  - `SeededRoles_LeadWrite_AddedOnlyToPlatformAndLeadGenAdmins`
  Depends on: none

- [x] 3. **Publish additive Lead SDK contracts.**
  Add ILeadApi and Lead requests/DTOs/enums under LeadGenSearch.Sdk/Leads, using task 2 EntityType.Lead. Preserve existing Search constructors/routes. Keep related response models/enums together where appropriate so this contract unit stays about 12 files. No handler, read context or migration changes here.
  Validation: build affected projects and run their existing regression tests.
  Depends on: 2

- [x] 4. **Add read projections, repository ports and target resolution.**
  Add IBusinessIdentityRepository/ILeadRepository and domain-based read projections, extending IReadDb, its read context/configurations and existing test doubles together. Add TargetOrganizations Lead resolution and its test here; use Domain LeadStatus in read models and map to SDK only in later handlers, so this unit needs no task 3 DTOs. About 10-12 files; reserve write mappings, repositories and ConfigureInfrastructure for task 5.
  Tests shipped:
  - `TargetOrganizations_LeadAndSearchIds_ResolveOnlyTheirOwningOrganizations`
  Depends on: 1, 2

- [x] 5. **Persist Lead identities and references in one unit of work.**
  Implement staged repositories, write mappings, write context/ConfigureInfrastructure registration and the LeadGenSearch migration/snapshot over task 4 ports. Migration required: unique keys, restricted local FKs, list index, no backfill or concurrency token; Down removes Leads first. Read context/configurations are already owned by task 4.
  Tests shipped:
  - `LeadMappings_ConstraintsAndColumns_EnforceDeclaredUniquenessAndLocalReferences`
  - `LeadSchemaMigration_ExistingSearchShape_IsUnchangedWithoutLeadBackfill`
  Depends on: 1, 4

- [x] 6. **Implement authorized idempotent single-Lead saving.**
  Add SaveLead with active target, secondary Search authorization before proof, rank-derived identity, unchanged normal duplicates and one pipeline commit. Do not catch/replay commit races or call providers. The delete-then-save case arranges a domain deletion and committed repository absence, testing recreation defaults without depending on task 8 Delete handler.
  Tests shipped:
  - `SaveLead_OmittedOrganization_UsesGateResolvedActiveTarget`
  - `SaveLead_SearchReadRefused_DoesNotReadProofOrStageChanges`
  - `SaveLead_SourceMismatchOrMissingRank_RefusesWithoutStaging`
  - `SaveLead_ValidStoredRank_DerivesReferenceWithoutProviderCall`
  - `SaveLead_NoSocialData_SavesReferenceWithoutVerification`
  - `SaveLead_ExistingLead_ReturnsAlreadySavedWithoutChangingTriageOrSource`
  - `SaveLead_SameIdentityInAnotherOrganization_CreatesSeparateLead`
  - `SaveLead_NewIdentityAndLead_StageInOneCommandUnitOfWork`
  - `SaveLead_CommitConflict_IsNotCaughtOrAutomaticallyReplayed`
  - `DeleteLead_ThenSaveAgain_CreatesNewDefaultLeadAndPreservesHistory`
  Depends on: 3, 4

- [x] 7. **Implement scoped Lead reads and permission cases.**
  Add list/by-ID handlers and escaped Maps links with active-only paging/counts and reference-only DTO mapping. Use task 4 target resolver. The no-Search-grant case exercises the real gate over all read/update/delete request contracts, without invoking mutation handlers; keep read tests distinct from save/mutation files.
  Tests shipped:
  - `GetLeads_ActiveOrganizationAndStatus_FiltersOrdersAndCountsSameSet`
  - `GetLeads_InvalidPagingOrStatus_IsRejected`
  - `LeadRequests_UnknownOrOutsideReach_DoNotRevealExistence`
  - `GetLead_AuthorizedReference_ReturnsNoProviderContentOrGlobalExistenceFlag`
  - `LeadMapsLink_ProviderId_IsEscapedWithoutReadingSourceSearchMetadata`
  - `LeadRequests_NoSearchGrant_CanReadUpdateAndDeleteAuthorizedLeads`
  Depends on: 3, 4

- [x] 8. **Implement Lead triage, deletion and mediated endpoints.**
  Add Update/Delete handlers and Api/Endpoints/Leads.cs over task 3 contracts and task 4 ports. Extend the existing organization-deletion consumer in place to remove Leads before Searches within its inbox commit; preserve identities/other tenants. Ship cleanup cases and update existing consumer test setup. No read-context, target-resolver, save-handler or DI-file edits here.
  Tests shipped:
  - `UpdateLead_AuthorizedExistingLead_StagesNormalizedTriageOnly`
  - `DeleteLead_AuthorizedExistingLead_RemovesLeadWithoutRemovingIdentityOrSearch`
  - `LeadMutation_RecordDisappearedAfterAuthorization_ReturnsNotFoundWithoutStaging`
  - `OrganizationDeletion_LeadsBeforeSearches_PreservesOtherOrganizationsAndIdentities`
  Depends on: 3, 4

## Review

Round 1 (range 40906ed2..c573bec9, 62 files): only `security-reviewer` selected (src touched in `*.Api`/`*.Infrastructure`, authorization, Access seed); no `src/` UI change, so no UI/UX review. Verdict PASS, no findings. Checked: every Lead contract carries `[RequiresPermission]` and no `[AllowsService]`; Get/Update/Delete resolve to the Lead's own organization; SaveLead authorizes `GetSearchByIdQuery` and requires same-organization proof; GetAll filters server-side by active organization. Not reviewed: BFF/UI surface (LG-009). No round 2.

## Open questions

- Service boundary? Extend LeadGenSearch, no new runtime service - default proposed by tech-lead; proof and persistence stay local.
- Business identity? Internal ID plus exact provider tuple, no global browser catalog - default proposed by tech-lead; preserve internal/external identity distinction.
- Data scope? Reference-only Leads with same-organization source proof - default proposed by product-owner, LG-DEC-13; preserve LG-DEC-09.
- Triage/removal? Four statuses, one 4,000-character note, permanent deletion and unchanged duplicate triage - default proposed by product-owner, LG-DEC-14; no archive/history model.
- Proof authorization? Reuse GetSearchByIdQuery's gate before stored proof lookup - decided by tech-lead; current gate has no multi-permission contract.
- Bulk/races? Independent single-item requests, normal duplicate success and commit-race 409 - decided by tech-lead; preserve existing unit-of-work policy.
- Retention/presentation scope? Content-free identities and reference-only Lead triage follow LG-DEC-09/10/13; provider/social content remains excluded - confirmed by product-owner and tech-lead; LG-011 owns later provider display/enablement, not an implementation prerequisite for this backend.
- Social verification before save? Not required for reference-only saving - decided by product-owner, LG-DEC-06; no profile verification is implied.
