# LG-005 - LeadGen search backend: run a search, keep its history

- **Status:** Implemented
- **Tier:** 2
- **Services:** LeadGenSearch, Access (entity type), Host (AppHost), deployment (deploy/, pipelines/, terraform/)
- **Architecture docs:** docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/06-Orchestration.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it adds auth, persistence and deployment to a service, and a new entity type to Access.
It is the first of two specs: LG-005 (this) is the backend; LG-006 adds the LeadGen BFF proxy and
the `/searches` pages. Together they would pass the Tier 2 budget, so they are two specs.
It is built on the product decisions `LG-DEC-01..05, 07, 08, 09` (`docs/LeadGen/06_Decisions.md`).

## Problem

`Kmg.Lumini.LeadGenSearch` is a skeleton (LG-003): `ILeadGenSearchApi` has no audience and no
resource, `AddApi` registers no authentication, `AddInfrastructure` registers nothing, and there
is no database. LeadGen has no way to run a search, no stored history, and
`EntityTypeAccess.LeadGenTypes` is empty, so LeadGen Admin holds no grant.

## Outcome

1. A caller with `Write` on the new `Search` entity type runs a search; the service queries
   Google Places Text Search (New) and answers with the live results and the stored Search's id.
2. Searches are listed (active organization only) and read by id; both come from the database.
3. Provider limits (LG-DEC-04) and the $0 monthly ceiling (LG-DEC-07) are enforced in the service.
4. `dotnet build`, `dotnet test` and RepoLint `check` pass; the service runs under the AppHost.

## Out of scope

- **BFF proxy and pages** (LG-006), including the YARP route timeout, Google attribution and the
  creator column. **Businesses, Leads, enrichment, filters, rerun, export** (later specs).
- **Choosing the area before the run** (doc 05 section 3): the provider reads "<Query> in
  <Location>"; no `resolved_area` is stored, no `regionCode` is sent.
- **Stored place content.** Only the place id is stored (LG-DEC-09). No purge job. No re-fetch of
  place details for a stored Search (not in 1.0; a rerun shows current details, LG-DEC-10).
- **Queued/running states and a background worker.** **Created-by**: `ICallerContext` exposes no
  user id, so `Search` records none; LG-006 decides it.

## Contracts

`Kmg.Lumini.LeadGenSearch.Sdk`: `[ServiceAudience("leadgensearch")]` on `ILeadGenSearchApi`;
`ISearchApi : ILeadGenSearchApi`, `[RestResource("searches")]`, as `ISubscriptionApi`.

| Route | Request | Answer |
|---|---|---|
| `POST /api/searches` | `RunSearchCommand : ICommand<SearchRunDto>, IOrganizationScopedRequest` (`Write`) | `SearchRunDto` |
| `GET /api/searches` | `GetSearchesQuery : IPaginatedQuery<SearchSummaryDto>` (`Read`, no organization parameter) | page of `SearchSummaryDto` |
| `GET /api/searches/{id}` | `GetSearchByIdQuery : IQuery<SearchDto?>, IScopedRequest` (`Read`) | `SearchDto`; 403 unknown or out of reach |

All carry `[RequiresPermission(EntityType.Search, ...)]`. `RunSearchCommand`: `OrganizationId?`,
`Query`, `Location`. DTOs: `SearchSummaryDto(Id, OrganizationId, Query, Location, Status,
ResultCount, CreatedAt)`; `SearchDto` = summary + `IncompleteReason`, `ProviderRequestCount`,
`FinishedAt`, `Results` (`SearchResultRefDto(Rank, SourcePlaceId, MapsUrl)` list); `SearchRunDto(Id, Status,
IncompleteReason, Results)`, each live result `FoundBusinessDto(Rank, SourcePlaceId, Name,
Category?, Address?, Phone?, WebsiteUrl?, MapsUrl?, Rating?, ReviewCount?, BusinessStatus?)`.
Enums `SearchStatus {Completed, Partial, Failed}` and `IncompleteReason {None, Timeout,
SourceUnavailable, MonthlyQuotaReached}` live in the Sdk.

Access: `EntityType.Search = 7` (`BuildingBlocks.Sdk/Authorization/EntityType.cs`) and
`EntityTypeAccess.Search = new(7, "Search")`, in `All` and `LeadGenTypes`.

## Domain

`Search` (aggregate, `Domain/Searches/Search.cs`, `SearchId`): `OrganizationId`, `Query`,
`Location`, `Status`, `IncompleteReason`, `ResultCount`, `ProviderRequestCount`, `StartedAt`,
`FinishedAt`; factory `Search.Start(organizationId, query, location, startedAt)` holds the input
guards (rule 1); child `SearchResult` (`SearchId`, `Rank`, `Source`, `SourcePlaceId`), mapped
`HasMany` + cascade + `_results` backing field, as `RoleConfiguration`. No domain event, no
concurrency token (written once, never updated). No foreign key into Access.

Migration `Initial` in schema `leadgensearch`: `searches`, `search_results` (PK `(search_id,
rank)`, `ON DELETE CASCADE`), `organization_daily_usage` `(organization_id, day, searches)` PK
`(organization_id, day)`, `source_monthly_usage` `(source, month, requests)` PK `(source,
month)`, and `inbox_messages` (`LeadGenSearchWriteDbContext` calls `ApplyInbox`, as Customer);
index `searches(organization_id, started_at DESC, id)`. The usage tables are not aggregates
(`IWriteModelConfiguration`, never tracked). Reversible: `Down` drops them. Access migration
`AddSearchEntityType` inserts two `role_access` rows, `(7, Write)` for Platform Admin and
LeadGen Admin, as `AddEmailTemplateEntityType`; no hand edit of `RoleAccessConfiguration`.

## Rules

**Input and status**

1. `Query` and `Location` are trimmed, non-empty, at most 200 characters, any language, checked
   by `Search.Start` before anything is reserved. Failures are `ArgumentException` with no
   `paramName` (so the text reaches the caller as written), answered 400 with "Enter a
   location." / "Enter what to search for." / "Location must be 200 characters or fewer." /
   "Search text must be 200 characters or fewer."; nothing is stored, no provider call, no
   limit counted.
2. The provider request text is `"<Query> in <Location>"`, no bias, no region code.
3. Results: at most `MaxResults` (60), at most `MaxSourceRequests` (3) requests, page size 20;
   the same place id collapses to one result; `Rank` is the 1-based position in the stored list,
   contiguous after collapsing.
4. Status: all planned pages done (including 0 results, or stopping at a cap) -> `Completed`;
   deadline or source failure after some result -> `Partial`; the same with no result ->
   `Failed`. `IncompleteReason` is `None` for `Completed`, otherwise the cause.
5. One deadline, `Timeout` (2 min), a `CancellationTokenSource` linked to the request token. If
   the deadline fires and the request did not, the status is `Timeout`; if the request was
   cancelled, the handler rethrows, stores nothing, and the reserved quota stays counted. Storing
   the Search and the commit use the request token, never the deadline's. The Places client is
   `AddHttpClient<IBusinessSource, GooglePlacesTextSearch>` with `RemoveAllResilienceHandlers()`
   (EXTEXP0001, `#pragma` on that one call) and `HttpClient.Timeout` = `PlacesOptions.RequestTimeout`
   (30 s per page); a retry would bill twice.
6. A source failure (`BusinessSourceUnavailableException`: transport, any non-2xx, request
   timeout, missing API key) on page 1 -> `Failed`/`SourceUnavailable`; after page 1 ->
   `Partial`. 429 and 5xx log at `Warning`, other non-2xx at `Error`; never the key or the body.

**Limits**

7. After validation the handler reserves one day of the organization
   (`DailySearchesPerOrganization`, 50, UTC day); refused -> `BusinessRuleException` (409) "Your
   organization has reached its limit of 50 searches for today. You can search again after
   00:00 UTC." (number from configuration). Every stored Search counts, whatever its status. A
   daily reservation counts once made: also a monthly refusal on page 1 and a browser abort.
   Only a daily refusal counts nothing.
8. Before each page request it reserves one source request (`MonthlySourceRequests`, default 900,
   calendar month in `America/Los_Angeles`: Google's free usage resets at midnight Pacific on the
   1st; 900 is 90% of the 1,000 free Text Search Enterprise events); refused on page 1 -> `BusinessRuleException` 409 "Search is unavailable until
   next month: this month's search allowance has been used up." (no provider, money or quota
   number named), nothing stored; refused later -> `Partial`/`MonthlyQuotaReached`. A
   reservation counts when made, even if the request then fails.
9. Reservation is one atomic `INSERT ... ON CONFLICT DO UPDATE ... WHERE n < limit RETURNING n`
   per call (`EfSearchQuota`, port `ISearchQuota`), run immediately outside the command's commit;
   no row returned means refused; a limit of 0 or less refuses without running SQL. A monthly
   refusal or exhaustion logs at `Error`; nothing in the deployment alerts on that log (the
   alert is the budget alert of rule 17, the cap is `MonthlySourceRequests`). The month key is
   `SourceMonth.Of(utcNow, zone)`, a pure helper; the zone is resolved once at startup and
   startup fails if it is missing, never falling back to UTC.

**Scope and auth**

10. `RunSearchCommand` takes `OrganizationId` or, when null, the caller's active organization;
    none -> `ForbiddenException`, as `Create` of Customer. The Search belongs to it.
11. `GetSearchesQuery` returns the active organization's own Searches, newest `StartedAt` first,
    then id; no active organization -> empty page. It has no organization parameter.
12. `GetSearchByIdQuery` resolves its organization through `ITargetOrganizations` (type `Search`
    only; any other type -> none). Each `SearchResultRefDto.MapsUrl` is built in the handler, not
    stored: `https://www.google.com/maps/search/?api=1&query=<URL-encoded "<Query> in
    <Location>">&query_place_id=<SourcePlaceId>`. An unknown id or one outside the caller's reach is refused by
    the gate with 403, which never says whether the Search exists; the handler's null (404)
    covers only a delete between the gate and the read.
13. `RemoveSearchesOfDeletedOrganization : IMessageHandler<OrganizationDeletedMessage>` deletes
    that organization's Searches (results by database cascade), as Customer's; queue
    `leadgensearch`. Its usage rows stay; they hold no content.
14. The only source is Google Places (`Source` = `"google-places"`), behind
    `IBusinessSource.SearchAsync(BusinessSourceQuery, pageToken, ct)` returning
    `BusinessSourcePage(Businesses, NextPageToken)`. The adapter `GooglePlacesTextSearch`
    (Infrastructure) POSTs `/v1/places:searchText`, key in `X-Goog-Api-Key` only, one
    `X-Goog-FieldMask` constant (`places.id` + the Enterprise fields of `FoundBusinessDto` +
    `nextPageToken`); pages 2 and 3 repeat every parameter except `pageToken`. Absent fields are
    absent, never 0 or "".
15. Options: `SearchOptions` (section `Search`, Application) and `PlacesOptions` (`Places`:
    `ApiKey`, `BaseAddress`, `RequestTimeout`, Infrastructure), each `Read(IConfiguration)` with
    defaults, as `EmailOptions`. A missing key does not stop startup: it logs a warning and rule
    6 applies. The clock is `TimeProvider`.
16. Wiring as Notifications/Customer: `AddCallerAuthentication` and `UseAuthentication`;
    write/read `DbContext` over connection and schema `leadgensearch`, `MigrateDatabaseAsync`;
    `AddRedisCache("cache")`; `AddAccessGateSources("http://accessapi")`;
    `AddMessagingConsumer("leadgensearch")`. AppHost: database (and the `useDevDb` connection
    string), `WithReference` of cache and accessapi with `WaitFor` and of messaging without,
    `CallerToken__*` with audience `lumini:leadgensearch`, Access
    `CallerToken__AdditionalAudiences__2`, `Places__ApiKey` from AppHost user-secrets when set.
    Deploy: `leadgensearch-dev.yaml` (audience, `Services__accessapi__http__0`, `envFromSecrets`:
    `leadgensearch-db`, `caller-token`, `messaging`, `leadgensearch-cache`,
    `leadgensearch-places`), `access-dev.yaml` additional audience, `bootstrap-dev.yml` Secrets
    `leadgensearch-db`, `leadgensearch-places`, `leadgensearch-cache` and a `leadgensearch` cache
    ACL user `%R~authz-* +get`; Terraform (`terraform/azure-devops/environments/main.tf`) adds
    `leadgensearch` to `random_password.cache`, `cache-leadgensearch-password` and a sensitive
    `places-api-key` variable (as `platform_administrator_password`) to `app_secrets`. The stale
    "no auth / no endpoint" comments in `ILeadGenSearchApi.cs` and `AppHost.cs` are rewritten.
17. Deployment notes of the PR: `terraform apply` (the key is supplied), deploy Access, then
    bootstrap-dev, then LeadGenSearch, then flush the authorization cache (`LG-001` Out of
    scope); a Google Cloud budget alert and a Places request cap, key restricted to Places API
    (New). The free allowance is per billing account, so the key's project sits on one with no
    other Text Search Enterprise use, or `MonthlySourceRequests` is lowered. The first rollout
    proves the zone data exists in the image: the pod starts.

## Acceptance

```
Kmg.Lumini.Access.Domain.UnitTests
- All_ContainsTheSevenHardcodedTypesWithStableIds   (renamed)
- FromId_WithKnownId_ReturnsTheType   (gains (7, "Search"))
- LeadGenTypes_ContainsSearch

Kmg.Lumini.Access.Application.UnitTests
- Handle_ReturnsTheHardcodedCatalog   (gains (7, "Search"))

Kmg.Lumini.LeadGenSearch.Domain.UnitTests
- Start_BlankLocation_ThrowsEnterALocation
- Start_BlankQuery_ThrowsEnterWhatToSearchFor
- Start_201CharLocation_ThrowsLocationTooLong
- Start_201CharQuery_ThrowsSearchTextTooLong
- Start_Input_IsTrimmed
- Search_Complete_SetsStatusCountAndFinishedAt
- Search_PartialOrFailed_RequiresAnIncompleteReason
- Search_DuplicatePlaceId_KeepsOneResultWithContiguousRanks

Kmg.Lumini.LeadGenSearch.Application.UnitTests
- Handle_InvalidInput_ReservesNothingAndCallsNoSource
- Handle_Valid_StoresSearchAndReturnsLiveResults
- Handle_Valid_StoresSourceGooglePlaces
- Handle_QueryAndLocation_AreJoinedAsQueryInLocation
- Handle_ThreePagesOf20_StopsAtSixtyResultsAndCompletes
- Handle_SourceReturnsNothing_StoresCompletedWithZero
- Handle_SamePlaceIdOnTwoPages_StoresItOnce
- Handle_ThreePagesWithDuplicates_CompletesWithFewerThanSixty
- Handle_SourceFailsOnPageOne_StoresFailedSourceUnavailable
- Handle_SourceFailsOnPageTwo_StoresPartialSourceUnavailable
- Handle_DeadlinePassesWithResults_StoresPartialTimeout
- Handle_DeadlinePassesWithoutResults_StoresFailedTimeout
- Handle_RequestAborted_StoresNothingAndRethrows
- Handle_DailyLimitReached_Throws409AndCallsNoSource
- Handle_DailyLimitReached_StoresNothing
- Handle_MonthlyRefusedOnPageOne_Throws409StoresNothingAndKeepsTheDailySlot
- Handle_MonthlyRefusedOnPageTwo_StoresPartialMonthlyQuotaReached
- Handle_MonthlyRefused_LogsError
- Handle_SourceFailsAfterReservation_KeepsTheMonthlyRequestCounted
- Handle_FailedSearch_CountsTowardTheDailyLimit
- Handle_NoOrganizationNamed_UsesTheActiveOne
- Handle_NoOrganizationAtAll_ThrowsForbidden
- GetAll_Caller_ReturnsActiveOrganizationOnlyNewestFirst
- GetAll_NoActiveOrganization_ReturnsEmptyPage
- GetById_Existing_ReturnsRunMetadataAndPlaceIds
- GetById_Existing_ReturnsMapsUrlBuiltFromQueryLocationAndPlaceId
- GetById_RowGoneAfterTheGate_ReturnsNull
- SourceMonth_Of_UtcEarlyFirstOfMonth_IsThePreviousPacificMonth
- SourceMonth_Of_PacificMidnight_IsTheNewMonth
- SourceMonth_Of_DuringPst_UsesEightHourOffset
- TargetOrganizations_SearchType_ReturnsItsOrganization
- TargetOrganizations_OtherType_ReturnsNone
- Handle_OrganizationDeleted_RemovesItsSearchesOnly
- SearchOptions_Read_Defaults_AreSixtyThreeTwoMinutesFiftyNineHundred
- AddApplication_RegistersTheSearchOptionsAndHandlers

Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests   (new project, in Lumini.slnx and 08 exceptions)
- Search_Request_CarriesKeyHeaderMaskAndTextQuery
- Search_KeyNeverInTheUrl
- Search_Json_MapsPresentFieldsAndLeavesAbsentOnesNull
- Search_NextPageToken_IsReturned
- Search_NextPage_SendsTheSameTextQueryAndThePageToken
- Search_Non2xxOrTransportOrTimeout_ThrowsSourceUnavailable   (incl. 403, 429, 500)
- Search_MissingApiKey_ThrowsSourceUnavailable
- AddInfrastructure_MissingApiKey_LogsWarningAndStarts
- PlacesHttpClient_HasNoResilienceHandler
- PlacesOptions_Read_Defaults_BaseAddressIsPlacesApiTimeoutThirtySecondsKeyEmpty
- EfSearchQuota_LimitZeroOrLess_RefusesWithoutSql
```

Access's `EntityTypeMirrorTests` and `Seed_LeadGenAdmin_HoldsWriteOnExactlyTheLeadGenTypes` pass
unchanged. The upsert SQL itself waits for the integration tier.

## Architecture docs at merge

- `09-Persistence-and-CQRS.md`: new `## LeadGen searches` (tables, usage counters, atomic
  upsert, place-id-only retention rule and its terms basis, the inbox consumer).
- `10-Roles-and-Access.md`: `Search = 7`, the LeadGen Admin and Platform Admin grant.
- `11-Authentication-and-Authorization.md`: the `leadgensearch` audience; Searches list page
  follows the active organization; an unknown id answers 403.
- `06-Orchestration.md`, `07-CICD-Pipelines.md`, `docs/Selfhosted/01-K3s-Deployment.md`: AppHost
  parameter and resources, the new Secrets, the Terraform step and ACL user.
  `08-Testing-Strategy.md`: new project.
- `docs/LeadGen/04_Data_Model_Dictionary.md` section 11 (retention).

## Plan

Three waves, five tasks, each one commit that builds and passes its tests. The two Access and
LeadGenSearch migrations are in different services, so tasks 1 and 4 do not depend on each other.
Deploy order is rule 17 (Terraform, Access, bootstrap-dev, LeadGenSearch, cache flush).

## Tasks

- [x] 1. The `Search` entity type and the LeadGenSearch.Sdk contracts: `EntityType.Search = 7`,
  `EntityTypeAccess.Search` in `All` and `LeadGenTypes`, the Access migration `AddSearchEntityType`
  (**migration**, two `role_access` rows; **deploy first**, then flush the cache); in
  `LeadGenSearch.Sdk` `[ServiceAudience("leadgensearch")]`, `ISearchApi`, commands, queries, DTOs
  and enums (**new SDK contract**). Tests: the four Access names under `Acceptance`.
  Depends on: none
- [x] 2. `Search` aggregate, `SearchResult`, `SearchId`, the Domain enums of status and incomplete
  reason (mapped to the Sdk enums in task 3, as Notifications' `TemplateKind`), `Search.Start` and
  its guards. Tests: the eight `LeadGenSearch.Domain.UnitTests` names. Depends on: none
- [x] 3. Application: `ISearchRepository`, `IReadDb` and read models, `ISearchQuota`,
  `IBusinessSource` with `BusinessSourceQuery`, `BusinessSourcePage`, `BusinessSourceUnavailableException`,
  `SearchOptions`, `SourceMonth` and the startup zone, `RunSearch`, `GetAll`, `GetById` (with
  `MapsUrl`), `TargetOrganizations`, `RemoveSearchesOfDeletedOrganization`, `AddApplication`.
  Tests: every name under `LeadGenSearch.Application.UnitTests` in `Acceptance`.
  Depends on: 1, 2
- [x] 4. Infrastructure and the new test project: `LeadGenSearchWriteDbContext` (`ApplyInbox`),
  read context, configurations, repository, `EfSearchQuota`, `PlacesOptions`,
  `GooglePlacesTextSearch` and its client registration (no resilience handler),
  `ConfigureInfrastructure`, the `Initial` migration (**migration**, new schema; reversible),
  `Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests` in `Lumini.slnx` and the 08 exceptions list.
  Tests: every name under `LeadGenSearch.Infrastructure.UnitTests` in `Acceptance`.
  Depends on: 3
- [x] 5. Api and hosting: `ISearchApi` endpoints (`Searches : IEndpoint`), `AddCallerAuthentication`
  and `UseAuthentication`, `MigrateDatabaseAsync` in `Program.cs`, the AppHost resources and
  audiences, `leadgensearch-dev.yaml`, `access-dev.yaml`, `bootstrap-dev.yml`, Terraform
  (**deploy order**), and the rewritten "no auth / no endpoint" comments. No unit tests (no
  `*.Api` project, rule of `08-Testing-Strategy.md`). Depends on: 1, 3

Wave 1: 1, 2 - Wave 2: 3 - Wave 3: 4, 5

## Open questions

1. Store provider content? Place id only; results from the live response - owner, LG-DEC-09.
2. Sync or background run? Synchronous, 2 min deadline - tech-lead.
3. Inputs, limits, wording, statuses, error codes - product-owner (200 characters, UTC day and
   message texts are defaults).
4. Quota storage: durable counters, atomic upsert; the month is the Pacific month - tech-lead,
   Google billing overview (a UTC key could overshoot the free cap).
5. Free cap: 1,000 events a month for Text Search Enterprise, default 900 - tech-lead, Google
   pricing page read 2026-10-30. Whether pages 2 and 3 bill separately is unstated; one
   reservation per page request is the conservative reading.
6. History detail: rank plus a built `MapsUrl`, no re-fetch in 1.0 - product-owner, LG-DEC-10.
7. Creator column and display name need a user id in `ICallerContext`. Carried to LG-006.
8. Daily cap and monthly allowance: one organization can use the allowance (~300 searches) in
   about a week. Accepted; values are configuration.
9. A monthly refusal on page 1 keeps the daily slot; no release operation - tech-lead, review.
10. Unknown or out-of-reach id answers 403 from the gate, not 404; LG-006 shows it - tech-lead.
11. LG-006 must set the BFF route's activity timeout above `Search:Timeout` (YARP default 100 s).
12. No alerting on Error logs exists; the Google budget alert is the alert - tech-lead.

## Review

Not reviewed beyond security: review=none (owner's default). The range touches `*.Api`,
`*.Infrastructure`, authentication and secrets, so `security-reviewer` ran (round 1, no round 2).

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| SEC-1 | major | `Access.Api/Endpoints/Authorization.cs` | Access accepts a forwarded audience only where `AcceptsAudience` names it; `lumini:leadgensearch` was not named, so the gate's cache-miss call from LeadGenSearch carries no caller and is refused | fixed (`fix(access): accept the LeadGenSearch audience ...`) |

Carried to LG-006's review: `FoundBusinessDto.WebsiteUrl` and `MapsUrl` come from Google; a page
that renders them as links must accept only `http` and `https`.
