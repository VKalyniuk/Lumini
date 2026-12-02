# 027 - Email templates per organization

- **Status:** Implemented
- **Tier:** 2
- **Services:** Notifications, Access, Platform.Web
- **Architecture docs:** docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/08-Testing-Strategy.md

Tier 2. It changes two published Access messages and the Notifications SDK contracts. It changes
the persistence shape of `notifications.email_templates`, with a data migration. It changes who
the gate admits to the templates.

It depends on spec 028 (a duplicate key at commit answers 409), which is implemented first.

## Problem

Spec 026 made the email templates editable, but only for the whole platform (its OQ1):

- `EmailTemplate` (`Notifications.Domain/Templates/EmailTemplate.cs`) is an
  `AggregateRoot<TemplateKind>`. There is one row per kind in `notifications.email_templates`,
  keyed by `kind`.
- Every template request implements `IOrganizationScopedRequest` with
  `TargetOrganizationId => PlatformRoot.OrganizationId`, so only a caller whose membership is at
  the root may read or change a template.
- `SendInvitationEmail` and `SendPasswordResetEmail` read the one row for their kind through
  `TemplatedEmail.RenderAsync`, or fall back to `EmailTemplateDefaults.For(kind)`.
- The two messages they consume carry no organization. These are
  `Access.Sdk/Messages/UserInvitedMessage` and `PasswordResetRequestedMessage`, both
  `(UserId, Email, FirstName, Token, ExpiresAt)`. So Notifications cannot tell which
  organization a recipient belongs to.
- `/email-templates` (`Platform.Web/Pages/EmailTemplates.razor`) is the recorded exception to the
  list page rule: it does not follow the active organization.

The user wants the templates bound to an organization: *"I want email templates bound to an
organization. If the active organization has not overridden a template, the nearest parent's
is used."*

## Outcome

1. **A template override belongs to one organization and one kind.**
   - An organization holds at most one override per `TemplateKind`.
   - The validation rules of spec 026 (subject, bodies, placeholders, `{{Link}}`) and the
     built-in defaults are unchanged.
2. **The text an email is sent with is the nearest override on the recipient's organization's
   path to the root**, and the built-in default when none of them has one.
   - Example: the recipient stands in Acme Netherlands. Acme Netherlands has no `Invitation`
     override and Acme has one, so the email uses Acme's. With none on the path, Platform's
     override is used. With none at all, the built-in default is used.
3. **The recipient's organization is the organization of their first membership** (OQ1).
   - The first membership is the one with the earliest `UserMembership.JoinedAt`, with the
     `ApplicationId` breaking a tie: the memberships backfilled by `AddUserMemberships` share one
     `JoinedAt`. `User.FirstMembership` (new, Domain) states this once.
   - For an invitation, that is the membership the invitation was issued in: `InviteUser` creates
     the user and that membership together.
   - A resent invitation and a password reset use the same membership. Its organization is
     wherever the membership is now, so a membership that was moved counts at its new
     organization.
   - If the first membership was removed, the earliest remaining one counts. A user always keeps
     at least one membership (`RemoveMembership` refuses the last).
   - A message published before this change carries no organization. It is treated as standing
     at the Platform root, so the email gets the root's override or the default, as it does today.
4. **Access puts the path into the message.**
   - `UserInvitedMessage` and `PasswordResetRequestedMessage` gain `OrganizationAncestry`. It
     lists the organization of the recipient's first membership first, then each organization
     above it, up to the root.
   - Access computes the path when it publishes: `PublishUserInvited` and
     `PublishPasswordResetRequested` load the user's first membership and ask
     `IOrganizationAncestry.AncestryOfAsync`.
   - Notifications does not look the tree up (OQ2). A message handler has no caller token to
     forward, so the `Access.Sdk.Gate` sources cannot ask Access on its behalf.
5. **The pages follow the active organization; they are no longer an exception to the list page
   rule.**
   - `/email-templates` lists every kind for the caller's active organization. Each row shows
     where the kind's effective text comes from:
     - **Overridden here**: this organization has an override;
     - **Inherited from &lt;organization&gt;**: the nearest ancestor that has one;
     - **Default**: no organization on the path has one.
   - `/email-templates/{kind}` shows the effective text for the active organization and its
     source.
   - "Edit" saves an override at the active organization: it creates one there, or changes the
     one there. It never changes an ancestor's.
   - The read-only page offers **"Remove override"** (renamed from "Restore default") only when
     the active organization has an override. It deletes that override, and the kind then
     inherits from the nearest ancestor again, or uses the default. It is confirmed in a
     `Dialog`.
   - Switching organization shows the new organization's view, as on every other list page.
   - "Inherited from &lt;organization&gt;" names the organization through Access's
     `IOrganizationApi.GetByIdAsync`. A caller who may not read that organization sees
     "Inherited from an organization above" instead; the text shown is the same either way.
6. **Who may read and change: the ordinary reach rule, at the active organization.**
   - Every template request names the active organization: `TargetOrganizationId => null`, which
     the gate reads as the active organization.
   - `EmailTemplate` `Read` is needed to read, and `Write` to change or remove an override. So an
     administrator whose membership is at Acme and whose role grants `EmailTemplate` `Write` may
     change Acme's templates and those of every organization below Acme. They cannot change
     Platform's, which is above their membership.
   - Spec 026's root-only rule, and its accepted OQ14 case, no longer apply to the templates.
   - `AuthState.Can` now matches the gate here, as on every other page. The limitation recorded
     for spec 026 is gone.
   - The request carries no organization of its own (OQ3). The pages act at the active
     organization only, as the Subscriptions pages do.
7. **An organization that is deleted takes its overrides with it.**
   - Notifications handles `OrganizationDeletedMessage` and deletes that organization's
     overrides.
   - Access refuses to delete an organization that has descendants, so no override of a child
     is left behind.
8. **Existing overrides become Platform's.** The migration moves every existing row to the
   Platform root. Every email reads exactly as it did the moment before the deployment.
9. **Concurrency follows the project-wide rule of spec 028** (OQ4):
   - Two saves of one override race, and the last write wins, as in spec 026.
   - Two first saves of one kind at one organization race too: the unique key refuses the second
     insert. Spec 028 translates that refusal into a 409 "reload and try again". The page shows
     it through `ForSave`, and reloading shows the override the other administrator saved.
   - Spec 028 is implemented first.

## Out of scope

- **Templates per application.** The organization is the only dimension.
- **Saving an override for an organization other than the active one** (OQ3).
- **Showing the ancestor's text beside the inherited one**, or a diff between them.
- **An `{{Organization}}` placeholder** (the organization's name). It would need the name in the
  message. This would be a later spec.
- **Per-organization languages.**
- **The signed-in run checks that spec 026 skipped.** They are run for this spec instead (see
  Acceptance).

## Contracts

**Access messages (`Kmg.Lumini.Access.Sdk/Messages/`), additive:**

```
UserInvitedMessage(UserId, Email, FirstName, Token, ExpiresAt,
                   IReadOnlyList<Guid>? OrganizationAncestry = null)
PasswordResetRequestedMessage(UserId, Email, FirstName, Token, ExpiresAt,
                              IReadOnlyList<Guid>? OrganizationAncestry = null)
```

- `OrganizationAncestry` lists the organization of the recipient's first membership first, then
  each ancestor in order, ending at the root.
- A consumer built before this change ignores it.
- A message published before this change has no such field. It deserializes to `null` (to be
  confirmed by a test, OQ5).

**`Kmg.Lumini.Notifications.Sdk/EmailTemplates/`:**

```
EmailTemplateSource.cs        enum { Default = 0, Inherited = 1, Overridden = 2 }
EmailTemplateSummaryDto.cs    record (EmailTemplateKind Kind, string Name,
                                      EmailTemplateSource Source, Guid? SourceOrganizationId)
EmailTemplateDto.cs           record (EmailTemplateKind Kind, string Name, string Subject,
                                      string TextBody, string? HtmlBody,
                                      EmailTemplateSource Source, Guid? SourceOrganizationId,
                                      IReadOnlyList<string> Placeholders)
Queries/GetEmailTemplatesQuery.cs              unchanged shape; TargetOrganizationId => null
Queries/GetEmailTemplateQuery.cs               { Kind };       TargetOrganizationId => null
Commands/UpdateEmailTemplateCommand.cs         { Kind, Subject, TextBody, HtmlBody? }; => null
Commands/RemoveEmailTemplateOverrideCommand.cs { Kind };       TargetOrganizationId => null
```

- `IsCustomized` is replaced by `Source`. `SourceOrganizationId` names the organization whose
  override is shown, and is `null` for `Default`. This is a breaking change to the Notifications
  SDK. Its only consumer is `Platform.Web`, in this repo, and it changes in the same PR.
- `RestoreDefaultEmailTemplateCommand` is renamed `RemoveEmailTemplateOverrideCommand`, because
  removing an override can reveal an ancestor's text rather than the default.
- `EmailTemplateEndpoints.RestoreDefault` becomes `RemoveOverride`. `IEmailTemplateApi.RestoreDefaultAsync`
  becomes `RemoveOverrideAsync`. The route stays `DELETE /api/email-templates/{kind}`.
- Every request keeps `[RequiresPermission(EntityType.EmailTemplate, Read|Write)]`.
- `GetEmailTemplateQuery` answers `null` (404) only for an undefined kind, as before.
- Removing an override where there is none succeeds and does nothing.

`PlatformRoot` stays. It is where a message without `OrganizationAncestry` stands (outcome 3).

## Domain

**`EmailTemplate` (`Notifications.Domain/Templates/`) is re-keyed.**

- It becomes `AggregateRoot<EmailTemplateId>`, where `EmailTemplateId` is a new `Guid` wrapper,
  as `EmailDeliveryId` is.
- It holds `OrganizationId` (`Guid`) and `Kind`.
- `Create(organizationId, kind, subject, textBody, htmlBody)` rejects an empty organization id,
  and otherwise validates as in spec 026. `Update` is unchanged.

**`EmailTemplateResolution` (Domain, new), pure:**

```
EmailTemplate Resolve(TemplateKind kind, IReadOnlyList<Guid> ancestry,
                      IReadOnlyCollection<EmailTemplate> overrides)
```

- It returns the override whose organization comes first in `ancestry`.
- It returns `EmailTemplateDefaults.For(kind)` when no override matches.
- An empty `ancestry` is read as `[PlatformRoot.OrganizationId]`. The Domain does not reference
  the Sdk, so it carries the root id as a literal, pinned by a test against `PlatformRoot`, as
  `Organization.RootId` is.
- The same function serves the message handlers (the recipient's path) and the queries (the
  active organization's path), so the page shows exactly what an email would be sent with.

**Application:**

- `IEmailTemplateRepository` (new) replaces the shared `IRepository<EmailTemplate, TemplateKind>`.
  It has:
  - `GetAsync(organizationId, kind)`;
  - `ListForAsync(kind, organizationIds)`, the overrides of one kind on a path;
  - `ListByOrganizationAsync(organizationId)`, for deletion;
  - `AddAsync` and `Remove`.
- `TemplatedEmail.RenderAsync(templates, kind, ancestry, values)` lists the overrides on the
  path, resolves, and renders.
- The message handlers pass `message.OrganizationAncestry`.
- `GetAll` and `Get` read the active organization's ancestry through `IOrganizationAncestry`,
  which the gate already uses on the request path. They read the overrides on it through
  `IReadDb` and resolve with the same function.
- `Update` and `RemoveOverride` act on the active organization (`ICallerContext.ActiveOrganizationAsync`).
- `RemoveEmailTemplatesOfDeletedOrganization` (new) is an `IMessageHandler<OrganizationDeletedMessage>`.
  It removes that organization's overrides, as Customer's `RemoveSubscriptionsOfDeletedOrganization`
  does.

**Access.Application:**

- **The organization travels in the domain event.** The publisher cannot look the user up:
  domain events are dispatched in `SavingChangesAsync`, before anything is flushed, and
  `UserRepository.GetByIdAsync` queries the database. So during `InviteUser`'s commit it would not
  find the user that is being added in the same unit of work (spec review, 2026-10-13).
- Instead, each command handler already holds the user and passes `user.FirstMembership.OrganizationId`:
  - `InviteUser` passes it to `Invitation.Issue`;
  - `ResendInvitation` passes it to `Invitation.Issue` or `Reissue`;
  - `RequestPasswordReset` passes it to `PasswordReset.Issue` or `Reissue`.
- The aggregates hand it to `UserInvitedDomainEvent` and `PasswordResetRequestedDomainEvent`,
  which gain `OrganizationId OrganizationId`. Nothing new is stored: the invitation and reset rows
  are unchanged, and the events are never persisted.
- `PublishUserInvited` and `PublishPasswordResetRequested` take `IOrganizationAncestry`, ask it
  for the event's organization, and publish that path, nearest first.
  - Access's `IOrganizationAncestry` reads through the no-tracking read context and the cache's
    own context, so asking it inside the commit does not re-enter the write context.
  - An empty answer (the organization was deleted in between) is published as no ancestry, which
    Notifications reads as the root.

**Migration (Notifications) `ScopeEmailTemplatesToOrganizations`:**

- **Up:**
  - adds `id` (uuid) and `organization_id` (uuid, not null);
  - fills every existing row with a fresh `id` and the Platform root as `organization_id`;
  - makes `id` the primary key and adds a unique index on (`organization_id`, `kind`);
  - existing overrides become Platform's (outcome 8).
- **Down** is reversible but lossy:
  - it deletes every row whose `organization_id` is not the root;
  - it drops `id` and `organization_id`;
  - it makes `kind` the key again.
  - The lost rows are only overrides below the root, which spec 026's shape cannot hold. This is
    stated in the migration's comment.

**Configuration and deployment:**

- No new settings.
- **Deployment order: Notifications before Access.**
  - Notifications reads `OrganizationAncestry` when it is present and treats its absence as the
    root. A Notifications deployed first therefore keeps sending today's text.
  - An Access deployed first adds a field that the old consumer ignores.
  - Either order is safe.
  - Platform must deploy together with Notifications, because the SDK contract breaks (OQ6).

## Acceptance

```
Kmg.Lumini.Notifications.Domain.UnitTests
- Create_EmptyOrganization_Throws
- Create_ValidTemplate_StoresTheOrganizationAndKind
- Resolve_OverrideOnTheOrganization_ReturnsIt
- Resolve_NoOverrideOnTheOrganization_ReturnsTheNearestAncestors
- Resolve_OverridesOnSeveralAncestors_ReturnsTheNearest
- Resolve_NoOverrideOnThePath_ReturnsTheDefault
- Resolve_OverrideOfAnotherKind_IsIgnored
- Resolve_OverrideOffThePath_IsIgnored
- Resolve_EmptyAncestry_UsesThePlatformRootsOverride
- Resolve_EmptyAncestryAndNoRootOverride_ReturnsTheDefault

Kmg.Lumini.Notifications.Application.UnitTests
- SendInvitationEmail_AncestorOverride_RecordsItsRendering
- SendInvitationEmail_NoAncestry_RecordsTheRootOverrideOrTheDefault
- SendPasswordResetEmail_AncestorOverride_RecordsItsRendering
- SendPasswordResetEmail_NoAncestry_RecordsTheRootOverrideOrTheDefault
- GetEmailTemplates_OverrideHere_IsOverridden
- GetEmailTemplates_OverrideOnAnAncestor_IsInheritedFromIt
- GetEmailTemplates_NoOverrideOnThePath_IsDefault
- GetEmailTemplate_InheritedOverride_ReturnsItsTextAndSource
- UpdateEmailTemplate_NoOverrideHere_AddsOneAtTheActiveOrganization
- UpdateEmailTemplate_OverrideHere_ChangesIt
- UpdateEmailTemplate_OnlyAnAncestorOverrides_AddsOneHereAndLeavesTheAncestorsAlone
- RemoveEmailTemplateOverride_OverrideHere_RemovesOnlyIt
- RemoveEmailTemplateOverride_NoOverrideHere_DoesNothing
- RemoveEmailTemplateOverride_UndefinedKind_ThrowsNotFound
- RemoveEmailTemplatesOfDeletedOrganization_RemovesItsOverridesOnly
- Requests_EveryTemplateRequest_TargetsTheActiveOrganization
- RequestAuthorizer_WriteWithMembershipAboveTheActiveOrganization_Allows
- RequestAuthorizer_WriteWithMembershipBelowTheActiveOrganization_Refuses
- PlatformRootLiteral_EqualsPlatformRoot

Kmg.Lumini.Notifications.Infrastructure.UnitTests
- EmailTemplateConfiguration_Model_IsUniqueByOrganizationAndKind

Kmg.Lumini.Access.Application.UnitTests
- PublishUserInvited_Always_PublishesTheEventsOrganizationsAncestryNearestFirst
- PublishUserInvited_UnknownOrganization_PublishesNoAncestry
- PublishPasswordResetRequested_Always_PublishesTheEventsOrganizationsAncestryNearestFirst
- InviteUser_NewUser_IssuesTheInvitationInItsMembershipsOrganization
- ResendInvitation_SeveralMemberships_UsesTheFirstMembershipsOrganization
- RequestPasswordReset_FirstMembershipMoved_UsesItsCurrentOrganization

Kmg.Lumini.Access.Domain.UnitTests
- FirstMembership_SeveralMemberships_IsTheEarliestJoined
- FirstMembership_SameJoinedAt_IsDecidedByTheApplicationId
- FirstMembership_FirstRemoved_IsTheEarliestRemaining
- Issue_Invitation_RaisesTheEventWithTheOrganization
- Reissue_Invitation_RaisesTheEventWithTheOrganization
- Issue_PasswordReset_RaisesTheEventWithTheOrganization
- Reissue_PasswordReset_RaisesTheEventWithTheOrganization
- UserInvitedMessage_WithoutAncestry_DeserializesWithNone

Kmg.Lumini.Platform.Web.UnitTests
- CanRemoveOverride_OnlyForAnOverrideHereWithWrite
- SourceText_Inherited_NamesTheOrganization
- ForRemoveOverride_WithNoServiceMessage_SaysItCouldNotBeRemoved
```

Spec 026 tests that no longer describe the code are rewritten or removed in the task that
changes them:

- `RestoreDefaultEmailTemplate_*` become `RemoveEmailTemplateOverride_*`.
- `CanRestoreDefault_*` becomes `CanRemoveOverride_*`.
- `RequestAuthorizer_WriteWithMembershipAtTheRoot_Allows` and its siblings give way to the
  active-organization tests above.
- `Requests_EveryTemplateRequest_TargetsThePlatformRoot` gives way to
  `Requests_EveryTemplateRequest_TargetsTheActiveOrganization`.

Checked by running, not by unit tests:

- **Ancestor override is inherited.** Platform Admin overrides `Invitation` at Acme, then
  invites a user into Acme Netherlands. Mailpit shows Acme's text.
- **Siblings are unaffected.** A user invited into Globex gets the default.
- **Remove override.** At Acme it brings back the default for both invitations above.
- **Reach.** An administrator whose membership is at Acme, holding `EmailTemplate` `Write`, can
  edit Acme's and Acme Netherlands' templates and cannot reach Platform's: the switcher does not
  offer an organization above their membership, so the 403 is reachable only with a forged
  context, which `RequestAuthorizer_WriteWithMembershipBelowTheActiveOrganization_Refuses` covers.
- **Deletion.** Deleting an organization with an override leaves no row for it.
- **Migration.** The `Down` script runs in a transaction that is rolled back. Existing rows read
  as Platform's after `Up`.

## Plan

The work goes Access first, then Notifications, then Platform. Each commit builds and its tests
pass.

- **Flags:**
  - **Migration:** task 3, `ScopeEmailTemplatesToOrganizations` (Notifications). It is
    reversible but lossy: `Down` drops the overrides below the root.
  - **Published SDK contract changes:**
    - task 2: `UserInvitedMessage` and `PasswordResetRequestedMessage` gain `OrganizationAncestry`.
      This is additive.
    - task 4: the Notifications contracts change. This is breaking; its only consumer is
      Platform.Web, changed in the same commit.
  - **Deployment order:** none is needed between Access and Notifications (Contracts). Platform
    must deploy with Notifications. Both trigger from one merge.
- **Why task 3 is large.** Re-keying `EmailTemplate` breaks every user of the old key at once:
  - the repository, the configuration and the migration;
  - the message handlers;
  - the four request handlers.

  Splitting it would leave a commit that does not build. The request handlers keep the old
  contracts in task 3: they act at the active organization and report `IsCustomized` as
  "overridden here". The contracts change in task 4, together with their one consumer.
- **This branch is rebased on `main` once spec 028 is merged** (spec 028, OQ3). Task 3's
  unique-key race relies on 028.

## Tasks

- [x] 1. Access.Domain + Application: the recipient's first membership, carried by the
  invitation and password-reset domain events.
  - `User.FirstMembership`; `Invitation.Issue`/`Reissue` and `PasswordReset.Issue`/`Reissue` take
    the organization; `UserInvitedDomainEvent` and `PasswordResetRequestedDomainEvent` carry it;
    `InviteUser`, `ResendInvitation` and `RequestPasswordReset` pass it.
  Tests:
  - Access.Domain.UnitTests: `FirstMembership_SeveralMemberships_IsTheEarliestJoined`,
    `FirstMembership_SameJoinedAt_IsDecidedByTheApplicationId`,
    `FirstMembership_FirstRemoved_IsTheEarliestRemaining`,
    `Issue_Invitation_RaisesTheEventWithTheOrganization`,
    `Reissue_Invitation_RaisesTheEventWithTheOrganization`,
    `Issue_PasswordReset_RaisesTheEventWithTheOrganization`,
    `Reissue_PasswordReset_RaisesTheEventWithTheOrganization`
  - Access.Application.UnitTests: `InviteUser_NewUser_IssuesTheInvitationInItsMembershipsOrganization`,
    `ResendInvitation_SeveralMemberships_UsesTheFirstMembershipsOrganization`,
    `RequestPasswordReset_FirstMembershipMoved_UsesItsCurrentOrganization`
- [x] 2. Access.Sdk + Application: the two messages carry the recipient's organization path.
  - `OrganizationAncestry` on `UserInvitedMessage` and `PasswordResetRequestedMessage`;
    `PublishUserInvited` and `PublishPasswordResetRequested` ask `IOrganizationAncestry`.
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `PublishUserInvited_Always_PublishesTheEventsOrganizationsAncestryNearestFirst`
  - `PublishUserInvited_UnknownOrganization_PublishesNoAncestry`
  - `PublishPasswordResetRequested_Always_PublishesTheEventsOrganizationsAncestryNearestFirst`
  - `UserInvitedMessage_WithoutAncestry_DeserializesWithNone`
- [x] 3. Notifications: templates keyed by organization and kind, resolved along the recipient's
  path.
  - Domain: `EmailTemplateId`, `EmailTemplate.OrganizationId`, `EmailTemplateResolution` with
    its root literal.
  - Application: `IEmailTemplateRepository`; `TemplatedEmail` and both message handlers resolve
    along `message.OrganizationAncestry`; `GetAll`, `Get`, `Update` and `RestoreDefault` act at
    the active organization under the unchanged contracts.
  - Infrastructure: the configuration (unique on organization and kind), the repository, the
    read model, and the migration `ScopeEmailTemplatesToOrganizations`.
  - **Migration.**
  Tests:
  - Notifications.Domain.UnitTests: `Create_EmptyOrganization_Throws`,
    `Create_ValidTemplate_StoresTheOrganizationAndKind`, and every `Resolve_*` (8)
  - Notifications.Application.UnitTests: `SendInvitationEmail_AncestorOverride_RecordsItsRendering`,
    `SendInvitationEmail_NoAncestry_RecordsTheRootOverrideOrTheDefault`,
    `SendPasswordResetEmail_AncestorOverride_RecordsItsRendering`,
    `SendPasswordResetEmail_NoAncestry_RecordsTheRootOverrideOrTheDefault`,
    `UpdateEmailTemplate_NoOverrideHere_AddsOneAtTheActiveOrganization`,
    `UpdateEmailTemplate_OverrideHere_ChangesIt`,
    `UpdateEmailTemplate_OnlyAnAncestorOverrides_AddsOneHereAndLeavesTheAncestorsAlone`,
    `PlatformRootLiteral_EqualsPlatformRoot`
  - Notifications.Infrastructure.UnitTests: `EmailTemplateConfiguration_Model_IsUniqueByOrganizationAndKind`
  - spec 026's handler, query and command tests are reworked to the new key in this task.
- [x] 4. Notifications.Sdk + Application + Platform.Web: the contracts say where the text comes
  from, the requests target the active organization, and the pages show it.
  - `EmailTemplateSource`, `Source` and `SourceOrganizationId` on both DTOs;
    `RemoveEmailTemplateOverrideCommand`, `RemoveOverride` and `RemoveOverrideAsync`;
    `TargetOrganizationId => null`.
  - Web: the list's source column, the detail's source line with the organization's name, and
    "Remove override". The list page is no longer an exception.
  - **SDK contract changed (breaking).**
  Tests:
  - Notifications.Application.UnitTests: `GetEmailTemplates_OverrideHere_IsOverridden`,
    `GetEmailTemplates_OverrideOnAnAncestor_IsInheritedFromIt`,
    `GetEmailTemplates_NoOverrideOnThePath_IsDefault`,
    `GetEmailTemplate_InheritedOverride_ReturnsItsTextAndSource`,
    `RemoveEmailTemplateOverride_OverrideHere_RemovesOnlyIt`,
    `RemoveEmailTemplateOverride_NoOverrideHere_DoesNothing`,
    `RemoveEmailTemplateOverride_UndefinedKind_ThrowsNotFound`,
    `Requests_EveryTemplateRequest_TargetsTheActiveOrganization`,
    `RequestAuthorizer_WriteWithMembershipAboveTheActiveOrganization_Allows`,
    `RequestAuthorizer_WriteWithMembershipBelowTheActiveOrganization_Refuses`
  - Platform.Web.UnitTests: `CanRemoveOverride_OnlyForAnOverrideHereWithWrite`,
    `SourceText_Inherited_NamesTheOrganization`,
    `ForRemoveOverride_WithNoServiceMessage_SaysItCouldNotBeRemoved`
- [x] 5. Notifications.Application: an organization's overrides go when it is deleted.
  Tests (Notifications.Application.UnitTests):
  - `RemoveEmailTemplatesOfDeletedOrganization_RemovesItsOverridesOnly`

The checks under Acceptance's "Checked by running" are done once, after task 5, before
close-out.

Run on 2026-10-13, after task 5:

- **Done:** the AppHost starts every resource, and Notifications applies
  `ScopeEmailTemplatesToOrganizations`. `/api/email-templates` through the BFF reaches
  Notifications' gate: unauthenticated, it answers `unauthorized`.
- **Done:** the migration, against the local database, in transactions that were rolled back.
  - `Down` drops the index and the two columns, restores `kind` as the key, and removes its
    history row.
  - `Down`, a row in the old shape, then `Up`: the row comes back with an id and the Platform
    root as its organization.
- **Not done:** the signed-in checks. These are inheritance and "Remove override" with the
  emails in Mailpit, an Acme administrator's reach, and deletion. This session had no signed-in
  administrator; the same checks were skipped for spec 026 by the user's decision. The rules are
  covered by the unit tests above.

## Open questions

1. **Which organization is the recipient's?** The draft uses the recipient's membership in the
   Platform application, because every email links to the Platform frontend. The alternatives:
   - the membership the invitation was issued in. That is the same application today, but it
     would be the caller's application for a resend;
   - for a reset, the application of the BFF that asked. `RequestPasswordResetCommand` would
     then carry an `ApplicationId`.

   Is the Platform membership right?
   **Answer (2026-10-13):** the membership the invitation was issued in. For a resend and a
   reset, the recipient's first membership (earliest `JoinedAt`), at its current organization;
   for an invitation that is the same membership. Nothing new is stored.
2. **Path in the message, or lookup in Notifications?** The draft puts the ancestry in the
   message. The alternative is to send only the organization id and have Notifications look its
   ancestry up. But a message handler has no caller token for `Access.Sdk.Gate`, so the lookup
   would need a service-to-service call (`[AllowsService("notifications")]` on Access's ancestry
   query) or a cache that may miss. The path in the message also fixes the text to the tree as
   it was when the email was requested. Agreed?
   **Answer (2026-10-13):** yes, the path travels in the message.
3. **Override only at the active organization?** The draft has no organization in the requests,
   as on the Subscriptions pages: an administrator switches organization to edit another one's
   templates. The alternative is an optional `OrganizationId` on the requests, with an
   organization picker on the page. Is the active organization enough?
   **Answer (2026-10-13):** yes, the active organization only.
4. **A race on the first override at an organization.** Two simultaneous first saves of one kind
   at one organization: the second insert breaks the unique index. Should it surface as a 500,
   be mapped to 409 (refresh and try again), or be retried as an update?
   **Answer (2026-10-13):** this needs one rule for every entity in the project. Doc 09
   (*Optimistic concurrency*) translates a lost token race and a foreign-key violation into 409,
   leaves a duplicate key (23505) as 500, and decides per entity between a concurrency token and
   last-write-wins, with no stated default. The rule chosen: **last write wins by default; a
   concurrency token only for an aggregate whose rules span rows; a duplicate key at commit
   answers 409 like any other lost race.** It is recorded in `CLAUDE.md` and implemented in
   BuildingBlocks by spec 028, which goes first.
5. **Old messages.** A message published before Access is deployed lacks `OrganizationAncestry`.
   The draft assumes the bus's JSON deserializes the missing positional parameter to its
   default (`null`). If it does not, the record needs a settable property instead. A test
   (`UserInvitedMessage_WithoutAncestry_DeserializesWithNone`) settles it. Acceptable?
   **Answer (2026-10-13):** yes.
6. **Breaking the Notifications SDK.** `IsCustomized` becomes `Source`, and "restore default"
   becomes "remove override". The only consumer is Platform.Web, in this repo. During the
   deployment window an old Web against a new Notifications would show a wrong "customized"
   flag and call a renamed client method. The route is unchanged, so the delete still works.
   Accept the break, or keep `IsCustomized` alongside `Source` for one release?
   **Answer (2026-10-13):** accept the break.
7. **Who gets `EmailTemplate` rights below the root?** Today only Platform Admin holds it, by
   seed. An organization administrator gets it only through a role that someone holding it
   creates (`GrantGuard`). Should a seeded or recommended organization-admin role carry it, or
   is granting it by hand enough?
   **Answer (2026-10-13):** through roles. Platform Admin already holds it, by spec 026's seed;
   nothing more is seeded.
