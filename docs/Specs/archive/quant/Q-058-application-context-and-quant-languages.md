# Q-058 - Application context and Quant's language list

- **Status:** Implemented
- **Tier:** 2 - crosses Access, BuildingBlocks and Quant.Bff, changes seeded persistence and the deployment of Quant
- **Services:** BuildingBlocks.Application, BuildingBlocks.Infrastructure, Access, Quant.Bff, AppHost, deploy
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md (*The cached caller*), 09-Persistence-and-CQRS.md (*Cache*), quant/frontend.md (*No sessions*), 10-Roles-and-Access.md (*Seeded data: the Quant application*)
- **Depends on:** spec 030 merged before any task (the Valkey store, `AddRedisCacheReader`, the `quant` ACL user and the `quant-cache` Secret); spec Q-059 merged before the Quant.Bff task (`Kmg.Lumini.Quant.Web.Localisation`'s `QuantLanguage`, `IOfferedLanguages`, `EnglishOnlyOfferedLanguages`, and DEC-434). Q-058 merges after both.

## Problem

The owner wants the languages Quant offers held in the Quant application's settings: the opaque
JSON `Application.Settings` in Access (`Application.QuantApplicationId`, seeded `{}` by
`ApplicationConfiguration.HasData`), edited raw on Platform.Web's `ApplicationDetail` page.
Quant.Bff cannot read it: it references no Access SDK, holds no token, no connection string and
no `appsettings.json` (frontend.md *No sessions*), and the owner decided it must not hold the
shared CallerToken signing key, with which a compromised public frontend could mint any token.
Nothing in Lumini publishes an application's settings where another process can read them.

## Outcome

An **application context** - an application's id and settings - kept in the shared cache by
Access, like the cached `UserContext` (11, *The cached caller*), and read by Quant.Bff through
spec 030's `quant` ACL user, which can read that one key and nothing else. Rules R1-R11.

**The context in the cache**

1. **R1 Shape.** `public sealed record ApplicationContext(Guid ApplicationId, string Settings)`
   and `ApplicationCacheKeys.Context(Guid applicationId)` = `app-context:{applicationId:D}`, both
   in `Kmg.Lumini.BuildingBlocks.Application/Applications/`. Not digested with `CacheKey.For`: a
   GUID is fixed-length and not personal, and the ACL names the key exactly (030 R10). The whole
   `Settings` document becomes readable by the application's frontend, so **an application's
   Settings never hold a secret**.
2. **R2 Replace after commit.** `ICacheInvalidation` gains
   `void Replace<T>(string key, T value, TimeSpan? lifetime)`. `CacheInvalidationQueue` holds
   `PendingCacheOperation` records (Infrastructure-internal: `Key` and
   `Func<ICacheService, CancellationToken, Task> Apply`, built in `Remove` and `Replace<T>` so
   the closure keeps `T`); one per key - the last queued wins, keys keep their first-queued
   order - and `TakeAll()` returns them. `UnitOfWork.RemoveStaleEntriesAsync` applies each after
   a successful save with `CancellationToken.None`, a failure logged at `Error` and swallowed,
   everything discarded when the save throws - as removes are today. The doc comments of
   `ICacheInvalidation`, `CacheInvalidationQueue` and `UnitOfWork` say replace as well as remove.
3. **R3 On change.** `WriteApplicationContext`, an Access handler of
   `DomainEventNotification<ApplicationSettingsChangedDomainEvent>` in
   `Access.Application/Applications/Contexts/`, queues
   `Replace(ApplicationCacheKeys.Context(id), new ApplicationContext(id, settings), null)` with the
   event's settings. `RemoveApplicationContext`, on `ApplicationDeletedDomainEvent`, queues
   `Remove` of the key. A remove-only invalidation is wrong here: no reader refills a miss.
4. **R4 Refresh.** `RefreshApplicationContexts`, an internal Access.Application class behind the
   public `IApplicationContextRefresh` (`RunAsync`; registered by `AddApplication`, because
   Access.Infrastructure cannot see Application's internals), taking
   `IReadDb` and `ICacheService` - not a MediatR request, no unit of work - reads every
   application's id and settings from `IReadDb.Applications` and writes each context straight to
   the cache with no lifetime. `ApplicationContextRefreshService : BackgroundService`
   (Access.Infrastructure, as `EmailDeliveryRelayService`: a scope per pass,
   `Task.Delay(interval, TimeProvider, token)`) runs it at start and then every minute; a failed
   run is logged at `Warning` and the loop goes on. It covers a created application (its event
   carries no settings), a lost after-commit write and a restarted cache (030 R9). It has no
   caller, so it passes no gate (`CLAUDE.md`, the message-handler rule). Accepted race: a pass
   that read before a commit can write the old settings after it, until the next pass; a pass
   that read an application just before its deletion leaves an orphan entry nobody reads (only
   Quant.Bff reads, by ACL, and the Quant application cannot be deleted) until the cache restarts.
5. **R5 Seed.** `Application.QuantDefaultSettings = "{\"languages\":[\"en\",\"es\",\"uk\"]}"`
   (Access.Domain, beside `EmptySettings`); `ApplicationConfiguration.HasData` seeds the Quant row
   with it (Platform's stays `EmptySettings`), and `SeedQuantLanguages` is the migration
   `dotnet ef migrations add` generates from that - an `UpdateData`, `Down` back to `{}`. It
   overwrites whatever a dev environment holds, which is `{}` today. The column is `jsonb`, so
   what Access reads back is Postgres's formatting of that document, not the constant's text.

**Quant.Bff reads it**

6. **R6 Wiring.** Quant.Bff references `Kmg.Lumini.BuildingBlocks.Infrastructure` (bringing EF
   Core, Npgsql and RabbitMQ.Client as dependencies, unused, as Platform.Bff.Infrastructure
   does). A new `src/Quant/Kmg.Lumini.Quant.Bff/appsettings.json` sets
   `"Bff": { "ApplicationId": "a2000000-0000-0000-0000-000000000002" }`, bound to
   `QuantBffOptions` (`Guid ApplicationId`, validated non-empty on start). A new
   `ConfigureOfferedLanguages.AddOfferedLanguages(this WebApplicationBuilder)`, called from
   `Program.cs`, calls `AddRedisCacheReader("cache")` (030 R3; a missing `ConnectionStrings:cache`
   fails the start), `TryAddSingleton(TimeProvider.System)`, the options and R8's snapshot. No
   `ICacheService` is registered. The configured id must equal the key in 030 R10's `quant`
   line; any other id is refused `NOPERM` and Quant serves English only (R8).
7. **R7 Parser.** `QuantLanguagesParser.Parse(string? settingsJson)` (Quant.Bff, static, no
   logging) returns `QuantLanguagesParse(IReadOnlyList<QuantLanguage> Offered,
   IReadOnlyList<string> Ignored)`, with `QuantLanguage` from `Kmg.Lumini.Quant.Web.Localisation`:
   - the shape is `{"languages":["en","es","uk"], ...}`; other keys are ignored;
   - codes compare case-insensitively (the parser's own comparison: `QuantLanguage.TryFromCode`
     is ordinal); a string that is no `QuantLanguage.Supported` code goes to
     `Ignored`; a non-string element is skipped and goes to `Ignored` as its JSON text;
     duplicates are dropped;
   - `Offered` keeps the settings' order; English is always in it, first when the list omits it
     (DEC-435) - `IOfferedLanguages`' doc comment, which Q-059 wrote as "English first", says so;
   - a missing `languages`, a value that is not an array, malformed JSON, `null` or empty
     settings: English only.
8. **R8 Snapshot.** `OfferedLanguagesSnapshot : BackgroundService, IOfferedLanguages` (Quant.Bff)
   reads `ApplicationCacheKeys.Context(QuantBffOptions.ApplicationId)` through `ICacheReader`
   and holds an immutable list behind a `volatile` field (DEC-441). It resolves the reader inside
   the bounded read, not in its constructor: the first resolve connects synchronously, for up to
   030's 5-second connect timeout, which would otherwise hold the start past the bound:
   - its first read is in `StartAsync`, before `base.StartAsync`, bounded by 2 seconds, so it is
     done before the server listens;
   - until a read has found an entry since start: English only, and it reads again every 5
     seconds; after the first entry found, every 30 seconds;
   - a read that finds an entry replaces the list with `Parse(context.Settings).Offered`;
   - a read that finds no entry, throws or times out keeps the last list, logged at `Warning`;
   - `Ignored` codes are logged at `Warning` only when the settings string differs from the
     previous read's;
   - one instance: `AddSingleton<OfferedLanguagesSnapshot>()`, with `IOfferedLanguages` and the
     hosted service both resolved from it; a request never touches the cache.
9. **R9 Replaces the default.** `OfferedLanguagesSnapshot` replaces Q-059's
   `EnglishOnlyOfferedLanguages` as `IOfferedLanguages`; `EnglishOnlyOfferedLanguages` is deleted.

**Hosting**

10. **R10 AppHost.** `quantbff` gets `.WithReference(cache)` and no `WaitFor`: it still starts and
    serves, in English, with every other resource stopped. The comment above it (today "no
    references ... no environment") says so.
11. **R11 k3s.** `deploy/values/quant-dev.yaml` adds the Secret `quant-cache`, created by spec
    030's Bootstrap DEV run, to `envFromSecrets`; the comment that Quant mounts no Secret and
    needs no Bootstrap run is rewritten. The chart's `secretRef` is not optional, so Q-058 deploys
    only where 030's bootstrap ran.

A saved change usually reaches Quant within about 30 seconds (R2 + R8); after a racing refresh or
a cache restart, within one refresh plus one snapshot interval, about 90 seconds (R4 + R8).

## Out of scope

- Quant's localisation, routing, switcher and copy: spec Q-059.
- An application context for any other application type, or any reader besides Quant.Bff:
  later specs; R4 already writes every application's context.
- Feedback in Platform.Web for an unsupported code: none. Platform keeps raw JSON editing and
  Access validates JSON only; Quant ignores a wrong code (R7) (DEC-435).

## Contracts

No `*.Sdk` or endpoint change. BuildingBlocks.Application gains `ApplicationContext`,
`ApplicationCacheKeys` and `ICacheInvalidation.Replace<T>`; Access.Domain gains
`Application.QuantDefaultSettings`.

## Domain

`Application.QuantDefaultSettings` is a new constant; no aggregate behaviour or event changes.
Migration `SeedQuantLanguages` (R5) is reversible. The cache entry is no record: R4 restores it.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Application.UnitTests
- Context_Guid_IsPrefixedPlainKey                                     (R1)

Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- Replace_ThenRemove_KeepsRemove                                      (R2)
- Remove_ThenReplace_KeepsReplace                                     (R2)
- Replace_Twice_KeepsLast                                             (R2)
- TakeAll_SeveralKeys_KeepsFirstQueuedOrder                           (R2)
- Handle_WhenAReplaceIsQueued_SetsItAfterSavingWithNoneToken          (R2)
- Handle_WhenTheCommitThrows_SetsNothing                              (R2)
- Handle_WhenASetThrowsAfterTheCommit_LogsAndReturnsTheResponse       (R2)

Kmg.Lumini.Access.Domain.UnitTests
- QuantDefaultSettings_Normalized_IsUnchanged                         (R5)

Kmg.Lumini.Access.Application.UnitTests
- Handle_SettingsChanged_QueuesReplaceWithoutLifetime                 (R3, WriteApplicationContext)
- Handle_ApplicationDeleted_QueuesRemove                              (R3, RemoveApplicationContext)
- RunAsync_TwoApplications_WritesBothWithoutLifetime                  (R4)

Kmg.Lumini.Access.Infrastructure.UnitTests
- ExecuteAsync_Started_RunsRefreshBeforeFirstTick                     (R4)
- ExecuteAsync_OneMinuteLater_RunsRefreshAgain                        (R4)
- ExecuteAsync_RunThrows_RunsAgainNextTick                            (R4)
- Seed_QuantApplication_IsQuantOfTypeQuantInQuantPlatformWithSeededLanguages  (R5, replaces ...WithEmptySettings)

Kmg.Lumini.Quant.Bff.UnitTests
- Parse_ThreeCodes_KeepsOrder                                         (R7)
- Parse_EnglishMissing_PutsEnglishFirst                               (R7)
- Parse_UnknownCode_IsIgnoredAndReported                              (R7)
- Parse_NonStringElement_IsSkippedAndReported                         (R7)
- Parse_UpperCaseCode_Matches                                         (R7)
- Parse_Duplicates_AreDropped                                         (R7)
- Parse_OtherKeys_AreIgnored                                          (R7)
- Parse_NoLanguagesKey_ReturnsEnglishOnly                             (R7)
- Parse_LanguagesNotArray_ReturnsEnglishOnly                          (R7)
- Parse_MalformedJson_ReturnsEnglishOnly                              (R7)
- Parse_Null_ReturnsEnglishOnly                                       (R7)
- Parse_EmptySettings_ReturnsEnglishOnly                              (R7)
- StartAsync_EntryPresent_OffersParsedLanguagesBeforeServing          (R8)
- StartAsync_ReaderSlowerThanTwoSeconds_OffersEnglishOnly             (R8)
- ExecuteAsync_NeverRead_RetriesEveryFiveSeconds                      (R8)
- ExecuteAsync_AfterFirstSuccess_ReadsEveryThirtySeconds              (R8)
- ExecuteAsync_EntryRemovedAfterSuccess_KeepsLastList                 (R8)
- ExecuteAsync_ReaderThrowsAfterSuccess_KeepsLastList                 (R8)
- ExecuteAsync_EntryWithoutLanguages_OffersEnglishOnly                (R8)
- ExecuteAsync_SameSettingsTwice_LogsUnknownCodeOnce                  (R8)

Kmg.Lumini.Quant.Bff.IntegrationTests
- Services_Host_SnapshotIsOfferedLanguagesAndHostedService            (R6, R8, R9)
- Services_Host_HasNoCacheService                                     (R6)
- Get_Home_CacheUnreachable_RendersInEnglish                          (R8, R10)
- Get_UkHome_CacheUnreachable_Redirects302ToEnglish                   (R8)
```

`QuantBffHostFactory` and Q-059's `QuantBffAllLanguagesHostFactory` set `ConnectionStrings:cache`
to `localhost:1,abortConnect=false` with `UseSetting` (030's options fix the connect timeout at 5
seconds, so the string carries none); Q-059's `EnglishOnlyOfferedLanguagesTests` goes with R9. By hand: the AppHost with Access stopped
serves Quant in English; on dev, editing the Quant application's settings in Platform.Web changes
the offered languages within the bound above, and `quant` is refused `GET` on any other key.

## Architecture docs at merge

- `11-Authentication-and-Authorization.md`: a section *The cached application context* beside
  *The cached caller* - R1-R4, who writes, who reads, the `quant` user, "Settings never hold a
  secret".
- `09-Persistence-and-CQRS.md` *Cache*: `Replace` in "Invalidation runs after the commit".
- `10-Roles-and-Access.md` *Seeded data: the Quant application*: the seeded languages.
- `quant/frontend.md` *No sessions*: one cache connection, one key, `Bff:ApplicationId` now set,
  still no token; `06-Orchestration.md` the `quantbff` reference;
  `docs/Selfhosted/01-K3s-Deployment.md` (030's cache subsection) Quant's Secret; `docs/.index`.

## Plan

Starts on a spec branch rebased onto main with spec 030 merged; task 4 also needs Q-059 merged.
Inside out: the BuildingBlocks cache seam (1) and the Access seed (2) first, with the hosting
wiring (5); then Access's writers (3) and Quant.Bff's reader (4), which both use task 1's key.
**Deployment order:** spec 030's Bootstrap DEV run before Q-058 deploys (R11); Access's migration
(task 2) runs at Access's start as every Access migration does.

## Tasks

Wave 1: 1, 2, 5 - Wave 2: 3, 4

- [x] 1. BuildingBlocks: `ApplicationContext`, `ApplicationCacheKeys` (R1); `ICacheInvalidation.Replace<T>`, `PendingCacheOperation` in `CacheInvalidationQueue`, `UnitOfWork` applying replaces after the commit, doc comments (R2). Changes the BuildingBlocks.Application public surface (additive). Tests: `Context_Guid_IsPrefixedPlainKey`, `Replace_ThenRemove_KeepsRemove`, `Remove_ThenReplace_KeepsReplace`, `Replace_Twice_KeepsLast`, `TakeAll_SeveralKeys_KeepsFirstQueuedOrder`, `Handle_WhenAReplaceIsQueued_SetsItAfterSavingWithNoneToken`, `Handle_WhenTheCommitThrows_SetsNothing`, `Handle_WhenASetThrowsAfterTheCommit_LogsAndReturnsTheResponse`. - Depends on: none
- [x] 2. Access seed: `Application.QuantDefaultSettings`, `ApplicationConfiguration.HasData` for the Quant row, generated **migration** `SeedQuantLanguages` with `Down` checked by script and rollback (R5). Tests: `QuantDefaultSettings_Normalized_IsUnchanged`, `Seed_QuantApplication_IsQuantOfTypeQuantInQuantPlatformWithSeededLanguages` (replacing `...WithEmptySettings`). - Depends on: none
- [x] 3. Access writers: `WriteApplicationContext` and `RemoveApplicationContext` handlers (R3), `RefreshApplicationContexts` and `ApplicationContextRefreshService` registered in Access.Infrastructure (R4). Tests: `Handle_SettingsChanged_QueuesReplaceWithoutLifetime`, `Handle_ApplicationDeleted_QueuesRemove`, `RunAsync_TwoApplications_WritesBothWithoutLifetime`, `ExecuteAsync_Started_RunsRefreshBeforeFirstTick`, `ExecuteAsync_OneMinuteLater_RunsRefreshAgain`, `ExecuteAsync_RunThrows_RunsAgainNextTick`. - Depends on: 1
- [x] 4. Quant.Bff reader: BuildingBlocks.Infrastructure reference, `appsettings.json`, `QuantBffOptions`, `AddOfferedLanguages` called from `Program.cs` (R6); `QuantLanguagesParser` (R7); `OfferedLanguagesSnapshot` (R8) replacing and deleting `EnglishOnlyOfferedLanguages` (R9); `QuantBffHostFactory`'s cache connection string. Needs Q-059 merged. Tests: every `Parse_*`, `StartAsync_*` and `ExecuteAsync_*` test of Quant.Bff.UnitTests in `Acceptance`, `Services_Host_SnapshotIsOfferedLanguagesAndHostedService`, `Services_Host_HasNoCacheService`, `Get_Home_CacheUnreachable_RendersInEnglish`, `Get_UkHome_CacheUnreachable_Redirects302ToEnglish`. - Depends on: 1
- [x] 5. Hosting: `quantbff` `.WithReference(cache)` without `WaitFor` and its rewritten comment in `AppHost.cs` (R10); `deploy/values/quant-dev.yaml` mounting `quant-cache` and its rewritten comment (R11). Deploy only where 030's Bootstrap DEV ran. Mechanical: yes - Depends on: none

## Review

Round 1 (review=none, the owner's default): `security-reviewer` only, selected because the range
changes BuildingBlocks, Access.Infrastructure, Quant.Bff and configuration. Verdict PASS, no
findings: the `quant` ACL line names exactly `ApplicationCacheKeys.Context` of the configured id,
`AddRedisCacheReader` registers no writer, settings reach no response, redirect or markup, and a
queued replace is applied only after a successful commit. No round 2.

Gates on the merged head (main with specs 030 and Q-059): build, 7820 tests in 23 projects and
RepoLint green.

## Open questions

All answered.

- Reading the list without the signing key? An application context in the cache - decided by the Owner.
- Which languages? en, es, uk per the settings - decided by the Owner (DEC-434, closes O-01); hence R5.
- Settings semantics? R7 - product-owner (DEC-435) and tech-lead (Quant owns the codes, Access stays opaque).
- Context shape, key, home, writers? R1-R4 - default proposed by tech-lead; modelled on `UserContext`.
- Seed via `HasData` and a generated migration? Yes - decided by tech-lead (review F1, SR-1); a hand migration would be reverted.
- Snapshot or per-request read? A snapshot, first read before serving - default proposed by tech-lead (review F2).
- Missing entry after a good read? Keep the last list - decided by product-owner (DEC-441); losing the entry is no settings change.
- First read failed at start? English only, retried every 5 seconds - default proposed by product-owner (DEC-441); interval as tech-lead's earlier retry.
- Where the unknown-code warning is logged? In the snapshot, once per settings change - decided by tech-lead (review F5).
- Refresh race and orphan entry? Accepted, bounded by one refresh - decided by tech-lead (review F7).
- Secrets in Settings? Never - decided by tech-lead (review F8); the frontend reads the whole document.
