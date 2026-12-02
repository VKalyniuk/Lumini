# 009 - An administrator creates and edits a user

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer, Platform.Bff, Platform.Web
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/08-Testing-Strategy.md

## Problem

An administrator cannot create or edit a user in a way that produces somebody who can sign in.

- **A user has one `Name`, not a first and a last name.** `User.Name`
  (`Customer.Domain/Users/User.cs`) is a single required string of at most
  `User.NameMaxLength` (200), mapped to `users.name` by `UserConfiguration` and read back as
  `UserReadModel.Name`, `UserDto.Name` and `CurrentUserDto.Name`. `UserRegisteredDomainEvent`
  carries it, and `LogUserRegistered` logs it.
- **Creating a user and giving them a password are two separate calls with no link between
  them.** `CreateUserCommand` (`Customer.Sdk/Users/Commands/`, handled by `Users/Create`)
  registers a user with an `Issuer`/`Subject` pair supplied by the caller and no credential.
  A first password arrives only through a second call, `SetInitialPasswordCommand`, made by the
  BFF route `POST /auth/users/{userId}/password`. If the second call fails, the first has
  already committed a user nobody can sign in as. A caller creating a local user must also
  make up a subject, although for a local identity the subject is by definition the user's own
  id (`User.EnsureLocalIdentity`), and that id does not exist until `User.Register` returns.
- **A password cannot go into `CreateUserCommand`.** It is served under `/api/users`, and the
  BFF forwards that resource (`customer-users` in `Platform.Bff/appsettings.json`). The rule
  in 11-Authentication-and-Authorization.md is that no route carrying a password is proxied.
- **Nothing edits a user.** `IUserApi` has no update.
- **A create does not default to the active organization.** `CreateUserCommand.OrganizationId`
  is a required `Guid`, and `IOrganizationScopedRequest.TargetOrganizationId` is a `Guid`, so
  the gate has no way to be told "the active one". `CLAUDE.md` requires creates to default to
  it.
- **The Users page is read-only.** `Platform.Web/Pages/Users.razor` lists name and id. It has
  no form to create, edit or set a password.

What already works and is **not** a gap: a password set by somebody other than its owner is
`MustChangePassword` (`LocalCredential.Issue`, `LocalCredential.SetPassword`). Sign-in reports
it (`VerifiedCallerDto.MustChangePassword`), the BFF's `MustChangePasswordGate` blocks
everything except changing the password, reading `/auth/session` and signing out, and the
client routes to `/change-password` (`AuthGate.razor`). `ChangePassword` is the only thing
that clears the flag. `POST /auth/users/{userId}/password` already ends every session of that
user.

## Outcome

- On the Users page, an administrator with `User` / `Write` opens a form, enters a first name,
  optionally a last name, an email address and a starting password, and submits it. The form
  has no organization field. A user now exists as a member of the administrator's application
  at the administrator's active organization, with a local identity
  `(lumini:local, own id)` and a local credential that has `MustChangePassword = true`. The
  user, the identity, the membership and the credential are created in one unit of work:
  either all of them commit or none do. Because the Users list page shows the active
  organization's members, the new user appears in the list the administrator is looking at.
- That user signs in with that email and password. They land on `/change-password`, can reach
  nothing else under `/api` or `/auth` until they change the password, and after changing it
  work normally.
- The administrator edits the user's first name and last name from the same page. The user's
  email, sessions, password, identities, memberships and roles are untouched.
- The administrator sets a new password for the user from the same page. Every session the
  user holds ends. At their next sign-in they are forced to change it, exactly as after their
  first sign-in. This is the existing `POST /auth/users/{userId}/password` path; this spec only
  gives it a form.
- A request that names no organization creates the user in the caller's active organization.
  A request that names one is gated on that organization as today. The contract keeps the
  optional organization because `CLAUDE.md` lets a create name another one; the Platform form
  never sends it (*Open question 9*).
- Everywhere a user's name is returned (`UserDto`, `CurrentUserDto`) there are `FirstName` and
  `LastName`, and no `Name`.

## Out of scope

- **An administrator changing somebody else's email.** Decided (*Open question 1*): the
  address stays the owner's to change, through `ChangeEmailCommand` and its password gate, as
  its remarks already say.
- **Cleaning up a user created with a wrong address.** Accepted with its name said out loud
  (*Open question 7*): if the administrator mistypes the email, nobody can sign in as that user
  and nobody can fix it - the administrator cannot change the address, the owner never learns
  it, and a user cannot be deleted. The administrator creates the user again with the right
  address, and the wrong one stays, holding its address, until deleting a user exists (the
  *Switching a user off* item in 11).
- **Mail of any kind.** The starting password reaches the person however the administrator
  hands it over. Nothing verifies the address (see *What is not here* in 11).
- **The administrator choosing whether a password must be changed.** A password somebody else
  chose is always `MustChangePassword`. This spec does not add an option to turn that off.
- **Generating a password.** The administrator types it. The existing `PasswordPolicy` applies.
- **Blocking or deleting a user.** Still the separate *Switching a user off* item in 11.
- **Administering memberships and role assignments from the page.** Still *A page that
  administers memberships* in 11. A created user has no roles, as today
  (`CreateUser_Always_AssignsNoRoles`).
- **Defaulting creates to the active organization for Organizations, Applications and Roles.**
  `IOrganizationScopedRequest` changes shape here (see *Contracts*), but those three commands
  keep sending an explicit organization. Each one is reworked by its own spec, as 11 already
  says.
- **Users who sign in through an external provider.** `CreateUserCommand` stays, with the name
  split, for a caller that supplies an issuer and a subject. Nothing in the platform calls it,
  and this spec adds no UI for it.
- **Tests for the other `/auth` routes.** Only the new route's decision is extracted and
  tested (see *Platform.Bff*). Extracting sign-in, sign-out, the password changes and the
  organization switch the same way is a refactor of unrelated routes and is left for its own
  change or the integration tier.
- **Sorting, searching and paging on the Users page.** It lists what `GetUsersQuery` returns,
  as today.

## Contracts

### Customer.Sdk - changed

`UserDto` (breaking):

```csharp
public record UserDto(Guid Id, string FirstName, string? LastName, string Email);
```

`CurrentUserDto` (breaking): `string Name` is replaced by `string FirstName, string? LastName`
in the same position. Every other parameter is unchanged.

No composed display name is added to either DTO (*Open question 4*, decided): the only client
composes it, the rule is one line (`LastName is null ? FirstName : $"{FirstName} {LastName}"`),
and a server-side one would fix a name order for every future client.

`CreateUserCommand` (breaking):

- `Name` is replaced by `string FirstName` and `string? LastName`.
- `OrganizationId` becomes `Guid?`. `null` means the caller's active organization.

`IOrganizationScopedRequest` (breaking at compile time for every implementer):

```csharp
/// <summary>The organization the new thing belongs to; null means the caller's active one.</summary>
Guid? TargetOrganizationId { get; }
```

All four existing implementations are explicit and typed `Guid`, so each one changes its
declared type to `Guid?` - an explicit `Guid` member does not implement a `Guid?` one. The
values they return are unchanged:

- `CreateApplicationCommand.cs:23` and `CreateRoleCommand.cs:20` return `OrganizationId`.
- `CreateOrganizationCommand.cs:18` returns `ParentId`.
- `CreateUserCommand.cs:33` returns its now-nullable `OrganizationId`.

Only `CreateUserCommand` and `RegisterLocalUserCommand` can return `null`; the other three keep
a required `Guid` property and never do.

### Customer.Sdk - new

`Credentials/Commands/RegisterLocalUserCommand.cs`, on the `credentials` resource because it
carries a password:

```csharp
/// Registers a user who signs in with a password somebody else chose, and must replace it.
[RequiresPermission(EntityType.User, AccessType.Write)]
public class RegisterLocalUserCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// null: the caller's active organization.
    public Guid? OrganizationId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
```

`ICreateCommand` returns the new user's id (`Guid`), as `CreateUserCommand` does.

- `ICredentialApi.RegisterLocalUserAsync([Body] RegisterLocalUserCommand, CancellationToken)`
  returns `Task<Result<Guid>>`.
- `CredentialEndpoints.RegisterLocalUser = "/users"`, so the route is
  `POST /api/credentials/users`. It is mapped in `Customer.Api/Endpoints/Credentials.cs` with
  `MediatePost`. The resource stays out of the BFF's route table.

`Users/Commands/UpdateUserCommand.cs`:

```csharp
/// Changes a user's first and last name. The address they sign in with is the owner's to change.
[RequiresPermission(EntityType.User, AccessType.Write)]
public class UpdateUserCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
```

- `IUserApi.UpdateAsync(Guid id, [Body] UpdateUserCommand, CancellationToken)` returns
  `Task<Result>`.
- `UserEndpoints.Update = "/{id}"`, so the route is `PUT /api/users/{id}`. It is mapped with
  `MediatePut` and proxied like the rest of `/api/users`, because it carries no password.

### Platform.Bff - new

`POST /auth/users`, mapped in `AuthEndpoints` beside the existing
`POST /auth/users/{userId}/password`:

- Body `RegisterUserRequest(string FirstName, string? LastName, string Email, string Password)`.
  No organization: this route serves the Platform form, which always creates in the active
  organization, and it sends `RegisterLocalUserCommand.OrganizationId = null`. A caller that
  must name another organization uses the SDK directly (*Open question 9*).
- 401 without a session. Otherwise it calls `ICredentialApi.RegisterLocalUserAsync`. On
  success it answers `201` with `{ id }`. On failure it passes the service's own status back,
  or 502 when there is no result at all.
- It touches no session: the new user has none.

The route's decision lives in a class of its own, `Platform.Bff/Auth/RegisterUser.cs`
(`internal static class RegisterUser` with
`Task<IResult> HandleAsync(RegisterUserRequest, ICredentialApi, CurrentSession, CancellationToken)`),
and `AuthEndpoints` maps it. That follows how the BFF already makes a decision testable
(`MustChangePasswordGate`, `SessionPolicy`; see the `Platform.Bff.UnitTests` entry in
08-Testing-Strategy.md), and is why this route gets unit tests where the other `/auth` routes
have none: those are inline minimal-API code that archived spec 006 left to the integration
tier. The status pass-through that `AuthEndpoints.Failure` does privately today moves to an
`internal` helper both use, so the new route does not grow a second copy of it.
`HandleAsync` returns `TypedResults`, so a test reads the status and the body without a
running host.

`POST /auth/users/{userId}/password` is unchanged.

### Platform.Web

`Pages/Users.razor` gains:

- A **create** form: first name, last name (optional), email and starting password. **No
  organization field**: the user is created in the active organization, which the page may
  name as a label from `AuthState.ActiveOrganizationName`. It posts to `auth/users` through the
  `bff` `HttpClient` (which carries `SessionTokenHandler`), the way `AuthState` posts to
  `auth/*`, not through `IUserApi`. On success it reloads the list, where the new user now is.
- An **edit** action per row: first name and last name go through `IUserApi.UpdateAsync`.
  The email is shown and not editable.
- A **set password** action per row: it posts to `auth/users/{id}/password`. It is a separate
  action rather than a field of the edit form, because it goes to a different route with a
  different effect (sessions end), and the two calls cannot share one unit of work.
- The list shows the name (first name, then last name when there is one) and the email.

No unit tests: the page is Razor markup over two calls, and a component render needs bUnit,
which is not in the toolchain (08-Testing-Strategy.md).

## Domain

### `User` (`Customer.Domain/Users/User.cs`)

- `Name` is replaced by `string FirstName` and `string? LastName`.
  - `FirstName` is trimmed, required (not empty or whitespace), and at most
    `User.NameMaxLength` characters, by the rule `NormalizeName` already applies to `Name`.
  - `LastName` is optional. `null`, empty and whitespace are all stored as `null`, so there is
    one way to have no last name. Otherwise it is trimmed and at most `User.NameMaxLength`
    characters.
  - The exception names the offending parameter.
- `PlatformAdministratorName` is replaced by `PlatformAdministratorFirstName = "Platform"` and
  `PlatformAdministratorLastName = "Administrator"`.
- `Register(...)` takes `string firstName, string? lastName` in place of `name`. Everything
  else is unchanged.
- New `RegisterLocal(Application application, OrganizationId organizationId,
  IReadOnlyCollection<OrganizationId> organizationAncestry, string firstName, string? lastName,
  string email, DateTimeOffset joinedAt)`. It is `Register` with the identity fixed to
  `(UserIdentity.LocalIssuer, own id)`. The caller cannot supply a subject, and the one it
  gets is what `EnsureLocalIdentity` would have produced. It raises the same events as
  `Register`.
- New `Rename(string firstName, string? lastName)`. It raises `UserRenamedDomainEvent` only
  when either value changes after normalization. Otherwise it is a no-op. On invalid input it
  throws and keeps the old names.
- `ChangeEmail` is unchanged, and still called only by the owner's `ChangeEmail` handler.

### Events

- `UserRegisteredDomainEvent(UserId UserId, string FirstName, string? LastName)` replaces the
  `Name` parameter. `LogUserRegistered` logs both names.
- New `UserRenamedDomainEvent(UserId UserId, string FirstName, string? LastName)`.

### `LocalCredential`

Unchanged. `Issue` already produces `MustChangePassword = true` and raises
`PasswordChangedDomainEvent(ChangedByTheOwner: false)`.

### Application handlers

- **`Credentials/RegisterLocalUser`** (new). It resolves the organization: the request's, or
  `ICallerScope.ActiveOrganizationAsync` when the request names none. It then does what
  `Users/Create` does: the caller's application, `RegisterLocal`, the normalized-email clash
  check. It applies `PasswordPolicy.EnsureAcceptable` to the password before anything is
  staged, and stages `LocalCredential.Issue(user.Id, hasher.Hash(password))` next to the user.
  The command pipeline commits both in one unit of work, as it already does for
  `SetInitialPassword`, which stages a `User` change and a `LocalCredential` together.
- **`Users/Create`**. It takes the split name, and resolves a `null` organization to the
  active one the same way.
- **`Users/Update`** (new). The gate admits the caller through any one of the user's
  memberships (`RequestAuthorizer.MembershipAncestriesOf`). A name is a property of the whole
  account, shown in every application the user is a member of. So, like `SetInitialPassword`,
  the handler requires **every** membership the user holds to lie within the caller's reach,
  and answers not-found otherwise. Then it calls `Rename`.
- **`Users/Get`**, **`Users/GetCurrent`**: project `FirstName` and `LastName`. `Users/Get`
  orders by `FirstName`, then `LastName`, then `Id`. The first name leads because it is the
  one that is always there, so the order needs no rule for a missing last name; `Id` keeps
  equal names paging stably.

### Authorization

`RequestAuthorizer`: an `IOrganizationScopedRequest` whose `TargetOrganizationId` is `null` is
gated on the ancestry of `ICallerScope.ActiveOrganizationAsync`. The gate has already refused
a caller with no active organization before this point. The handler resolves `null` from the
same per-request `ICallerScope`, so the gate and the handler cannot disagree about which
organization "the active one" is.

### Persistence

One migration in `Customer.Infrastructure`:

- `users.name` is replaced by `users.first_name varchar(200) not null` and
  `users.last_name varchar(200) null`.
- Existing rows are split in SQL, not dropped (*Open question 2*, decided): the last word
  becomes `last_name`, and everything before it `first_name`. A value with no space goes whole
  into `first_name`, and `last_name` stays `null`.
- The seeded administrator's `HasData` becomes `FirstName = "Platform", LastName = "Administrator"`.
- `UserReadModel` and `UserReadModelConfiguration` follow.
- **Reversible**: `Down` restores `name` as `first_name`, followed by a space and `last_name`
  when there is one. A name stored trimmed and single-spaced makes the round trip unchanged.

No change to `local_credentials` or `bff.sessions`.

### Concurrency

Both behaviours below are what the code already does for the same shapes, and are accepted:

- **Two renames of one user at once: the last write wins.** `Rename` changes columns of the
  `users` row itself and does not move `Version`, which guards memberships, roles and the last
  active organization (see 09). A rename racing a membership change does not conflict either:
  each writes its own columns.
- **Two registrations with one address at once: the second answers 500.** Both pass the
  clash check, and the unique index on `users.email` refuses the second at commit. A duplicate
  key is deliberately not translated (09, *Optimistic concurrency*), exactly as for
  `Users/Create` and `ChangeEmail` today. Nothing is half-created: the user and the credential
  are one unit of work.

## Acceptance

```
Kmg.Lumini.Customer.Domain.UnitTests
- Register_WithFirstAndLastName_TrimsAndStoresBoth
- Register_WithNoLastName_StoresNull
- Register_WithAWhitespaceLastName_StoresNull
- Register_WithEmptyFirstName_Throws
- Register_WithFirstNameOverTheMaximum_Throws
- Register_WithLastNameOverTheMaximum_Throws
- Register_Always_RaisesUserRegisteredWithBothNames
- RegisterLocal_Always_HoldsExactlyTheLocalIdentityWithItsOwnId
- RegisterLocal_Always_MakesTheUserAMemberOfTheOrganization
- RegisterLocal_Always_RaisesTheSameEventsAsRegister
- Rename_WithNewNames_StoresThemAndRaisesUserRenamed
- Rename_WithNoLastName_ClearsIt
- Rename_WithTheSameNamesAfterTrimming_RaisesNothing
- Rename_WithAnEmptyFirstName_ThrowsAndKeepsTheOldNames
- Rename_WithLastNameOverTheMaximum_ThrowsAndKeepsTheOldNames

Kmg.Lumini.Customer.Application.UnitTests
- RegisterLocalUser_Always_StagesTheUserAndACredentialThatMustBeChanged
- RegisterLocalUser_Always_ReturnsTheNewUsersId
- RegisterLocalUser_Always_AssignsNoRoles
- RegisterLocalUser_WithNoOrganization_MakesTheUserAMemberAtTheActiveOrganization
- RegisterLocalUser_WithAnOrganization_MakesTheUserAMemberThere
- RegisterLocalUser_WithAnUnacceptablePassword_ThrowsAndStagesNothing
- RegisterLocalUser_WithAnEmailSomebodyElseHolds_ThrowsBusinessRuleAndStagesNothing
- RegisterLocalUser_WhenTheEmailDiffersOnlyInCaseOrWhitespace_StillClashes
- RegisterLocalUser_WhenCallerHasNoApplication_ThrowsForbidden
- RegisterLocalUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule
- RegisterLocalUser_WithUnknownOrganization_ThrowsNotFound
- CreateUser_WithNoOrganization_MakesTheUserAMemberAtTheActiveOrganization
- CreateUser_Always_StoresFirstAndLastName
- UpdateUser_WhenEveryMembershipIsWithinTheCallersReach_Renames
- UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound
- UpdateUser_ForAnUnknownUser_ThrowsNotFound
- UpdateUser_Always_LeavesTheEmailAndTheCredentialUntouched
- GetUsers_Always_ReturnsFirstAndLastNameOrderedByFirstNameThenLastName
- GetCurrentUser_Always_ReturnsFirstAndLastName
- LogUserRegistered_Always_LogsBothNames
- Authorization_WhenACreateNamesNoOrganization_IsGatedOnTheActiveOrganization
- Authorization_WhenACreateNamesNoOrganizationAndTheCallerHoldsOnlyRead_Denies

Kmg.Lumini.Customer.Infrastructure.UnitTests
- SeededAdministrator_HasFirstAndLastName

Kmg.Lumini.BuildingBlocks.Api.UnitTests
- InvokeAsync_WhenACommandReturningAGuidFails_ReadsBackAsAResultOfGuidWithItsStatus

Kmg.Lumini.Platform.Bff.UnitTests
- RegisterUser_WithNoSession_Answers401AndCallsNothing
- RegisterUser_WhenTheServiceAccepts_Answers201WithTheNewId
- RegisterUser_Always_PassesEveryFieldToTheService
- RegisterUser_WhenTheServiceRefuses_PassesItsStatusThrough
- RegisterUser_WhenTheServiceGivesNoResult_Answers502
```

The existing `SetInitialPassword_ByAnAdministrator_MarksThePasswordAsMustChange` and the
`MustChangePasswordGate` tests in `Kmg.Lumini.Platform.Bff.UnitTests` already cover the rule
that an administrator's password edit forces a change. They stay as they are and must stay
green. `EveryContract_DeclaresExactlyOnePermissionDecision` and `EveryContract_IsActuallyChecked`
(`ContractDeclarationTests`) cover the two new contracts without new names.

**Existing tests that change with the name split.** Named here so the plan budgets for them
rather than discovering them at build time:

- `User.Register` takes one more parameter. It is called directly from eight test files:
  `UserTests`, `UserMembershipTests` and `ActiveOrganizationTests` in the Domain project, and
  `MembershipAdministrationFixture`, `RoleAssignmentTests`, `SetInitialPasswordTests`,
  `ChangeEmailTests` and `SetActiveOrganizationTests` in the Application project. Those call
  sites move from `name` to `firstName, lastName` mechanically; no assertion changes.
- Nine Application test files seed `UserReadModel` with `Name = ...` (`CallerScopeTests`,
  `RequestAuthorizerTests`, `ChangeEmailTests`, `VerifyTests`, `CreateTests`,
  `GetCurrentTests`, `GetReachableOrganizationsTests`, `GetTests`, `ReachFixture`). Those
  initializers move to `FirstName`/`LastName` the same way.
- `GetTests.Handle_OrdersByNameAndProjectsToDto` and `GetTests.Handle_CarriesIdAndNameIntoTheDto`
  are replaced by `GetUsers_Always_ReturnsFirstAndLastNameOrderedByFirstNameThenLastName`.
- `Users/CreateTests.Handle_WithInvalidName_ThrowsAndStagesNothing` asserts on the first name.
- `LogUserRegisteredTests.Handle_LogsTheRegisteredUserAtInformation` is replaced by
  `LogUserRegistered_Always_LogsBothNames`.
- `SeededPlatformAdministratorTests` (`user["Name"]`, `User.PlatformAdministratorName`) is
  replaced by `SeededAdministrator_HasFirstAndLastName`.
- `Platform.Web.UnitTests/Auth/AuthStateTests.cs` builds a `CurrentUserDto` positionally
  (`UserWithAccess`), and moves from `Name` to `FirstName, LastName`.

Rules with no unit test, stated so they are not mistaken for covered: that the migration
splits real rows as described, that `credentials` still has no proxy route, and that
`AuthEndpoints` maps `POST /auth/users` to `RegisterUser.HandleAsync`. All three are I/O or
wiring and wait for the integration tier.

## Plan

The name split cannot follow the usual strict layer order. `User.Name` is read by the domain,
the handlers, the read model, the EF mapping, both DTOs and the Users page in the same
build, so removing it breaks all of them at once. Task 2 therefore carries the split
**through every layer it touches** in one commit, the way spec 008 carried its model change.
The migration for it is task 3, straight after, so the window in which the EF model and the
migrations disagree is one commit wide. Everything else is ordered inside out:

1. **The gate learns "no organization means the active one"** (task 1). It comes first
   because both creates rely on it.
2. **The name split** (task 2), then **its migration** (task 3).
3. **`CreateUserCommand` defaults to the active organization** (task 4), on top of tasks 1
   and 2.
4. **Domain behaviour for the two new operations**: `RegisterLocal` (task 5) and `Rename`
   (task 6). Nothing calls either yet.
5. **The two new contracts**, each with its handler and endpoint in one commit, because an
   Application handler cannot compile without its `*.Sdk` command: register a local user
   (task 7), and update a user (task 8).
6. **The BFF route** for registering (task 9), which calls the task 7 SDK method.
7. **The Users page**: create (task 10), then edit and set password (task 11).

**The branch cannot run against a database between task 2 and task 3.** From task 2 the EF
model has `first_name`/`last_name` and the last migration has `name`, so the Customer
service fails at its first query. Unit tests touch no database, so every commit is still
green. This is acceptable only because spec 009 merges as one PR (`CLAUDE.md`: one spec, one
branch, one PR). No task may be merged or deployed on its own.

**Existing tests** that the name split changes (listed under *Acceptance*) are updated in
task 2, not in a separate sweep. **Code comments** that describe a changed member are
corrected in the task that changes it.

**Deployment - order matters.** The Customer service and the Platform BFF (which hosts
Platform.Web) must be released **together**, from this one merge:

- `UserDto` and `CurrentUserDto` change shape (task 2). The WASM client deserializes both
  from the Customer service through the proxy, so an old client against a new service, or the
  reverse, shows no names at all.
- The BFF's `POST /auth/users` (task 9) calls `POST /api/credentials/users` (task 7). A BFF
  released before the service answers 404 on every create.
- The Customer service runs the task 3 migration on startup (`ConfigureInfrastructure`), so
  the migration goes out with the service and needs no separate step.

**Architecture docs at merge**, for `/implement` to fold in at close-out:

- `11-Authentication-and-Authorization.md` - *Local credentials*: a local user is created with
  their first password in one unit of work through `RegisterLocalUserCommand`, and that
  password is `MustChangePassword`; an administrator edits a user's names but never their
  address. *Two rules that live outside the code*: `POST /auth/users` joins the password
  routes the BFF handles itself. *What is not here*: the create-defaults bullet now names the
  Users create as done, and a user created with a mistyped address stays until deleting a user
  exists.
- `05-BFF-Topology.md` - *Sign-in and the session*: `POST /auth/users`, its body and answers.
- `08-Testing-Strategy.md` - the `Platform.Bff.UnitTests` entry gains the `RegisterUser`
  route decision, extracted so it could be tested.
- `09-Persistence-and-CQRS.md` - `users` carries `first_name` and a nullable `last_name`.
- `10-Roles-and-Access.md` - the seeded administrator's name, if the table there shows it.

## Tasks

- [x] 1. **Application + Sdk: a create that names no organization is gated on the active one.**
  `IOrganizationScopedRequest.TargetOrganizationId` becomes `Guid?`. The four explicit
  implementations (`CreateApplicationCommand`, `CreateOrganizationCommand`, `CreateRoleCommand`,
  `CreateUserCommand`) change their declared type only. `RequestAuthorizer` resolves `null`
  through `CallerScope.ActiveOrganizationAsync`. Nothing sends `null` yet.
  **Changes a published SDK contract** (source-level; the wire shape is unchanged).
  Tests: `Authorization_WhenACreateNamesNoOrganization_IsGatedOnTheActiveOrganization`,
  `Authorization_WhenACreateNamesNoOrganizationAndTheCallerHoldsOnlyRead_Denies`.
- [x] 2. **Every layer: a user has a first name and an optional last name instead of one name.**
  - Domain: `User.FirstName`/`LastName`, `Register(firstName, lastName, ...)`,
    `PlatformAdministratorFirstName`/`LastName`, `UserRegisteredDomainEvent(UserId, FirstName, LastName)`.
  - Application: `LogUserRegistered`, `Users/Create`, `Users/Get` (ordered by first name,
    last name, id), `Users/GetCurrent`, `UserReadModel`.
  - Sdk: `CreateUserCommand`, `UserDto`, `CurrentUserDto`.
  - Infrastructure: `UserConfiguration` (including `HasData`), `UserReadModelConfiguration`.
  - Web: `Users.razor` shows the composed name and the email.
  - Existing tests moved mechanically, as listed under *Acceptance*.
  **Changes a published SDK contract** (`UserDto`, `CurrentUserDto`, `CreateUserCommand`).
  **Needs the task 3 migration before it can run against a database.**
  Tests: `Register_WithFirstAndLastName_TrimsAndStoresBoth`, `Register_WithNoLastName_StoresNull`,
  `Register_WithAWhitespaceLastName_StoresNull`, `Register_WithEmptyFirstName_Throws`,
  `Register_WithFirstNameOverTheMaximum_Throws`, `Register_WithLastNameOverTheMaximum_Throws`,
  `Register_Always_RaisesUserRegisteredWithBothNames`, `CreateUser_Always_StoresFirstAndLastName`,
  `GetUsers_Always_ReturnsFirstAndLastNameOrderedByFirstNameThenLastName`,
  `GetCurrentUser_Always_ReturnsFirstAndLastName`, `LogUserRegistered_Always_LogsBothNames`,
  `SeededAdministrator_HasFirstAndLastName`.
- [x] 3. **Infrastructure: the migration splits `users.name` into `first_name` and `last_name`.**
  Generated from the task 2 model, then edited so it adds the columns, fills them from `name`
  in SQL by the rule under *Persistence*, and only then drops `name`; `Down` rebuilds `name`.
  **Needs a migration** (reversible).
  Tests: none - the split runs against real rows and waits for the integration tier
  (*Acceptance*).
- [x] 4. **Application + Sdk: `CreateUserCommand` with no organization creates in the active one.**
  `CreateUserCommand.OrganizationId` becomes `Guid?`; `Users/Create` resolves `null` through
  `ICallerScope.ActiveOrganizationAsync`. **Changes a published SDK contract.**
  Tests: `CreateUser_WithNoOrganization_MakesTheUserAMemberAtTheActiveOrganization`.
- [x] 5. **Domain: `User.RegisterLocal` registers a user whose only identity is the local one with their own id.**
  Tests: `RegisterLocal_Always_HoldsExactlyTheLocalIdentityWithItsOwnId`,
  `RegisterLocal_Always_MakesTheUserAMemberOfTheOrganization`,
  `RegisterLocal_Always_RaisesTheSameEventsAsRegister`.
- [x] 6. **Domain: `User.Rename` changes the names and raises `UserRenamedDomainEvent` when they differ.**
  Tests: `Rename_WithNewNames_StoresThemAndRaisesUserRenamed`, `Rename_WithNoLastName_ClearsIt`,
  `Rename_WithTheSameNamesAfterTrimming_RaisesNothing`,
  `Rename_WithAnEmptyFirstName_ThrowsAndKeepsTheOldNames`,
  `Rename_WithLastNameOverTheMaximum_ThrowsAndKeepsTheOldNames`.
- [x] 7. **Sdk + Application + Api: `POST /api/credentials/users` registers a local user with a password that must be changed.**
  `RegisterLocalUserCommand`, `ICredentialApi.RegisterLocalUserAsync`,
  `CredentialEndpoints.RegisterLocalUser`, the `Credentials/RegisterLocalUser` handler, and the
  `MediatePost` in `Customer.Api/Endpoints/Credentials.cs`. The `credentials` resource stays
  out of the BFF route table. **Adds to a published SDK contract** (non-breaking).
  Tests: `RegisterLocalUser_Always_StagesTheUserAndACredentialThatMustBeChanged`,
  `RegisterLocalUser_Always_ReturnsTheNewUsersId`, `RegisterLocalUser_Always_AssignsNoRoles`,
  `RegisterLocalUser_WithNoOrganization_MakesTheUserAMemberAtTheActiveOrganization`,
  `RegisterLocalUser_WithAnOrganization_MakesTheUserAMemberThere`,
  `RegisterLocalUser_WithAnUnacceptablePassword_ThrowsAndStagesNothing`,
  `RegisterLocalUser_WithAnEmailSomebodyElseHolds_ThrowsBusinessRuleAndStagesNothing`,
  `RegisterLocalUser_WhenTheEmailDiffersOnlyInCaseOrWhitespace_StillClashes`,
  `RegisterLocalUser_WhenCallerHasNoApplication_ThrowsForbidden`,
  `RegisterLocalUser_ForAnOrganizationOutsideTheApplicationsOrganization_ThrowsBusinessRule`,
  `RegisterLocalUser_WithUnknownOrganization_ThrowsNotFound`.
- [x] 8. **Sdk + Application + Api: `PUT /api/users/{id}` renames a user whose every membership is within reach.**
  `UpdateUserCommand`, `IUserApi.UpdateAsync`, `UserEndpoints.Update`, the `Users/Update`
  handler, and the `MediatePut` in `Customer.Api/Endpoints/Users.cs`.
  **Adds to a published SDK contract** (non-breaking).
  Tests: `UpdateUser_WhenEveryMembershipIsWithinTheCallersReach_Renames`,
  `UpdateUser_WhenAnotherMembershipIsOutsideTheCallersReach_ThrowsNotFound`,
  `UpdateUser_ForAnUnknownUser_ThrowsNotFound`,
  `UpdateUser_Always_LeavesTheEmailAndTheCredentialUntouched`.
- [x] 9. **Bff: `POST /auth/users` registers a user through the service and answers 201 with the id.**
  `RegisterUser` in `Platform.Bff/Auth/`, the status pass-through moved out of
  `AuthEndpoints.Failure` into an `internal` helper both use, and the route mapped in
  `AuthEndpoints`. **Deploy order:** calls the task 7 endpoint, so it ships in the same
  release as the Customer service.
  Tests: `RegisterUser_WithNoSession_Answers401AndCallsNothing`,
  `RegisterUser_WhenTheServiceAccepts_Answers201WithTheNewId`,
  `RegisterUser_Always_PassesEveryFieldToTheService`,
  `RegisterUser_WhenTheServiceRefuses_PassesItsStatusThrough`,
  `RegisterUser_WhenTheServiceGivesNoResult_Answers502`.
- [x] 10. **Web: the Users page creates a user in the active organization.**
  The create form (first name, optional last name, email, starting password, no organization
  field) posts to `auth/users` through the `bff` client and reloads the list.
  Tests: none - Razor markup, and bUnit is not in the toolchain (*Contracts → Platform.Web*).
- [x] 11. **Web: the Users page edits a user's names and sets their password.**
  The edit action calls `IUserApi.UpdateAsync`, with the email shown read-only; the set
  password action posts to `auth/users/{id}/password`.
  Tests: none - as task 10.
- [x] 12. **BuildingBlocks.Sdk: a failed `Result<Guid>` reads back with its status instead of throwing** (*Open question 10*).
  `Result<TResult>.Data` is written only when it is not the default
  (`JsonIgnoreCondition.WhenWritingDefault` - `WhenWritingNull` is refused on a value-type
  member), so a refusal's envelope carries no `"data": null` for a value type to choke on, and
  an omitted value reads back as the same default. **Changes the published envelope** (a
  default `data` is omitted rather than written); every reader is one of this repo's Refit
  clients.
  Tests: `InvokeAsync_WhenACommandReturningAGuidFails_ReadsBackAsAResultOfGuidWithItsStatus`,
  written first and failing without the fix.

## Open questions

1. **Does an administrator's edit include the email address?** Answered 2026-09-30: **no.**
   The edit changes the first and last name only. The address stays the owner's to change
   through `ChangeEmailCommand`, gated on their current password, as its remarks say.
2. **How are existing `users.name` values split?** Answered 2026-09-30: as proposed. The last
   word becomes the last name, and everything before it the first name. Since the last name is
   now optional (question 3), a single word goes into the first name alone.
3. **Are both names required?** Answered 2026-09-30: **only the first name.** `LastName` is
   optional, stored as `null` when absent.
4. **Should `UserDto`/`CurrentUserDto` also carry a composed display name?** Left to the
   implementer as a technical choice. Decided: **no** (reasoning under *Contracts*).
5. **Do the `/auth/users` BFF routes need tests?** Answered 2026-09-30: yes, unless something
   blocks it. Why none exist: the `/auth` handlers are inline minimal-API code, which archived
   spec 006 left to the integration tier. Nothing blocks it: `CurrentSession` is a plain
   class, `ICredentialApi` an interface, and `Result<T>` is constructed directly. So the new
   route's decision goes into `RegisterUser` and is tested, following the BFF's existing
   pattern of extracting decisions into classes. The other routes are out of scope.
6. **Should an administrator's email change raise a domain event?** Moot: an administrator
   does not change the email (question 1).
7. **What happens to a user created with a mistyped address?** Raised by `/spec-review`.
   Answered 2026-09-30: **they stay.** Nobody can sign in as them or correct them; the
   administrator creates the user again, and deleting the wrong one is a later concern (see
   *Out of scope*).
8. **An administrator setting their own password from the page.** Raised by `/spec-review`:
   `POST /auth/users/{userId}/password` ends every session of the user, the caller's own
   included, and forces a change - so the administrator is signed out and forced to change it
   at the next sign-in. Answered 2026-09-30: **keep it as it is.** The action is not hidden on
   the administrator's own row.
9. **Does the create form have an organization field?** Raised by `/spec-review`. Answered
   2026-09-30: **no.** The user is always created in the administrator's active organization,
   so the form needs no organization list and the new user always appears in the list page.
   `RegisterLocalUserCommand.OrganizationId` and `CreateUserCommand.OrganizationId` stay as
   optional fields in the SDK, because `CLAUDE.md` allows a create to name another
   organization, checked like any other target; the BFF route and the form never set it.
10. **A refused create answers 500 at the BFF instead of the service's status.** Found running
    the system after task 11: registering an address somebody holds answered 500, not 409.
    Not this spec's code: `ResponseDecorator` writes a refusal as `Result<object>` with
    `"data": null`, and `Result<TResult>.Data` is declared `TResult?`, which for a value type
    such as `Guid` is plain `Guid` - so `System.Text.Json` throws reading any failed
    `Result<Guid>`. Every `ICreateCommand` read through Refit is affected, including the
    Roles, Organizations and Applications pages on `main`, which show the exception text
    instead of the service's message. Answered 2026-09-30: **fixed here** as task 12 - the
    envelope omits `data` when it is the default - because spec 009 promises the 409.
