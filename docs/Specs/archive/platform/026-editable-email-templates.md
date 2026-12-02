# 026 - Email templates editable on the platform

- **Status:** Implemented
- **Tier:** 2
- **Services:** Notifications, Access, Customer, BuildingBlocks, Platform.Bff, Platform.Web
- **Architecture docs:** docs/Architecture/02-Service-Architecture.md,
  docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md,
  docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/10-Roles-and-Access.md,
  docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/08-Testing-Strategy.md

Tier 2. The change gives Notifications its first HTTP API, authorization gate and SDK contract. It
adds an entry to the platform's permission catalog, with a seeded grant migration in Access. It
adds a table to Notifications. It moves Customer's Access-backed authorization sources into a
new project in the Access zone, shared by Customer and Notifications. It adds a BFF route and new
pages, and generalizes the key of the shared `EntityPage`. It changes what three deployables
are configured with, and the CD triggers and PR-gate path filters of three pipelines.

## Problem

The text of every email Lumini sends is compiled into Notifications:

- `Notifications.Application/Invitations/InvitationEmail.Compose` builds the invitation email.
  The subject is the constant "You're invited to Lumini", and the text and HTML bodies are C#
  string concatenations.
- `Notifications.Application/PasswordResets/PasswordResetEmail.Compose` does the same for the
  password-reset email, with the subject "Reset your Lumini password".

The handlers `SendInvitationEmail` and `SendPasswordResetEmail` call them and record an
`EmailDelivery`. Changing a word in either email takes a code change, a PR and a deployment.
The user wants these texts editable on the platform, as templates with placeholders for the
user's data. Specs 024 (OQ9) and 025 (OQ5) shipped one built-in English template each and left
this to spec 026.

Nothing exists to edit them with:

- Notifications has no HTTP API. `Notifications.Api/Program.cs` maps only the default health
  endpoints and configures no caller authentication.
- `Notifications.Application/ConfigureApplication.AddApplication` registers no authorization
  gate.
- `Notifications.Sdk` is an empty project "by design (spec 023)".
- The BFF has no route or cluster for Notifications (`Platform.Bff/appsettings.json`
  `ReverseProxy`), and the AppHost gives `platformbff` no reference to `notificationsapi`.
- The permission catalog (`Access.Domain/Roles/EntityTypeAccess`, mirrored by
  `BuildingBlocks.Sdk/Authorization/EntityType`) has no entry a grant over email text could
  name.

## Outcome

1. **Two templates, one per email kind** (OQ1). `EmailTemplateKind` is `Invitation` or
   `PasswordReset`. Each kind has exactly one template for the whole platform. There is none per
   organization or per application.
2. **A template is a subject, a plain-text body and an optional HTML body**, each of which may
   hold placeholders (OQ3, OQ4, OQ5):
   - Placeholders are written `{{Name}}`. The names are case-sensitive and spaces inside the
     braces are not allowed.
   - Both kinds have the same placeholders:
     - `{{FirstName}}` - the message's `FirstName`;
     - `{{Email}}` - the message's `Email`, the address the email is sent to;
     - `{{Link}}` - `{Frontend:BaseUrl}/invitation#<token>` or `{Frontend:BaseUrl}/reset-password#<token>`, built
       exactly as today;
     - `{{ExpiresAt}}` - the expiry in today's format, `d MMMM yyyy, HH:mm 'UTC'`, invariant
       culture.
   - Substitution is plain text replacement. There are no conditions, loops, filters or
     expressions. There is no template library (OQ4).
   - In the HTML body, every substituted value is HTML-encoded (`WebUtility.HtmlEncode`). In
     the subject and the text body, values go in as they are. The template's own HTML is sent as
     the administrator wrote it (OQ5).
3. **A template that could send a broken email cannot be saved.** Saving refuses with 400, and
   stores nothing, when:
   - the subject is empty or whitespace, holds a line break, or is longer than
     `EmailTemplate.SubjectMaxLength` after trimming;
   - the subject holds `{{Link}}` or `{{Email}}`, or holds `{{FirstName}}` or `{{ExpiresAt}}`
     more than once (OQ12). A rendered subject then stays under
     `EmailDelivery`'s 1000-character column: at most 200 characters of template, one first
     name (`User.NameMaxLength` = 200) and one expiry (about 30);
   - the text body is empty or longer than `EmailTemplate.BodyMaxLength`;
   - the HTML body, when present, is longer than `EmailTemplate.BodyMaxLength`;
   - any part holds `{{...}}` that is not a known placeholder, or an unmatched `{{` or `}}`;
   - the text body does not contain `{{Link}}`, or an HTML body is present and does not contain
     `{{Link}}`. An email without its link is useless.
   The subject is stored trimmed. An empty or whitespace-only HTML body is saved as none, as
   `EmailDelivery.Create` already treats it (`IsNullOrWhiteSpace`). `EmailDelivery.Create`
   checks no lengths, so these limits are new.
   `SubjectMaxLength` is 200 characters and `BodyMaxLength` is 20,000 characters for each body
   (OQ9).
4. **The built-in texts stay the default** (OQ6):
   - Today's wording, rewritten with placeholders, stays in code as each kind's built-in default.
     `EmailTemplateDefaults.For(kind)` returns it.
   - A stored row exists only for a kind an administrator has changed, and it overrides the
     default.
   - "Restore default" deletes the row. The kind then sends the built-in text again.
   - Every mail sent before any edit reads exactly as it does today. A test pins each default's
     rendering to today's `Compose` output.
5. **The handlers render from the template.**
   - `SendInvitationEmail` and `SendPasswordResetEmail` read the stored template for their kind,
     or the default when there is none, and render it with the message's values.
   - They record the `EmailDelivery` exactly as before. The invalid-recipient guard comes first,
     unchanged.
   - An edit applies to every email rendered after it commits. A delivery already recorded keeps
     the text it was rendered with.
   - `InvitationEmail` and `PasswordResetEmail` are deleted, and so are their tests
     (`InvitationEmailTests`: 3 cases, `PasswordResetEmailTests`: 4 cases). What each case pins
     is covered under Acceptance: the link and its fragment by the handlers' `_Link_` tests, the
     expiry by `Render_ExpiresAt_...`, the encoded first name by `Render_HtmlBody_EncodesTheValues`,
     and the full wording, "ignore this email" included, by `Defaults_..._RendersTodays...`.
   - The existing handler tests stay and keep passing: `..._ValidMessage_RecordsOneDeliveryToTheAddress`
     and `..._InvalidAddress_RecordsNothingAndDoesNotThrow`, for both handlers. Their handler now
     also takes the repository, given an empty one.
   - `ConfigureApplicationTests.AddApplication_RegistersNoAuthorizationBehavior` asserts the
     opposite of outcome 7 and is replaced by `AddApplication_RegistersTheGate`.
6. **Who may read and edit** (OQ2):
   - A new catalog entry, **`EmailTemplate`**, id **6**, is added to `EntityTypeAccess.All` and
     to the `EntityType` mirror. Reading a template needs `Read`, and changing or restoring one
     needs `Write`.
   - Because the templates are platform-wide, every template request is judged at the **Platform
     root organization**. The request names the root as its target. `EffectivePermissions.Allows`
     passes only when the caller's scope, which is their **membership's organization**, is on the
     target's path to the root; for the root that path is the root alone. So only a caller whose
     membership is at the root can read or change a template. A caller whose membership is below
     the root is refused (403), whatever roles they hold. Without this, a role anywhere in the
     tree would change what every user of the platform receives.
   - A role counts when its organization is on the active organization's path. A root member can
     hold a role defined below the root (`User.AssignRole`: "one below it"). While their active
     organization is at or under that role's organization, its `EmailTemplate` `Write` counts,
     and they pass. This is accepted (OQ14): `GrantGuard` lets only a caller who already holds
     `EmailTemplate` `Write` create such a role, and the membership is still at the root.
   - The application of the permission tuple is the caller's `app` claim, the Platform
     application the BFF signs in to. `EntityTypeAccess` has no application of its own.
   - The seeded Platform Admin role gets `EmailTemplate` `Write`. The grant comes from
     `EntityTypeAccess.All` through `RoleAccessConfiguration.HasData`, in a new Access migration
     like `AddSubscriptionEntityType`.
7. **Notifications gets an HTTP API like Customer's.**
   - `AddApi` registers `AddEndpoints` and `AddCallerAuthentication`, and `UseApi` runs
     `UseAuthentication` and `UseEndpoints`.
   - The gate is registered in `AddApplication`: `AuthorizationBehavior<,>`, `RequestAuthorizer`,
     `CallerContext`, `UserContextProvider`, `OrganizationAncestry`, and Notifications' own
     `ITargetOrganizations`. That last one returns `[]` for every type, because no template
     request is an `IScopedRequest`.
   - The facts come from Access's `authorization` resource, read with the caller token forwarded,
     through the same sources as Customer's (outcome 11, OQ8).
   - Access's `Authorization` endpoints accept the audience `lumini:notifications` beside
     `lumini:customer`: by configuration and by an `AcceptsAudienceAttribute` on the endpoint
     group (see Contracts).
   - The message handlers still pass no gate.
8. **The BFF proxies the resource.** A route `notifications-email-templates` matches
   `/api/email-templates/{**catch-all}` and goes to a cluster `notifications` at
   `http://notificationsapi`. The caller token's audience is then `lumini:notifications`,
   derived from the cluster id as for the other clusters. The AppHost references
   `notificationsapi` from `platformbff`.
9. **Platform.Web has a page for each.**
   - `/email-templates` lists the two kinds. Each row shows the kind's name and whether it is
     customized, and opens `/email-templates/{kind}`.
   - The detail page shows the subject and both bodies read-only, with the placeholders listed
     beside them. "Edit" (`/email-templates/{kind}/edit`) edits the three fields, with Save and
     Cancel. Save returns to the detail page, and Cancel discards and returns there.
   - The pages are built on `EntityPage`, whose key is generalized from `Guid` to a string
     (OQ13). `EntityRoutes.Detail`/`Edit` and `EntityPageModel.Id` take the key as a string,
     and the existing pages pass their `Guid` formatted, so their URLs do not change. The
     template pages route `{Kind}` as a string and parse it to `EmailTemplateKind`; a value that
     does not parse shows the read error, as a 404 does. `RedirectWithoutWrite` then sends an
     `/edit` URL opened without `Write` to the detail page, as for every entity. Doc 05's "Entity
     pages" section records the string key.
   - "Restore default" is a button on the read-only page, shown only for a customized template
     and confirmed in a `Dialog`.
   - There is **no "New" button and no `/email-templates/new`**, and no delete: the set of kinds
     is fixed in code.
   - As on every list page, a caller the service refuses sees `EmailTemplateMessages.ForList`'s
     message for 403 instead of the list. The detail page shows `ForRead`'s message for 403 or
     404, without saying which. The controls (Edit, Restore default) are hidden from callers
     without `Write`, through `AuthState.Can`. The service still decides. Like every other
     entry, the nav link in `NavMenu` stays visible.
   - **`AuthState.Can` does not see where a grant applies** (accepted limitation). It answers
     "holds `EmailTemplate` `Write` at the active organization", while the gate requires a
     membership at the root. A caller whose membership is below the root but whose role holds
     the grant sees Edit and Restore default, is not redirected from `/edit`, and gets 403 on
     Save, shown by `ForSave`. Doc 05 records it beside the same limitation for "Set password".
   - **The list is the recorded exception to the list page rule**: templates belong to no
     organization, so the list does not follow the active organization (OQ1). The exception is
     recorded in doc 05 and doc 11.
10. **A save races a save: the last write wins** (OQ7), as for roles. A Save from a page opened
    before another administrator's change silently replaces it.
11. **The Access-backed gate sources are shared, not copied** (OQ8).
    - `ForwardCallerTokenHandler`, `AccessUserContextSource`, `AccessOrganizationAncestrySource`
      and `AccessCall` move unchanged in behaviour from `Customer.Infrastructure/Authorization/`
      into a new project, `src/Access/Kmg.Lumini.Access.Sdk.Gate`. It references
      `Access.Sdk` and `BuildingBlocks.Application`, and the `Microsoft.AspNetCore.App`
      framework for the inbound request.
    - The name is not `Access.Sdk.Authorization`, because `Access.Sdk` already has an
      `Authorization` namespace (`CallerContextDto`, `GrantDto`), and a second assembly in it
      would blur which project owns what.
    - The project exposes one extension, `AddAccessGateSources(this IServiceCollection,
      string accessAddress)`. It registers what `Customer.Infrastructure.AddInfrastructure` registers
      today: `AddHttpContextAccessor`, the handler, `AddAccessSdk<ForwardCallerTokenHandler>`, and
      the two sources as `IUserContextSource` and `IOrganizationAncestrySource`. The classes stay
      `internal`.
    - Customer and Notifications both call it with `http://accessapi`. Customer's behaviour does
      not change.
    - `Access.Sdk` stays as it is: it references only `BuildingBlocks.Sdk`, so a consumer that
      only calls Access gains no ASP.NET or Application dependency.
    - The existing tests `AccessSourcesTests` and `ForwardCallerTokenHandlerTests` move with the
      code into `test/Access/Kmg.Lumini.Access.Sdk.Gate.UnitTests`.
    - It is the one project in a service zone outside the five-layer layout. Doc 02 records
      it, and doc 03 records it as the way a service reads the caller's facts from Access.
12. **Every statement that Notifications has no HTTP API, SDK or gate is rewritten**, in the docs
    and in the code comments:
    - doc 01 (the Notifications line), doc 02 (its opening paragraph on Notifications, and the
      Gate project beside the five-layer layout), doc 06 (Notifications "waits for its database
      only ... nothing references it"), doc 05 (the cluster and route lists, the list page
      exception, the `Can` limitation, the string key of entity pages), doc 11 (the gate in
      Notifications, the list page exception, `IOrganizationScopedRequest`);
    - the comments in `Notifications.Api.csproj`, `Notifications.Api/Program.cs`,
      `Notifications.Application/ConfigureApplication.cs`,
      `Notifications.Infrastructure/ConfigureInfrastructure.cs` ("caches nothing ... does not
      wait for Access"), `Notifications.Sdk.csproj`, and the AppHost's `notificationsapi`
      resource.

## Out of scope

- **Templates per organization or per application.** The messages carry neither, so this
  would need a contract change in Access first. It would be a later spec, if wanted (OQ1).
- **More user data in placeholders**, such as the last name or the organization's name. The
  messages carry only `FirstName`, `Email`, `Token` and `ExpiresAt`, so this would also need an
  Access contract change (OQ3).
- **Languages.** There is one template per kind and no locale.
- **A preview, or a test email to oneself** (OQ10).
- **History of edits**, or who changed a template and when, beyond the logs.
- **Sanitizing administrator-written HTML** (OQ5).
- **New email kinds.** A future email adds its kind, its default and its placeholders in its
  own spec.

## Contracts

`Kmg.Lumini.Notifications.Sdk`. Today it is empty, and its csproj comment is rewritten.

```
INotificationsApi.cs          [ServiceAudience("notifications")] public interface INotificationsApi : IKmgHttpClient
IEmailTemplateApi.cs          [RestResource(EmailTemplateEndpoints.Resource)] : INotificationsApi
                              + public static class EmailTemplateEndpoints
                                  Resource = "email-templates"; GetList = ""; Get = "/{kind}";
                                  Update = "/{kind}"; RestoreDefault = "/{kind}"
ConfigureSdk.cs               AddNotificationsSdk(baseUrl), AddNotificationsSdk<TDelegatingHandler>(baseUrl)
EmailTemplates/
  EmailTemplateKind.cs        enum { Invitation = 1, PasswordReset = 2 }
  EmailTemplateSummaryDto.cs  record (EmailTemplateKind Kind, string Name, bool IsCustomized)
  EmailTemplateDto.cs         record (EmailTemplateKind Kind, string Name, string Subject,
                                      string TextBody, string? HtmlBody, bool IsCustomized,
                                      IReadOnlyList<string> Placeholders)
  Queries/GetEmailTemplatesQuery.cs       IQuery<IReadOnlyList<EmailTemplateSummaryDto>>   Read
  Queries/GetEmailTemplateQuery.cs        IQuery<EmailTemplateDto?>  { Kind }              Read
  Commands/UpdateEmailTemplateCommand.cs  ICommand { Kind, Subject, TextBody, HtmlBody? }        Write
  Commands/RestoreDefaultEmailTemplateCommand.cs  ICommand { Kind }                        Write
```

- Every request carries `[RequiresPermission(EntityType.EmailTemplate, ...)]` and implements
  `IOrganizationScopedRequest` with `TargetOrganizationId => PlatformRoot.OrganizationId`. This
  is how outcome 6 gates them at the root: the gate checks the ancestry of the root, so only a
  scope at the root passes. None names a service.
- `GetEmailTemplateQuery` answers `null` for a kind that is not defined, and the endpoint maps
  that to 404 as for other `GetById` queries. It never answers null for a defined kind: an
  uncustomized kind answers its default, with `IsCustomized = false`.
- `RestoreDefaultEmailTemplateCommand` on an uncustomized kind succeeds and does nothing.
- The route value `{kind}` is the enum member's name (`Invitation`, `PasswordReset`).
  `HttpDataBinder` binds it with `Enum.TryParse(ignoreCase)`. In a JSON body the kind is
  camelCase (`invitation`), as every enum is.
- `UpdateEmailTemplateCommand` is a plain `ICommand`, not an `IUpdateCommand`: that interface
  requires a `Guid Id`, and a template has none.

| Method | Route (Notifications, proxied by the BFF) | Contract |
|---|---|---|
| GET | `/api/email-templates` | `GetEmailTemplatesQuery` |
| GET | `/api/email-templates/{kind}` | `GetEmailTemplateQuery` |
| PUT | `/api/email-templates/{kind}` | `UpdateEmailTemplateCommand` |
| DELETE | `/api/email-templates/{kind}` | `RestoreDefaultEmailTemplateCommand` |

Shared contracts change as follows:

- `BuildingBlocks.Sdk/Authorization/EntityType` gains `EmailTemplate = 6`.
- `BuildingBlocks.Sdk/Authorization/PlatformRoot.OrganizationId` (new) is
  `00000000-0000-0000-0000-000000000001`, the same value as
  `Access.Domain/Organizations/Organization.RootId`. The two stay separate literals: `Access.Domain`
  references only `BuildingBlocks.Domain`, and building `RootId` from an Sdk would make a Domain
  reference an Sdk. The test `PlatformRoot_OrganizationId_EqualsOrganizationRootId` pins them
  together.
- `IOrganizationScopedRequest` is documented today as "a request that creates something"
  (`BuildingBlocks.Sdk/Authorization/IOrganizationScopedRequest.cs`, doc 11). The gate already
  judges any request by it (`RequestAuthorizer` gates on `TargetOrganizationId ?? active`). Its
  doc comment and doc 11 are reworded to "a request that names the organization it acts in",
  with creates as one use. The template requests implement the property explicitly
  (`Guid? IOrganizationScopedRequest.TargetOrganizationId => PlatformRoot.OrganizationId`), as
  `CreateRoleCommand` does, so it is not serialized into the request.
- Adding an enum member is additive. A consumer built before it never sees the new id, because
  only grants carry it.

Messages are unchanged: `UserInvitedMessage` and `PasswordResetRequestedMessage` keep their
shape.

`Kmg.Lumini.Access.Sdk.Gate` is new (outcome 11). It publishes no wire contract:

```
ConfigureGateSources.cs       public static AddAccessGateSources(this IServiceCollection, string accessAddress)
ForwardCallerTokenHandler.cs  internal, moved from Customer.Infrastructure/Authorization
AccessUserContextSource.cs    internal, moved
AccessOrganizationAncestrySource.cs  internal, moved
AccessCall.cs                 internal, moved
```

`Customer.Infrastructure` and `Notifications.Infrastructure` reference it. `Customer.Infrastructure`
drops its own `Authorization/` folder, its `Access.Sdk` reference and its `Microsoft.AspNetCore.App`
framework reference: outside `Authorization/`, only the five registration lines in
`ConfigureInfrastructure` use them, and those become one `AddAccessGateSources` call. The Gate
project declares `InternalsVisibleTo` for its test project.

`Access.Api/Endpoints/Authorization.cs` gains a second
`.WithMetadata(new AcceptsAudienceAttribute(NotificationsAudience))` on its group, with
`NotificationsAudience = "lumini:notifications"` beside `CustomerAudience`. `HttpCallerIdentity`
counts a forwarded token only on an endpoint that declares its audience, so the configured
`AdditionalAudiences__1` alone would leave Notifications' fact calls answered 401, and the pages
500. The group's remarks are rewritten to name both callers.

`Platform.Web` references `Notifications.Sdk` and registers
`AddNotificationsSdk<SessionTokenHandler>(builder.HostEnvironment.BaseAddress)` in its
`Program.cs`, beside the Customer and Access SDKs. The pages call `IEmailTemplateApi`.

## Domain

**`EmailTemplate`** (`Notifications.Domain/Templates/`) is a new aggregate,
`AggregateRoot<TemplateKind>`, keyed by its kind. It is the stored override for one kind.

- `EmailTemplate.Create(kind, subject, textBody, htmlBody)` and
  `Update(subject, textBody, htmlBody)` validate as outcome 3 says, and throw `ArgumentException`
  naming the problem, which is answered 400.
- `EmailTemplate.Placeholders` holds the known names: `FirstName`, `Email`, `Link` and
  `ExpiresAt`.
- `EmailTemplate.Render(EmailTemplateValues values)` returns the subject and both bodies with
  every placeholder replaced, HTML-encoding the values in the HTML body only.
- The kind is a Domain enum of its own (`Notifications.Domain/Templates/TemplateKind`). No Domain
  in this repo references its Sdk, so the Application maps it to and from the Sdk's
  `EmailTemplateKind`, and a test pins the two together by value and name (OQ11).
- `EmailTemplateDefaults` (Domain) holds the built-in subject and bodies for each kind, as
  `EmailTemplate` values that are never persisted. They are today's texts with
  `{{FirstName}}`, `{{Link}}` and `{{ExpiresAt}}` in place of the interpolations.
- Each kind's display name lives in the Application's mapping beside the kind: "Invitation" and
  "Password reset". The DTOs carry it as `Name`.
- No domain events: nothing consumes a template change.

Application:

- `GetEmailTemplates` and `GetEmailTemplate` read through a new `IReadDb`
  (`Notifications.Application/Database/IReadDb`, `EmailTemplateReadModel`), merged with the
  defaults.
- `UpdateEmailTemplate` creates the row or updates it. `RestoreDefaultEmailTemplate` deletes it.
  Both throw `NotFoundException` (404) for a kind that is not defined.
- The repository is the shared `IRepository<EmailTemplate, TemplateKind>`
  (`GetByIdAsync`, `AddAsync`, `Remove`) over the EF `Repository` base; no interface of its own.
  `AddWriteDbContext`'s `CommitUnitOfWorkBehavior` commits, after the gate.
- The message handlers read the row through `GetByIdAsync(kind)`, fall back to the default, and
  render.
- The route value `{kind}` binds through `HttpDataBinder`'s `Enum.TryParse(ignoreCase)`. A
  number binds too, and a value it cannot parse leaves `0`, so every handler checks
  `Enum.IsDefined` and answers as for an undefined kind.

**Migration (Notifications), reversible.** It adds the table `notifications.email_templates` with
the columns `kind` (int, PK), `subject` (varchar), `text_body` (text) and `html_body` (text,
null). `Down` drops it. Nothing is seeded, because the defaults live in code, and existing data
is untouched. It also brings the new read context (`NotificationsReadDbContext`), which owns no
migration.

**Migration (Access), reversible.** `AddEmailTemplateEntityType` inserts the Platform Admin's
`(role b1000000-...-000000000001, entity type 6, Write)` row into `access.role_access`, and
`Down` deletes it. As with `AddSubscriptionEntityType`, the deployment flushes the cache, or the
administrator's cached context lacks the grant for up to the hour's backstop.

**Configuration and deployment:**

- **Solution:** `Lumini.slnx` lists `src/Access/Kmg.Lumini.Access.Sdk.Gate` under `/src/Access/`
  and its test project under `/test/Access/`.

- **AppHost** (`src/Host/Kmg.Lumini.AppHost/AppHost.cs`):
  - `notificationsapi` gets `CallerToken__Issuer`, `CallerToken__Audience`
    (`lumini:notifications`) and `CallerToken__SigningKey`, plus
    `WithReference(accessApi).WaitFor(accessApi)`. It now reads cached user contexts, which
    Access's cache schema holds; `AddPostgresCache("notifications")` is already registered.
  - `platformbff` gets `WithReference(notificationsApi)`. `notificationsapi` already references
    the BFF's endpoint for `Frontend__BaseUrl`, so the two reference each other; neither waits
    for the other, and no `WaitFor` is added between them.
  - Access gets `CallerToken__AdditionalAudiences__1 = lumini:notifications`, and the comment
    above `AdditionalAudiences__0` names both callers.
  - The comments on `notificationsapi` ("It has no HTTP API, so nothing references it", "it
    caches nothing") are rewritten.
- **Pipelines.** The CD triggers (`pipelines/*.yml`, `paths.include`) and the PR-gate
  `path_filters` (`terraform/azure-devops/project/main.tf`, "the source of truth for the PR
  gate") list the code each service compiles against. They change together:
  - Customer and Notifications add `src/Access/Kmg.Lumini.Access.Sdk.Gate`, beside
    `src/Access/Kmg.Lumini.Access.Sdk`, so a change to the Gate rebuilds, gates and redeploys
    both. Their trigger comments name the Gate.
  - Platform adds `src/Notifications/Kmg.Lumini.Notifications.Sdk`, which Platform.Web now
    compiles against.
  - `Kmg.Lumini.Access.Sdk.Gate.UnitTests` lives under `test/Access` and runs in the Access CI,
    whose filters already cover `/src/Access/*` and `/test/Access/*`.
  - The Terraform change is applied before the PR's own gate can reflect it; until then the PR
    runs on today's filters, which already include Access, Customer and Notifications for the
    files this spec touches.
- **Dev values:**
  - `notifications-dev.yaml` gets `CallerToken__Audience`, `Services__accessapi__http__0` and
    the `caller-token` secret, and its ingress comment is rewritten.
  - `access-dev.yaml` gets `CallerToken__AdditionalAudiences__1`, and its comment names both
    callers.
  - `platform-dev.yaml` gets `Services__notificationsapi__http__0: "notifications:80"`.
- **Deployment order:** Access first, so the audience is accepted and the grant seeded. Then
  Notifications, then Platform. Deployed in another order, the pages answer 404, 403 or 500
  until the rest arrive; no email is affected.

## Acceptance

```
Kmg.Lumini.Notifications.Domain.UnitTests
- Create_ValidTemplate_StoresTheTrimmedSubjectAndTheBodies
- Create_EmptyOrWhitespaceSubject_Throws
- Create_SubjectWithALineBreak_Throws
- Create_SubjectOverTheLimitAfterTrimming_Throws
- Create_SubjectWithLinkOrEmail_Throws
- Create_SubjectWithAPlaceholderTwice_Throws
- Create_EmptyTextBody_Throws
- Create_TextBodyOverTheLimit_Throws
- Create_HtmlBodyOverTheLimit_Throws
- Create_UnknownPlaceholder_Throws
- Create_PlaceholderWithSpacesInside_Throws
- Create_PlaceholderInTheWrongCase_Throws
- Create_UnmatchedOpeningBraces_Throws
- Create_UnmatchedClosingBraces_Throws
- Create_TextBodyWithoutLink_Throws
- Create_HtmlBodyWithoutLink_Throws
- Create_EmptyOrWhitespaceHtmlBody_StoresNone
- Update_InvalidTemplate_ThrowsAndKeepsTheOldText
- Render_EveryPlaceholder_IsReplacedInEveryPart
- Render_HtmlBody_EncodesTheValues
- Render_SubjectAndTextBody_DoNotEncodeTheValues
- Render_PlaceholderUsedTwice_IsReplacedBothTimes
- Render_Email_IsTheRecipientAddress
- Render_ExpiresAt_IsFormattedInUtcWithTheInvariantCulture
- Render_LongestAllowedSubject_StaysUnderTheDeliveryColumnOf1000
- Defaults_EveryKind_HasADefault
- Defaults_EveryDefault_IsAValidTemplate
- Defaults_Invitation_RendersTodaysInvitationEmail
- Defaults_PasswordReset_RendersTodaysPasswordResetEmail

Kmg.Lumini.Notifications.Application.UnitTests
- SendInvitationEmail_NoStoredTemplate_RecordsTheDefaultRendering
- SendInvitationEmail_StoredTemplate_RecordsItsRendering
- SendInvitationEmail_InvalidRecipient_RecordsNothingAndReadsNoTemplate
- SendInvitationEmail_Link_PointsAtTheInvitationPageWithTheTokenInTheFragment
- SendPasswordResetEmail_NoStoredTemplate_RecordsTheDefaultRendering
- SendPasswordResetEmail_StoredTemplate_RecordsItsRendering
- SendPasswordResetEmail_InvalidRecipient_RecordsNothingAndReadsNoTemplate
- SendPasswordResetEmail_Link_PointsAtTheResetPageWithTheTokenInTheFragment
- SendInvitationEmail / SendPasswordResetEmail: the existing
  _ValidMessage_RecordsOneDeliveryToTheAddress and _InvalidAddress_RecordsNothingAndDoesNotThrow
  stay, given an empty repository
- GetEmailTemplates_NothingStored_ListsEveryKindAsNotCustomized
- GetEmailTemplates_OneStored_MarksOnlyThatKindCustomized
- GetEmailTemplate_NotStored_ReturnsTheDefault
- GetEmailTemplate_Stored_ReturnsTheStoredText
- GetEmailTemplate_UndefinedKind_ReturnsNull
- GetEmailTemplate_Any_ListsThePlaceholders
- UpdateEmailTemplate_NotStored_AddsARow
- UpdateEmailTemplate_Stored_ChangesTheRow
- UpdateEmailTemplate_InvalidTemplate_ThrowsAndStagesNothing
- UpdateEmailTemplate_UndefinedKind_ThrowsNotFound
- RestoreDefaultEmailTemplate_Stored_RemovesTheRow
- RestoreDefaultEmailTemplate_NotStored_DoesNothing
- RestoreDefaultEmailTemplate_UndefinedKind_ThrowsNotFound
- KindNames_EveryKind_HasADisplayName
- Requests_EveryTemplateRequest_RequiresEmailTemplatePermission
- Requests_EveryTemplateRequest_TargetsThePlatformRoot
- RequestAuthorizer_WriteWithMembershipAtTheRoot_Allows
- RequestAuthorizer_WriteWithMembershipBelowTheRoot_Refuses
- RequestAuthorizer_RootMemberWithWriteFromARoleDefinedBelow_Allows   (pins OQ14)
- RequestAuthorizer_ReadOnly_RefusesAnUpdate
- AddApplication_RegistersTheGate   (replaces AddApplication_RegistersNoAuthorizationBehavior)

Kmg.Lumini.Notifications.Infrastructure.UnitTests
- EmailTemplateConfiguration_Model_MapsTheTableInTheNotificationsSchema

Kmg.Lumini.Access.Application.UnitTests
- EntityTypeMirrorTests (existing) - covers EmailTemplate = 6 by id and name
- PlatformRoot_OrganizationId_EqualsOrganizationRootId

Kmg.Lumini.Access.Domain.UnitTests
- EntityTypeAccess_All_ContainsEmailTemplate

Kmg.Lumini.Access.Sdk.Gate.UnitTests (new; moved from Customer.Infrastructure.UnitTests)
- AccessSourcesTests (existing, every case, unchanged)
- ForwardCallerTokenHandlerTests (existing, every case, unchanged)
- AddAccessGateSources_RegistersBothSourcesAndTheForwardingHandler

Kmg.Lumini.Customer.Infrastructure.UnitTests
- AddInfrastructure_RegistersTheAccessGateSources

Kmg.Lumini.Platform.Bff.UnitTests
- ProxyRoutes_EmailTemplates_GoToTheNotificationsCluster

Kmg.Lumini.Platform.Web.UnitTests
EntityRoutesTests / EntityPageModelTests (existing, updated to the string key)
- Detail_GuidKey_FormatsAsBefore
- Detail_StringKey_IsTheSegment
- RedirectWithoutWrite_EditWithAStringKey_GoesToTheDetail
EmailTemplateFormTests
- FromDto_Always_CopiesTheThreeFields
- ToCommand_EmptyOrWhitespaceHtmlBody_SendsNone
- CanRestoreDefault_OnlyForACustomizedTemplateWithWrite
- TryParseKind_MemberName_ReturnsTheKind
- TryParseKind_UnknownValue_ReturnsFalse
EmailTemplateMessagesTests
- ForList_Forbidden_SaysTheCallerMayNotSeeTemplates
- ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded
- ForRead_ForbiddenOrNotFound_DoesNotSayWhich
- ForSave_WithAServiceMessage_ShowsIt
- ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved
- ForRestoreDefault_WithNoServiceMessage_SaysItCouldNotBeRestored
```

Platform.Web tests the plain-C# form and message classes, as for every other entity
(`Subscriptions/SubscriptionFormTests`, `SubscriptionMessagesTests`), with the same
`ForSave(string? serviceMessage)` shape and the same test naming. The repo has no component
test library, so the page's markup is checked by running.

`Kmg.Lumini.Notifications.Application.UnitTests` also gets
`TemplateKind_MirrorsEmailTemplateKind_ByValueAndName`. That project already sees both the Domain
and the Sdk.

Checked by running, not by unit tests:

- With the AppHost, Platform Admin edits the invitation template and invites a user. Mailpit
  shows the edited text with the values filled in. "Restore default" brings back today's text.
- An administrator whose membership is below the root and whose role holds `EmailTemplate`
  `Write` gets 403 from `/api/email-templates`, and sees the `ForList` refusal on the page.
- `/email-templates/Invitation/edit` opened without `Write` goes to the detail page; an
  existing entity's URLs (`/subscriptions/{id}`) are unchanged.
- Notifications' facts reach Access with the forwarded token: no 500 on the pages.
- Both migrations' `Down` scripts, run in a transaction that is rolled back (memory note:
  `dotnet ef database update` looks in `public`).

## Plan

The work goes inside out, Access first, then Notifications, then Platform. Every commit builds,
its tests pass, and the running system stays usable between commits: no email changes until
task 9 switches the handlers, and that task's defaults render today's text exactly.

- **Flags:**
  - **Migrations:**
    - task 1: `AddEmailTemplateEntityType` (Access), reversible. It seeds the Platform Admin's
      grant.
    - task 8: `AddEmailTemplates` (Notifications), reversible.
  - **Published SDK contract changes**, all additive:
    - task 1 adds `EntityType.EmailTemplate = 6` to `BuildingBlocks.Sdk`;
    - task 2 adds `PlatformRoot` to `BuildingBlocks.Sdk`;
    - task 10 fills `Notifications.Sdk`, empty until then.
  - **New project:** task 4 adds `Kmg.Lumini.Access.Sdk.Gate` and its test project, and moves
    code and tests out of Customer.
  - **Deployment order:** Access (tasks 1 and 3) before Notifications (tasks 11 and 14), then
    Platform (tasks 15 to 17). Deployed out of order, the template pages answer 401, 403 or 500
    until the rest arrive; no email is affected. The first deploy after task 1 flushes the user
    context cache, as for `AddSubscriptionEntityType`.
  - **Pipelines and Terraform:** tasks 4, 11 and 17 change CD triggers in `pipelines/*.yml` and
    PR-gate `path_filters` in `terraform/azure-devops/project/main.tf`. The Terraform change
    takes effect only when applied, after merge.
- **Why Notifications' write-side persistence (task 8) comes before its handlers (task 9).**
  The handlers take `IRepository<EmailTemplate, TemplateKind>` from task 9 on. If its
  registration and table came later, every email between the two commits would fail to resolve
  its handler. Task 8 needs only the Domain.
- **Why the gate (task 11) needs the contracts (task 10).** Its `RequestAuthorizer` tests judge a
  real template request.
- **Why the read side and the write side are two tasks (12, 13).** The queries bring a read
  context and a read model; the commands bring only handlers. Each stands on its own.
- **Why `EntityPage`'s key changes on its own (task 16).** It touches every existing entity
  page. A commit that keeps every URL and every test green, before any template page exists,
  shows that.
- **Docs.** The code comments named in outcome 12 change in the task that makes them false.
  The architecture docs (01, 02, 03, 05, 06, 10, 11) change at close-out, when `/implement`
  moves the spec's durable rules into `docs/Architecture/`.

## Tasks

- [x] 1. BuildingBlocks.Sdk + Access: the `EmailTemplate` catalog entry and the Platform Admin's
  grant.
  - `EntityType.EmailTemplate = 6`; `EntityTypeAccess.EmailTemplate` (id 6) in `All`.
  - Access.Infrastructure: migration `AddEmailTemplateEntityType`, from
    `RoleAccessConfiguration.HasData`; `Down` deletes the row.
  - **Migration. SDK contract added.**
  Tests:
  - Access.Domain.UnitTests: `EntityTypeAccess_All_ContainsEmailTemplate`
  - Access.Application.UnitTests: `EntityTypeMirrorTests` (existing, unchanged, covers id 6)
- [x] 2. BuildingBlocks.Sdk: `PlatformRoot.OrganizationId`, and `IOrganizationScopedRequest`
  reworded to "names the organization it acts in".
  - **SDK contract added.**
  Tests (Access.Application.UnitTests):
  - `PlatformRoot_OrganizationId_EqualsOrganizationRootId`
- [x] 3. Access.Api + AppHost + values: Access accepts the `lumini:notifications` audience.
  - `Authorization.cs`: `NotificationsAudience` and a second `AcceptsAudienceAttribute`; remarks
    name both callers.
  - `AppHost.cs` `CallerToken__AdditionalAudiences__1`, `access-dev.yaml` likewise, comments
    in both.
  - No unit test: an Api endpoint's metadata (`08-Testing-Strategy.md`). Checked by running in
    task 14.
  - **Deploy before Notifications' gate.**
- [x] 4. Access.Sdk.Gate: the Access-backed gate sources move out of Customer into a shared
  project.
  - New `src/Access/Kmg.Lumini.Access.Sdk.Gate` with `AddAccessGateSources`, the four classes
    moved unchanged, `InternalsVisibleTo`; new `test/Access/Kmg.Lumini.Access.Sdk.Gate.UnitTests`
    with the two test classes moved unchanged.
  - Customer.Infrastructure calls `AddAccessGateSources(AccessAddress)` and drops its
    `Authorization/` folder, its `Access.Sdk` reference and its ASP.NET framework reference.
  - `Lumini.slnx` under `/src/Access/` and `/test/Access/`; `pipelines/customer.yml` trigger and
    Terraform `customer.path_filters` add the Gate.
  - **New project. Pipelines and Terraform.**
  Tests:
  - Access.Sdk.Gate.UnitTests: `AccessSourcesTests` and `ForwardCallerTokenHandlerTests`
    (existing, every case); `AddAccessGateSources_RegistersBothSourcesAndTheForwardingHandler`
  - Customer.Infrastructure.UnitTests: `AddInfrastructure_RegistersTheAccessGateSources`
- [x] 5. Notifications.Domain: `TemplateKind` and `EmailTemplate` with its validation.
  - `Create`, `Update`, `Placeholders`, `SubjectMaxLength`, `BodyMaxLength`, as outcome 3 and
    OQ12 say.
  Tests (Notifications.Domain.UnitTests):
  - `Create_ValidTemplate_StoresTheTrimmedSubjectAndTheBodies`
  - `Create_EmptyOrWhitespaceSubject_Throws`
  - `Create_SubjectWithALineBreak_Throws`
  - `Create_SubjectOverTheLimitAfterTrimming_Throws`
  - `Create_SubjectWithLinkOrEmail_Throws`
  - `Create_SubjectWithAPlaceholderTwice_Throws`
  - `Create_EmptyTextBody_Throws`
  - `Create_TextBodyOverTheLimit_Throws`
  - `Create_HtmlBodyOverTheLimit_Throws`
  - `Create_UnknownPlaceholder_Throws`
  - `Create_PlaceholderWithSpacesInside_Throws`
  - `Create_PlaceholderInTheWrongCase_Throws`
  - `Create_UnmatchedOpeningBraces_Throws`
  - `Create_UnmatchedClosingBraces_Throws`
  - `Create_TextBodyWithoutLink_Throws`
  - `Create_HtmlBodyWithoutLink_Throws`
  - `Create_EmptyOrWhitespaceHtmlBody_StoresNone`
  - `Update_InvalidTemplate_ThrowsAndKeepsTheOldText`
- [x] 6. Notifications.Domain: `EmailTemplateValues` and `EmailTemplate.Render`.
  Tests (Notifications.Domain.UnitTests):
  - `Render_EveryPlaceholder_IsReplacedInEveryPart`
  - `Render_HtmlBody_EncodesTheValues`
  - `Render_SubjectAndTextBody_DoNotEncodeTheValues`
  - `Render_PlaceholderUsedTwice_IsReplacedBothTimes`
  - `Render_Email_IsTheRecipientAddress`
  - `Render_ExpiresAt_IsFormattedInUtcWithTheInvariantCulture`
  - `Render_LongestAllowedSubject_StaysUnderTheDeliveryColumnOf1000`
- [x] 7. Notifications.Domain: `EmailTemplateDefaults`, today's two emails with placeholders.
  - The rendering tests compare with today's `Compose` output, copied literally, since the Domain
    test project does not see the Application.
  Tests (Notifications.Domain.UnitTests):
  - `Defaults_EveryKind_HasADefault`
  - `Defaults_EveryDefault_IsAValidTemplate`
  - `Defaults_Invitation_RendersTodaysInvitationEmail`
  - `Defaults_PasswordReset_RendersTodaysPasswordResetEmail`
- [x] 8. Notifications.Infrastructure: the `email_templates` table and the template repository.
  - `EmailTemplateConfiguration`, the `DbSet` on `NotificationsWriteDbContext`,
    `EmailTemplateRepository : Repository<EmailTemplate, TemplateKind>` registered as
    `IRepository<EmailTemplate, TemplateKind>`, migration `AddEmailTemplates`.
  - **Migration.**
  Tests (Notifications.Infrastructure.UnitTests):
  - `EmailTemplateConfiguration_Model_MapsTheTableInTheNotificationsSchema`
- [x] 9. Notifications.Application: the two email handlers render from the stored template or the
  default.
  - `SendInvitationEmail` and `SendPasswordResetEmail` take the repository and render;
    `InvitationEmail`, `PasswordResetEmail` and their tests are deleted.
  Tests (Notifications.Application.UnitTests):
  - `SendInvitationEmail_NoStoredTemplate_RecordsTheDefaultRendering`
  - `SendInvitationEmail_StoredTemplate_RecordsItsRendering`
  - `SendInvitationEmail_InvalidRecipient_RecordsNothingAndReadsNoTemplate`
  - `SendInvitationEmail_Link_PointsAtTheInvitationPageWithTheTokenInTheFragment`
  - `SendPasswordResetEmail_NoStoredTemplate_RecordsTheDefaultRendering`
  - `SendPasswordResetEmail_StoredTemplate_RecordsItsRendering`
  - `SendPasswordResetEmail_InvalidRecipient_RecordsNothingAndReadsNoTemplate`
  - `SendPasswordResetEmail_Link_PointsAtTheResetPageWithTheTokenInTheFragment`
  - the existing `_ValidMessage_RecordsOneDeliveryToTheAddress` and
    `_InvalidAddress_RecordsNothingAndDoesNotThrow` of both handlers, given an empty repository
- [x] 10. Notifications.Sdk: the email template contracts.
  - `INotificationsApi`, `IEmailTemplateApi` with `EmailTemplateEndpoints`, `ConfigureSdk`,
    `EmailTemplateKind`, the two DTOs, the two queries and the two commands with
    `RequiresPermission` and the explicit `TargetOrganizationId`; csproj comment rewritten.
  - **SDK contract added.**
  Tests (Notifications.Application.UnitTests):
  - `Requests_EveryTemplateRequest_RequiresEmailTemplatePermission`
  - `Requests_EveryTemplateRequest_TargetsThePlatformRoot`
  - `TemplateKind_MirrorsEmailTemplateKind_ByValueAndName`
- [x] 11. Notifications.Application + Infrastructure: the authorization gate, with facts from
  Access.
  - `AddApplication` registers the gate and Notifications' `TargetOrganizations` (`[]`);
    Infrastructure references the Gate project and calls `AddAccessGateSources`.
  - AppHost: `notificationsapi` `WithReference(accessApi).WaitFor(accessApi)`;
    `notifications-dev.yaml` `Services__accessapi__http__0`. Comments in `ConfigureApplication`,
    `ConfigureInfrastructure` and the AppHost rewritten.
  - `pipelines/notifications.yml` trigger and Terraform `notifications.path_filters` add the
    Gate.
  - **Pipelines and Terraform. Deploy after task 3.**
  Tests (Notifications.Application.UnitTests):
  - `AddApplication_RegistersTheGate` (replaces `AddApplication_RegistersNoAuthorizationBehavior`)
  - `RequestAuthorizer_WriteWithMembershipAtTheRoot_Allows`
  - `RequestAuthorizer_WriteWithMembershipBelowTheRoot_Refuses`
  - `RequestAuthorizer_RootMemberWithWriteFromARoleDefinedBelow_Allows`
  - `RequestAuthorizer_ReadOnly_RefusesAnUpdate`
- [x] 12. Notifications.Application + Infrastructure: reading the templates.
  - `IReadDb` and `EmailTemplateReadModel`; `NotificationsReadDbContext` registered with
    `AddReadDbContext`; the kind mapping with display names; `GetEmailTemplates` and
    `GetEmailTemplate`.
  Tests (Notifications.Application.UnitTests):
  - `GetEmailTemplates_NothingStored_ListsEveryKindAsNotCustomized`
  - `GetEmailTemplates_OneStored_MarksOnlyThatKindCustomized`
  - `GetEmailTemplate_NotStored_ReturnsTheDefault`
  - `GetEmailTemplate_Stored_ReturnsTheStoredText`
  - `GetEmailTemplate_UndefinedKind_ReturnsNull`
  - `GetEmailTemplate_Any_ListsThePlaceholders`
  - `KindNames_EveryKind_HasADisplayName`
- [x] 13. Notifications.Application: changing a template and restoring its default.
  Tests (Notifications.Application.UnitTests):
  - `UpdateEmailTemplate_NotStored_AddsARow`
  - `UpdateEmailTemplate_Stored_ChangesTheRow`
  - `UpdateEmailTemplate_InvalidTemplate_ThrowsAndStagesNothing`
  - `UpdateEmailTemplate_UndefinedKind_ThrowsNotFound`
  - `RestoreDefaultEmailTemplate_Stored_RemovesTheRow`
  - `RestoreDefaultEmailTemplate_NotStored_DoesNothing`
  - `RestoreDefaultEmailTemplate_UndefinedKind_ThrowsNotFound`
- [x] 14. Notifications.Api: the first HTTP API, `/api/email-templates`.
  - `ConfigureApi` with `AddApi` (`AddEndpoints`, `AddCallerAuthentication`) and `UseApi`;
    `Endpoints/EmailTemplates.cs` with `MediateGet`/`MediatePut`/`MediateDelete`; `Program.cs`
    and the csproj comment rewritten.
  - AppHost: `notificationsapi` `CallerToken__Issuer`, `__Audience` (`lumini:notifications`),
    `__SigningKey`. `notifications-dev.yaml`: `CallerToken__Audience`, the `caller-token` secret,
    the ingress comment.
  - No unit test: endpoint mapping (`08-Testing-Strategy.md`). Checked by running: the API
    answers through Access's facts with no 500.
  - **Deploy after task 3.**
- [x] 15. Platform.Bff + AppHost: the `notifications` cluster and the `email-templates` route.
  - `appsettings.json` route `notifications-email-templates` and cluster `notifications`;
    `platformbff` `WithReference(notificationsApi)` with no `WaitFor`;
    `platform-dev.yaml` `Services__notificationsapi__http__0`.
  Tests (Platform.Bff.UnitTests):
  - `ProxyRoutes_EmailTemplates_GoToTheNotificationsCluster`
- [x] 16. Platform.Web: `EntityPage` keyed by a string, every existing URL unchanged.
  Tests (Platform.Web.UnitTests, `EntityRoutesTests` / `EntityPageModelTests` updated):
  - `Detail_GuidKey_FormatsAsBefore`
  - `Detail_StringKey_IsTheSegment`
  - `RedirectWithoutWrite_EditWithAStringKey_GoesToTheDetail`
- [x] 17. Platform.Web: the email template list and detail pages.
  - Reference `Notifications.Sdk` and `AddNotificationsSdk<SessionTokenHandler>`;
    `EmailTemplates/` with the list page, the detail/edit page, `EmailTemplateForm`,
    `EmailTemplateMessages`, the Restore default `Dialog`; the `NavMenu` entry.
  - `pipelines/platform.yml` trigger and Terraform `platform.path_filters` add
    `Notifications.Sdk`.
  - **Pipelines and Terraform.**
  Tests (Platform.Web.UnitTests):
  - `FromDto_Always_CopiesTheThreeFields`
  - `ToCommand_EmptyOrWhitespaceHtmlBody_SendsNone`
  - `CanRestoreDefault_OnlyForACustomizedTemplateWithWrite`
  - `TryParseKind_MemberName_ReturnsTheKind`
  - `TryParseKind_UnknownValue_ReturnsFalse`
  - `ForList_Forbidden_SaysTheCallerMayNotSeeTemplates`
  - `ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded`
  - `ForRead_ForbiddenOrNotFound_DoesNotSayWhich`
  - `ForSave_WithAServiceMessage_ShowsIt`
  - `ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved`
  - `ForRestoreDefault_WithNoServiceMessage_SaysItCouldNotBeRestored`

The checks under Acceptance's "Checked by running" are done once, after task 17, before
close-out.

Run on 2026-10-13, after task 17:

- Done: the AppHost starts every resource. Notifications applies `AddEmailTemplates`, and
  `/api/email-templates` through the BFF reaches Notifications' gate: unauthenticated, it
  answers `unauthorized` ("The request carries no identity"), not 404 or 500.
- Done: both migrations' `Down` scripts (`dotnet ef migrations script` from each migration back
  to the one before it), run against the local database in a transaction that was rolled back.
  `AddEmailTemplates` drops `notifications.email_templates`; `AddEmailTemplateEntityType`
  deletes the Platform Admin's `(6, Write)` row; each removes its own history row.
- Not done, by the user's decision: the signed-in checks - Platform Admin editing and restoring
  the invitation template with the email in Mailpit, the 403 for an administrator whose
  membership is below the root, the `/edit` redirect without `Write`, and the facts reaching
  Access with the forwarded token on a cache miss.

## Open questions

1. **Scope of a template.** The draft has one template per kind for the whole platform, judged
   at the Platform root, with a list page that is an exception to the list page rule. The
   alternative is a template per organization, with the nearest ancestor's or the default as the
   fallback, or one per application. Either needs Access to add the organization or the
   application to `UserInvitedMessage` and `PasswordResetRequestedMessage`, and whichever
   organization an invited user belongs to would need deciding. Is platform-wide enough?
   **Answer (2026-10-13):** one template per kind for the whole platform, judged at the Platform root; the list page is the recorded exception. Per-organization or per-application templates would be a later spec.
2. **Who may edit.** The draft adds a catalog entry `EmailTemplate` (id 6) and accepts only
   rights that apply at the Platform root. The alternatives are to reuse an existing entry (for
   example `Application` `Write`), or to accept a grant anywhere in the tree. Is a new entry,
   gated at the root, right?
   **Answer (2026-10-13):** a new catalog entry `EmailTemplate` (id 6), gated at the Platform root. Reusing another entry would mix unrelated rights.
3. **Placeholders.** The draft has `{{FirstName}}`, `{{Link}}` and `{{ExpiresAt}}`, which is
   what the messages already carry; `{{Email}}` would be free too. "Placeholders for the user's
   data" may mean more, such as `{{LastName}}` or the organization, and each of those needs an
   Access message change (see Out of scope). Is this set enough for now, and should `{{Email}}`
   be in it?
   **Answer (2026-10-13):** `{{FirstName}}`, `{{Email}}`, `{{Link}}` and `{{ExpiresAt}}`. `{{Email}}` is added: the message already carries it.
4. **Syntax and engine.** The draft uses `{{Name}}` with plain substitution, no logic, written
   in-house and validated on save. A library (Scriban or Fluid, both free) would add conditions
   and loops at the cost of a dependency, and of templates that can fail at render time. Is
   plain substitution right?
   **Answer (2026-10-13):** plain `{{Name}}` substitution, in-house, validated on save; no template library.
5. **The HTML body.** The draft lets the administrator write the HTML, sent as written, with
   only the values encoded. The administrator is trusted, holding `Write` at the root. The
   alternatives are to edit only the text and generate the HTML from it (paragraphs, and the link
   as an anchor), or to drop HTML. Which?
   **Answer (2026-10-13):** the administrator writes the HTML, sent as written, with only the values encoded. Generating it from the text would change today's HTML, and outcome 4 promises that unedited mail reads as today.
6. **Where the default lives.** The draft keeps it in code: a row is stored only for an
   overridden kind, and "Restore default" deletes the row. The alternative seeds both rows in
   the migration, which needs no fallback but leaves "Restore default" with nothing to restore
   from. Is the in-code default right?
   **Answer (2026-10-13):** in code; a row exists only for an overridden kind, and "Restore default" deletes it.
7. **Concurrent edits.** The draft says the last write wins, as for roles. The alternative is a
   concurrency token, so a stale Save answers 409. Which?
   **Answer (2026-10-13):** the last write wins, as for roles.
8. **Customer's Access-backed sources.** `ForwardCallerTokenHandler`,
   `AccessUserContextSource`, `AccessOrganizationAncestrySource` and `AccessCall` (139 lines in
   `Customer.Infrastructure/Authorization/`) are needed by Notifications as well. BuildingBlocks
   cannot reference `Access.Sdk`. Should Notifications copy them, as the draft assumes, or should
   this spec move them into a shared project first, such as an `Access.Sdk` extension or a new
   `BuildingBlocks.Authorization.Access`?
   **Answer (2026-10-13):** move them into a shared project in this spec, not copy them: two copies of security code drift. `Access.Sdk` cannot hold them (it references only `BuildingBlocks.Sdk`, and they need `BuildingBlocks.Application` and ASP.NET), so they go into a new project in the Access zone - outcome 11. It was agreed as `Access.Sdk.Authorization`; the spec names it `Access.Sdk.Gate`, because `Access.Sdk` already has an `Authorization` namespace.
9. **Limits.** Proposed: `SubjectMaxLength` 200 and `BodyMaxLength` 20,000 characters for each
   body. Are they acceptable?
   **Answer (2026-10-13):** yes: subject 200, each body 20,000 characters.
10. **Preview or test email.** Left out. Should the edit page show a rendering with sample
    values, or send a test email to the editor? Either is small, but the test email is a new
    send path.
    **Answer (2026-10-13):** neither in this spec. A client-side preview with sample values is cheap if wanted later; a test email is a new send path.
11. **Where `EmailTemplateKind` lives.** The Domain would use the Sdk enum, but in this repo a
    Domain does not reference its Sdk. Either the Domain has its own kind and the Application
    maps it, as Access does with `EntityTypeAccess` and `EntityType`, or the kind becomes an int
    in the Domain. The draft takes a Domain enum of its own, mirrored by a test. Agreed?
    **Answer (2026-10-13):** yes: a Domain enum of its own, mapped by the Application and pinned by a mirror test.

Raised by the spec review (2026-10-13):

12. **Placeholders in the subject.** A 200-character subject made of `{{Email}}` or `{{Link}}`, or
    of a repeated `{{FirstName}}` (up to 200 characters each), renders past the 1000-character
    `email_deliveries.subject` column; the insert then fails inside the message handler and the
    message goes to the dead-letter queue. Restrict the subject, cap the rendered subject, or
    widen the column?
    **Answer (2026-10-13):** restrict the subject: no `{{Link}}` or `{{Email}}`, and
    `{{FirstName}}` and `{{ExpiresAt}}` at most once each. A link in a subject is no use, and the
    bound is then provable on save.
13. **The key of `EntityPage`.** `EntityRoutes`, `EntityPageModel` and the `{Id:guid}` routes take
    a `Guid`; a template is keyed by its kind. Generalize the key, or build the template pages by
    hand?
    **Answer (2026-10-13):** generalize the key to a string, keeping every existing URL; the
    "edit without `Write` goes to the detail" rule then stays in one place.
14. **A root member holding a role defined below the root.** The gate scopes by membership, and
    a role below the root counts while the active organization is on its branch. Such a member
    passes the root check. Accept, or also require the role's organization to be the root?
    **Answer (2026-10-13):** accept. Only a holder of `EmailTemplate` `Write` can create such a
    role (`GrantGuard`), and the membership is still at the root. A test pins it.
