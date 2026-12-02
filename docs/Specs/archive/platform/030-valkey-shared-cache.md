# 030 - Valkey shared cache

- **Status:** Implemented
- **Tier:** 2 - changes BuildingBlocks persistence (the cache store and its schema), every service's registration, the AppHost and the k3s deployment
- **Services:** BuildingBlocks.Application, BuildingBlocks.Infrastructure, Access, Customer, Notifications, AppHost, deploy, pipelines, terraform
- **Architecture docs:** docs/Architecture/09-Persistence-and-CQRS.md (*Cache*), 11-Authentication-and-Authorization.md (*The cached caller*), 06-Orchestration.md, 08-Testing-Strategy.md, docs/Selfhosted/01-K3s-Deployment.md

## Problem

The shared cache is the table `cache.entries` in the one PostgreSQL database
(`PostgresCacheService`, `CacheDbContext`, `CacheEntry`, `CacheSchema` and `Caching/Migrations/`
in `Kmg.Lumini.BuildingBlocks.Infrastructure`). Access, Customer and Notifications register it
with `AddPostgresCache("access"|"customer"|"notifications")` over their own database connection
strings, and Access applies its schema with `MigrateCacheAsync`. Any process holding one of these
connection strings can read every entry and every table it is granted. There is no way to give a
process access to some cache keys only, which spec Q-058 needs: Quant.Bff, a public frontend,
must read its application's context and nothing else. The owner decided to replace the store
with a real cache server in the k3s cluster and in the AppHost.

## Outcome

Rules R1-R13. `ICacheService`, `ICacheReader`, `ICacheInvalidation`, `CacheKey`,
`AuthorizationCacheKeys`, `CacheValueSerializer` and every caller's behaviour stay as they are,
except where a rule says otherwise.

1. **R1 Server.** The store is Valkey 9.0 (`valkey/valkey:9.0` image, pinned to a 9.0.x tag),
   reached with `StackExchange.Redis` (MIT) from `Kmg.Lumini.BuildingBlocks.Infrastructure`. No
   `Aspire.StackExchange.Redis` client package.
2. **R2 Registration.** `AddPostgresCache(connectionName)` is replaced by
   `AddRedisCache(string connectionName)`: it reads `GetConnectionString(connectionName)` (missing:
   throws `InvalidOperationException` naming the connection, as today), registers one singleton
   `IConnectionMultiplexer`, created lazily in its factory, and a singleton
   `RedisCacheService(IConnectionMultiplexer)` as `ICacheService`; `ICacheReader` resolves to the
   same instance. Every caller passes `"cache"`. The connection string is parsed into
   `ConfigurationOptions` and the registration sets `AbortOnConnectFail = false`,
   `ConfigurationChannel = ""`, `TieBreaker = ""` and a `CommandMap` without `SUBSCRIBE`,
   `CONFIG`, `CLUSTER` and `SENTINEL` - commands R10's users may not run, which the client would
   otherwise send at connect. `ConnectTimeout`, `SyncTimeout` and `AsyncTimeout` are set
   explicitly to the client's defaults (5 s); the outage check under *Acceptance* times them.
3. **R3 Reader only.** `AddRedisCacheReader(string connectionName)` registers the multiplexer and
   `ICacheReader` only; `ICacheService` stays unresolvable. Used by Q-058's Quant.Bff.
4. **R4 Mapping.** `RedisCacheService` maps `GetAsync` to one `GET` deserialized by
   `CacheValueSerializer` (absent: `default`; of another shape: a `Warning` and `default`, as
   today), `SetAsync` to one `StringSetAsync` with the lifetime as a `TimeSpan` at millisecond
   precision (the client sends `SET`, `SETEX` or `PSETEX`; `null`: no expiry), a lifetime of
   zero or less to one `DEL` (expired equals absent, as on Postgres), `RemoveAsync` to one `DEL`.
   Values are the serializer's JSON as UTF-8 strings. Keys are used verbatim.
5. **R5 Failed read.** A store error (connection, timeout, `NOPERM`) propagates from every member;
   it is never read as a miss. Reason: a throttle read as a miss fails open (`SignInThrottle`,
   `PasswordResetThrottle`). Removal failures after a commit stay logged at `Error` and swallowed
   (`UnitOfWork.RemoveStaleEntriesAsync`), unchanged. The cache is now a dependency of its own:
   while it is down every gate read waits for the client timeout and fails. The remarks of
   `ICacheService`, `CacheRegistrationExtensions` and `DbContextRegistrationExtensions` are
   rewritten to this reason and this store; "same database" and "Redis later" go.
6. **R6 The old store goes.** `PostgresCacheService`, `CacheDbContext`, `CacheDbContextFactory`,
   `CacheEntry`, `CacheSchema`, `Caching/Migrations/` and `MigrateCacheAsync` are deleted, and
   `Access.Infrastructure/ConfigureInfrastructure.cs` no longer calls it. The startup check of
   `AddWriteDbContext` (`CacheRegistrationCheck`) names `AddRedisCache` in its message.
7. **R7 Schema left, dropped later.** This spec drops nothing: the `cache` schema stays, inert,
   so pods still on the old image keep working during the rollout (R13). A follow-up Tier 0
   change, merged once Access, Customer and Notifications all run on Valkey, adds the Access
   migration `DropSharedCacheSchema` (`DROP SCHEMA IF EXISTS cache CASCADE;`, empty `Down`).
8. **R8 AppHost.** `builder.AddValkey("cache").WithImageTag(<R9's 9.0.x tag>)`
   (`Aspire.Hosting.Valkey`, the version of `Aspire.Hosting.PostgreSQL`), no data volume, in
   every local run, `Lumini:UseDevDb` or not, like `messaging`. Access, Customer and Notifications get
   `.WithReference(cache)` and `.WaitFor(cache)`. Locally every service uses the default user
   the resource generates (no ACL): R10's ACL is exercised on dev only.
9. **R9 k3s.** `deploy/cache/cache.dev.yaml`: a Deployment of one replica, no volume, and a
   ClusterIP Service `cache` on 6379 in `lumini-dev`, the server started with
   `--save "" --appendonly no --aclfile /etc/valkey/users.acl --maxmemory 128mb
   --maxmemory-policy allkeys-lru`, a `tcpSocket` readiness and liveness probe on 6379 (no
   credential in the probe; `default` is off) and `resources.limits.memory: 192Mi`, above
   `maxmemory` (a default; `INFO memory` `used_memory_peak` is read on dev after the manual
   acceptance run). Nothing it holds must survive a restart (the remark of `ICacheService`);
   throttle counters lost on a restart are accepted, and so is their eviction under memory
   pressure - `noeviction` would instead fail the gate's writes.
10. **R10 ACL users.** `users.acl` holds `user default off` and one user per service, each a
    line `user <name> on #<sha256 of the password> resetchannels -@all +@connection +info` plus:
    - `access`: `~*` `+get +set +setex +psetex +del`;
    - `customer`, `notifications`: `%R~authz-*` `+get`;
    - `quant`: `%R~app-context:a2000000-0000-0000-0000-000000000002` `+get` (used by Q-058).

    The file holds hashes, never a plaintext password. `ACL LOG` on the first dev run verifies
    that nothing is refused (R2 keeps the client inside these commands); the spec's `Review`
    records it. Customer and Notifications resolve `ICacheService` for the commit but queue no
    removal today; one added later fails with `NOPERM` and is only logged at `Error` until its
    user is widened.
11. **R11 Secrets.** `secrets-dev` gains `cache-access-password`, `cache-customer-password`,
    `cache-notifications-password`, `cache-quant-password` (Terraform, as `rabbitmq-password`).
    `pipelines/bootstrap-dev.yml` renders `users.acl` into the Secret `cache-acl`, mounted as a
    file into the cache pod, applies `deploy/cache/cache.dev.yaml` after it, and creates
    `access-cache`, `customer-cache`, `notifications-cache` and `quant-cache`, each with
    `ConnectionStrings__cache=cache:6379,user=<name>,password=<pw>,abortConnect=false`. Each of
    `deploy/values/{access,customer,notifications}-dev.yaml` adds its Secret to
    `envFromSecrets`; `quant-dev.yaml` is Q-058's.
12. **R12 Recovery.** A stale entry is fixed by `DEL <key>` as `access`, or by restarting the
    cache (`kubectl -n lumini-dev rollout restart deployment/cache`); `TRUNCATE cache.entries`
    is gone from the docs. Bootstrap DEV's final restart of every deployment empties the cache
    too, which is harmless. Under `Lumini:UseDevDb` the local run and the dev pods share the
    database but not the cache: after a local session that wrote authorization data (grants,
    memberships, roles, organizations), restart the dev cache or `DEL` the affected keys as
    `access`; the local cache starts empty with every AppHost run.
13. **R13 Rollout.** Bootstrap DEV is run from the spec branch before the merge: it creates the
    cache workload, `cache-acl` and the four `*-cache` Secrets, all unused by the old images.
    Then the merge deploys Access, Customer and Notifications, each pipeline on its own; a pod
    still on the old image keeps reading `cache.entries` (R7), so no request fails in between.

## Out of scope

- Dropping the `cache` schema: the follow-up of R7.
- An atomic increment for throttles: get-then-set stays as on Postgres; a later spec if wanted.
- Container-backed tests (Testcontainers): still deferred, `08-Testing-Strategy.md`.
- High availability, persistence or a managed cache: a later deployment change.
- Anything reading the application context: spec Q-058.

## Contracts

No `*.Sdk` or endpoint change. BuildingBlocks.Infrastructure's public surface changes:
`AddPostgresCache` and `MigrateCacheAsync` go, `AddRedisCache` and `AddRedisCacheReader` come.

## Domain

No aggregate changes and no migration (R7). Rolling back is redeploying the old images: the
`cache` schema is still there.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- GetAsync_KeyAbsent_ReturnsDefault                         (R4)
- GetAsync_ValueOfOtherShape_ReturnsDefault                 (R4)
- GetAsync_StoredValue_ReturnsDeserialized                  (R4)
- SetAsync_WithLifetime_PassesExpiry                        (R4)
- SetAsync_NullLifetime_PassesNoExpiry                      (R4)
- SetAsync_SubSecondLifetime_KeepsMilliseconds              (R4)
- SetAsync_NonPositiveLifetime_DeletesKey                   (R4)
- RemoveAsync_Always_DeletesKey                             (R4)
- GetAsync_StoreThrows_Propagates                           (R5)
- SetAsync_StoreThrows_Propagates                           (R5)
- RemoveAsync_StoreThrows_Propagates                        (R5)
- AddRedisCache_MissingConnectionString_Throws              (R2)
- AddRedisCache_ReaderAndService_AreOneSingleton            (R2)
- AddRedisCache_Options_DisableChannelTieBreakerAndRefusedCommands  (R2)
- AddRedisCacheReader_RegistersReaderOnly                   (R3)
- AddWriteDbContext_WithoutACacheService_FailsAtStartupNamingAddRedisCache  (R6; renames
  the existing ...NamingAddPostgresCache)

Kmg.Lumini.Access.Infrastructure.UnitTests
- AddInfrastructure_RegistersTheRedisCacheService           (R2; replaces
  AddInfrastructure_RegistersThePostgresCacheService)

Kmg.Lumini.Customer.Infrastructure.UnitTests
- AddInfrastructure_RegistersTheRedisCacheService           (R2; replaces the same)
```

The singleton tests replace the multiplexer with a substitute after registration, so no test
opens a socket. Every `ConfigureInfrastructureTests` (Access, Customer, Notifications) gains a
`ConnectionStrings:cache` entry. `CacheDbContextTests` is deleted with what it tests. R1, R8-R12 are deployment and are checked
by hand: the AppHost starts with every service healthy; on dev, `ACL WHOAMI` per service and a
sign-in, a password-reset request and a Customer request succeed; `quant` is refused `GET` on
`authz-*`; with the cache scaled to 0, a Customer request fails within R2's timeouts.

## Architecture docs at merge

- `09-Persistence-and-CQRS.md` *Cache*: the store is Valkey, singleton registration,
  `AddRedisCache`/`AddRedisCacheReader`, R5's reason; "One service migrates it" removed.
- `11-Authentication-and-Authorization.md` *The cached caller*: recovery per R12.
- `10-Roles-and-Access.md` *Seeded data: the Platform Admin role*: R12's recovery in place of
  `TRUNCATE cache.entries`.
- `09-Persistence-and-CQRS.md` *Testing*: the cache tests, no cache migration.
- `06-Orchestration.md`: the `cache` resource and its references, local in every mode, the
  `Lumini:UseDevDb` note of R12; AppHost "After Access"
  comments lose the cache-schema reason.
- `08-Testing-Strategy.md`: the BuildingBlocks.Infrastructure test entry.
- `docs/Selfhosted/01-K3s-Deployment.md` section 3: a cache subsection (manifest, ACL Secret,
  per-service Secrets, recovery).

## Plan

Three slices, one wave: the code change is one coherent unit, because removing
`AddPostgresCache` breaks its three callers in the same commit; the AppHost and the k3s
artifacts compile and deploy apart from it. Deployment order is R13: Bootstrap DEV from the
spec branch (task 3's files) before the merge, then the services' pipelines. No migration
(R7); no published SDK contract changes.

## Tasks

Wave 1: 1, 2, 3

- [x] 1. Valkey store in BuildingBlocks and its three callers: `RedisCacheService`,
  `AddRedisCache`/`AddRedisCacheReader` with R2's options, the Postgres cache deleted (R6), the
  remarks of R5, `CacheRegistrationCheck`'s message, Access/Customer/Notifications calling
  `AddRedisCache("cache")` and Access no longer calling `MigrateCacheAsync`. Tests: every
  `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests` name in *Acceptance*, both
  `AddInfrastructure_RegistersTheRedisCacheService`, `ConnectionStrings:cache` in the three
  `ConfigureInfrastructureTests`, `CacheDbContextTests` deleted. Deploy order: R13. -
  Depends on: none
- [x] 2. AppHost: `Aspire.Hosting.Valkey`, `AddValkey("cache").WithImageTag(...)` with no
  volume, `.WithReference(cache).WaitFor(cache)` on Access, Customer and Notifications, the
  "After Access" comments without the cache-schema reason (R8). Mechanical: yes - Depends
  on: none
- [x] 3. k3s: `deploy/cache/cache.dev.yaml` (R9), the ACL rendering, `cache-acl` and the four
  `*-cache` Secrets in `pipelines/bootstrap-dev.yml` (R10, R11), the four passwords in
  `terraform/azure-devops/environments/main.tf`, `envFromSecrets` in
  `deploy/values/{access,customer,notifications}-dev.yaml`, `deploy/cache` in `Lumini.slnx`.
  Must be applied by Bootstrap DEV before the merge (R13). - Depends on: none

## Review

Final review `review=none` (the owner's default): `security-reviewer` only, selected because the
range touches Infrastructure, the AppHost and secrets. Round 1, range `cbdc9ca7..0ee28fa6`:
**PASS, no findings**. No round 2.

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| I-1 | minor | AppHost.cs, task 2 | image tag `9.0.0`, the manifest's `9.0.7`; two comments over-long | fixed by the integrator in task 2's commit (`eb8ef446`) |

Not run here, left to the dev rollout (R10, R13): `ACL LOG` and `ACL WHOAMI` per service, a
sign-in, a password-reset request and a Customer request on dev.

## Open questions

All answered.

- Which server? Valkey 9.0 - decided by the Owner (tech-lead's escalation): BSD-3, Aspire
  first-party hosting, same client and protocol as Redis.
- Postgres cache kept beside it? No, full replacement - decided by the Owner.
- Client package and lifetime? Plain StackExchange.Redis, singleton multiplexer - decided by
  tech-lead; as `RabbitMQ.Client` in Messaging.
- Persistence in k3s? None, `allkeys-lru` - decided by tech-lead; every entry is rebuildable.
- ACL scheme and secrets? R10-R11 - default proposed by tech-lead; per-service users cost a
  password each and the Quant user needs one anyway; hashed lines and `+setex +psetex` for
  `access` (review: tech-lead F1, F10).
- Client settings under the ACL? R2's `ConfigurationOptions` - decided by tech-lead (review F2);
  the client's docs require refused commands to be disabled client-side.
- Lifetime precision? Milliseconds, non-positive deletes - decided by tech-lead (review F4,
  spec-reviewer SR-5).
- Rollout and the schema drop? R13, and the drop in a follow-up - default proposed by tech-lead
  (review F3, spec-reviewer SR-3); no window of failing requests.
- Probe and memory limit? R9 - default proposed by tech-lead (review F6).
- `Lumini:UseDevDb`? Shares the database, not the cache; recovery is R12 - decided by
  tech-lead (spec-reviewer SR-4); as `messaging`, and no cluster credential on a laptop.
- Failed read = miss? No - decided by tech-lead; throttles would fail open.
- How the Postgres schema goes? One Access migration - decided by tech-lead; raw-SQL migrations
  are established.
- Tests? Unit tests over a substitute `IDatabase`, no containers - decided by tech-lead.
