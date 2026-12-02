# 002 - Local credentials and sign-in

- **Status:** Implemented
- **Tier:** 2 - crosses `Customer.Domain` through `Platform.Bff`, adds persistence and a project to a service that has neither, changes a published contract, and is authentication
- **Services:** Customer, Platform.Bff
- **Architecture docs:** `docs/Architecture/11-Authentication-and-Authorization.md`, `docs/Architecture/05-BFF-Topology.md`, `docs/Architecture/09-Persistence-and-CQRS.md`, `docs/Architecture/10-Roles-and-Access.md`, `docs/Architecture/08-Testing-Strategy.md`

## Problem

Spec 001 built everything below the seam and nothing above it. `Customer.Api` validates a
bearer token, resolves `(idp, sub)` to a user through `user_identities`, and enforces
permissions - and **nothing mints that token**, so no request can reach a handler
successfully. The service is not insecure; it is unreachable.

Three things are missing, and they are the same size as each other:

| Missing | Consequence today |
|---|---|
| a credential to check | `lumini:local` is an issuer with nothing behind it |
| a way in | `Platform.Bff/Program.cs` serves the WASM client, proxies `/api/*` per resource, answers 404 for unmatched `/api` paths and falls back to `index.html`. It handles nothing itself |
| somewhere to remember a signed-in person | the BFF holds no state, references no database and appears in the AppHost with no connection string |

The seeded administrator (`c1000000-0000-0000-0000-000000000001`, `lumini:local`, subject
equal to its own id) exists and holds `Platform Admin`, with no password. Nobody can sign in
as anybody.

### What already constrains the answer

- **The subject is opaque and stable, never a sign-in handle** (`UserIdentity` rule 5). So
  whatever somebody types to sign in is a different value, living somewhere else. It is the
  person's **email address, on `User`** - see question 1.
- **The BFF has no database and no Customer reference.** `Platform.Bff.csproj` references
  `Platform.Web` and `ServiceDefaults`; it reaches services only through YARP configuration.
  Both of those change here, and the AppHost has to hand it a connection - see question 14.
- **The cache service interface `CLAUDE.md` requires does not exist.** Question 7 of 001 put
  the session behind it; this spec defines the interface and gives it a consumer that is
  genuinely cache-shaped - the sign-in throttle counters. The session store itself is a query
  store, not a cache; see question 3.
- **Proxy routes are opt-in per resource.** `Platform.Bff/appsettings.json` lists one YARP
  route per resource (`users`, `organizations`, `applications`, `roles`), and
  `app.Map("/api/{**path}", () => Results.NotFound())` answers 404 for anything under `/api`
  that no route matched. A resource nobody adds a route for is therefore unreachable from a
  browser by default, which is what keeps the password-carrying routes away from it - see
  question 15.
- **Every application gets its own sign-in form, and the Platform is an application.**
  `Application.PlatformApplicationId` (type `Platform`) is seeded in the root organization by
  `20260704201948_AddApplications` and is one application row among the others. The form built
  here is the Platform application's; an application with no form of its own reuses it. So
  `Platform.Bff` is **an application's BFF**, of which exactly one exists today.
- **The `Application` dimension of the permission tuple is not implemented.**
  `10-Roles-and-Access.md` states plainly that what is built is the subset
  (`EntityTypeAccess`, `AccessType`). Sign-in therefore cannot ask "what may this person do
  in this application" - and does not try to; see question 11.
- **The seeded administrator is model seed data**, not a hand-written insert:
  `UserConfiguration.HasData` declares the row and
  `Customer.Infrastructure.UnitTests/Domain/Users/SeededPlatformAdministratorTests` asserts
  it out of the design-time model. Adding a required column to `User` therefore changes that
  seed and that test, not only a migration.

## Outcome

1. Somebody can sign in at an application's BFF with an **email address** and a password, and
   is refused with the same answer and the same timing whether the address is unknown or the
   password is wrong.
2. A signed-in browser holds one httpOnly, secure, same-site cookie carrying a session id
   and nothing else. No token is ever in the browser.
3. Each proxied request carries a short-lived JWT the BFF mints, with `sub`, `idp` and `app`
   and nothing else, which `Customer.Api` already validates.
4. Signing out ends the session server-side, so the cookie alone cannot be replayed.
5. The **rate** of sign-in attempts is limited in two places - per source address at the edge
   and per email inside Customer - so neither one account nor the endpoint as a whole can be
   hammered, and no correct password is ever refused.
6. Somebody who knows their current password can change it, and doing so ends their other
   sessions **in every application**.
7. Somebody who knows their current password can change their **email address**, which is
   what they type to sign in; their sessions, identities and grants are untouched.
8. An administrator who sets somebody else's password ends that person's sessions in every
   application, because the BFF handles that call rather than proxying it.
9. The seeded administrator can sign in with a password supplied from configuration, and
   **cannot do anything else until it is changed**.
10. Sessions survive a pod restart and are readable by every replica. **A session belongs to
    one application**: signing in to one is not signing in to another.
11. Signing in to an application where the person holds no permission succeeds and lands on
    an explicit "no access" page, rather than on an empty interface.
12. **No route that carries a password is reachable from a browser except through `/auth/*`**,
    so nothing can change a password without the session revocation that goes with it.

## Out of scope

- **Verifying the email address, password reset, and anything else needing a delivered
  message.** The address is stored, is the sign-in handle and can be changed by its owner, but
  nothing confirms that the person owns it and no mail leaves the system. Until that changes
  the recovery path is an administrator setting a new password - outcome 8, and question 8.
- **An administrator changing somebody else's email.** Only the owner can, because only the
  owner knows the password that gates it (question 16). There is no `UpdateUserCommand` today
  and this spec does not add one.
- **MFA.** Wanted eventually; nothing here should make it harder, and nothing here builds it.
- **Self-service registration.** Users are created by somebody holding `User` / `Write`, as
  spec 001 left it.
- **Additional identity providers.** The model takes them (001); wiring one into the BFF is a
  later spec.
- **Sign-in forms for applications other than the Platform**, and the mechanism by which a
  form is reused - a shared component inside one origin, or a redirect to the platform form
  with a return URL. Only the platform's form is built here. The session model takes an
  application from day one, and `Platform.Bff.Infrastructure` is shared from day one, so a
  second form adds no migration.
- **Single sign-on across applications.** A session belongs to one application by decision
  (question 11); crossing from one to another without signing in again is a later spec and
  needs a ticket flow this one does not build.
- **Aggregation endpoints** in the BFF. Still separately planned in `05-BFF-Topology.md`.

## Contracts

### Customer.Sdk

The credential lives with the user, in the Customer service - not in the BFF, which is an
edge and owns no data. The BFF gains a `Customer.Sdk` project reference to call it, which is
the SDK-first pattern the repo already uses everywhere else.

Everything that carries a password lives under a **new `credentials` resource** which the BFF
does **not** proxy, so it is reachable only server-to-server:

| Contract | Interface | Members | Route | Permission |
|---|---|---|---|---|
| `VerifyCredentialCommand` | `ICommand<VerifiedCallerDto?>` | `Email`, `Password` | `POST /api/credentials/verify` | `[NoPermissionRequired]` |
| `ChangePasswordCommand` | `ICommand` | `CurrentPassword`, `NewPassword` | `POST /api/credentials/password` | `[NoPermissionRequired]` |
| `ChangeEmailCommand` | `ICommand` | `CurrentPassword`, `NewEmail` | `POST /api/credentials/email` | `[NoPermissionRequired]` |
| `SetInitialPasswordCommand` | `ICommand` | `UserId`, `Password` | `POST /api/credentials/{userId}/password` | `EntityType.User`, `Write`, `IScopedRequest` |

`ICredentialApi : ICustomerApi` carries them, with `[RestResource("credentials")]`. The
resource is absent from the BFF's route table on purpose, and the existing
`/api/{**path}` -> 404 guard is what a browser gets if it tries.

`VerifiedCallerDto` carries the **user id**, the issuer, the subject and whether a password
change is outstanding. The user id is there because the BFF keys sessions by it and revokes
by it; the subject cannot stand in for it, being caller-supplied and opaque (question 12). It
never carries roles or grants; those are read per request, as 001 established.

`CreateUserCommand` gains a required `Email`, and `UserDto` and `CurrentUserDto` gain it too -
an administrator listing users needs to see the handle, and a signed-in person needs to see
their own address. That is a published-contract change, which is part of why this spec is
Tier 2.

**The first three are `[NoPermissionRequired]`, and that is not an oversight.** Verifying a
credential is what produces an identity, so it cannot require one. Changing a password or an
email identifies the caller through `ICallerIdentity` and acts only on them, gated by the
current password, so a permission over `User` would be the wrong question - it would let
anybody holding `User` / `Write` change somebody else's credentials without knowing them,
which is exactly what `SetInitialPasswordCommand` is for and should look different.

### Platform.Bff

New endpoints, mapped **inline in the BFF's own `Configure*` extension** and outside the YARP
routes so they are handled rather than proxied:

| Method | Route | Does |
|---|---|---|
| POST | `/auth/sign-in` | verifies through the SDK, creates a session for this application, sets the cookie |
| GET | `/auth/session` | answers whether this browser is signed in and whether a password change is outstanding |
| POST | `/auth/sign-out` | ends the session, clears the cookie |
| POST | `/auth/change-password` | forwards to the SDK, then ends the caller's other sessions |
| POST | `/auth/change-email` | forwards to the SDK; sessions are untouched, the handle changes |
| POST | `/auth/users/{userId}/password` | an administrator sets somebody else's password: forwards to the SDK, then ends **that user's** sessions in every application |

`/auth/*` is deliberately not under `/api/*`: those paths exist to be forwarded, and a route
the BFF must handle itself should not sit inside that prefix.

The BFF answers a **real 401** here, not the `Result` envelope. It faces a browser and no
Refit client, and that split is what question 5 of 001 settled. For the same reason it does
**not** adopt `IEndpoint`/`AddEndpoints` and does not reference `BuildingBlocks.Api`: that
package's `ResponseDecorator` exists to produce the envelope, and `HttpCallerIdentity` exists
to read a token this process is the one minting - see question 15.

**Which application this BFF serves comes from its own configuration** (`Bff:ApplicationId`),
never from the request. A browser that could name its own application would pick one. The id
is checked against Customer at startup through the SDK, and the BFF refuses to start if it is
not a known application (question 17).

## Domain

### `User` gains an email address

Required, normalized to lower case, and **unique across the platform** - not per
organization, because the sign-in form has two fields and no organization picker, so one
address has to resolve to one person.

- It is the sign-in handle **and nothing verifies it**. It is an address by shape and by
  intent, not by proof; see `Out of scope`.
- `ChangeEmail(email)` replaces the handle. `UserIdentity.Subject` stays opaque and stable, so
  identities, roles, grants and live sessions are all untouched.
- A user holding only external identities has an email too, which is why it lives on `User`
  and not on the credential - see question 1.

### A local credential implies a local identity

`EnsureLocalIdentity()` adds `(lumini:local, Id)` when the user has no local identity, and
does nothing when they have one. Setting a password calls it, so a person given a password
always has a pair the seam can resolve; the subject is the user's own id, exactly as the
seeded administrator's already is.

Without this, a user created with an external identity could be given a password that
verifies and still produce no `(idp, sub)` for the token - a credential that works and an
account that cannot be reached. The cost is accepted: the command touches two aggregates, in
the one unit of work the pipeline commits per command.

### `LocalCredential` (`Customer.Domain/Users/`)

An aggregate of its own rather than a member of `User`: a password hash is not what the
`User` aggregate is a consistency boundary for, and loading a user to read their roles
should not drag a secret into memory with it.

Keyed by `UserId` - at most one local credential per user, and a user holding only external
identities has none.

- **The hash is an opaque string**, produced and verified by an `IPasswordHasher` port in
  `Customer.Application`, implemented in `Customer.Infrastructure`. The domain never sees a
  password and never does cryptography; it holds the result and the policy around it.
- **No lockout state.** There is no failure count and no locked-until instant: guessing is
  bounded by rate, not by locking an account that somebody else can lock on your behalf. See
  question 3.
- **`MustChangePassword`** is set when a password is set by anybody other than its owner, and
  cleared when the owner changes it.
- `ChangePassword(newHash)` raises `PasswordChangedDomainEvent`, and so does an
  administrative set - that event is what makes the act auditable (question 8). It is an
  **in-process notification inside Customer**, like `LogUserRegistered`:
  `DispatchDomainEventsInterceptor` publishes through MediatR's `IPublisher`, from the same
  DI container, during `SaveChanges`. It cannot reach the BFF, which is a separate process
  with no message bus between them. Ending sessions is the BFF's own job; see below.

### Ending a session is the BFF's decision, not an event

The BFF handles `/auth/change-password` itself, so on a successful response it knows whose
password changed and deletes that user's other sessions from the session store directly. No
cross-process delivery, and nothing to go wrong asynchronously.

An administrator setting somebody else's password is the same shape, which is how question 10
is closed: `/auth/users/{userId}/password` is handled, not proxied, so the BFF knows whose
sessions to delete. Because the session store is shared by every application's BFF
(`Persistence`), one deletion reaches every application at once.

What remains open by construction: a caller that reaches the `credentials` resource without
going through a BFF - another service, or somebody inside the cluster - changes the password
and leaves the sessions alone. That is why the rule belongs in
`11-Authentication-and-Authorization.md` and not only in the BFF's code.

### What counts as an acceptable password

Enforced in `Customer.Application`, wherever a password is set - the domain never sees a
password, so it cannot be the domain's rule.

- **At least 12 characters.** Length is the only requirement that reliably costs an
  attacker anything.
- **At most 256 characters.** Not a security rule but a cost one: hashing is deliberately
  slow, so an unbounded input is a way to make the server do arbitrary work per request.
- **No composition rules** - no required digit, symbol or mixed case. They push people
  towards `Password1!` and towards writing it down, and they buy far less than the length
  minimum already does.
- **Nothing is rejected for being "common".** A breached-password list is a real
  improvement and a real dependency; it is not in this spec, and pretending a regular
  expression substitutes for it would be worse than the silence.

A password below the minimum is refused as a bad request, not as a business-rule
conflict: the caller sent something the contract does not accept.

### Verification is uniform in answer and in time

An unknown address and a wrong password return the same failure. An unknown address must
also take about as long, which means the handler performs a hash verification against a dummy
hash rather than returning early - otherwise response time enumerates who has an account.

When the stored hash's parameters are below current policy, a successful verification
**rehashes and stores** the password, so raising the cost later upgrades accounts as people
sign in.

### Throttling replaces lockout

Two layers, because each one alone is defeated by the obvious move:

- **Per source address, at the BFF**, on `/auth/sign-in`, through ASP.NET rate limiting
  partitioned by the client address: **20 attempts per minute**. Exceeding it answers `429`.
  This is what stops one source from working through many addresses - how credential
  stuffing is actually run. The number is generous for a person and useless for a script,
  and it is per address rather than global so one office behind one NAT cannot lock out
  another.
- **Per email, in Customer**, inside `VerifyCredentialCommand`'s handler, counted through
  `ICacheService`: **10 failed attempts per 15 minutes**. Exceeding it answers **exactly
  like a wrong password**, so the limit cannot be used to discover which addresses exist.
  This layer cannot be bypassed by another application's form or by a direct SDK call from
  inside the cluster, and it is the one that is unit-testable.

A successful verification clears that email's counter, so somebody who mistypes their
password a few times and then gets it right starts from zero rather than carrying a
countdown for a quarter of an hour.

Only failures count. Counting successes would turn a busy shared account into a
self-inflicted outage, and it is guessing that the limit exists to bound.

## Persistence

### Customer

`users.email` is added in **three steps inside one migration**, because the column is
required and unique while the table already has rows: add it nullable, backfill every row,
then alter it to `NOT NULL` and create the unique index. A single non-nullable `AddColumn`
would give every existing row the same empty default and the unique index would fail on the
second one.

- The seeded administrator's value comes from the model seed:
  `UserConfiguration.HasData` gains `admin@lumini.local`, which is what EF writes and what
  `SeededPlatformAdministratorTests` asserts. Configuration may replace it at startup under
  the same condition as the password below.
- Any other pre-existing row is backfilled with `{id}@invalid.local` - unique by
  construction, and unusable as a handle on purpose, because nobody can claim to know what a
  dev-database user's address should be.

`local_credentials` is keyed by `user_id` (cascade FK to `users`) and holds the hash and the
must-change flag. No failure count and no locked-until instant. The seeded administrator gets
a row with no usable hash and `MustChangePassword` set.

The read side changes too, since sign-in resolves a person by address and both DTOs now carry
it: `UserReadModel` gains `Email`, mapped in
`Customer.Infrastructure/Database/Configurations/UserReadModelConfiguration.cs`.

`PasswordHasher<T>` lives in `Microsoft.Extensions.Identity.Core`, which ships inside the
ASP.NET Core shared framework, so `Customer.Infrastructure` - a plain library today - adds
`<FrameworkReference Include="Microsoft.AspNetCore.App" />`. That is the whole cost of
question 2's answer and it is named rather than assumed.

**The administrator's first password and optional email arrive from configuration at
startup**, in a seeder that lives in `Customer.Infrastructure` beside `MigrateDatabaseAsync`
and is called from `Customer.Api/Program.cs` immediately after it, per the `Configure*` rule.
It is conditional and idempotent, so two replicas racing is harmless; it inherits the note
already in that file about moving migration out of the API before scaling out.

### Platform.Bff

A **new project, `Kmg.Lumini.Platform.Bff.Infrastructure`**, owns the BFF's persistence: the
`DbContext`, the migrations, the session store and the Data Protection key store. It is
shared - every application's BFF references it, so there is one set of migrations and one
session table no matter how many forms exist. `Program.cs` stays a composition root and calls
`AddBffInfrastructure()`; the new project and its test project are added to `Lumini.slnx` at
their physical paths.

It holds, in a `bff` schema:

- **sessions** - id, **user id**, **application id**, issuer, subject, created, idle expiry,
  absolute deadline, and whether a password change is outstanding. That last column is what
  lets outcome 9 hold per request: the flag arrives once in `VerifiedCallerDto` at sign-in,
  and a gate that has to run on every request cannot ask Customer again each time. It is
  cleared when the change succeeds. Reached through an `ISessionStore` port: revoking by user is a query
  over rows, not a keyed lookup, so a cache interface is the wrong shape for it. `ICacheService`
  is still defined by this spec, in BuildingBlocks as `CLAUDE.md` requires, and its consumer
  is the per-email throttle counter above.
- **Data Protection keys**, through `PersistKeysToDbContext` (package
  `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`), so a cookie issued by one
  replica is readable by another and survives a deployment. They are **not encrypted at rest**
  unless `ProtectKeysWith*` is configured - a deployment item, recorded so it is a choice
  rather than an omission.

**The `bff` schema is shared by every application's BFF**, with `application_id` telling the
rows apart. That is a deliberate, recorded exception to one-schema-per-service: a store per
application would put session revocation back across a process boundary, which is precisely
what outcomes 6 and 8 need it not to be. Its owner is the BFF layer as a whole - the
migrations live in `Platform.Bff.Infrastructure`, and no domain service touches it.

The AppHost gains a **second connection name, `bff`, on the same physical `lumini`
database**, referenced by `platformbff` with a `WaitFor`, mirroring the `customer` resource
including its dev-connection-string branch. Migrations are applied at startup the way
`Customer.Api` does it.

## Acceptance

```
Kmg.Lumini.Customer.Domain.UnitTests
- Register_WithoutAnEmail_Throws
- Register_NormalizesTheEmailToLowerCase
- ChangeEmail_ReplacesTheHandleAndLeavesIdentitiesUntouched
- EnsureLocalIdentity_WhenAbsent_AddsOneWithTheUsersOwnIdAsSubject
- EnsureLocalIdentity_WhenPresent_ChangesNothing
- ChangePassword_ByTheOwner_ClearsMustChangePasswordAndRaisesTheEvent
- SetPassword_ByAnotherUser_SetsMustChangePasswordAndRaisesTheEvent

Kmg.Lumini.Customer.Application.UnitTests
- VerifyCredential_WithAnUnknownEmail_FailsLikeAWrongPassword
- VerifyCredential_WithAnUnknownEmail_StillVerifiesAgainstADummyHash
- VerifyCredential_WhenThrottled_FailsLikeAWrongPassword
- VerifyCredential_WhenValid_ReturnsTheUserIdIssuerAndSubject
- VerifyCredential_WhenValid_ClearsTheThrottleCounter
- VerifyCredential_WhenAChangeIsOutstanding_SaysSo
- VerifyCredential_WithAStaleHashFormat_StoresARehashedPassword
- ChangePassword_WithTheWrongCurrentPassword_ThrowsForbidden
- ChangePassword_WhenValid_StagesTheNewHashAndRaisesTheEvent
- ChangePassword_WithNoCallerIdentity_Refuses
- ChangeEmail_WithTheWrongPassword_ThrowsForbidden
- ChangeEmail_WithAnEmailSomebodyElseHolds_Refuses
- ChangeEmail_WithNoCallerIdentity_Refuses
- SetInitialPassword_ByAnAdministrator_MarksThePasswordAsMustChange
- SetInitialPassword_ForAUserWithNoLocalIdentity_AddsOne
- CreateUser_WithAnEmailSomebodyElseHolds_Refuses

Kmg.Lumini.Customer.Infrastructure.UnitTests
- Seeded_PlatformAdministrator_HasTheFallbackEmail
- PasswordSeed_WhenAUsableHashExists_DoesNothing
- PasswordSeed_WhenNoHashExists_SetsItAndForcesAChange
- PasswordSeed_WhenConfigurationIsAbsent_DoesNothingAndWarns

Kmg.Lumini.Platform.Bff.UnitTests
- SessionPolicy_WithLessThanHalfTheIdleWindowLeft_SlidesAndAsksForAWrite
- SessionPolicy_WithMoreThanHalfTheIdleWindowLeft_DoesNotWrite
- SessionPolicy_AfterTheIdleWindow_IsExpired
- SessionPolicy_AtTheAbsoluteDeadline_IsExpiredEvenWhenActive
- Session_ForAnotherApplication_IsNotAccepted
- MintedToken_CarriesSubjectIssuerAndApplication
- MintedToken_CarriesNothingElse
- CookieOptions_AreHttpOnlySecureAndSameSite
- MustChangePassword_BlocksEveryRouteExceptChangePasswordAndSignOut
- ConfiguredApplication_WhenCustomerDoesNotKnowIt_RefusesToStart

Kmg.Lumini.BuildingBlocks.Application.UnitTests
- CacheKey_ForTheSameInputs_IsStable
```

`Platform.Bff` gets its first test project, for the decisions that need no I/O - session
policy against a passed-in instant, the minted token's claims, the cookie options, the
must-change block and the startup check of the configured application. Getting them under
test means they live in classes rather than in `Program.cs`; `08-Testing-Strategy.md` gains
the exception that allows it.

What stays untested until an integration tier exists, and is listed so it is a known hole
rather than an assumption: that the middleware is registered in that order; that the
`credentials` resource really has no proxy route; that the per-address limiter answers `429`
end to end; and every EF mapping and migration on both sides.

## Closeout

Implemented across seventeen task commits on one branch, with four spec commits along the
way for decisions the implementation exposed: the two throttle limits, what counts as an
acceptable password, and `/auth/session` as the route a client asks its own state from.

The durable rules have moved into `docs/Architecture/`, which is now where they are read:

- `11-Authentication-and-Authorization.md` - the seam now forwards the application context as
  well as the identity key, and the claim table carries `app`. It also became the home for
  local credentials themselves and for the two rules that live outside the code enforcing
  them: a password-carrying route is never proxied, and whoever changes a password ends the
  sessions that belong with it.
- `09-Persistence-and-CQRS.md` - the `Cache` section said the interface's first consumer would
  be the BFF's session. It is the sign-in throttle instead: a session is revoked by person,
  which is a query rather than a keyed lookup. The `bff` schema, its owner and its sharing
  across BFFs are recorded there too.
- `05-BFF-Topology.md` - the `(planned)` bullets for cookie auth, the session and token
  minting are implemented; per-application forms and sessions are described, as is the
  boundary that `/auth/*` uses neither `IEndpoint` nor the `Result` envelope.
- `08-Testing-Strategy.md` - the exceptions list gained `Kmg.Lumini.Platform.Bff.UnitTests`,
  with what it may and may not cover.
- `10-Roles-and-Access.md` - the note about the unimplemented `Application` dimension records
  that the token already carries the value it will need.

No `CLAUDE.md` rule changed: its persistence bullet permits a schema per service without
forbidding a schema shared by one layer, and the shared store's owner is named above.

What this spec deliberately left undone is in `Out of scope` and in `What is not here` in
`11-Authentication-and-Authorization.md`: email verification and password reset, MFA,
self-service registration, sign-in forms for other applications, and single sign-on between
them.

## Plan

### Ordering

The layer order is the one 001 had to correct mid-flight: **Domain -> Sdk contracts ->
Application -> Api -> Infrastructure -> BFF -> UI**, because `Customer.Application.csproj`
references `Customer.Sdk` and a handler cannot compile before the contract it handles.

Three things shape where the commits are cut:

- **A required column cannot half-exist.** `User.Register` gaining an email breaks
  `Users/Create.cs` in the same commit, and `Customer.Infrastructure.UnitTests` builds the
  whole EF model, so an unmapped property fails the test run rather than a deployment. Task 1
  therefore carries the aggregate, the contract, the handler, both mappings, the read model
  and the migration together - the smallest thing that still compiles, not the smallest thing
  that is one idea.
- **A task carries the EF mapping for whatever it adds**, for the same reason.
- **Four migrations, four tasks**: `users.email` (1), `local_credentials` (3), the cache table
  (4), and the BFF's own initial migration (12). Each sits in the task that introduces the
  state, so the window where the model and the database disagree is one commit wide.

The BFF comes last because it needs both the `credentials` contracts (5) and its own store
(12); the UI comes after the routes it calls.

### Deployment

- **Task 1's migration backfills, and what it backfills is unusable on purpose.** The seeded
  administrator gets `admin@lumini.local`; every other pre-existing row gets
  `{id}@invalid.local`. Those people cannot sign in - which is already true today, since they
  have no password either. The path back is the one this spec builds: an administrator reads
  the address off the user list (`UserDto` now carries it), sets a password, and the person
  signs in and changes both. Worth saying out loud before somebody treats the backfill as a
  bug.
- **Task 1 is a breaking SDK contract change** (`CreateUserCommand` requires `Email`; `UserDto`
  and `CurrentUserDto` grow a field). Every caller is in this repo and moves in the same
  commit.
- **Task 12 gives the BFF a database.** After it, the BFF does not start without a `bff`
  connection string: the k3s manifests and the AppHost both need the entry before that
  rollout.
- **Task 14 is the half 001 deferred.** Once the BFF mints tokens, `Customer.Api`'s bearer
  validation has a source, which is what 001's plan meant by "001 and 002 deploy together".
- **Task 10's endpoints must never appear in `Platform.Bff/appsettings.json`.** Outcome 12 is
  enforced by absence, so the risk is a later, well-meaning route addition rather than
  anything in this spec.

### Two things to settle before task 16

- **The "no access" page needs a signal.** `GET /api/users/me` already returns
  `EffectiveAccesses`, and an empty list is the obvious thing for the page to key off. Nothing
  in the spec says so, and task 16 is where guessing it would quietly become the contract.
- **The forced-change screen has to be reachable while everything else is blocked**, so the
  client needs to know the flag. **Settled: `GET /auth/session`**, which answers whether this
  browser is signed in and whether a change is outstanding. The alternative - inferring it
  from the gate's 403 - would make every future 403 ambiguous, and a page reload would have
  to provoke a refusal in order to learn what to render.

  The route is allowed through the gate, since a client that cannot ask what is wrong cannot
  show the screen that fixes it.

## Tasks

- [x] 1. `User` gains a required email address, normalized and globally unique, plus
      `ChangeEmail`. **Carries its callers:** `CreateUserCommand` gains `Email` (breaking SDK
      change), `Users/Create.cs` guards the duplicate, and `UserDto` / `CurrentUserDto`
      project it. **Carries its mappings:** `UserConfiguration` (column, unique index, and the
      `HasData` seed gaining `admin@lumini.local`), `UserReadModel` and
      `UserReadModelConfiguration`. **Carries the migration:** nullable, backfill, then
      `NOT NULL` plus the unique index.
      *Tests:* `Register_WithoutAnEmail_Throws`, `Register_NormalizesTheEmailToLowerCase`,
      `ChangeEmail_ReplacesTheHandleAndLeavesIdentitiesUntouched`,
      `CreateUser_WithAnEmailSomebodyElseHolds_Refuses`,
      `Seeded_PlatformAdministrator_HasTheFallbackEmail`.
      **Migration. Breaking SDK contract.**

- [x] 2. `User.EnsureLocalIdentity()` - adds `(lumini:local, Id)` when the user has no local
      identity, does nothing when they have one. Domain only; `user_identities` is already
      mapped.
      *Tests:* `EnsureLocalIdentity_WhenAbsent_AddsOneWithTheUsersOwnIdAsSubject`,
      `EnsureLocalIdentity_WhenPresent_ChangesNothing`.

- [x] 3. The `LocalCredential` aggregate with `MustChangePassword` and
      `PasswordChangedDomainEvent`, the `IPasswordHasher` port in `Customer.Application`, its
      `PasswordHasher<T>` implementation and `ILocalCredentialRepository` in
      `Customer.Infrastructure`, the `local_credentials` mapping, and the migration that
      creates the table plus the seeded administrator's hashless row.
      *Tests:* `ChangePassword_ByTheOwner_ClearsMustChangePasswordAndRaisesTheEvent`,
      `SetPassword_ByAnotherUser_SetsMustChangePasswordAndRaisesTheEvent`.
      **Migration.** Adds `<FrameworkReference Include="Microsoft.AspNetCore.App" />` to
      `Customer.Infrastructure`.

- [x] 4. `ICacheService` in `BuildingBlocks.Application` - keyed get, set with expiry, remove -
      with its `customer`-schema implementation in `Customer.Infrastructure` and the migration
      for the table behind it. Question 18.
      *Tests:* `CacheKey_ForTheSameInputs_IsStable`.
      **Migration.**

- [x] 5. The `credentials` contracts in `Customer.Sdk`: `ICredentialApi`,
      `VerifyCredentialCommand`, `ChangePasswordCommand`, `ChangeEmailCommand`,
      `SetInitialPasswordCommand`, `VerifiedCallerDto` and the route constants. Contracts
      only; `ContractDeclarationTests` stays green because each one declares its permission or
      declares that it needs none.
      **New published resource.**

- [x] 6. `VerifyCredential` in `Customer.Application`: resolve by email, verify against a dummy
      hash when nobody matches, count the attempt per email through `ICacheService`, rehash a
      stale format, and answer with the user id, issuer, subject and the must-change flag.
      *Tests:* `VerifyCredential_WithAnUnknownEmail_FailsLikeAWrongPassword`,
      `VerifyCredential_WithAnUnknownEmail_StillVerifiesAgainstADummyHash`,
      `VerifyCredential_WhenThrottled_FailsLikeAWrongPassword`,
      `VerifyCredential_WhenValid_ReturnsTheUserIdIssuerAndSubject`,
      `VerifyCredential_WhenValid_ClearsTheThrottleCounter`,
      `VerifyCredential_WhenAChangeIsOutstanding_SaysSo`,
      `VerifyCredential_WithAStaleHashFormat_StoresARehashedPassword`.

- [x] 7. `ChangePassword` in `Customer.Application`: the caller from `ICallerIdentity`, gated on
      the current password, clearing the must-change flag.
      *Tests:* `ChangePassword_WithTheWrongCurrentPassword_ThrowsForbidden`,
      `ChangePassword_WhenValid_StagesTheNewHashAndRaisesTheEvent`,
      `ChangePassword_WithNoCallerIdentity_Refuses`.

- [x] 8. `ChangeEmail` in `Customer.Application`: same caller, same password gate, refusing an
      address somebody else holds.
      *Tests:* `ChangeEmail_WithTheWrongPassword_ThrowsForbidden`,
      `ChangeEmail_WithAnEmailSomebodyElseHolds_Refuses`,
      `ChangeEmail_WithNoCallerIdentity_Refuses`.

- [x] 9. `SetInitialPassword` in `Customer.Application`: scoped to the caller's subtree, marking
      the password must-change, and calling `EnsureLocalIdentity` so the person has a pair the
      seam can resolve.
      *Tests:* `SetInitialPassword_ByAnAdministrator_MarksThePasswordAsMustChange`,
      `SetInitialPassword_ForAUserWithNoLocalIdentity_AddsOne`.

- [x] 10. `Credentials : IEndpoint` in `Customer.Api`, mediating the four routes under
      `/api/credentials`. No new tests: this is wiring, and the declarations are already
      covered. The invariant it establishes is an absence - this resource never gets a YARP
      route.

- [x] 11. The administrator seeder: reads the configured password and optional email, applies
      them only when no usable hash exists, warns and does nothing when the configuration is
      absent. Lives in `Customer.Infrastructure` beside `MigrateDatabaseAsync` and is called
      from `Customer.Api/Program.cs` right after it.
      *Tests:* `PasswordSeed_WhenAUsableHashExists_DoesNothing`,
      `PasswordSeed_WhenNoHashExists_SetsItAndForcesAChange`,
      `PasswordSeed_WhenConfigurationIsAbsent_DoesNothingAndWarns`.

- [x] 12. New project `Kmg.Lumini.Platform.Bff.Infrastructure`: the `bff` schema `DbContext`,
      the `sessions` table (including the must-change column), Data Protection keys through
      `PersistKeysToDbContext`, the `ISessionStore` port and its EF implementation, the initial
      migration, and `AddBffInfrastructure()`. The AppHost gains a `bff` connection name on the
      same physical database with `WithReference` / `WaitFor` and the dev-connection-string
      branch; `Program.cs` applies migrations the way `Customer.Api` does. Both new projects go
      into `Lumini.slnx` at their physical paths.
      **Migration. New projects. Deployment: the BFF stops starting without a `bff` connection
      string.**

- [x] 13. New test project `Kmg.Lumini.Platform.Bff.UnitTests`, and the decisions it tests
      extracted from `Program.cs` into classes: `SessionPolicy` (sliding, idle window,
      absolute deadline, application match), the caller-token factory and the cookie options.
      *Tests:* `SessionPolicy_WithLessThanHalfTheIdleWindowLeft_SlidesAndAsksForAWrite`,
      `SessionPolicy_WithMoreThanHalfTheIdleWindowLeft_DoesNotWrite`,
      `SessionPolicy_AfterTheIdleWindow_IsExpired`,
      `SessionPolicy_AtTheAbsoluteDeadline_IsExpiredEvenWhenActive`,
      `Session_ForAnotherApplication_IsNotAccepted`,
      `MintedToken_CarriesSubjectIssuerAndApplication`, `MintedToken_CarriesNothingElse`,
      `CookieOptions_AreHttpOnlySecureAndSameSite`.
      **New test project in `Lumini.slnx`.**

- [x] 14. `/auth/sign-in` and `/auth/sign-out` in `Platform.Bff`, mapped inline in its own
      `Configure*`: cookie authentication over the session store, the per-address rate limiter,
      the `Customer.Sdk` reference, and the startup check that `Bff:ApplicationId` names an
      application Customer knows.
      *Tests:* `ConfiguredApplication_WhenCustomerDoesNotKnowIt_RefusesToStart`.

- [x] 15. `/auth/change-password`, `/auth/change-email` and `/auth/users/{userId}/password`,
      each forwarding through the SDK and then revoking what it must, plus the gate that blocks
      every route while a password change is outstanding.
      *Tests:* `MustChangePassword_BlocksEveryRouteExceptChangePasswordAndSignOut`.

- [x] 16. `Platform.Web`: the sign-in form, the forced password-change screen, the "no access"
      page and a sign-out control. No unit tests - `*.Web` has no test project and this is
      rendering rather than decision. Settle the two items above first.

- [x] 17. Closeout: fold the durable rules into the five documents listed under `Closeout`, set
      `Status: Implemented`, and archive the spec.

## Open questions

**1. What does somebody type to sign in?**

`UserIdentity.Subject` is opaque and stable, so the handle is a separate value. A username
collides rarely inside one organization. An email-shaped handle is what people expect and
what they will assume can recover their account - which it cannot, because nothing verifies
it. If it looks like an email address it will be treated as one, by users and eventually by a
developer.

**Answered: the email address, and it lives on `User`, unique across the platform.**

The platform owns every user for every application, so the address identifies the person, not
one of their credentials: somebody with only an external identity has an email too, and the
verification and notification features that will eventually want it would otherwise have to
read it out of the credential table. `LocalCredential` therefore holds no handle at all.

*Consequences, settled by this answer:*

- `User.Email` is required and normalized; the unique index is global, which is what lets the
  form have two fields and no organization picker.
- `CreateUserCommand`, `UserDto`, `CurrentUserDto` and `User.Register` change shape, the read
  model gains the column, and the migration backfills existing rows - see `Persistence`.
- Nothing verifies the address. `Out of scope` says so where a reader will look for it,
  because the shape of the value invites the opposite assumption.

**2. Which password hashing algorithm, with which parameters?**

Argon2id is the current recommendation and needs a package; ASP.NET's `PasswordHasher<T>`
(PBKDF2) is weaker per unit of work. Whichever is chosen, the stored hash must record its own
parameters so they can be raised later, and verification must rehash on sign-in when the
stored parameters are below current policy. Parameters are also a deployment concern: the cost
that is right on a laptop is wrong on a small pod.

**Answered: `PasswordHasher<T>`, behind the `IPasswordHasher` port.**

Its v3 format carries its own iteration count, and `VerifyHashedPassword` returns
`SuccessRehashNeeded`, so "record the parameters" and "rehash on sign-in" are the framework's
behaviour rather than ours to write. The port keeps the choice reversible: moving to Argon2id
later replaces one class in `Customer.Infrastructure` and touches neither the domain nor any
handler. The one cost is a `FrameworkReference` on that project, named in `Persistence`.

**3. What is the lockout policy?**

How many failures, over what window, locking for how long, and counted per credential or also
per source address. A per-credential lock alone lets somebody lock a known administrator out
deliberately; a per-address limit alone is defeated by distribution. This is the question
where getting it wrong is either a denial-of-service on your own users or no protection at
all.

**Answered: there is no lockout. Rate limiting replaces it, in two layers.**

A per-credential lock is a denial-of-service primitive handed to anybody who knows an
address, and after question 1 every sign-in handle is an address somebody can guess.
Bounding the *rate* costs an attacker the same time and costs a legitimate person nothing: a
correct password is never refused.

*Consequences, settled by this answer:*

- `LocalCredential` has no `FailureCount`, `LockedUntil`, `RecordFailure`, `RecordSuccess` or
  `IsLocked`.
- The per-email layer lives in Customer, not only at the edge, so another application's form
  or a direct SDK call cannot skip it - and so that it is unit-testable at all.
- Being throttled per email answers like a wrong password; being throttled per address
  answers `429`. The first must not become an oracle for which addresses exist; the second
  says nothing about any account.
- `ICacheService` gets its first real consumer here, which is what it is actually shaped for.
  The session store is not it - see `Persistence` and the `Closeout` note on `09`.

**4. How long does a session last, and does it slide?**

A fixed lifetime is predictable and logs people out mid-task. A sliding one is kinder and
means a stolen cookie stays useful for as long as it is used. Also: how long the minted JWT
lives, which is a different and much shorter number, and what the BFF does when it expires
mid-session.

**Answered: sliding, 30 minutes idle, with a 12-hour absolute deadline.**

The session row carries both instants. It is extended only when less than half the idle
window is left, so an active session does not write to the store on every request. A stolen
cookie is dead 30 minutes after it stops being used and dead outright after 12 hours, which
is also what bounds the residual gap in question 10.

The minted token lives two minutes and is minted per proxied request, so "the token expired
mid-session" is not a state that exists - there is nothing cached to go stale.

**5. Where do the Data Protection keys live?**

The cookie is encrypted with them, and in k3s a cookie issued by one replica must be readable
by another. Options are the `bff` schema this spec already adds, a mounted volume, or
accepting a single replica.

**Answered: in the `bff` schema, through `PersistKeysToDbContext`.**

The store already exists for sessions, so this adds a table and a package rather than
infrastructure: no ReadWriteMany volume to keep alive next to the database, and no deployment
that silently signs everybody out when it scales to two replicas. Encrypting the keys at rest
is a deployment item, written down in `Persistence` so it is a decision rather than something
nobody looked at.

**6. How does the seeded administrator's first password arrive?**

From configuration at startup, the way the Azure DevOps PAT already is - but applied when?
On every start, which makes the configured value permanently authoritative and undoes a
change; or only when no usable hash exists, which is idempotent but silently does nothing if
somebody expects it to reset. Also what happens if it is absent: refuse to start, or start
with an administrator nobody can use.

**Answered: from configuration, applied only when no usable hash exists.**

Applying it on every start would make the configured value a permanent back door and would
quietly undo outcome 9 - the administrator changes the password, the pod restarts, and the
old one works again. If the value is absent the service starts and logs a warning that
nobody can sign in, rather than failing: local runs and CI have no secret configured, and
there is nothing dangerous about a platform whose administrator has no password yet.

The seeded administrator's email arrives the same way: the model seed carries
`admin@lumini.local` so the required column is filled deterministically, and configuration
may replace it under the same condition.

**7. Is there rate limiting in front of sign-in, beyond lockout?**

Lockout protects one credential. Nothing here protects the endpoint from being hammered
across many handles, which is both a resource question and how credential-stuffing is usually
run.

**Answered: yes, and after question 3 it is the whole of the protection.** See
`Throttling replaces lockout`: per address at the BFF, per email in Customer.

**8. What is the recovery path until email exists?**

`SetInitialPasswordCommand` lets somebody holding `User` / `Write` set another user's
password, and the must-change flag means the owner replaces it immediately. That is a real
account-takeover primitive in the hands of any user administrator, and it needs to be an
accepted decision rather than a side effect - including whether the user is told it happened.

**Answered: it stays as specified - `User` / `Write`, scoped to the caller's organization.**

Accepted with its cost named: a user administrator can take over any account in their
organization, and the person finds out because their password stopped working, since there is
no channel to tell them on. The alternatives were a separate credential permission in the
hardcoded catalog, or one-time invite codes the administrator never sees the password for;
both are real improvements and neither is free. This is also the only way a new employee gets
a first password at all while self-service registration is out of scope.
`PasswordChangedDomainEvent` is what makes the act auditable.

**9. Does this spec ship without any test of the BFF?**

Everything in `Platform.Bff` - the cookie flags, the session, the minted token, the
must-change block - is untested by construction, because there is no test project for it and
no integration tier.

**Answered: no. `Kmg.Lumini.Platform.Bff.UnitTests` is added for what needs no I/O.**

Session policy against a passed-in instant, the minted token's claims, the cookie options,
the must-change block and the configured-application check are decisions, not plumbing, and
they are exactly the parts whose mistakes stay quiet. Getting them under test forces them out
of `Program.cs` into classes, which is worth doing anyway. `08-Testing-Strategy.md` gains the
exception; `Acceptance` lists what still has no test at all.

**10. Do sessions survive an administrator resetting somebody's password?**

As first specified they did: the BFF ends sessions when it handles the change itself, and
`SetInitialPasswordCommand` went through the proxied `/api/*` routes, which the BFF forwards
without looking at. That is the wrong way round for the case administrators reset passwords
in - an account is believed compromised, the password is changed, and the attacker's session
keeps working until it expires.

**Answered: no. The BFF handles the administrative reset itself.**

`/auth/users/{userId}/password` joins `/auth/change-password` as a handled route: the BFF
calls the SDK and then deletes that user's sessions. Because the session store is shared
rather than one per application, a single deletion covers every application. The route it
calls lives on the unproxied `credentials` resource, so a browser cannot reach past the BFF
to skip the revocation (question 15).

The residual hole is named in `Domain`: a caller inside the cluster that reaches Customer
without going through a BFF changes the password and leaves sessions alone, bounded by
question 4's 30 minutes and 12 hours. That is why the rule is written into
`11-Authentication-and-Authorization.md` rather than living only in the BFF.

**11. Is sign-in tied to the application whose form was used?**

Each application gets its own sign-in form, and the platform's form is reused by any
application that has not defined one. That leaves two things to decide: whether a session
obtained through one application's form works in another, and whether sign-in refuses
somebody who holds no permission in the application they are entering.

**Answered: a session belongs to one application, and sign-in does not look at permissions.**

The session row carries `application_id` and the cookie lives on that application's origin,
so entering one application is not entering another; crossing between them without signing in
again would need a ticket flow, which `Out of scope` defers.

Sign-in itself checks the credential and nothing else. Refusing somebody whose password was
correct would make the form an oracle - a different answer for "right password, no access"
than for "wrong password" tells an attacker they have found a working password. Instead the
person signs in and lands on an explicit "no access" page, which is a UI decision on the far
side of authentication (outcome 11).

*Consequences, settled by this answer:*

- The minted token carries an `app` claim from the first day. The BFF knows its application
  from its own configuration, so the claim is free now and is where enforcement will read it
  when the `Application` dimension of the permission tuple is implemented.
- `Platform.Bff` is one application's BFF. Its configuration names the application it serves;
  the browser never does.

**12. How does the BFF know whose sessions to end?**

Sessions have to be revocable by person, for outcomes 6 and 8. The seam's key is
`(issuer, subject)`, and `VerifiedCallerDto` was specified to carry that and nothing else.

**Answered: `VerifiedCallerDto` carries the user id, and sessions are keyed by it.**

The subject cannot stand in for the user id: `CreateUserCommand.Subject` is supplied by the
caller and documented as not a sign-in name, so it equals the user's id only for the seeded
administrator, by construction. Keying sessions by `(issuer, subject)` instead would also
revoke by identity rather than by person - a user with two identities would keep the sessions
created through the other one. Asking `/api/users/me` after every sign-in would buy the same
value with an extra round trip and a second place for sign-in to fail.

**13. What happens when a password is set for somebody with no local identity?**

Email now lives on `User`, so a user created with an external identity can be given a
password. Verification would then succeed and produce no `(idp, sub)` that the seam can
resolve.

**Answered: setting a password ensures a `lumini:local` identity whose subject is the
user's own id.** See `A local credential implies a local identity`. Refusing instead would
hand an administrator an error they cannot fix, because no command adds an identity today;
creating the identity lazily during verification would let an unauthenticated request change
the identity set, which is worse for audit than doing it where the password is set.

**14. Where does the BFF's persistence live, and how does it reach a database?**

`Platform.Bff` is a single web project with no layers, and the AppHost gives it no
connection string. The spec adds a `DbContext`, migrations, two tables and five routes.

**Answered: a new shared `Kmg.Lumini.Platform.Bff.Infrastructure`, and a `bff` connection
name on the same physical database.** The project keeps `CLAUDE.md`'s layout and keeps
`Program.cs` a composition root, and because the `bff` schema is shared, the same project
serves every application's BFF instead of each one growing its own copy of a session table.
Putting it in `BuildingBlocks.Infrastructure` was rejected: sessions and the `bff` schema are
one concrete subsystem, not a primitive every service needs.

**15. How is a password-carrying route kept away from the browser?**

`/api/users/{**catch-all}` is proxied wholesale, so an endpoint at
`/api/users/{userId}/password` is forwarded and the BFF's revocation can be skipped by
calling the proxy directly. "The YARP configuration must not forward it" is not achievable by
removing a route that does not exist.

**Answered: the credential operations live on a new `credentials` resource that has no proxy
route, and `/auth/*` is mapped inline without `BuildingBlocks.Api`.**

Proxy routes are opt-in per resource, so a resource nobody routes is unreachable from a
browser by default and the existing `/api/{**path}` -> 404 guard is what answers. That makes
outcome 12 a property of the route table rather than of route precedence, which nothing in a
unit test could check. Relying on a more specific local route winning over the catch-all was
rejected for exactly that reason.

Mapping `/auth/*` inline keeps the edge free of `ResponseDecorator` and its `Result` envelope,
which would contradict the real 401 this spec needs, and free of `HttpCallerIdentity`, which
reads the very token this process mints. The `IEndpoint` rule in `CLAUDE.md` describes
service APIs behind the seam; `05-BFF-Topology.md` gains that boundary at closeout.

**16. Can somebody change their email after the account exists?**

It is the sign-in handle, so a typo locks somebody out of their own account, and there is no
`UpdateUserCommand` to fix it with.

**Answered: yes - the owner, with their current password.** `ChangeEmailCommand` sits beside
`ChangePasswordCommand`: same `[NoPermissionRequired]`, same caller from `ICallerIdentity`,
same password gate, because changing what you type to sign in deserves the same proof as
changing the password. Sessions survive, since they are keyed by user id. An administrator
changing somebody else's address is deliberately not built - that is a takeover primitive
with no password to gate it, and `Out of scope` says so.

**17. Is `Bff:ApplicationId` validated?**

Nothing checked that the configured id names a real `Application`, and the `bff` schema cannot
foreign-key into `customer.applications` without crossing an ownership boundary.

**Answered: checked at startup through the SDK; the BFF refuses to start on an unknown id.**
The AppHost already orders `platformbff` after `customerapi` with `WaitFor`, so the dependency
is not new. The alternative - logging the id and moving on - turns a one-character
configuration mistake into sessions quietly attributed to an application that does not exist.

**18. What is behind `ICacheService`?**

The spec names the interface and its first consumer but not its backing store, and the
throttle counter is only a real limit if every replica counts into the same place.

**Answered: a table in the `customer` schema, which is what
`09-Persistence-and-CQRS.md` already names as the intended first backing store.** No new
infrastructure, and one limit across replicas. The costs are accepted and small at this
traffic: a write per sign-in attempt, and expired rows removed lazily rather than by a
sweeper. Redis stays available later behind the same interface, which is the entire reason
`CLAUDE.md` asks for the interface; in-memory was rejected because it multiplies the limit by
the replica count, and after question 3 this is one of only two limits that exist.
