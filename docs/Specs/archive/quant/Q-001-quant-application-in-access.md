# Q-001 - The Quant application in Access

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access
- **Architecture docs:** docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it changes seeded persistence (a new organization, application and role) and
authorization data (a new role and the grant rule for it), and the behaviour of an
application-type query the SDK exposes.

## Problem

Access knows one product. `ApplicationType` (`Access.Domain/Applications/ApplicationType.cs`)
holds only `Platform`, and the seeds hold only the Platform world: the root organization
(`OrganizationConfiguration`, `OrganizationClosureConfiguration`), the Platform application
in it (`ApplicationConfiguration`, `Application.PlatformApplicationId`) and the Platform Admin
role with `Write` on every catalog entry (`RoleConfiguration`, `RoleAccessConfiguration`).

The owner's brief for Quant (`docs/Quant/General.md`, *Application*) asks for a Quant
application type, a "Quant Platform" organization under the Platform root, the Quant
application in it, and a "Quant Admin" role there holding all Quant permissions, with the
same permissions also in Platform Admin. None of that exists, so a Quant frontend has no
application id to run as and nothing to authorize against.

Two gaps make the seeded records fragile once they exist. `Applications/Delete.cs` refuses
only an application with members, and `Roles/Delete.cs` only a role somebody holds; an
application or role nobody uses can be deleted, which for a record other code refers to by
fixed id breaks that code in a way no administrator can repair from the UI. And
`Applications/Create.cs` accepts any catalog type, so nothing would stop a second Quant
application that no frontend serves.

## Outcome

After the migration is applied:

- The application-type catalog holds `Quant` (`a1000000-0000-0000-0000-000000000002`) next
  to `Platform`.
- The organization tree holds **Quant Platform** (`00000000-0000-0000-0000-000000000002`),
  level 2, a child of the root, with its closure rows: itself at depth 0, the root at
  depth 1.
- **Quant** (`a2000000-0000-0000-0000-000000000002`), an application of type Quant with
  empty settings, is installed in Quant Platform.
- **Quant Admin** (`b1000000-0000-0000-0000-000000000002`) is a role defined at Quant
  Platform. It holds `Write` on exactly the entity types in `EntityTypeAccess.QuantTypes`,
  which is empty in this change, so the role has no grants yet (DEC-11).
- Platform Admin still holds `Write` on every catalog entry. A Quant entity type, when one
  is added, is in both `EntityTypeAccess.All` and `QuantTypes`, so one migration grants it to
  Quant Admin and Platform Admin alike.
- Deleting Quant Platform, the Quant application or Quant Admin answers 409
  `"<Name> is built in and cannot be deleted."`, where `<Name>` is the record's current name.
  The refusal comes before every other check of the delete handler. All three can still be
  renamed, and Quant Admin's grants can be edited like any role's (DEC-12). In Platform.Web
  only Quant Platform has a Delete button (OrganizationDetail), which shows the 409 as it does
  for the root; Platform.Web has no Delete for applications or roles, so those two refusals
  are reached only through `DELETE /api/applications/{id}` and `DELETE /api/roles/{id}`.
- Creating an application of a single-instance type - Quant - answers 409
  `"<Type> is a built-in application; another one cannot be created."`, and
  `GET /api/applications/types` no longer lists Quant, so Platform.Web's create form does not
  offer it (DEC-13).
- No membership is seeded in Quant. The seeded administrator administers Quant Platform, the
  Quant application and Quant Admin from Platform.Web through the root Platform membership,
  whose reach is the whole tree; the Applications and Roles list pages follow the active
  organization, so the administrator switches to Quant Platform to see them there.
- Administrators may add Quant memberships, at Quant Platform or below, and assign roles on
  them, like for any application. In stage 1 such a membership is inert: Quant has no sign-in
  (DEC-04) and Quant Admin no grants (DEC-11). It becomes meaningful with stage-2 accounts
  (D09; DEC-14).

## Out of scope

- **A Quant membership for the seeded administrator.** Stage 1 has no sign-in to Quant
  (DEC-04, `docs/Quant/spec/01-product-and-scope.md` 1.4); the membership is decided with
  stage-2 accounts (D09).
- **Quant entity types.** None exists in stage 1. The spec that adds the first one adds it to
  `All` and `QuantTypes`, and flushes the authorization cache on deploy because Platform
  Admin's seeded grants change (`TRUNCATE cache.entries`, see *Seeded data* in
  `10-Roles-and-Access.md`).
- **An application dimension on grants.** Grants stay (entity type, access level); the
  application comes from the membership a role is assigned on. Not built today and not
  needed here.
- **Hiding Delete for built-in organizations** on OrganizationDetail. The root keeps its
  Delete button and shows the service's 409; Quant Platform does the same. Hiding needs a
  flag on the Access.Sdk DTO and is a later platform spec covering the root too.
- **Protecting the Platform seeds** (the Platform application, the Platform Admin role) the
  same way. Today they are protected only because they are held or have members. A platform
  spec may extend the rule; this one does not widen it silently.
- **The existing gap in `Organizations/Delete.cs`**: it does not check for roles in the
  organization, though `roles.organization_id` restricts deletes, so deleting an organization
  that has a role answers a concurrency 409 naming the wrong reason. The Quant Platform guard
  hides this for Quant Platform only. A platform spec fixes it.
- **The Quant frontend and its `Bff:ApplicationId`** - the Quant BFF spec.

## Contracts

No new command, query, DTO or route. One behaviour change on an existing query and one on an
existing command:

- `GetApplicationTypesQuery` (`GET /api/applications/types`) returns the types **an
  application can be created with**: `ApplicationType.All` minus single-instance types. The
  XML summaries of `GetApplicationTypesQuery` (Access.Sdk) and of the `GetTypes` handler,
  which now say "the hardcoded catalog", change to say so. Its only consumer is the type
  selector of `ApplicationDetail.razor` in create mode; existing applications show their type
  through `ApplicationDto.TypeName`, resolved from the full catalog by
  `ApplicationType.FromId` and unaffected.
- `CreateApplicationCommand` with the `TypeId` of a single-instance type answers 409
  (`BusinessRuleException`). An application's type cannot change after create
  (`UpdateApplicationCommand` carries no type), so no second path exists.

## Domain

All in `Kmg.Lumini.Access.Domain`. Constants sit on the owning aggregate beside the Platform
ones; no Quant constant goes into BuildingBlocks, and no Quant zone reads them - a Quant BFF
takes its application id from configuration, as Platform.Bff does.

- `ApplicationType`
  - `Quant = new(new Guid("a1000000-0000-0000-0000-000000000002"), "Quant")`, added to `All`.
  - `bool IsSingleInstance` - true for Quant, false for Platform. A single-instance type has
    exactly its seeded application and no other is created.
- `Organization`: `QuantPlatformId` (`00000000-0000-0000-0000-000000000002`),
  `QuantPlatformName` (`"Quant Platform"`).
- `Application`: `QuantApplicationId` (`a2000000-0000-0000-0000-000000000002`).
- `Role`: `QuantAdminId` (`b1000000-0000-0000-0000-000000000002`), `QuantAdminName`
  (`"Quant Admin"`).
- `EntityTypeAccess`: `QuantTypes`, the entity types Quant owns, which the Quant Admin role
  holds at `Write`. Every entry is also in `All`. Empty in this change.

The name constants are seed values only: no runtime code reads them. A rebrand (O-03) renames
the records; it does not change the constants, because a later migration changing a seeded
`Name` would overwrite an administrator's rename.

Built-in records are recognised by fixed id in the delete handlers. No aggregate can be built
with a chosen id (`Organization.CreateChild`, `Application.Create` and `Role.Create` take a
new one; `Entity.Id` has a protected setter), so the aggregates get no `Is...` member and the
check lives where it can be tested. Handlers in `Kmg.Lumini.Access.Application`:

- `Organizations/Delete.cs`: after loading, and after the root guard, the requested id equal
  to `Organization.QuantPlatformId` -> `BusinessRuleException`
  `$"{organization.Name} is built in and cannot be deleted."`, before the descendants and
  applications checks.
- `Applications/Delete.cs`: after loading, the id equal to `Application.QuantApplicationId` ->
  the same refusal with the application's name, before the members check.
- `Roles/Delete.cs`: after loading, the id equal to `Role.QuantAdminId` -> the same refusal
  with the role's name, before `AnyHoldingRoleAsync`.
- `Applications/Create.cs`: right after the type resolves, `type.IsSingleInstance` ->
  `BusinessRuleException` `$"{type.Name} is a built-in application; another one cannot be created."`,
  before the organization is resolved or anything is staged.
- `Applications/GetTypes.cs`: leaves out single-instance types.

Loading first keeps an unknown id a 404 and lets the message carry the current name. The gate
runs before every handler (`IScopedRequest` on the delete commands), so a caller outside reach
still gets its 403 or 404, never this 409. The aggregates' own methods do not change; rename
and grant edits go through as today.

Seeds in `Kmg.Lumini.Access.Infrastructure/Domain/`, by EF `HasData`:

| Configuration | Row |
|---|---|
| `OrganizationConfiguration` | Quant Platform, level 2 |
| `OrganizationClosureConfiguration` | (Quant Platform, Quant Platform, 0), (root, Quant Platform, 1) |
| `ApplicationConfiguration` | Quant, type Quant, in Quant Platform, name `"Quant"`, `EmptySettings` |
| `RoleConfiguration` | Quant Admin, in Quant Platform |
| `RoleAccessConfiguration` | one row per `QuantTypes` entry for Quant Admin at `Write` (none now); Platform Admin's rows over `All` unchanged |

The application's name is a literal, as the Platform application's (`"Platform"`) is.

**Migration:** one, `AddQuantApplication`, generated, with its model snapshot. It inserts the
organization, its two closure rows, the application and the role, and raises no domain
events, as no seed does.

**Down** keeps the generated `DeleteData`, as `AddEmailTemplateEntityType` does. It is a
development rollback, not a production path. While anything restricts it - a child
organization of Quant Platform, an application or role in Quant Platform other than the
seeded ones, a membership at Quant Platform or in the Quant application, an assignment of
Quant Admin - the database refuses it and the migration transaction rolls back. Otherwise it
deletes the seeded rows, and the database deletes with them, by cascade, every grant on Quant
Admin (including grants an administrator added) and every remembered active organization
(`user_active_organizations`) pointing at Quant Platform or the Quant application.

No cache flush is needed: Platform Admin's grants do not change, and a new organization and
application have nothing cached yet.

## Acceptance

```
Kmg.Lumini.Access.Domain.UnitTests
- ApplicationTypeTests.Quant_IsInTheHardcodedCatalog
- ApplicationTypeTests.FromId_WithQuantId_ReturnsQuant
- ApplicationTypeTests.IsSingleInstance_ForQuant_IsTrue
- ApplicationTypeTests.IsSingleInstance_ForPlatform_IsFalse
- EntityTypeAccessTests.QuantTypes_EveryEntry_IsInTheCatalog

Kmg.Lumini.Access.Application.UnitTests
- Organizations/DeleteTests.Handle_WhenOrganizationIsQuantPlatform_ThrowsAndRemovesNothing
- Applications/DeleteTests.Handle_WhenApplicationIsQuant_ThrowsAndRemovesNothing
- Roles/DeleteTests.Handle_WhenRoleIsQuantAdmin_ThrowsAndRemovesNothing
- Applications/CreateTests.Handle_WithASingleInstanceType_ThrowsAndStagesNothing
- Applications/GetTypesTests.Handle_LeavesOutSingleInstanceTypes

Kmg.Lumini.Access.Infrastructure.UnitTests
- Domain/Organizations/SeededQuantPlatformTests.Seed_QuantPlatform_IsNamedQuantPlatformAtLevelTwo
- Domain/Organizations/SeededQuantPlatformTests.Seed_QuantPlatformClosure_HoldsItselfAtDepthZeroAndTheRootAtDepthOne
- Domain/Organizations/SeededQuantPlatformTests.Seed_QuantPlatformClosure_MatchesWhatCreateChildOfRootBuilds
- Domain/Applications/SeededQuantApplicationTests.Seed_QuantApplication_IsQuantOfTypeQuantInQuantPlatformWithEmptySettings
- Domain/Roles/SeededQuantAdminTests.Seed_QuantAdmin_IsNamedQuantAdminInQuantPlatform
- Domain/Roles/SeededQuantAdminTests.Seed_QuantAdmin_HoldsWriteOnExactlyTheQuantTypes
```

What the tests must show:

- **The three delete guards** send the command with the constant's id, return any aggregate
  from the substituted repository (the existing `Arg.Any` stubs), and stub every later check
  of the handler to refuse as well - descendants and applications for the organization, a
  membership for the application, a holder for the role - so the test proves the built-in
  refusal comes first. Each asserts the exact message with the aggregate's name, and that
  nothing was removed and no deletion event raised.
- **The create refusal** asserts the exact message, and that the organization was not
  resolved and `AddAsync` not received.
- **`Handle_LeavesOutSingleInstanceTypes`** asserts Quant is absent and Platform present. The
  existing `Handle_ReturnsTheHardcodedCatalogIncludingPlatform` keeps passing; it may be
  renamed to say Platform is creatable.
- **`Seed_QuantAdmin_HoldsWriteOnExactlyTheQuantTypes`** is set equality between Quant Admin's
  seeded `role_access` rows and `QuantTypes`, all at `Write`, in the shape of
  `SeededPlatformAdminTests`; empty now, so it pins DEC-11 against any platform type creeping
  in. Platform Admin holding the Quant types needs no test of its own: it follows from
  `SeededPlatformAdminTests.Seed_PlatformAdmin_HoldsWriteOnEveryCatalogType` and
  `QuantTypes_EveryEntry_IsInTheCatalog`.
- **`Seed_QuantPlatformClosure_MatchesWhatCreateChildOfRootBuilds`** compares the shape -
  (ancestor is the root or the node itself, depth) - against
  `Organization.CreateChild(Organization.CreateRoot(), ...)`, not ids, since `CreateChild`
  takes a new id.
- The seed tests read `IDesignTimeModel` seed data from an `AccessWriteDbContext` configured
  with a dummy connection string and open no connection, as `SeededPlatformAdminTests` and
  `SeededPlatformAdministratorTests` do (the Infrastructure exception in
  `08-Testing-Strategy.md`).

The migration's Up and Down are checked by script and rollback against a database, not by
unit tests.

Test fixtures already use `a2000000-...-0002` ("Billing"), `00000000-...-0002`
("AcmeNetherlands") and `b1000000-...-0002` for unrelated test entities. They keep working;
an implementer touching one of those files may rename the literal to avoid confusion with the
Quant seeds, and must not reuse a Quant constant where a fixture means another entity.

## Architecture docs at merge

- `10-Roles-and-Access.md`, *Seeded data*: the Quant Platform, Quant application and Quant
  Admin seeds and `QuantTypes`; the catalog section: a Quant entity type goes into `All` and
  `QuantTypes`; *Assignment* rule 8: a built-in role cannot be deleted. It is also the home of
  the application-type catalog and `IsSingleInstance`, which no document describes today.
- `11-Authentication-and-Authorization.md`, *Memberships and the active organization* rule 12:
  built-in organizations and applications cannot be deleted.
- `05-BFF-Topology.md`, the organization delete refusals: Quant Platform beside the root.
- `08-Testing-Strategy.md`, the Infrastructure seed exception: the seed tests cover the Quant
  seeds; and correct "from the model without a provider" to "without a database connection",
  since the tests configure Npgsql but open no connection.
- `docs/Architecture/README.md`: the row for 10, if its scope line changes.

## Plan

Inside out, in two waves:

1. **Domain** (wave 1, in parallel): the Quant type and `IsSingleInstance` in one task; the
   seed constants and `QuantTypes` in another. They touch different files.
2. **Application and Infrastructure** (wave 2, in parallel): the delete guards need the id
   constants; the create refusal and the types query need `IsSingleInstance`; the seeds and
   the migration need both. The three touch disjoint files.

No task changes the shape of a published SDK contract; task 4 changes what
`GetApplicationTypesQuery` returns and its XML summary in Access.Sdk. Task 5 is the only
migration (`AddQuantApplication`, Access). Nothing must be deployed in a particular order,
and no cache flush is needed. The architecture docs listed under *Architecture docs at
merge* are updated at close-out.

## Tasks

- [x] 1. `ApplicationType.Quant` in the catalog and `ApplicationType.IsSingleInstance` (true for Quant, false for Platform); tests `ApplicationTypeTests.Quant_IsInTheHardcodedCatalog`, `FromId_WithQuantId_ReturnsQuant`, `IsSingleInstance_ForQuant_IsTrue`, `IsSingleInstance_ForPlatform_IsFalse` - Depends on: none
- [x] 2. Seed constants `Organization.QuantPlatformId`/`QuantPlatformName`, `Application.QuantApplicationId`, `Role.QuantAdminId`/`QuantAdminName`, and the empty `EntityTypeAccess.QuantTypes`; test `EntityTypeAccessTests.QuantTypes_EveryEntry_IsInTheCatalog` - Depends on: none
- [x] 3. Built-in delete guards in `Organizations/Delete.cs`, `Applications/Delete.cs` and `Roles/Delete.cs`, checked first after loading; tests `Organizations/DeleteTests.Handle_WhenOrganizationIsQuantPlatform_ThrowsAndRemovesNothing`, `Applications/DeleteTests.Handle_WhenApplicationIsQuant_ThrowsAndRemovesNothing`, `Roles/DeleteTests.Handle_WhenRoleIsQuantAdmin_ThrowsAndRemovesNothing` - Depends on: 2
- [x] 4. `Applications/Create.cs` refuses a single-instance type and `Applications/GetTypes.cs` leaves single-instance types out, with the XML summaries of `GetTypes` and `GetApplicationTypesQuery` (Access.Sdk) updated; tests `Applications/CreateTests.Handle_WithASingleInstanceType_ThrowsAndStagesNothing`, `Applications/GetTypesTests.Handle_LeavesOutSingleInstanceTypes`. **Changes the behaviour of an SDK query (not its shape).** - Depends on: 1
- [x] 5. `HasData` seeds for Quant Platform, its closure rows, the Quant application, Quant Admin and its `QuantTypes` grants, plus the generated migration `AddQuantApplication` and model snapshot (Up and Down checked by script and rollback against a database); tests `SeededQuantPlatformTests.Seed_QuantPlatform_IsNamedQuantPlatformAtLevelTwo`, `Seed_QuantPlatformClosure_HoldsItselfAtDepthZeroAndTheRootAtDepthOne`, `Seed_QuantPlatformClosure_MatchesWhatCreateChildOfRootBuilds`, `SeededQuantApplicationTests.Seed_QuantApplication_IsQuantOfTypeQuantInQuantPlatformWithEmptySettings`, `SeededQuantAdminTests.Seed_QuantAdmin_IsNamedQuantAdminInQuantPlatform`, `Seed_QuantAdmin_HoldsWriteOnExactlyTheQuantTypes`. **Migration.** - Depends on: 1, 2

## Open questions

All answered.

1. **What are "all Quant permissions" in stage 1?** `Write` on every entity type Quant owns;
   none exists yet, so Quant Admin is seeded empty and each later Quant entity type is
   granted to it in the migration that adds it. Quant Admin does not get the platform's
   administrative types. *Default proposed by product-owner* (DEC-11): the owner's words name
   rights for the Quant application, and the administrative types would count only on a
   Quant membership, which stage 1 has no use for.
2. **How is the Quant Admin grant set defined so Platform Admin keeps a copy?**
   `EntityTypeAccess.QuantTypes`, a subset of `All`, seeding Quant Admin; Platform Admin keeps
   seeding from `All`. *Default proposed by tech-lead*: no Lumini precedent for a named
   subset, a reversible code constant; no application-to-entity-type mapping, because grants
   carry no application dimension.
3. **Does the seeded administrator get a Quant membership?** No; decided with stage-2
   accounts (D09). *Decided by product-owner*: entering an application is being a member, and
   stage 1 has no Quant sign-in.
4. **Names.** Organization "Quant Platform", application type and application "Quant", role
   "Quant Admin". *Decided by product-owner*: the owner's words, in the Platform naming
   pattern. A rebrand (O-03) is a rename of the records, never a change of the seed constants
   (*decided by tech-lead* in review: a changed seeded name would overwrite a rename).
5. **Seeding mechanism, ids, constants, migration, cache.** As in *Domain*. *Decided by
   tech-lead* on the precedent of the existing seeds and `AddEmailTemplateEntityType`.
6. **Are the seeded records protected?** From delete, yes; rename and grant edits stay
   allowed. *Decided by product-owner* (DEC-12), following the root organization. Mechanism:
   the fixed id checked in the delete handler after loading - *decided by tech-lead* in review,
   replacing `Is...` members on the aggregates, which no test could exercise because no
   aggregate can be built with a chosen id.
7. **Is Delete hidden for them in Platform.Web?** No. *Decided by product-owner* on
   reconsideration: the `CLAUDE.md` hiding rule is about the caller's grants, and the root
   keeps its Delete button. Only Quant Platform has a Delete button at all; applications and
   roles have none in Platform.Web (DEC-12 corrected in review).
8. **May more Quant applications be created?** No. *Default proposed by product-owner*
   (DEC-13): the brief names one application and a second would have no frontend. The
   mechanism - `ApplicationType.IsSingleInstance`, refused in `Create` with a message naming
   the type, left out by `GetTypes` - decided by the spec author from the code:
   `GetApplicationTypesQuery`'s only consumer is the create form, and an application's type
   cannot change.
9. **May administrators add Quant memberships?** Yes, unguarded, like any application's.
   *Decided by product-owner* (DEC-14) in review: the membership is inert in stage 1 (no
   Quant sign-in, Quant Admin empty) and a Quant-only refusal would be special-case code
   guarding a harmless state.
10. **What does Down do once the Quant records were used?** As in *Domain*: refused while
    anything restricts it, otherwise deletes the seeds and cascades their grants and
    remembered active organizations. *Default proposed by tech-lead* in review, on the
    `AddEmailTemplateEntityType` precedent; Down is a development rollback.
