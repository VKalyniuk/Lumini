# 024 - An invitation link that verifies the address

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access, Notifications, Platform.Bff, Platform.Web
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/07-CICD-Pipelines.md,
  docs/Architecture/08-Testing-Strategy.md

Tier 2: it crosses four deployables, replaces a published SDK command, adds an anonymous
credential route and changes the `users` table.

## Problem

An administrator creates a local user with a password they choose themselves:
`UserDetail.razor` has a "Starting password" field, `POST /auth/users`
(`Platform.Bff/Auth/RegisterUser.cs`) forwards it to `RegisterLocalUserCommand`
(`Access.Sdk/Credentials/Commands/`), and `RegisterLocalUser`
(`Access.Application/Credentials/`) stages the user together with
`LocalCredential.Issue(userId, hash)`, marked `MustChangePassword`. The administrator then has to
get that password to the person over some other channel. So:

- every new account starts with a secret somebody else knows, until its owner signs in and
  changes it;
- `User.Email` is the sign-in handle, but nothing proves it reaches the person. Doc 11 says so
  ("**Nothing verifies it.**"), and it lists verifying an address as ⏳ blocking password reset.
  A user created with a mistyped address stays that way: nobody can sign in as them, and nobody
  finds out.

Notifications can now send email (spec 023), but no flow uses it: its queue `notifications` has
no handler, and `Notifications.Application` references no SDK of another service.

## Outcome

1. **An administrator invites rather than sets a password.** The new-user form on
   `/users/new` asks for first name, last name and email only, and posts to the proxied
   `POST /api/users/invitations`. Saving creates the user in the active organization, as before,
   with their local identity `(lumini:local, own id)` and their first membership. It creates **no
   credential**. Instead Access issues an **invitation**, and the person receives an email with a
   link. The form's help line says so.
2. **The invitation is a one-time token for one address.**
   - Access draws 32 random bytes (base64url) and stores only their SHA-256 hash, the user's
     normalized address at issue, and an expiry `Invitation:Lifetime` after issue (OQ1).
   - A user has at most one invitation.
   - Access publishes `UserInvitedMessage` carrying the raw token, the address, the first name
     and the expiry.
   - The raw token is never stored by Access in a column of its own. It lives only in the message
     and the email: Access's outbox row (until `Messaging:Retention`), the broker, a dead-lettered
     copy in `notifications.dead` if the handler failed, and the delivery's body until the relay
     sends it (OQ2).
3. **Notifications sends the email.** Its handler `SendInvitationEmail` does the following:
   - it composes the subject and the text and HTML bodies with `InvitationEmail.Compose` (OQ9);
   - the email links to `{Invitation:LinkBaseUrl}/invitation#<token>` (OQ3) and states the
     expiry in UTC;
   - HTML-sensitive characters in the first name are encoded in the HTML body;
   - it records an `EmailDelivery`, and the relay from spec 023 sends it.
4. **An address the mail server cannot take is the handler's problem, not the bus's.** If the
   address is not one valid recipient (`EmailDelivery.IsValidRecipient` is false), the handler logs
   a warning naming the user id (not the address) and returns normally. The message counts as
   handled, records no delivery, and is not retried or dead-lettered. Without this,
   `EmailDelivery.Create` throws: the message goes through five bus retries and ends in
   `notifications.dead`. Access does not check the shape (OQ6).
5. **Following the link sets the password and verifies the address.**
   - `/invitation` in Platform.Web can be reached in every auth state: signed out, signed in,
     `MustChangePassword` and `NoAccess`. Neither AuthGate nor the BFF's
     `MustChangePasswordGate` redirects or refuses it.
   - The page reads the token from the fragment, asks for the new password twice, and posts to
     the BFF's anonymous `POST /auth/invitation`. That route goes to `AcceptInvitationCommand`.
   - The command ignores any caller identity that comes with the request: the token is the only
     proof.
   - In one unit of work it:
     1. checks the password against `PasswordPolicy`. A refused password stages nothing and
        leaves the link usable;
     2. finds the invitation by the token's hash;
     3. refuses it when it has expired, or when the user's current address is no longer the one it
        was issued to;
     4. gives the user a credential **of their own choice**: `LocalCredential.Choose`, or
        `ChangePassword` if a credential already exists. Either way it is not
        `MustChangePassword`;
     5. calls `User.EnsureLocalIdentity()` and `User.VerifyEmail(now)`;
     6. removes the invitation, so the link works once.
   - The BFF then ends every session the user holds, as any password change does, and answers
     204. The page sends the person to `/sign-in?passwordSet=true`, where a line says the password
     is set (OQ4).
6. **A bad link answers one way.**
   - An unknown, already-used or expired token, or one issued to an address the user no longer
     has, answers 404 in every case.
   - The page says the link is invalid or has expired and that an administrator can send a new
     one.
   - The BFF route is rate-limited by a policy of its own, `ConfigureAuth.InvitationPolicy`, with
     the sign-in policy's numbers (20 a minute per source address) in a separate bucket.
7. **Races end with one winner.** The `invitations` row carries `token_hash` as a concurrency
   token.
   - **Two accepts of one link at once:** one sets the password, the other stores nothing and
     answers 409 (or 500, if the database rejects its credential first). The page treats 409 like
     404.
   - **An accept racing a resend:** whichever commits second fails. A resend that loses answers
     409 and can be repeated; an old link that loses answers 409, so the old link never works
     after the new one is issued.
8. **An administrator can resend.**
   - On a user's detail page, while the address is unverified, there is a "Resend invitation"
     button, confirmed in a dialog. It is shown only with `User` `Write`, like "Set password".
   - It calls `ResendInvitationCommand`, which draws a new token, replaces the stored hash,
     address and expiry, and publishes `UserInvitedMessage` again. The old link stops working.
   - With no invitation yet (every user who exists at merge), it issues one.
   - It refuses with 409 once the address is verified.
   - It refuses with 409 for a user with no local identity, someone who signs in only through an
     external provider. Attaching a local sign-in to them is the undecided linking flow (doc 11).
   - It requires every membership the user holds to be within the caller's reach and answers 404
     otherwise, as `SetInitialPassword` does: an invitation opens the whole account.
9. **Verified means proven by a link.**
   - `User.EmailVerifiedAt` is set only by accepting an invitation.
   - `User.ChangeEmail` clears it when the normalized address changes, because the new address
     has proven nothing.
   - `UserDto` carries `EmailVerified` and the pending invitation's `InvitationExpiresAt` (`null`
     when there is none), from both queries that return it: the list and by id.
   - The detail page shows one of four states: "Verified", "Not verified" (no invitation),
     "Invitation pending until …" or "Invitation expired".
10. **Existing users are untouched.**
    - Users who exist at merge keep their credentials, their `MustChangePassword` and their
      sessions.
    - Their address counts as unverified (`email_verified_at` is `null`), and so does the seeded
      administrator's.
    - None of them gets an invitation unless an administrator sends one. Accepting it replaces
      their password with one they choose and verifies the address.
11. **The administrator's "Set password" stays** (OQ7).
    - It is still the only recovery path until the password-reset spec.
    - A password set that way does not verify the address and does not cancel a pending
      invitation.
    - Accepting that invitation later replaces the password, as long as the address has not
      changed since it was issued.

## Out of scope

- **Password reset** for verified addresses: the next spec. Doc 11 keeps its ⏳ for it.
- **Inviting through an external provider**, inviting somebody who already has an account into
  another organization (adding a membership stays `AddUserMembershipCommand`), and linking a local
  sign-in to an external user.
- **Cleaning up expired invitations.** An expired row stays until it is resent or the user is
  deleted. Deleting users does not exist yet (doc 11, *Switching a user off*).
- **Email wording beyond one English template** (OQ9), localization, and branding.
- **`CreateUserCommand`** (an identity from a named provider, no credential): unchanged.
- **Alerting on `notifications.dead`**: still nothing alerts on it (doc 09).
- **Enforcing the deployment order:** see *Deployment* below.

## Contracts

**Access.Sdk**

| Change | Contract | Route |
|---|---|---|
| removed | `RegisterLocalUserCommand` and `ICredentialApi.RegisterLocalUserAsync` | `POST /api/credentials/users` |
| added | `InviteUserCommand : ICreateCommand, IOrganizationScopedRequest`, `[RequiresPermission(User, Write)]`: `OrganizationId?`, `FirstName`, `LastName?`, `Email`. Returns the user id. On `IUserApi.InviteAsync` | `POST /api/users/invitations` |
| added | `ResendInvitationCommand : ICommand, IScopedRequest` (`TargetId => UserId`), `[RequiresPermission(User, Write)]`: `UserId`. On `IUserApi.ResendInvitationAsync` | `POST /api/users/{userId}/invitation` |
| added | `AcceptInvitationCommand : ICommand<Guid>`, `[NoPermissionRequired]`: `Token`, `Password`. Returns the user id, so the BFF can end that user's sessions. On `ICredentialApi.AcceptInvitationAsync` | `POST /api/credentials/invitation` |
| changed | `UserDto` gains `bool EmailVerified` and `DateTimeOffset? InvitationExpiresAt`, filled by `Users/Get` and `Users/GetById` (`GetCurrent` returns `CurrentUserDto`, unchanged) | - |
| added | `Messages/UserInvitedMessage(Guid UserId, string Email, string FirstName, string Token, DateTimeOffset ExpiresAt) : IIntegrationMessage` | routing key `UserInvitedMessage` |

- `AcceptInvitationCommand` carries a password, so it sits on the `credentials` resource, which
  is never proxied.
- `InviteUserCommand` and `ResendInvitationCommand` carry no secret, so they sit on the proxied
  `users` resource (OQ5).
- The only production caller of `RegisterLocalUserCommand` is the BFF's `RegisterUser`, and
  this change removes it. These go with it or are rewritten:
  - `RegisterLocalUserTests` (Access.Application.UnitTests) becomes `InviteUserTests`;
  - `RegisterUserTests` (Platform.Bff.UnitTests) is deleted;
  - Web's `CreateUserRequest`, `UserForm.Password` and `UserForm.ToCreateRequest` are replaced
    by `UserForm.ToInviteCommand()`, which returns `InviteUserCommand`, together with their
    `UserFormTests`;
  - the password wording in `UserMessages.ForCreate` is removed.

**Platform.Bff**

- **Removed:** `POST /auth/users` (`RegisterUser`, `AuthEndpoints.RegisterUserRequest`).
- **Added:** `POST /auth/invitation`, a class of its own, `Auth/AcceptInvitation.cs`, so that it
  can be tested without a host, as `RegisterUser` was.
  - The body is `AcceptInvitationRequest(string Token, string Password)`. It needs no session.
  - It is rate-limited by `ConfigureAuth.InvitationPolicy`.
  - On success it calls `ISessionStore.RemoveForUserAsync(userId, exceptSessionId: null)` and
    answers 204. A failure passes the service's status through (`ServiceStatus.PassThrough`) and
    touches no session.
- **Changed:** `MustChangePasswordGate.Allows` also lets `/auth/invitation` through
  (`MustChangePasswordGate.InvitationRoute`).

**Platform.Web**

- **New page `Pages/Invitation.razor`** at `/invitation`, using `EmptyLayout` like `SignIn.razor`.
  - It holds a password field, a confirm field, and Save.
  - Save stays disabled until both fields are filled and equal.
  - On success it navigates to `/sign-in?passwordSet=true`.
  - On 404 or 409 it shows `UserMessages.ForAcceptInvitation`. With no token in the URL it shows
    the same message without a form.
- **`Auth/InvitationToken.FromUri(string uri)`** returns the fragment's token, or `null` when the
  fragment is missing or empty.
- **`Auth/AuthGateRoutes.IsOpen(string path)`** is true for `/invitation`. `AuthGate.Redirect`
  leaves an open path alone in every state, so the fragment survives.
- **`SignIn.razor`** shows "Your password is set. Sign in with it." when `passwordSet=true`.
- **`UserDetail.razor`:**
  - the create form drops "Starting password";
  - the detail view shows `Users/InvitationStatus.Describe(UserDto, now)`;
  - "Resend invitation" is shown, outside edit mode, when the address is unverified and the
    caller holds `User` `Write`;
  - failures use `UserMessages.ForResendInvitation`.

**Configuration**

- **Access:** `Invitation:Lifetime`, a `TimeSpan`, default 7 days (OQ1). It is bound in Access's
  `AddApplication`, next to `PasswordPolicy`; a value that is not positive is refused at
  composition.
- **Notifications:** `Invitation:LinkBaseUrl`, an absolute URL required at startup (OQ8).
  - Notifications' `AddApplication` gains an `IConfiguration` parameter, as Access's has, and
    reads it through `InvitationOptions.Read`.
  - The AppHost passes the BFF's `https` endpoint to `notificationsapi` once the BFF is declared,
    falling back to `http` when the launch profile has no https.
  - `deploy/values/notifications-dev.yaml` sets `https://vkalyniukkuber.sharpminds.com`.

## Domain

**Access.Domain**

- **`Invitation`** (`Users/Invitation.cs`): an aggregate keyed by `UserId`, with `TokenHash`,
  `Email` (normalized, at issue), `IssuedAt` and `ExpiresAt`. It is not part of `User`, for the
  reason `LocalCredential` is not: loading a user should not load a secret's hash.
  - `Invitation.Issue(userId, email, firstName, token, tokenHash, now, lifetime)` raises
    `UserInvitedDomainEvent(UserId, Email, FirstName, Token, ExpiresAt)`. The event carries
    everything the message needs, because the user being invited has not been saved yet when
    domain events are dispatched (before `SaveChanges`), so the publisher cannot load them.
  - `Reissue(email, firstName, token, tokenHash, now, lifetime)` replaces the hash, the address
    and the expiry, and raises the same event.
  - `IsExpired(now)` is true from `ExpiresAt` on.
  - `IsFor(email)` compares with the stored address, ordinally (both normalized).
  - The raw token and the first name are in the event only, never in a field, and domain events
    are never stored.
  - `TokenHash` is the concurrency token: a reissue changes it, so an accept that read the old
    hash fails at commit.
  - The token generator and the hash are an Application port, `IInvitationTokens`
    (`NewToken()`, `Hash(token)`), so unit tests stay deterministic. Infrastructure implements
    it with `RandomNumberGenerator` and SHA-256.
- **`User`:**
  - adds `DateTimeOffset? EmailVerifiedAt`;
  - `VerifyEmail(now)` sets it; verifying an address that is already verified changes nothing.
    No domain event: nothing consumes one;
  - `ChangeEmail` sets it back to `null` when the normalized address actually changes;
  - `HasLocalIdentity` is true when the user holds `(lumini:local, own id)`.
- **`LocalCredential.Choose(userId, hash)`**: a credential the owner chose. It is not
  `MustChangePassword` and raises `PasswordChangedDomainEvent(userId, ChangedByTheOwner: true)`.
- **`User.RegisterLocal`** is reused unchanged; `UserRegisteredDomainEvent` is still raised.

**Access.Application**

- `InviteUser` replaces `RegisterLocalUser`. It uses the same placement
  (`Registration.PlaceAsync`) and the same check that the address is free (409), and applies no
  password policy.
- New handlers:
  - `ResendInvitation`, which checks reach like `SetInitialPassword`;
  - `AcceptInvitation`, which follows outcome 5's order;
  - `PublishUserInvited`, the domain-event handler that calls `IMessagePublisher`, as
    `PublishOrganizationDeleted` does.
- `IInvitationRepository` is added (`GetByUserIdAsync`, `GetByTokenHashAsync`, `AddAsync`,
  `Remove`).
- `InvitationOptions` is added for the lifetime.

**Notifications.Domain**

- `EmailDelivery.IsValidRecipient(string)`: a public static method extracted from the private
  `NormalizeRecipient`, which then uses it, so a handler and the aggregate cannot disagree.

**Notifications.Application**

- References `Access.Sdk`, for the message type only. This is its first SDK of another service.
- New: `Invitations/SendInvitationEmail`, `Invitations/InvitationEmail` (pure composition), and
  `Invitations/InvitationOptions` (`Read` refuses a missing or non-absolute `LinkBaseUrl`).

**Migration:** `AddInvitations` in Access.

- It adds the nullable `users.email_verified_at` and the `invitations` table: `user_id` as the
  primary key and a foreign key to `users`, `token_hash` with a unique index, `email`,
  `issued_at` and `expires_at`.
- Reversible: `Down` drops both. That is checked by running, not by a unit test.
- Existing rows get `null`, which is "unverified".
- Notifications needs no migration.

**Deployment.** One merge to `main` path-triggers the Access, Notifications and Platform CDs
together, and they queue on one agent in no fixed order. Decided in review: the race is
accepted.

- If Access is serving the new code before Notifications has bound `UserInvitedMessage`, an
  invitation sent in those minutes is dropped by the broker (doc 09, *Not mandatory*). Resend
  recovers it.
- If Platform still runs the old form, a create posts to the removed `POST /api/credentials/users`
  and fails until Platform rolls out.
- Stage and Prod, when they exist, should deploy Notifications first.
- The Notifications path filters, in `pipelines/notifications.yml` and in the Terraform
  `services.notifications.path_filters`, gain `src/Access/Kmg.Lumini.Access.Sdk`, as Customer's
  do. The Terraform change applies through the `Azure DevOps` pipeline after merge.

**Docs at close-out:**

- 11 (*Local credentials*, the ⏳ list, the token window from OQ2, resend refused for external
  users);
- 05 (the `/auth` route table, `/auth/users` removed, `/auth/invitation` added, the gate's
  allow-list);
- 09 (Notifications' first handler);
- 03 (`UserInvitedMessage`);
- 07 (the Notifications path filter);
- 08 (the Bff test list).

## Acceptance

Checked by running, not by unit test: the rate limit, the migration's `Down`, the AppHost wiring,
and the email arriving in Mailpit end to end.

```
Kmg.Lumini.Access.Domain.UnitTests
- Issue_NewInvitation_StoresHashAddressAndExpiry
- Issue_NewInvitation_RaisesUserInvitedWithTokenAddressAndName
- Reissue_ExistingInvitation_ReplacesHashAddressAndExpiry
- Reissue_ExistingInvitation_RaisesUserInvitedAgain
- IsExpired_BeforeExpiry_ReturnsFalse
- IsExpired_AtExpiry_ReturnsTrue
- IsFor_SameAddress_ReturnsTrue
- IsFor_DifferentAddress_ReturnsFalse
- VerifyEmail_Unverified_SetsVerifiedAt
- VerifyEmail_AlreadyVerified_KeepsFirstVerifiedAt
- ChangeEmail_DifferentAddress_ClearsVerification
- ChangeEmail_SameAddressDifferentCase_KeepsVerification
- HasLocalIdentity_RegisteredLocal_ReturnsTrue
- HasLocalIdentity_ExternalOnly_ReturnsFalse
- Choose_NewCredential_IsNotMustChangePassword
- Choose_NewCredential_RaisesPasswordChangedByTheOwner

Kmg.Lumini.Access.Application.UnitTests
- InviteUser_ValidRequest_StagesUserAndInvitationWithoutCredential
- InviteUser_ValidRequest_StoresOnlyTheTokenHash
- InviteUser_ValidRequest_ExpiresAfterConfiguredLifetime
- InviteUser_TakenEmail_ThrowsConflict
- InviteUser_NoOrganizationNamed_PlacesAtActiveOrganization
- ResendInvitation_PendingInvitation_ReissuesWithNewToken
- ResendInvitation_NoInvitationYet_IssuesOne
- ResendInvitation_VerifiedAddress_ThrowsConflict
- ResendInvitation_NoLocalIdentity_ThrowsConflict
- ResendInvitation_MembershipOutsideReach_ThrowsNotFound
- ResendInvitation_UnknownUser_ThrowsNotFound
- AcceptInvitation_ValidToken_IssuesOwnersCredential
- AcceptInvitation_ExistingCredential_ChangesPasswordAndClearsMustChange
- AcceptInvitation_ValidToken_VerifiesEmail
- AcceptInvitation_ValidToken_RemovesInvitation
- AcceptInvitation_ValidToken_EnsuresLocalIdentity
- AcceptInvitation_ValidToken_ReturnsUserId
- AcceptInvitation_UnknownToken_ThrowsNotFound
- AcceptInvitation_ExpiredToken_ThrowsNotFound
- AcceptInvitation_AddressChangedSinceIssue_ThrowsNotFound
- AcceptInvitation_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing
- AcceptInvitation_EmptyPassword_ThrowsValidation
- PublishUserInvited_Event_PublishesMessageWithTokenAddressNameAndExpiry
- GetUsers_PendingInvitation_ReturnsVerificationAndInvitationExpiry
- GetUserById_PendingInvitation_ReturnsInvitationExpiry
- GetUserById_NoInvitation_ReturnsNullExpiry
- GetUserById_VerifiedUser_ReturnsEmailVerified
- InvitationOptions_Default_IsSevenDays
- InvitationOptions_NonPositiveLifetime_Throws

Kmg.Lumini.Access.Infrastructure.UnitTests
- InvitationTokens_NewToken_Is32BytesBase64Url
- InvitationTokens_Hash_IsDeterministicSha256

Kmg.Lumini.Notifications.Domain.UnitTests
- IsValidRecipient_BareAddress_ReturnsTrue
- IsValidRecipient_DisplayNameOrList_ReturnsFalse
- IsValidRecipient_Empty_ReturnsFalse

Kmg.Lumini.Notifications.Application.UnitTests
- SendInvitationEmail_ValidMessage_RecordsOneDeliveryToTheAddress
- SendInvitationEmail_InvalidAddress_RecordsNothingAndDoesNotThrow
- Compose_Message_LinksToInvitationPageWithTokenInFragment
- Compose_Message_TextBodyStatesExpiry
- Compose_FirstNameWithMarkup_IsEncodedInHtmlBody
- InvitationOptions_MissingLinkBaseUrl_Throws
- InvitationOptions_RelativeLinkBaseUrl_Throws

Kmg.Lumini.Platform.Bff.UnitTests
- AcceptInvitation_Accepted_EndsEveryUserSessionAndReturnsNoContent
- AcceptInvitation_ServiceRefuses_PassesStatusThroughAndKeepsSessions
- Allows_InvitationRouteWhileMustChangePassword_ReturnsTrue

Kmg.Lumini.Platform.Web.UnitTests
- FromUri_TokenInFragment_ReturnsToken
- FromUri_NoFragment_ReturnsNull
- FromUri_EmptyFragment_ReturnsNull
- IsOpen_InvitationPath_ReturnsTrue
- IsOpen_OtherPath_ReturnsFalse
- Describe_Verified_ShowsVerified
- Describe_UnverifiedWithoutInvitation_ShowsNotVerified
- Describe_PendingBeforeExpiry_ShowsPendingUntil
- Describe_PastExpiry_ShowsExpired
- ToInviteCommand_FilledForm_CarriesNameAndEmailOnly
- ForAcceptInvitation_NotFoundOrConflict_SaysInvalidOrExpired
- ForResendInvitation_Conflict_SaysCannotResend
- ForCreate_BadRequest_DoesNotMentionPassword
```

## Plan

The work goes inside out, Access first, then Notifications, then Platform. The old
starting-password path keeps working until task 11 removes it, so every commit builds, its tests
pass, and the running system stays usable between commits.

- **Flags:**
  - **Migration:** task 6 (`AddInvitations`, reversible).
  - **Published SDK contract changes:**
    - task 3 adds `InviteUserCommand` and `UserInvitedMessage`;
    - task 4 adds `ResendInvitationCommand` and `AcceptInvitationCommand`;
    - task 5 adds two fields to `UserDto`;
    - task 11 removes `RegisterLocalUserCommand`.
  - **Deployment order:** none is enforced (OQ11). Task 8 changes the Notifications path filter
    and the Terraform, which applies after merge through the `Azure DevOps` pipeline.
- **Why `RegisterLocalUserCommand` goes last.** Removing it in the same commit as the BFF route
  that calls it, and after Web has stopped posting there, means no commit leaves a caller without
  its callee.

## Tasks

- [x] 1. Access.Domain: `Invitation` with `UserInvitedDomainEvent`; `User.EmailVerifiedAt`,
  `VerifyEmail`, `HasLocalIdentity`, `ChangeEmail` clearing verification;
  `LocalCredential.Choose`.
  Tests (Access.Domain.UnitTests):
  - `Issue_NewInvitation_StoresHashAddressAndExpiry`
  - `Issue_NewInvitation_RaisesUserInvitedWithTokenAddressAndName`
  - `Reissue_ExistingInvitation_ReplacesHashAddressAndExpiry`
  - `Reissue_ExistingInvitation_RaisesUserInvitedAgain`
  - `IsExpired_BeforeExpiry_ReturnsFalse`
  - `IsExpired_AtExpiry_ReturnsTrue`
  - `IsFor_SameAddress_ReturnsTrue`
  - `IsFor_DifferentAddress_ReturnsFalse`
  - `VerifyEmail_Unverified_SetsVerifiedAt`
  - `VerifyEmail_AlreadyVerified_KeepsFirstVerifiedAt`
  - `ChangeEmail_DifferentAddress_ClearsVerification`
  - `ChangeEmail_SameAddressDifferentCase_KeepsVerification`
  - `HasLocalIdentity_RegisteredLocal_ReturnsTrue`
  - `HasLocalIdentity_ExternalOnly_ReturnsFalse`
  - `Choose_NewCredential_IsNotMustChangePassword`
  - `Choose_NewCredential_RaisesPasswordChangedByTheOwner`
- [x] 2. Notifications.Domain: `EmailDelivery.IsValidRecipient`, extracted from
  `NormalizeRecipient`.
  Tests (Notifications.Domain.UnitTests):
  - `IsValidRecipient_BareAddress_ReturnsTrue`
  - `IsValidRecipient_DisplayNameOrList_ReturnsFalse`
  - `IsValidRecipient_Empty_ReturnsFalse`
- [x] 3. Access.Sdk + Application: inviting a user.
  - Sdk: `InviteUserCommand`, `IUserApi.InviteAsync`, `Messages/UserInvitedMessage`.
  - Application ports: `IInvitationTokens`, `IInvitationRepository`.
  - Application: `InvitationOptions` bound in `AddApplication`, the `InviteUser` handler, and
    `PublishUserInvited`.
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `InviteUser_ValidRequest_StagesUserAndInvitationWithoutCredential`
  - `InviteUser_ValidRequest_StoresOnlyTheTokenHash`
  - `InviteUser_ValidRequest_ExpiresAfterConfiguredLifetime`
  - `InviteUser_TakenEmail_ThrowsConflict`
  - `InviteUser_NoOrganizationNamed_PlacesAtActiveOrganization`
  - `PublishUserInvited_Event_PublishesMessageWithTokenAddressNameAndExpiry`
  - `InvitationOptions_Default_IsSevenDays`
  - `InvitationOptions_NonPositiveLifetime_Throws`
- [x] 4. Access.Sdk + Application: resending and accepting an invitation.
  - `ResendInvitationCommand` with `IUserApi.ResendInvitationAsync`.
  - `AcceptInvitationCommand` with `ICredentialApi.AcceptInvitationAsync`.
  - The `ResendInvitation` and `AcceptInvitation` handlers.
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `ResendInvitation_PendingInvitation_ReissuesWithNewToken`
  - `ResendInvitation_NoInvitationYet_IssuesOne`
  - `ResendInvitation_VerifiedAddress_ThrowsConflict`
  - `ResendInvitation_NoLocalIdentity_ThrowsConflict`
  - `ResendInvitation_MembershipOutsideReach_ThrowsNotFound`
  - `ResendInvitation_UnknownUser_ThrowsNotFound`
  - `AcceptInvitation_ValidToken_IssuesOwnersCredential`
  - `AcceptInvitation_ExistingCredential_ChangesPasswordAndClearsMustChange`
  - `AcceptInvitation_ValidToken_VerifiesEmail`
  - `AcceptInvitation_ValidToken_RemovesInvitation`
  - `AcceptInvitation_ValidToken_EnsuresLocalIdentity`
  - `AcceptInvitation_ValidToken_ReturnsUserId`
  - `AcceptInvitation_UnknownToken_ThrowsNotFound`
  - `AcceptInvitation_ExpiredToken_ThrowsNotFound`
  - `AcceptInvitation_AddressChangedSinceIssue_ThrowsNotFound`
  - `AcceptInvitation_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing`
  - `AcceptInvitation_EmptyPassword_ThrowsValidation`
- [x] 5. Access.Sdk + Application: `UserDto.EmailVerified` and `UserDto.InvitationExpiresAt`,
  filled by `Users/Get` and `Users/GetById`. The existing `new UserDto(...)` callers are updated.
  - **SDK contract changed.**
  Tests (Access.Application.UnitTests):
  - `GetUsers_PendingInvitation_ReturnsVerificationAndInvitationExpiry`
  - `GetUserById_PendingInvitation_ReturnsInvitationExpiry`
  - `GetUserById_NoInvitation_ReturnsNullExpiry`
  - `GetUserById_VerifiedUser_ReturnsEmailVerified`
- [x] 6. Access.Api + Infrastructure: storing and serving invitations.
  - Api: the endpoints `POST /api/users/invitations`, `POST /api/users/{userId}/invitation` and
    `POST /api/credentials/invitation`.
  - Infrastructure:
    - `InvitationTokens` and `InvitationRepository`;
    - `InvitationConfiguration`, with `token_hash` as a unique index and the concurrency token;
    - `users.email_verified_at`.
  - **Migration `AddInvitations`.**
  Tests (Access.Infrastructure.UnitTests):
  - `InvitationTokens_NewToken_Is32BytesBase64Url`
  - `InvitationTokens_Hash_IsDeterministicSha256`
- [x] 7. Notifications.Application: sending the invitation email.
  - A reference to `Access.Sdk`.
  - `Invitations/InvitationOptions`, `Invitations/InvitationEmail` and
    `Invitations/SendInvitationEmail`.
  - `AddApplication(IConfiguration)`, with the matching change in `Program.cs`.
  - `Invitation:LinkBaseUrl` in `appsettings.json` for a run outside the AppHost.
  Tests (Notifications.Application.UnitTests):
  - `SendInvitationEmail_ValidMessage_RecordsOneDeliveryToTheAddress`
  - `SendInvitationEmail_InvalidAddress_RecordsNothingAndDoesNotThrow`
  - `Compose_Message_LinksToInvitationPageWithTokenInFragment`
  - `Compose_Message_TextBodyStatesExpiry`
  - `Compose_FirstNameWithMarkup_IsEncodedInHtmlBody`
  - `InvitationOptions_MissingLinkBaseUrl_Throws`
  - `InvitationOptions_RelativeLinkBaseUrl_Throws`
- [x] 8. Host, deploy and pipelines: the link base URL and the new dependency.
  - AppHost: `platformbff` is declared before `notificationsapi`, and `Invitation__LinkBaseUrl`
    comes from the BFF's https endpoint, falling back to http.
  - `deploy/values/notifications-dev.yaml` gets `Invitation__LinkBaseUrl`.
  - `pipelines/notifications.yml` and the Terraform `services.notifications.path_filters` gain
    `src/Access/Kmg.Lumini.Access.Sdk`, and `pipelines/README.md` is updated.
  - No unit tests: wiring and configuration, checked by running under the AppHost.
- [x] 9. Platform.Bff: `POST /auth/invitation`.
  - `Auth/AcceptInvitation.cs`, with the route mapped in `AuthEndpoints`.
  - `ConfigureAuth.InvitationPolicy`.
  - `MustChangePasswordGate.InvitationRoute` in `Allows`.
  Tests (Platform.Bff.UnitTests):
  - `AcceptInvitation_Accepted_EndsEveryUserSessionAndReturnsNoContent`
  - `AcceptInvitation_ServiceRefuses_PassesStatusThroughAndKeepsSessions`
  - `Allows_InvitationRouteWhileMustChangePassword_ReturnsTrue`
- [x] 10. Platform.Web: invite instead of a starting password.
  - The `/invitation` page (`Pages/Invitation.razor`), with `Auth/InvitationToken` and
    `Auth/AuthGateRoutes`, and AuthGate leaving open paths alone.
  - The `SignIn.razor` notice.
  - In `UserDetail.razor`:
    - the create form posts `InviteUserCommand` to `api/users/invitations` through
      `UserForm.ToInviteCommand()`. `CreateUserRequest`, `UserForm.Password` and their tests go;
    - `Users/InvitationStatus` is shown;
    - the "Resend invitation" dialog is added.
  - `UserMessages.ForAcceptInvitation` and `ForResendInvitation`, and `ForCreate` without the
    password.
  Tests (Platform.Web.UnitTests):
  - `FromUri_TokenInFragment_ReturnsToken`
  - `FromUri_NoFragment_ReturnsNull`
  - `FromUri_EmptyFragment_ReturnsNull`
  - `IsOpen_InvitationPath_ReturnsTrue`
  - `IsOpen_OtherPath_ReturnsFalse`
  - `Describe_Verified_ShowsVerified`
  - `Describe_UnverifiedWithoutInvitation_ShowsNotVerified`
  - `Describe_PendingBeforeExpiry_ShowsPendingUntil`
  - `Describe_PastExpiry_ShowsExpired`
  - `ToInviteCommand_FilledForm_CarriesNameAndEmailOnly`
  - `ForAcceptInvitation_NotFoundOrConflict_SaysInvalidOrExpired`
  - `ForResendInvitation_Conflict_SaysCannotResend`
  - `ForCreate_BadRequest_DoesNotMentionPassword`
- [x] 11. Remove the starting-password registration.
  - From Access: `RegisterLocalUserCommand`, `ICredentialApi.RegisterLocalUserAsync`,
    `CredentialEndpoints.RegisterLocalUser` with its endpoint, and the `RegisterLocalUser`
    handler.
  - From the BFF: `RegisterUser`, `AuthEndpoints.RegisterUserRequest` and `POST /auth/users`.
  - Tests that go: `RegisterLocalUserTests` and `RegisterUserTests`. Their still-relevant cases
    already live in `InviteUserTests`.
  - **SDK contract removed.**

## Open questions

1. **Lifetime of an invitation.** The draft says 7 days, configurable as
   `Invitation:Lifetime`. Is that right, or should it be shorter (48 h) or longer?
   **Answer (2026-10-12):** 7 days, `Invitation:Lifetime`.

2. **The raw token travels in the message.** Access must know the hash and Notifications must
   know the token, so the token is in `UserInvitedMessage`. It therefore also sits in Access's
   `outbox_messages` payload until `Messaging:Retention` (7 days) deletes the sent row, and in
   the delivery's body until the relay sends it and clears it.
   - Anyone who can read the Access schema in that window can accept a pending invitation.
   - The alternative is a second round trip, with Notifications asking Access for a token. That
     only moves the secret.
   - Accept as drafted, with the window stated in doc 11?
   **Answer (2026-10-12):** accepted as drafted; doc 11 states the window.

3. **Token in the fragment (`/invitation#<token>`) or in the query (`/invitation?token=`)?** The
   draft uses the fragment: browsers never send it, so it stays out of ingress and proxy logs.
   The WASM page reads it and posts it in a body.
   **Answer (2026-10-12):** the fragment.

4. **After setting the password, sign in automatically or go to `/sign-in`?** The draft goes to
   `/sign-in`: the person proves the new password once, and the anonymous route returns no
   session. Signing in directly would need Access to return a `VerifiedCallerDto` from
   `AcceptInvitationCommand`.
   **Answer (2026-10-12):** go to `/sign-in`.

5. **Where invite lives.** The draft moves it to the proxied `users` resource
   (`POST /api/users/invitations`) and deletes the BFF's `POST /auth/users`, since nothing in
   the request is secret any more. Alternatively, keep a BFF route and the `credentials`
   resource.
   **Answer (2026-10-12):** the proxied `users` resource; `POST /auth/users` is deleted.

6. **Should Access refuse an address that is not a valid recipient at invite time** (400),
   using the same shape rule as `EmailDelivery.IsValidRecipient`? The draft does not: the rule
   would then live in two services, and the Notifications handler has to skip invalid addresses
   anyway (outcome 4). Without it, a mistyped address is accepted and only a log line in
   Notifications tells anyone.
   **Answer (2026-10-12):** no; only the Notifications handler checks the address.

7. **Keep the administrator's "Set password"?** The draft keeps it unchanged until password
   reset exists. Remove it now instead, leaving resend as the only way in?
   **Answer (2026-10-12):** keep it unchanged until password reset.

8. **The link's base URL** comes from Notifications configuration (`Invitation:LinkBaseUrl`).
   That assumes one frontend, Platform.Web, whatever application the user was invited into. Is
   that right while the BFF is the only frontend?
   **Answer (2026-10-12):** yes, one `Invitation:LinkBaseUrl` in Notifications.

9. **Email language and wording.** One English template: subject "You're invited to Lumini",
   a line with the first name, the link, and the expiry date in UTC. Is English right, and
   should the email name the inviting administrator or the organization?
   **Answer (2026-10-12):** one English template, naming neither the administrator nor the organization.

10. **(From review) May an invitation be resent to a user who signs in only through an external
    provider?** Accepting it would attach a local password and identity - the linking flow doc 11
    calls undecided.
    **Answer (2026-10-12):** no; resend answers 409 for a user with no local identity.

11. **(From review) The deployment order cannot be enforced:** one merge path-triggers the Access,
    Notifications and Platform CDs together. Accept the race on dev, or deploy by hand?
    **Answer (2026-10-12):** accept the race; a lost invitation is resent. Stage and Prod deploy
    Notifications first.
