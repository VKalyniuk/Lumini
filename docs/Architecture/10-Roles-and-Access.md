# Roles and Access

How the Access service models **roles** and the **access** they grant. This is the
first building block of the platform's permission-based authorization: roles are
administrative containers that group
access grants for later assignment. This document is the home for **Role business
rules**.

The authorization principle in `CLAUDE.md` states the effective permission unit as the
tuple (`Application`, `EntityTypeAccess`, `EntitySubTypeAccess?`, `AccessType`). What is
built today is the **subset** (`EntityTypeAccess`, `AccessType`): a grant carries neither
an application nor an entity sub-type. `CLAUDE.md` is the rule and the code has not
reached it yet. Enforcement runs on the built subset; see
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

The caller token already carries the application the request came from (`app`), minted by the
BFF from its own configuration. The service reads it to decide which membership counts and
that entering needs one, and grants are already scoped per application through it: a role is
assigned on a user's membership in one application and counts only there. What is missing is
a role that itself belongs to an application — so implementing this dimension is a change to
the role model and to enforcement rather than to the token, the BFF and the validation all at
once. Memberships are described in
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

## Concepts

| Concept | Type | Where |
|---|---|---|
| `Role` | Aggregate root | `Access.Domain/Roles/Role.cs` |
| `RoleAccess` | Owned child entity (a single grant) | `Access.Domain/Roles/RoleAccess.cs` |
| `EntityTypeAccess` | Hardcoded catalog (value object, integer id) | `Access.Domain/Roles/EntityTypeAccess.cs` |
| `AccessType` | Enum (`Read`, `Write`) | `BuildingBlocks.Domain/Authorization/AccessType.cs` |

A **role** belongs to exactly one organization and holds a set of **access grants**.
Each grant pairs one **entity type** with one **access level**.

### Entity-type-access catalog

`EntityTypeAccess` is a **hardcoded catalog**, not a database table — the fixed set of
protected resource types the platform knows about. Each entry has a **stable integer
id** and a name. Grants persist the id; the name is resolved from the catalog on read.

| Id | Name |
|---|---|
| 1 | Organization |
| 2 | User |
| 3 | Application |
| 4 | Role |
| 5 | Subscription |
| 6 | EmailTemplate |
| 7 | Search |
| 8 | Lead |

New entity types will be added over time: assign the next free id, add the entry to
`EntityTypeAccess.All`. Existing data and grants are unaffected. Ids are permanent — a
retired type keeps its id reserved rather than reusing it.

There is **one catalog for the whole platform**, because one role grants over every
service's entity types. `Subscription` is the first entry another service owns: subscriptions
live in Customer, and the catalog entry, like every grant over them, lives here.
`Lead` is the fourth: the leads live in LeadGenSearch beside the searches (spec LG-008), belong to one organization and are reached the same way, and the grant is independent of `Search`. `Search` is the third: the searches live in LeadGenSearch (spec LG-005), belong to one organization and are reached at the active organization by the ordinary rule. `EmailTemplate` is the second: the templates live in Notifications (spec 026). An override
belongs to one organization, so a grant over it reaches like any other: at the active
organization, by the ordinary reach rule (spec 027); see *Email templates* in
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md). Its contract mirror is the `EntityType` enum in
`BuildingBlocks.Sdk/Authorization/`, which every service's requests name. Adding another
service's entity type adds it to both, and `EntityTypeMirrorTests` pins the two together by
id and name. `EntityTypeAccess` stays the authority.

**`EntityTypeAccess.QuantTypes`** names the entries Quant owns, which the seeded Quant Admin
role holds at `Write` (spec Q-001). Every entry is also in `All`
(`QuantTypes_EveryEntry_IsInTheCatalog`). It is empty until Quant adds its first entity type;
that type then goes into `All` and `QuantTypes` alike, and one migration grants it to Quant
Admin and Platform Admin. **`EntityTypeAccess.LeadGenTypes`** is the same for LeadGen and
LeadGen Admin (spec LG-001; `LeadGenTypes_EveryEntry_IsInTheCatalog`); it holds `Search` and `Lead`.

### Access levels

`AccessType` is a **ladder**, not a set of independent flags:

- `Read` — may read entities of the granted type.
- `Write` — may read **and** modify. **Write implies Read.**

Because the levels form a ladder, a role holds **at most one grant per entity type**.

## Role business rules

1. **A role is created within an organization.** `Role.Create(organizationId, name)`
   requires the owning organization id; a role cannot exist without one. The
   application layer verifies the organization exists before the role is created.
2. **Name is required and bounded.** The name is trimmed and must be non-empty and at
   most `Role.NameMaxLength` (200) characters. Renaming to the same (trimmed) value is a
   no-op.
3. **At most one grant per entity type.** `GrantAccess(entityType, access)` upserts:
   granting an entity type that already has a grant **replaces** its level rather than
   adding a second row. Granting the level it already has is a no-op (no event).
4. **Grants reference the hardcoded catalog only.** A grant can only be made for a known
   `EntityTypeAccess`. The application layer rejects an unknown entity-type id with an
   error and stages nothing.
5. **Revoking is idempotent.** `RevokeAccess(entityType)` removes the grant if present
   and is a no-op otherwise.
6. **Deleting a role removes its grants.** `role_access` rows cascade-delete with their
   role.
7. **Grants are owned by the role.** They are only ever created, changed, or removed
   through the `Role` aggregate — never mutated independently — so the aggregate is the
   single consistency boundary.
8. **Concurrent updates: the last write wins.** A role has no concurrency token, and an
   update reconciles the whole grant set. So a Save from an edit page opened before another
   administrator's change silently restores the grants that change removed, or removes the
   ones it added. This is accepted as a risk (spec 011). The domain events still record every
   change.

### Domain events

Raised by the aggregate and dispatched in the command's unit of work (see
`09-Persistence-and-CQRS.md`):

- `RoleCreatedDomainEvent`
- `RoleRenamedDomainEvent`
- `RoleAccessGrantedDomainEvent` (raised on both a new grant and a level change)
- `RoleAccessRevokedDomainEvent`
- `RoleDeletedDomainEvent`

## Assignment

A role is **assigned on a membership**: `user_roles` holds (`user_id`, `application_id`,
`role_id`), owned by the `User` aggregate (`Access.Domain/Users/UserRole.cs`), with a
cascading foreign key to the membership it sits on, and mutated only through `AssignRole`,
`RemoveRole`, `MoveMembership` and `RemoveMembership`. The contracts are on the user's
membership: `/api/users/{userId}/memberships/{applicationId}/roles` to list, assign and
remove, and `/assignable-roles` beside it.

1. **A role counts only in its membership's application, only while the caller stands at its
   organization or below it, and then applies from the membership's organization down.**
   Standing in organization A, a role defined at A or any ancestor of A, up to the Platform root,
   counts; one defined below A, or in another branch, counts for nothing. Where a counted role
   applies does not follow where the caller stands: a member at P standing in P's child C, with a
   role defined at P, acts over P, C, C's siblings and everything below them. A role defined at
   C, once counted there, reaches as far - the whole of P's subtree (spec 018).
2. **A role goes on a membership only from that membership's line.** When A assigns a role on
   B's membership, the role's organization must be B's membership organization, one of its
   descendants, or one of its ancestors - but not above A's own membership organization.
   `AssignRole` takes the `Role`, its ancestry and the membership's ancestry, and refuses a
   role off the line with a 409. The gate, `Role` `Write` over the role, is what keeps it
   from above A. B's membership must lie within A's reach, or the handler answers 404.
3. **Which roles can be assigned** is answered by `GetAssignableRolesQuery`: exactly the set
   `AssignRole` accepts by organization, minus the roles the membership already holds, ordered
   by the role's organization's level, then name, then id. It compares no permissions.
4. **Assignment is not guarded by `GrantGuard`.** A may assign a role that grants more than A
   holds - decided on 2026-09-29, and recorded as a ⚠️ in
   [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).
   `GrantGuard` guards the content of roles, when they are created or updated.
5. **A Move keeps the roles on its new line.** Roles whose organization is an ancestor of the
   target, the target or a descendant of it stay; the others are removed, each raising
   `RoleRemovedFromUserDomainEvent` - one rule, `User.RolesKeptOnMove`, used by the handler
   and the aggregate. Keeping a role changes where it applies, so a Move that keeps any needs
   `Role` `Write` over the target; and a Move that is not downwards is refused (403) while it
   would keep a role of an organization outside the caller's reach, because it would widen
   that role past anything the caller could assign. A Move down may keep it: where it applies
   only narrows. A Move that keeps no roles needs only `User` `Write`.
6. **Removing a membership removes its roles**, each raising `RoleRemovedFromUserDomainEvent`.
7. **Assigning a role already held is a no-op**, as is removing one not held. A role on
   another application's membership is a different assignment.
8. **A role somebody holds cannot be deleted.** `user_roles` restricts deletes on the role
   side, and `DeleteRoleCommand` checks first so the caller gets a 409 naming the problem
   rather than a concurrency conflict naming the wrong one. **A built-in role** - Quant Admin and LeadGen Admin -
   **cannot be deleted at all**: `Roles/Delete.cs` recognises it by its fixed id after loading
   and answers 409 `"<Name> is built in and cannot be deleted."` before any other check. It can
   be renamed and its grants edited like any role's (spec Q-001).
9. **What a role permits is never copied into the assignment.** Changing a role's grants
   takes effect for every membership holding it at once.
10. **`GetUserRolesQuery` shows every role on the membership**, including roles of
    organizations above the caller's reach; see *Refusals that say something* in
    [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

What a user's roles add up to, and how far that reach extends through the organization
tree, is in [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

In Platform.Web, roles are assigned and removed from the user's detail page, in its
Memberships section (spec 029; see *The Memberships section* in
[05-BFF-Topology.md](05-BFF-Topology.md)). Two decisions were made with the user on 2026-10-13:

- **A role from above the caller's reach is shown, linked and offered for removal** like any
  other, because `GetUserRolesQuery` returns it (rule 10) and the page does not know the
  caller's reach. Its link lands on RoleDetail's "does not exist, or is not yours to see", and
  its removal on the dialog's 403 text.
- **Move offers the caller's whole reach** as the target, not only the organizations under the
  application's own. A target outside the application answers 409 with the server's reason.
  The dialog says that roles off the new line are removed and that keeping roles needs
  `Role` `Write` (rule 5). It does not list which roles go: that needs a query of its own.

## Seeded data: the Platform Admin role

The Platform (root) organization is seeded with a **Platform Admin** role that holds
**Write** access to **every** entity type in the catalog. Seeding is done with EF Core
`HasData` in the write-side configurations (`RoleConfiguration`,
`RoleAccessConfiguration`) and applied by the `AddRoles` migration. The grants are built from
`EntityTypeAccess.All`, so a new catalog entry brings its grant with the migration that adds
it - `AddSubscriptionEntityType` for Subscription, `AddEmailTemplateEntityType` for
EmailTemplate (spec 026), `AddSearchEntityType` for Search (spec LG-005; it inserts the `Write` grant of Platform Admin and LeadGen Admin), `AddLeadEntityType` for Lead (spec LG-008). A deployment that changes seeded grants
restarts the cache (`kubectl -n lumini-dev rollout restart deployment/cache`), or the administrator's cached context lacks the
new grant for up to the hour's backstop.

| | Value |
|---|---|
| Role id | `b1000000-0000-0000-0000-000000000001` |
| Name | `Platform Admin` |
| Organization | Platform root (`00000000-0000-0000-0000-000000000001`) |
| Grants | Organization, User, Application, Role, Subscription, EmailTemplate, Search, Lead — all `Write` |

The role is held by a seeded administrator, on their Platform membership at the root; see
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

## Seeded data: the Quant application

Quant is the second product (spec Q-001; its decisions DEC-11..DEC-14 are in
`docs/Quant/spec/07-decisions.md`). Its records are seeded the same way, by `HasData`, and
applied by the `AddQuantApplication` migration:

| Record | Id | Seeded in |
|---|---|---|
| Application type `Quant` | `a1000000-0000-0000-0000-000000000002` | `ApplicationType` (catalog, no row) |
| Organization `Quant Platform`, level 2, child of the root | `00000000-0000-0000-0000-000000000002` | `OrganizationConfiguration`, `OrganizationClosureConfiguration` |
| Application `Quant`, type Quant, settings `Application.QuantDefaultSettings` = `{"languages":["en","es","uk"]}` (migration `SeedQuantLanguages`, spec Q-058) | `a2000000-0000-0000-0000-000000000002` | `ApplicationConfiguration` |
| Role `Quant Admin`, in Quant Platform | `b1000000-0000-0000-0000-000000000002` | `RoleConfiguration`; grants from `QuantTypes` in `RoleAccessConfiguration` (none yet) |

- **Built in.** Quant Platform, the Quant application and Quant Admin cannot be deleted: each
  delete handler recognises its record by fixed id after loading and answers 409
  `"<Name> is built in and cannot be deleted."` before any other check. They can be renamed. A
  rebrand renames the records and leaves the seed constants alone, because a migration
  changing a seeded name would overwrite an administrator's rename. The Platform application
  and Platform Admin are not built in this sense; they are protected only while held or
  joined.
- **Single instance.** `ApplicationType.IsSingleInstance` is true for Quant: creating another
  Quant application answers 409 `"<Type> is a built-in application; another one cannot be
  created."`, and `GetApplicationTypesQuery` returns only the types an application can be
  created with, so the create form never offers Quant. An application's type never changes
  after create.
- **No Quant membership is seeded.** The seeded administrator administers the Quant records
  from Platform.Web through the root Platform membership. Administrators may add Quant
  memberships at Quant Platform or below; in stage 1 they grant nothing, because Quant has no
  sign-in and Quant Admin no grants.
- **Down** of `AddQuantApplication` is a development rollback: refused while anything restricts
  it (a child organization, another application or role in Quant Platform, a membership, an
  assignment of Quant Admin), otherwise it deletes the seeds and, by cascade, Quant Admin's
  grants and remembered active organizations pointing at them.
- No cache flush was needed: Platform Admin's grants did not change.

## Seeded data: the LeadGen application

LeadGen is the third product (spec LG-001; its open product items are `LG-DEC-01..06` in
`docs/LeadGen/01_MVP_Scope.md`, resolved ones in `docs/LeadGen/06_Decisions.md`). Its records
are seeded exactly as Quant's are, by `HasData`, and applied by the `AddLeadGenApplication`
migration; every rule of *Seeded data: the Quant application* holds for them (built in,
single instance, no membership seeded, the same `Down`), with these records:

| Record | Id | Seeded in |
|---|---|---|
| Application type `LeadGen` | `a1000000-0000-0000-0000-000000000003` | `ApplicationType` (catalog, no row) |
| Organization `LeadGen Platform`, level 2, child of the root | `00000000-0000-0000-0000-000000000003` | `OrganizationConfiguration`, `OrganizationClosureConfiguration` |
| Application `LeadGen`, type LeadGen, empty settings | `a2000000-0000-0000-0000-000000000003` | `ApplicationConfiguration` |
| Role `LeadGen Admin`, in LeadGen Platform | `b1000000-0000-0000-0000-000000000003` | `RoleConfiguration`; grants from `LeadGenTypes` (`Search`, `Lead`, `Write`) in `RoleAccessConfiguration` |

Migration `AddLeadEntityType` (spec LG-008) grants `Lead` Write to Platform Admin and LeadGen Admin only; custom roles gain nothing, and its `Down` removes just those grants.

LeadGen's BFF (spec LG-006) adds no grant, role or entity type and checks no grant: the client opens on the Searches when the effective grants where the session stands include `Search` Read (Write includes it), otherwise on the Leads with `Lead` Read or Write, otherwise on the no-access screen (`ProductGrants`), and LeadGenSearch decides every request; the existing `LeadGen Admin` role is the pilot's path in. See [05-BFF-Topology.md](05-BFF-Topology.md), *LeadGen frontend*.

"LeadGen" is a working name: a rename changes the records, never the constants.

## Persistence

Two tables in the `access` schema (write side owns the migration):

- `roles` — `id`, `organization_id` (restricted FK to `organizations` so a role is
  never orphaned), `name`.
- `role_access` — composite primary key (`role_id`, `entity_type_access_id`),
  `access_type` (integer). `role_id` is a cascade FK to `roles`.

Reads follow the CQRS read/write split: query handlers project `RoleReadModel` /
`RoleAccessReadModel` through `IReadDb` and resolve entity-type names from the catalog
in memory.

## API and SDK surface

`roles` resource (`Access.Sdk/IRoleApi.cs`), mediated endpoints in
`Access.Api/Endpoints/Roles.cs`:

| Method | Route | Contract |
|---|---|---|
| GET | `/api/roles/entity-type-accesses` | `GetEntityTypeAccessesQuery` → catalog |
| GET | `/api/roles` | `GetRolesQuery` (the active organization's roles) |
| GET | `/api/roles/{id}` | `GetRoleByIdQuery` |
| POST | `/api/roles` | `CreateRoleCommand` |
| PUT | `/api/roles/{id}` | `UpdateRoleCommand` (rename + reconcile grants) |
| DELETE | `/api/roles/{id}` | `DeleteRoleCommand` |

`UpdateRoleCommand` **reconciles** grants to exactly the supplied set: entity types in
the request are granted or updated; grants absent from the request are revoked.

`CreateRoleCommand.OrganizationId` is optional: a role created with none lands in the
caller's active organization.

In Platform.Web, roles follow the entity page rule (see
[05-BFF-Topology.md](05-BFF-Topology.md), *Entity pages*):
- `Pages/Roles.razor` lists the active organization's roles with their grants;
- `Pages/RoleDetail.razor` shows one role with a level per catalog entity type, and
  creates and edits it with a None / Read / Write selector per type. A type set back to
  None is left out of the update, so the reconcile revokes it.

"Edit" is shown to every caller with `Role` / `Write`, but `GrantGuard` refuses a save
whose grants exceed what the caller holds. That includes a rename alone, since the update
carries the whole grant set. The page then shows the refusal and stays in edit mode. This
consequence is accepted.
