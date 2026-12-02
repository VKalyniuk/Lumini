# 025 - Password reset for verified addresses

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access, Notifications, Platform.Bff, Platform.Web
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md,
  docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it crosses four deployables, adds two anonymous credential routes, adds a published
message and changes Access's persistence shape (a new table).

## Problem

A person who forgets their password cannot get back in on their own. The sign-in page
(`Platform.Web/Pages/SignIn.razor`) has no way out but asking an administrator, who then sets a
password through "Set password" (`SetInitialPasswordCommand`, handled by
`Access.Application/Credentials/SetInitialPassword`), which is marked `MustChangePassword`, or
resends an invitation, which works only while the address is unverified
(`ResendInvitation` refuses a verified one with 409).

Doc 11 lists this as ⏳ **Password reset**: "the only recovery path is an administrator setting a
new password or resending an invitation — a real account-takeover primitive in the hands of every
user administrator".

Spec 024 made the missing piece exist. `User.EmailVerifiedAt` is now set when a person follows an
invitation link, so Access knows which addresses provably reach their owner. The machinery to send
them a link exists too: `Invitation` (a one-time token stored as a hash), `IInvitationTokens`,
`UserInvitedMessage` through the outbox, Notifications' `SendInvitationEmail`, the BFF's anonymous
`POST /auth/invitation`, and Platform.Web's `/invitation` page. No flow uses any of it for a person
who already has a password.

## Outcome

1. **"Forgot your password?" on the sign-in page.**
   - `SignIn.razor` gains a link to `/forgot-password`.
   - `/forgot-password` (new, `EmptyLayout`) takes an email address and posts it to the BFF's
     anonymous `POST /auth/forgot-password`, which calls `RequestPasswordResetCommand`.
   - Whatever the outcome, the page then says the same thing: if the address belongs to an
     account whose address is verified, a link is on its way. It names no account, and it adds
     that an administrator can help otherwise.
2. **The answer does not tell who has an account.**
   - `RequestPasswordResetCommand` succeeds the same way for an unknown address, an unverified
     one, a user with no local identity, a throttled address and an eligible one. Only an empty
     address, or one longer than `User.EmailMaxLength` (`User.NormalizeEmail` throws
     `ArgumentException`), is refused (400), since that says nothing about anybody.
   - The BFF passes 400 through and answers 502 with no answer from Access. Every other answer,
     success or refusal, becomes 204 (OQ9): a 409 from a race lost to a completion, or a 500 from
     two first requests for one address colliding on the primary key, happens only for an
     eligible address, so passing it on would tell who has an account. The BFF logs such a
     refusal; the person asks again if no email comes.
   - Response time is not equalized: an eligible address costs one more insert (the reset and its
     outbox row) than an ineligible one, and the email itself is sent later by the relay (OQ4).
3. **Only a verified address with a local sign-in gets a link.** Access issues a reset only when:
   - a user holds the normalized address (`User.NormalizeEmail`);
   - their `EmailVerifiedAt` is set;
   - they have a local identity (`User.HasLocalIdentity`) - a person who signs in through
     another provider has no Lumini password to reset.
   Otherwise it does nothing and stores nothing.
4. **A reset is a one-time token for one address.**
   - Access draws a token through `IInvitationTokens` (32 random bytes, base64url) and stores only
     its SHA-256 hash, the normalized address at issue, and an expiry `PasswordReset:Lifetime`
     after issue (OQ1).
   - A user has at most one pending reset. A new request replaces the stored hash, address and
     expiry, so the older link stops working.
   - Access publishes `PasswordResetRequestedMessage` carrying the raw token, the address, the
     first name and the expiry. As with invitations (spec 024, OQ2), the raw token is never
     stored in a column of Access's own. It exists readable only in the outbox row (until
     `Messaging:Retention`), the broker, a dead-lettered copy in `notifications.dead`, and the
     delivery's body until the relay sends it.
5. **Requests per address are throttled in Access** (OQ2).
   - `PasswordResetThrottle` counts requests per normalized address in the cache, under a key of
     its own (`CacheKey.For("password-reset", ...)`): at most `MaxRequests` within `Window`.
   - The window is **fixed** from the first request and never extended (OQ8). The cache holds the
     count together with the instant the window ends, and every write passes the lifetime that is
     left, not `Window`. `SignInThrottle`'s pattern - `SetAsync(key, count + 1, Window)` - would
     renew the lifetime on every request, so one request every 50 minutes would keep an address
     throttled forever and its owner without a link.
   - Every request counts, eligible or not, so the throttle itself reveals nothing.
   - A request over the limit does nothing and answers like any other. Without it, anybody who
     knows an address could fill its inbox, since the BFF limits per source address only.
6. **Notifications sends the email.** Its handler `SendPasswordResetEmail`:
   - composes the subject and the text and HTML bodies with `PasswordResetEmail.Compose` - one
     built-in English template (OQ5), made editable by spec 026;
   - links to `{Frontend:BaseUrl}/reset-password#<token>` (OQ3) and states the expiry in UTC;
   - says that a person who did not ask can ignore the email and their password stays as it is;
   - encodes HTML-sensitive characters in the first name in the HTML body;
   - records an `EmailDelivery` for the relay from spec 023 to send.
7. **An invalid recipient is the handler's problem.** If `EmailDelivery.IsValidRecipient` is
   false, the handler logs a warning naming the user id (not the address, not the token) and
   returns normally, as `SendInvitationEmail` does: no delivery, no retry, no dead letter. A
   verified address got there by receiving an email, so this is a guard, not an expected path.
8. **Following the link sets the password.**
   - `/reset-password` in Platform.Web can be reached in every auth state, like `/invitation`.
     Neither AuthGate nor the BFF's `MustChangePasswordGate` redirects or refuses it.
   - The page reads the token from the fragment (`InvitationToken.FromUri`), asks for the new
     password twice, and posts to the BFF's anonymous `POST /auth/reset-password`, which calls
     `ResetPasswordCommand`. The command ignores any caller identity: the token is the only proof.
   - In one unit of work it:
     1. checks the password against `PasswordPolicy`. A refused password stages nothing and
        leaves the link usable;
     2. finds the reset by the token's hash;
     3. refuses it when it has expired, when the user is gone, when the user's current address is
        no longer the one it was issued to, when that address is no longer verified, or when the
        user no longer holds a local identity (OQ10) - outcome 3's conditions, checked again.
        Unlike `AcceptInvitation`, it never calls `User.EnsureLocalIdentity`: a local sign-in
        removed since the request stays removed;
     4. sets the password as the owner's own choice: `LocalCredential.ChangePassword`, which
        clears `MustChangePassword`, or `LocalCredential.Choose` when the user has no credential;
     5. removes the reset, so the link works once.
   - The BFF then ends every session the user holds and answers 204. The page sends the person
     to `/sign-in?passwordSet=true`, whose existing line says the password is set.
9. **A bad link answers one way.** An unknown, already-used or expired token, or one whose
   address changed or lost its verification, or whose user lost their local identity, answers
   404 in every case. The page says the link
   is invalid or has expired and offers `/forgot-password` to ask for a new one.
10. **Both BFF routes are rate-limited** by `ConfigureAuth.PasswordResetPolicy`: the sign-in
    policy's numbers (20 a minute per source address) in a bucket of its own, shared by the two
    routes.
11. **Races end with one winner.** The `password_resets` row carries `token_hash` as a
    concurrency token, as `invitations` does.
    - **Two completions of one link at once:** one sets the password; the other stores nothing
      and answers 409. The page treats 409 like 404.
    - **A completion racing a newer request:** whichever commits second fails. A request that
      loses answers 409 to the BFF, which still answers 204 - the person asks again if no email
      comes; a completion that loses answers 409, so the old link never works after a new one is
      issued.
    - **Two first requests for one address at once:** both insert a row keyed by the same
      `user_id`; the second fails on the primary key, which `UnitOfWork` does not translate, so
      Access answers 500. The BFF answers 204 (OQ9), and the first request's email goes out.
12. **What happens to a pending reset when the account changes.**
    - **The address changes** (`User.ChangeEmail`, by the owner or an administrator): the
      verification is cleared and the reset no longer matches the address, so the link answers
      404. Changing back to the old address does not revive it, because the address is not
      verified any more.
    - **An administrator sets a password** ("Set password") while a reset is pending: the reset
      stays valid, and completing it replaces the administrator's password with the owner's
      (OQ6).
    - **An invitation**: a verified user cannot be sent one (`ResendInvitation` answers 409), and
      a user who can be sent one is unverified and so cannot request a reset. The two never hold
      a pending token for the same verified address.
13. **The administrator's "Set password" stays** (OQ7).

## Out of scope

- **Reset for an unverified address.** Its owner still needs an administrator: a resent
  invitation, or "Set password".
- **An email telling the owner their password changed.** Worth having; a later spec if wanted.
- **Cleaning up expired resets.** An expired row stays until the next request or the user's
  deletion, as with invitations.
- **Equalizing the response time** of the request route beyond the outbox insert (OQ4).
- **Editing the email's text on the platform** (templates with placeholders): spec 026, for the
  invitation and the reset email alike (OQ5). Localization and branding go there too, if at
  all.
- **MFA**, self-service registration, and linking providers: still ⏳ in doc 11.
- **Removing or renaming `IInvitationTokens` / `InvitationToken`.** Both are reused as they are;
  only their doc comments widen to "one-time link tokens".

## Contracts

**Access.Sdk**

| Change | Contract | Route |
|---|---|---|
| added | `RequestPasswordResetCommand : ICommand`, `[NoPermissionRequired]`: `Email`. On `ICredentialApi.RequestPasswordResetAsync` | `POST /api/credentials/password-reset` |
| added | `ResetPasswordCommand : ICommand<Guid>`, `[NoPermissionRequired]`: `Token`, `Password`. Returns the user id, so the BFF can end that user's sessions. On `ICredentialApi.ResetPasswordAsync` | `POST /api/credentials/password-reset/complete` |
| added | `Messages/PasswordResetRequestedMessage(Guid UserId, string Email, string FirstName, string Token, DateTimeOffset ExpiresAt) : IIntegrationMessage` | routing key `PasswordResetRequestedMessage` |

- Both commands sit on the `credentials` resource, which is never proxied: the request must be
  anonymous and rate-limited by the BFF, and the completion carries a password.
- `CredentialEndpoints` gains `RequestPasswordReset` and `ResetPassword`; the Access API's
  `Endpoints/Credentials.cs` maps both with `MediatePost`.
- No existing contract changes.

**Platform.Bff**

- **Added:** `POST /auth/forgot-password`, `Auth/RequestPasswordReset.cs` (a class of its own so
  it is unit-tested). Body `ForgotPasswordRequest(string Email)`. No session needed. 400 passed
  through, 502 with no answer, and 204 for every other answer - success, 409, 500 or any other
  refusal, which is logged (OQ9). Touches no session.
- **Added:** `POST /auth/reset-password`, `Auth/ResetPassword.cs`. Body
  `ResetPasswordRequest(string Token, string Password)`. No session needed. On success
  `ISessionStore.RemoveForUserAsync(userId, exceptSessionId: null)` and 204; a failure passes the
  service's status through (`ServiceStatus.PassThrough`) and touches no session.
- Both are rate-limited by `ConfigureAuth.PasswordResetPolicy`.
- **Changed:** `MustChangePasswordGate.Allows` also lets `/auth/forgot-password` and
  `/auth/reset-password` through (`ForgotPasswordRoute`, `ResetPasswordRoute`).

**Platform.Web**

- **New page `Pages/ForgotPassword.razor`** at `/forgot-password`, `EmptyLayout`: an email field
  and Send. After a 204 (or a 400 for an empty address, which the required field prevents) it
  shows `UserMessages.PasswordResetSent` in place of the form; on 429 or a failure it shows
  `UserMessages.ForRequestPasswordReset`.
- **New page `Pages/ResetPassword.razor`** at `/reset-password`, `EmptyLayout`, shaped like
  `Invitation.razor`: password, confirmation, Save disabled until both are filled and equal. On
  success it calls `Auth.RefreshAsync()` - every session the user held has just ended, this
  browser's included if it had one - and navigates to `/sign-in?passwordSet=true`. On 404 or 409
  it shows `UserMessages.ForResetPassword`, which names the link invalid or expired, with a link
  to `/forgot-password`; on 400 it names the password policy, and on 429 it asks the person to
  wait a minute, as `ForAcceptInvitation` does. With no token in the URL it shows the invalid-link
  message without a form.
- **`Auth/AuthGateRoutes.IsOpen`** is also true for `/forgot-password` and `/reset-password`.
- **`SignIn.razor`** shows a "Forgot your password?" link to `/forgot-password`.

**Configuration**

- **Access:** `PasswordReset:Lifetime`, a `TimeSpan`, default 1 hour (OQ1), read by
  `PasswordResetOptions.Read` in Access's `AddApplication` next to `InvitationOptions`; a value
  that is not positive is refused at composition.
- **Notifications:** `Invitation:LinkBaseUrl` is renamed `Frontend:BaseUrl` (OQ3).
  - Notifications' `Invitations/InvitationOptions` becomes `FrontendOptions` (`BaseUrl`,
    `Read` refusing a missing or non-absolute http(s) URL as today), used by both
    `InvitationEmail` and `PasswordResetEmail`.
  - `InvitationEmail.Compose` takes `FrontendOptions` in place of `InvitationOptions`. The tests
    `InvitationOptions_MissingLinkBaseUrl_Throws` and `InvitationOptions_RelativeLinkBaseUrl_Throws`
    are replaced by `FrontendOptions_MissingBaseUrl_Throws` and `FrontendOptions_RelativeBaseUrl_Throws`.
  - The AppHost sets `Frontend__BaseUrl` instead of `Invitation__LinkBaseUrl`;
    `deploy/values/notifications-dev.yaml` renames its key, and
    `Notifications.Api/appsettings.json` replaces its `Invitation:LinkBaseUrl` (the value for a
    run outside the AppHost) with `Frontend:BaseUrl`. All three change in this PR, so a
    Notifications process never starts with only the old key.

## Domain

**Access.Domain**

- **`PasswordReset`** (`Users/PasswordReset.cs`): an aggregate keyed by `UserId`, with
  `TokenHash`, `Email` (normalized, at issue), `IssuedAt` and `ExpiresAt`. It mirrors
  `Invitation` and is not part of `User`, for the same reason.
  - `PasswordReset.Issue(userId, email, firstName, token, tokenHash, now, lifetime)` raises
    `PasswordResetRequestedDomainEvent(UserId, Email, FirstName, Token, ExpiresAt)`.
  - `Reissue(email, firstName, token, tokenHash, now, lifetime)` replaces the hash, the address
    and the expiry, and raises the same event.
  - `IsExpired(now)` is true from `ExpiresAt` on; `IsFor(email)` compares ordinally.
  - The same argument checks as `Invitation`: empty address, first name, token or hash, a hash
    over `TokenHashMaxLength`, or a lifetime that is not positive throw `ArgumentException`.
  - `TokenHash` is the concurrency token.
  - The raw token and first name are in the event only, never in a field.
- **`User`** and **`LocalCredential`**: unchanged. `ChangePassword` already clears
  `MustChangePassword` and raises `PasswordChangedDomainEvent(ChangedByTheOwner: true)`.

**Access.Application** (`PasswordResets/`)

- `RequestPasswordReset`: normalizes the address, counts it in `PasswordResetThrottle`, and,
  under the limit, looks the user up through `IUserRepository` by address. When outcome 3 holds,
  it issues or reissues the user's reset.
- `ResetPassword`: follows outcome 8's order.
- `PublishPasswordResetRequested`: the domain-event handler that calls `IMessagePublisher`, as
  `PublishUserInvited` does.
- `IPasswordResetRepository : IRepository<PasswordReset, UserId>` with `GetByTokenHashAsync`.
- `IUserRepository` gains `GetByEmailAsync(string normalizedEmail)`, implemented in
  Infrastructure's `UserRepository`; it has no lookup by address today.
- `PasswordResetOptions` (the lifetime) and `PasswordResetThrottle` (`MaxRequests` = 3,
  `Window` = 1 hour, `KeyFor`, and the fixed-window count it stores, OQ8).

**Access.Infrastructure**

- `PasswordResetRepository` and its EF configuration (concurrency token on `token_hash`, unique
  index on it), applied as an `IWriteModelConfiguration`. No `DbSet` on `AccessWriteDbContext`:
  `invitations` and `local_credentials` have none either (corrected during implementation).

**Notifications.Application** (`PasswordResets/`)

- `SendPasswordResetEmail : IMessageHandler<PasswordResetRequestedMessage>`.
- `PasswordResetEmail` (pure composition).
- `FrontendOptions`, renamed from `Invitations/InvitationOptions` (OQ3).

**Migration:** `AddPasswordResets` in Access.

- It adds the `password_resets` table: `user_id` as the primary key and a foreign key to `users`
  with `ON DELETE CASCADE`, as `invitations` has, `token_hash` with a unique index, `email`,
  `issued_at` and `expires_at`.
- Reversible: `Down` drops it. That is checked by running, not by a unit test.
- Existing users get no row. Notifications needs no migration.

**Deployment.** One merge path-triggers the Access, Notifications and Platform CDs in no fixed
order, as in spec 024, whose decision (OQ11 there) is followed: a reset requested before
Notifications binds `PasswordResetRequestedMessage` is dropped by the broker, and the person asks
again. Notifications' path filters already include `Access.Sdk`. The `Frontend:BaseUrl` rename
(OQ3) ships in the same PR as the code that reads it, and needs no Bootstrap DEV run: the
setting is a plain value in the Notifications chart's values.

**Docs at close-out:**

- 11 (a *Password reset* section beside *Invitations*, the ⏳ entry removed, the recovery-path
  wording updated, and the invitation link's `{Invitation:LinkBaseUrl}` renamed
  `{Frontend:BaseUrl}`);
- 05 (the two `/auth` routes, the gate's allow-list, the two pages);
- 09 (Notifications' second handler);
- 03 (`PasswordResetRequestedMessage`);
- 08 (the Bff test list).

## Acceptance

Checked by running, not by unit test: the rate limit, the migration's `Down`, the configuration
wiring, the email arriving in Mailpit end to end, and the races of outcome 11 (they are decided
by the database's concurrency token and primary key).

```
Kmg.Lumini.Access.Domain.UnitTests
- Issue_NewReset_StoresHashAddressAndExpiry
- Issue_NewReset_RaisesPasswordResetRequestedWithTokenAddressAndName
- Issue_NonPositiveLifetime_Throws
- Issue_EmptyToken_Throws
- Issue_EmptyAddress_Throws
- Issue_EmptyFirstName_Throws
- Issue_EmptyHash_Throws
- Issue_HashTooLong_Throws
- Reissue_ExistingReset_ReplacesHashAddressAndExpiry
- Reissue_ExistingReset_RaisesPasswordResetRequestedAgain
- IsExpired_BeforeExpiry_ReturnsFalse
- IsExpired_AtExpiry_ReturnsTrue
- IsFor_SameAddress_ReturnsTrue
- IsFor_DifferentAddress_ReturnsFalse

Kmg.Lumini.Access.Application.UnitTests
- RequestPasswordReset_VerifiedLocalUser_IssuesReset
- RequestPasswordReset_VerifiedLocalUser_StoresOnlyTheTokenHash
- RequestPasswordReset_VerifiedLocalUser_ExpiresAfterConfiguredLifetime
- RequestPasswordReset_AddressInOtherCase_FindsTheUser
- RequestPasswordReset_PendingReset_ReissuesWithNewToken
- RequestPasswordReset_UnknownAddress_StoresNothingAndSucceeds
- RequestPasswordReset_UnverifiedAddress_StoresNothingAndSucceeds
- RequestPasswordReset_NoLocalIdentity_StoresNothingAndSucceeds
- RequestPasswordReset_OverThrottle_StoresNothingAndSucceeds
- RequestPasswordReset_IneligibleAddress_StillCountsTowardThrottle
- RequestPasswordReset_LaterRequestInWindow_KeepsTheWindowsEnd
- RequestPasswordReset_WindowEnded_IssuesResetAgain
- RequestPasswordReset_EmptyAddress_ThrowsArgument
- RequestPasswordReset_OverlongAddress_ThrowsArgument
- PasswordResetThrottle_KeyFor_DiffersFromSignInKey
- ResetPassword_ValidToken_ChangesPasswordAndClearsMustChange
- ResetPassword_NoCredential_ChoosesOwnersCredential
- ResetPassword_ValidToken_RemovesReset
- ResetPassword_ValidToken_ReturnsUserId
- ResetPassword_UnknownToken_ThrowsNotFound
- ResetPassword_ExpiredToken_ThrowsNotFound
- ResetPassword_AddressChangedSinceIssue_ThrowsNotFound
- ResetPassword_AddressNoLongerVerified_ThrowsNotFound
- ResetPassword_NoLongerLocalIdentity_ThrowsNotFoundAndAddsNoIdentity
- ResetPassword_UserGone_ThrowsNotFound
- ResetPassword_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing
- ResetPassword_EmptyToken_ThrowsNotFound
- PublishPasswordResetRequested_Event_PublishesMessageWithTokenAddressNameAndExpiry
- PasswordResetOptions_Default_IsOneHour
- PasswordResetOptions_NonPositiveLifetime_Throws

Kmg.Lumini.Notifications.Application.UnitTests
- SendPasswordResetEmail_ValidMessage_RecordsOneDeliveryToTheAddress
- SendPasswordResetEmail_InvalidAddress_RecordsNothingAndDoesNotThrow
- Compose_ResetMessage_LinksToResetPageWithTokenInFragment
- Compose_ResetMessage_TextBodyStatesExpiry
- Compose_ResetMessage_SaysUnrequestedEmailCanBeIgnored
- Compose_ResetFirstNameWithMarkup_IsEncodedInHtmlBody
- FrontendOptions_MissingBaseUrl_Throws
- FrontendOptions_RelativeBaseUrl_Throws

Kmg.Lumini.Platform.Bff.UnitTests
- RequestPasswordReset_ServiceSucceeds_ReturnsNoContent
- RequestPasswordReset_ServiceRefusesEmptyAddress_PassesBadRequestThrough
- RequestPasswordReset_NoAnswer_ReturnsBadGateway
- RequestPasswordReset_ServiceConflict_ReturnsNoContent
- RequestPasswordReset_ServiceFails_ReturnsNoContent
- ResetPassword_Accepted_EndsEveryUserSessionAndReturnsNoContent
- ResetPassword_ServiceRefuses_PassesStatusThroughAndKeepsSessions
- Allows_ForgotPasswordRouteWhileMustChangePassword_ReturnsTrue
- Allows_ResetPasswordRouteWhileMustChangePassword_ReturnsTrue

Kmg.Lumini.Platform.Web.UnitTests
- IsOpen_ForgotPasswordPath_ReturnsTrue
- IsOpen_ResetPasswordPath_ReturnsTrue
- ForResetPassword_NotFoundOrConflict_SaysInvalidOrExpired
- ForResetPassword_BadRequest_SaysPolicy
- ForResetPassword_TooManyRequests_SaysWait
- ForRequestPasswordReset_TooManyRequests_SaysWait
```

## Plan

The work goes inside out: Access first, then Notifications, then Platform. Nothing existing is
removed, so every commit builds, its tests pass, and the running system stays usable between
commits. A message Access publishes before task 6 adds its Notifications handler is dropped by
the broker, as decided for spec 024 (OQ11 there).

- **Flags:**
  - **Migration:** task 4 (`AddPasswordResets`, reversible).
  - **Published SDK contract changes**, all additive:
    - task 2 adds `RequestPasswordResetCommand`, `ICredentialApi.RequestPasswordResetAsync` and
      `PasswordResetRequestedMessage`;
    - task 3 adds `ResetPasswordCommand` and `ICredentialApi.ResetPasswordAsync`.
  - **Deployment order:** none is enforced. Task 5 renames a setting in code, the AppHost,
    `appsettings.json` and `deploy/values/notifications-dev.yaml` in **one commit**, so no
    Notifications build ever reads a key its configuration does not set; the values overlay is in
    Notifications' CD path filter, so they deploy together.
- **Why `IUserRepository.GetByEmailAsync` is implemented in task 2.** A new interface member
  breaks `UserRepository`'s compile until it is implemented, so the implementation travels with
  the member rather than waiting for task 4.
- **Why the rename (task 5) precedes the reset email (task 6).** `PasswordResetEmail` takes
  `FrontendOptions` from its first commit, so it is never written against `InvitationOptions`.

## Tasks

- [x] 1. Access.Domain: `PasswordReset` with `PasswordResetRequestedDomainEvent`.
  Tests (Access.Domain.UnitTests):
  - `Issue_NewReset_StoresHashAddressAndExpiry`
  - `Issue_NewReset_RaisesPasswordResetRequestedWithTokenAddressAndName`
  - `Issue_NonPositiveLifetime_Throws`
  - `Issue_EmptyToken_Throws`
  - `Issue_EmptyAddress_Throws`
  - `Issue_EmptyFirstName_Throws`
  - `Issue_EmptyHash_Throws`
  - `Issue_HashTooLong_Throws`
  - `Reissue_ExistingReset_ReplacesHashAddressAndExpiry`
  - `Reissue_ExistingReset_RaisesPasswordResetRequestedAgain`
  - `IsExpired_BeforeExpiry_ReturnsFalse`
  - `IsExpired_AtExpiry_ReturnsTrue`
  - `IsFor_SameAddress_ReturnsTrue`
  - `IsFor_DifferentAddress_ReturnsFalse`
- [x] 2. Access.Sdk + Application: requesting a password reset.
  - Sdk: `RequestPasswordResetCommand`, `ICredentialApi.RequestPasswordResetAsync`,
    `CredentialEndpoints.RequestPasswordReset`, `Messages/PasswordResetRequestedMessage`.
  - Application ports: `IPasswordResetRepository`; `IUserRepository.GetByEmailAsync`, with its
    implementation in Infrastructure's `UserRepository`.
  - Application: `PasswordResetOptions` read in `AddApplication`, `PasswordResetThrottle` with
    its fixed window (OQ8), the `RequestPasswordReset` handler and `PublishPasswordResetRequested`.
  - `IInvitationTokens` / `InvitationToken` doc comments widen to "one-time link tokens".
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `RequestPasswordReset_VerifiedLocalUser_IssuesReset`
  - `RequestPasswordReset_VerifiedLocalUser_StoresOnlyTheTokenHash`
  - `RequestPasswordReset_VerifiedLocalUser_ExpiresAfterConfiguredLifetime`
  - `RequestPasswordReset_AddressInOtherCase_FindsTheUser`
  - `RequestPasswordReset_PendingReset_ReissuesWithNewToken`
  - `RequestPasswordReset_UnknownAddress_StoresNothingAndSucceeds`
  - `RequestPasswordReset_UnverifiedAddress_StoresNothingAndSucceeds`
  - `RequestPasswordReset_NoLocalIdentity_StoresNothingAndSucceeds`
  - `RequestPasswordReset_OverThrottle_StoresNothingAndSucceeds`
  - `RequestPasswordReset_IneligibleAddress_StillCountsTowardThrottle`
  - `RequestPasswordReset_LaterRequestInWindow_KeepsTheWindowsEnd`
  - `RequestPasswordReset_WindowEnded_IssuesResetAgain`
  - `RequestPasswordReset_EmptyAddress_ThrowsArgument`
  - `RequestPasswordReset_OverlongAddress_ThrowsArgument`
  - `PasswordResetThrottle_KeyFor_DiffersFromSignInKey`
  - `PublishPasswordResetRequested_Event_PublishesMessageWithTokenAddressNameAndExpiry`
  - `PasswordResetOptions_Default_IsOneHour`
  - `PasswordResetOptions_NonPositiveLifetime_Throws`
- [x] 3. Access.Sdk + Application: completing a password reset.
  - Sdk: `ResetPasswordCommand`, `ICredentialApi.ResetPasswordAsync`,
    `CredentialEndpoints.ResetPassword`.
  - Application: the `ResetPassword` handler, in outcome 8's order and with OQ10's identity check.
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `ResetPassword_ValidToken_ChangesPasswordAndClearsMustChange`
  - `ResetPassword_NoCredential_ChoosesOwnersCredential`
  - `ResetPassword_ValidToken_RemovesReset`
  - `ResetPassword_ValidToken_ReturnsUserId`
  - `ResetPassword_UnknownToken_ThrowsNotFound`
  - `ResetPassword_ExpiredToken_ThrowsNotFound`
  - `ResetPassword_AddressChangedSinceIssue_ThrowsNotFound`
  - `ResetPassword_AddressNoLongerVerified_ThrowsNotFound`
  - `ResetPassword_NoLongerLocalIdentity_ThrowsNotFoundAndAddsNoIdentity`
  - `ResetPassword_UserGone_ThrowsNotFound`
  - `ResetPassword_PasswordBelowPolicy_ThrowsValidationAndLooksUpNothing`
  - `ResetPassword_EmptyToken_ThrowsNotFound`
- [x] 4. Access.Api + Infrastructure: storing and serving password resets.
  - Api: `Endpoints/Credentials.cs` maps `RequestPasswordReset` and `ResetPassword` with
    `MediatePost`.
  - Infrastructure: `PasswordResetRepository`; `PasswordResetConfiguration` (unique index and
    concurrency token on `token_hash`, cascade from `users`), with no `DbSet`, as for
    `Invitation`.
  - **Migration `AddPasswordResets`.** `Down` checked by running.
  - No unit tests: persistence and mapping only, checked by running under the AppHost.
- [x] 5. Notifications + Host + deploy: `Invitation:LinkBaseUrl` becomes `Frontend:BaseUrl`.
  - `FrontendOptions` replaces `Invitations/InvitationOptions`; `InvitationEmail.Compose`,
    `SendInvitationEmail` and `AddApplication` take it.
  - In the same commit: the AppHost sets `Frontend__BaseUrl`, and `appsettings.json` and
    `deploy/values/notifications-dev.yaml` rename their keys.
  - The tests `InvitationOptions_MissingLinkBaseUrl_Throws` and
    `InvitationOptions_RelativeLinkBaseUrl_Throws` go; the invitation tests build `FrontendOptions`.
  Tests (Notifications.Application.UnitTests):
  - `FrontendOptions_MissingBaseUrl_Throws`
  - `FrontendOptions_RelativeBaseUrl_Throws`
- [x] 6. Notifications.Application: sending the password-reset email.
  - `PasswordResets/PasswordResetEmail` and `PasswordResets/SendPasswordResetEmail`.
  Tests (Notifications.Application.UnitTests):
  - `SendPasswordResetEmail_ValidMessage_RecordsOneDeliveryToTheAddress`
  - `SendPasswordResetEmail_InvalidAddress_RecordsNothingAndDoesNotThrow`
  - `Compose_ResetMessage_LinksToResetPageWithTokenInFragment`
  - `Compose_ResetMessage_TextBodyStatesExpiry`
  - `Compose_ResetMessage_SaysUnrequestedEmailCanBeIgnored`
  - `Compose_ResetFirstNameWithMarkup_IsEncodedInHtmlBody`
- [x] 7. Platform.Bff: `POST /auth/forgot-password` and `POST /auth/reset-password`.
  - `Auth/RequestPasswordReset.cs` (204 for all but 400 and no answer, OQ9) and
    `Auth/ResetPassword.cs`, mapped in `AuthEndpoints` with their request records.
  - `ConfigureAuth.PasswordResetPolicy` on both routes.
  - `MustChangePasswordGate.ForgotPasswordRoute` and `ResetPasswordRoute` in `Allows`.
  Tests (Platform.Bff.UnitTests):
  - `RequestPasswordReset_ServiceSucceeds_ReturnsNoContent`
  - `RequestPasswordReset_ServiceRefusesEmptyAddress_PassesBadRequestThrough`
  - `RequestPasswordReset_NoAnswer_ReturnsBadGateway`
  - `RequestPasswordReset_ServiceConflict_ReturnsNoContent`
  - `RequestPasswordReset_ServiceFails_ReturnsNoContent`
  - `ResetPassword_Accepted_EndsEveryUserSessionAndReturnsNoContent`
  - `ResetPassword_ServiceRefuses_PassesStatusThroughAndKeepsSessions`
  - `Allows_ForgotPasswordRouteWhileMustChangePassword_ReturnsTrue`
  - `Allows_ResetPasswordRouteWhileMustChangePassword_ReturnsTrue`
- [x] 8. Platform.Web: the forgot-password and reset-password pages.
  - `Pages/ForgotPassword.razor` and `Pages/ResetPassword.razor`.
  - `AuthGateRoutes.IsOpen` for both paths.
  - The "Forgot your password?" link on `SignIn.razor`.
  - `UserMessages.PasswordResetSent`, `ForRequestPasswordReset` and `ForResetPassword`.
  Tests (Platform.Web.UnitTests):
  - `IsOpen_ForgotPasswordPath_ReturnsTrue`
  - `IsOpen_ResetPasswordPath_ReturnsTrue`
  - `ForResetPassword_NotFoundOrConflict_SaysInvalidOrExpired`
  - `ForResetPassword_BadRequest_SaysPolicy`
  - `ForResetPassword_TooManyRequests_SaysWait`
  - `ForRequestPasswordReset_TooManyRequests_SaysWait`

## Open questions

1. **Lifetime of a reset link.** The draft says 1 hour, configurable as `PasswordReset:Lifetime`.
   An invitation lasts 7 days, but a reset link opens an account that already exists and the
   person asking is waiting for it. 1 hour, or longer (24 h)?
   **Answer (2026-10-12):** 1 hour, `PasswordReset:Lifetime`.
2. **Per-address throttle numbers.** The draft caps requests per address in Access at
   `PasswordResetThrottle.MaxRequests` = 3 per `Window` = 1 hour, silently ignoring the rest. Are
   those numbers right, and should the cap exist at all (the BFF already limits per source
   address)?
   **Answer (2026-10-12):** keep the cap: 3 requests per address per hour.
3. **The link base URL.** Notifications reads `Invitation:LinkBaseUrl` today. Reuse it for reset
   links as it is, or rename it to one setting for the frontend's address (for example
   `Frontend:BaseUrl`, read by a shared `FrontendOptions`), changing the AppHost and
   `deploy/values/notifications-dev.yaml` in this PR?
   **Answer (2026-10-12):** rename it to `Frontend:BaseUrl`, read by `FrontendOptions`, in this PR. The
   address belongs to the frontend, not to invitations, and spec 026's templates build every link
   from it.
4. **Timing.** An eligible request costs an extra insert, so a careful attacker could tell
   eligible addresses by response time. The draft accepts this. Should the request instead be
   deferred (always stage a message, and let a handler decide eligibility), at the cost of a
   message for every request?
   **Answer (2026-10-12):** accept the difference; the request stays synchronous.
5. **Email wording.** One English template: subject "Reset your Lumini password", the first name,
   the link, the expiry in UTC, and "If you did not ask for this, ignore this email; your
   password has not changed." Right?
   **Answer (2026-10-12):** yes, as a built-in template for now. The user wants every email's text
   editable on the platform, as templates with placeholders for the user's data; that is spec
   026, which comes after this one and makes both the invitation and the reset email editable.
6. **An administrator's "Set password" while a reset is pending.** The draft leaves the reset
   valid, so completing it later replaces the administrator's password. Should "Set password"
   cancel a pending reset instead?
   **Answer (2026-10-12):** no; the reset stays valid.
7. **Keep "Set password"?** Doc 11 calls it an account-takeover primitive tolerated only for
   want of a reset. Now that a verified owner can reset, should it stay unchanged, or be limited
   (for example, refused for a verified address) - in this spec or a later one?
   **Answer (2026-10-12):** keep it unchanged.

Raised by the spec review (2026-10-12):

8. **How the per-address throttle counts.** Counting as `SignInThrottle` does renews the entry's
   lifetime on every write, so one request every 50 minutes would keep an address throttled
   forever. A fixed window from the first request, or not counting requests over the limit?
   **Answer (2026-10-12):** a fixed window from the first request, never extended; the cache
   holds the count with the window's end.
9. **What the BFF answers when Access refuses a request.** Two first requests for one address
   collide on the primary key (500), and a request losing to a completion answers 409; both
   happen only for an eligible address. Pass them through, or answer 204?
   **Answer (2026-10-12):** the BFF answers 204 to everything but 400 (passed through) and no
   answer (502), and logs the refusal. `UnitOfWork` stays as it is.
10. **A local identity removed between request and completion.** Refuse the link, or add the
    local identity back as `AcceptInvitation` does?
    **Answer (2026-10-12):** refuse it with 404, like every other bad link; nothing is added back.
