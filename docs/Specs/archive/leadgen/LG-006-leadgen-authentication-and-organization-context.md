# LG-006 - LeadGen authentication and organization context

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Draft review:** Ready for `/plan` (2026-11-03); spec-reviewer and independent technical review found no open findings.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGen.Web, Platform.Bff, Access.Sdk, BuildingBlocks, Host, deployment, RepoLint
- **Depends on:** Implemented LG-001..LG-005
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/06-Orchestration.md, docs/Architecture/07-CICD-Pipelines.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: authentication, shared persistence ownership, service admission and deployment
cross service boundaries. LG-007 supplies the search UI after this authenticated edge.

## Problem

`src/LeadGen/Kmg.Lumini.LeadGen.Bff/Program.cs` serves a public WASM placeholder, with
no session, application configuration, Access client or proxy. LeadGen.Web has no auth
state or organization switcher. Access already seeds the LeadGen application and
LeadGenSearch already authorizes searches by organization (LG-001, LG-005).

Platform's auth and organization UI are local to `src/Platform/`. Its
`Kmg.Lumini.Platform.Bff.Infrastructure` owns the shared `bff` session schema, while
`GetApplicationExistsQuery` admits only service `platform`. `Rules.IsActiveSpec` recognizes
`docs/Specs/` but not the owner's new LeadGen spec directory.

## Outcome

Each R number identifies one rule; Acceptance refers to these numbers.

1. **R1 - Application entry.** Use Platform's sign-in behavior with
   `Bff:ApplicationId=a2000000-0000-0000-0000-000000000003`. A Platform-only membership
   does not admit its user to LeadGen (LG-DEC-01; Architecture 05, *Sign-in and the session*).
2. **R2 - Session boundary.** Apply Platform's session lifecycle unchanged, including
   application isolation, revocation and forced-password gating; see the same section
   and `Platform.Bff/Auth/ConfigureAuth.cs`. Retain its no-cookie and token-loss rules.
3. **R3 - Account flows.** Apply Platform's invitation acceptance, forgot/reset password
   and change-password behavior unchanged, including status masking and rate limits.
   The enabled endpoint subset is in Contracts; email link routing remains in Notifications.
4. **R4 - Product readiness.** Resolve context through `IUserApi.GetCurrentAsync`;
   this slice's readiness requires Search Read, including Write. A member without it
   uses `/no-access` and the switcher. LG-009 explicitly expands this baseline to
   Search Read OR Lead Read when Lead pages exist, as LG-DEC-11 requires.
5. **R5 - Context loading failure.** A failed context load exposes a retryable error,
   retains a live token and enables no product action; a missing application membership
   offers no organization switcher.
6. **R6 - Organization switching.** Adapt Platform's switcher unchanged except for the
   application-specific keys in Domain. Access acceptance precedes session movement;
   a successful move reloads this and other tabs, while failed/no-op switches preserve
   context (Architecture 05, *The organization switcher*; LG-DEC-12).
7. **R7 - Proxy boundary.** Admit exactly the method/path pairs in Contracts. Replace
   the browser bearer with a destination-audience caller token from the session; strip
   it even when anonymous. Unknown/wrong-method `/api/*` requests never reach the SPA.
8. **R8 - Startup identity.** Use Platform's `ApplicationCheck` behavior as service
   `leadgen`, admitted explicitly by Access; reject missing application/connection settings.
   Keep startup service-token and person-token clients separate.
9. **R9 - Credential delivery.** LeadGen BFF Access SDK clients do not replay credential
   requests automatically. Remove their inherited resilience handlers as in Contracts;
   retain ApplicationCheck's explicit retry/deadline loop. Platform's behavior is unchanged.
10. **R10 - Search transport.** The `leadgensearch` proxy has a 180-second activity timeout
    for the backend's 120-second default; it adds no POST replay. LG-007 sets 210 seconds
    on its browser Search client. Changed deadlines require corresponding outer margins;
    an activity timeout is not a total transaction deadline.
    Before pilot search is enabled, the release operator verifies installed Traefik and
    effective ingress/upstream deadlines: finite outer response/header deadlines must
    allow at least 240 seconds, or an intentional unlimited setting is recorded. This
    is a proposed operational margin, not measured performance. Verify a delayed response
    through the actual route with a controlled test, without a paid provider call.
11. **R11 - Shared persistence.** Both BFFs use the single extracted infrastructure owner
    described in Domain; the existing schema, migration history and valid Platform sessions
    survive the move. No replacement initial migration is applied.
12. **R12 - Browser isolation.** Token storage and switch broadcasts use LeadGen-specific
    keys in Domain, with Platform's keys untouched. No provider content enters browser storage.
13. **R13 - Composition and hosting.** The LeadGen BFF receives the application identity,
    shared session connection and service discovery settings in Domain. Keep the existing
    CSP/static hosting/noindex behavior, same-origin SDK calls and English shell. Before
    LG-007 lands, authenticated `/` shows organization context and sign-out.
14. **R14 - Deployed TLS.** Deployed credential/bearer flows require a certificate trusted
    by supported pilot browsers. Before accepting deployed credentials/session bearers,
    the release operator supplies an existing Kubernetes TLS Secret through
    `ingress.tls.secretName`, verifies hostname/SAN, chain and browser trust, and records
    the Secret reference and provisioning/renewal owner. These are pre-pilot deployment
    inputs, not prerequisites for planning, implementation or local development. Do not
    invent a Secret/person or treat the current empty value/self-signed certificate as
    a passed verification.
15. **R15 - Build coverage.** LeadGen CI/deploy triggers and Terraform branch-policy filters
    include its new shared/SDK dependencies and their relevant unit tests, as Architecture 07,
    *Path-scoped triggers* and *Merge gating* require.
16. **R16 - Spec discovery.** RepoLint recognizes new `docs/LeadGen/specs/LG-NNN-*.md`
    drafts for budget enforcement, excludes `.copy.md`, and retains legacy recognition.

## Out of scope

- Search pages: LG-007; Leads, enrichment, filters, rerun and creator display: later slices.
- Membership, role and organization administration: Platform. No self-sign-up or cross-product SSO.
- Wider auth/UI framework extraction, new permission dimensions or changes to membership reach.
- Quant's cached `ApplicationContext(Settings)`: authentication needs no settings-cache reader.
- Changes to Platform's public auth behavior, session schema or email link destination policy.

## Contracts

**R1-R3, R6.** Adapt `Platform.Bff/Auth/AuthEndpoints.cs` JSON request/response contracts
and status handling, enabling only GET `/auth/session` and POST `/auth/sign-in`,
`/auth/sign-out`, `/auth/change-password`, `/auth/active-organization`, `/auth/invitation`,
`/auth/forgot-password`, `/auth/reset-password`. The existing nested DTO definitions are
the contract reference; do not re-specify their fields. Omit change-email and admin
set-password endpoints. Apply `MustChangePasswordGate` to this subset as Platform does.

Corresponding client routes and `AuthGate` transitions follow Platform's
`Pages/SignIn.razor`, `ChangePassword.razor`, `Invitation.razor`, `ForgotPassword.razor`,
`ResetPassword.razor` and `NoAccess.razor`. The readiness difference is R4.

**R7.** Configure distinct method/path YARP matches; no wildcard descendants:

| Methods | Path | Cluster / destination |
| --- | --- | --- |
| GET | `/api/users/me` | `access` / `http://accessapi` |
| GET | `/api/users/me/organizations` | `access` |
| GET | `/api/users/me/organizations/children` | `access` |
| GET | `/api/users/me/organizations/{organizationId:guid}/path` | `access` |
| GET | `/api/users/me/organizations/search` | `access` |
| GET, POST | `/api/searches` | `leadgensearch` / `http://leadgensearchapi` |
| GET | `/api/searches/{id:guid}` | `leadgensearch` |

Audiences follow `CallerTokenAudience.For(clusterId)`. The incoming session bearer never
leaves the BFF. Apply Platform's `/api/{**path}` non-HTML 404 fallback; a matched route
with a wrong method may answer 405 but cannot forward. Internal Access resources
`credentials`, `authorization`, `active-organization` and application-exists remain unproxied.

**R8.** Add `[AllowsService("leadgen")]` alongside `platform` on
`Access.Sdk/Applications/Queries/GetApplicationExistsQuery.cs`; people and unrelated
services remain refused. Caller-token claims and service DTO shapes are unchanged.

**R9.** Add non-breaking configuration overloads (existing signatures remain):

```csharp
// BuildingBlocks.Sdk.HttpClient.HttpClientConfiguration
IServiceCollection AddApiHttpClientsFor<TIClient>(
    this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure);
IServiceCollection AddApiHttpClientsFor<TIClient, TDelegatingHandler>(
    this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure);
// Access.Sdk.ConfigureSdk
IServiceCollection AddAccessSdk<TDelegatingHandler>(
    this IServiceCollection services, string baseUrl, Action<IHttpClientBuilder> configure);
```

Preserve existing generic constraints, Refit settings and resource base-address resolution.
Invoke the callback once per registered resource client, after the optional delegating
handler is attached. The Access wrapper forwards to that helper. LeadGen BFF's caller
Access registration uses `configure: client => client.RemoveAllResilienceHandlers()`;
keep service discovery. `Host/ServiceDefaults/Extensions.cs` currently adds standard
resilience to factory clients, so merely omitting an explicit retry policy is insufficient.
The separately named startup-check client retains its existing configuration.

LeadGen.Web uses `AddAccessSdk<SessionTokenHandler>` at its own origin. Search browser
registration is LG-007; no second registration or shared timeout default is introduced here.

## Domain

No new business aggregate, domain event or message. Organization ownership, role activation,
membership reach and active-only lists remain as Architecture 11, *Deciding*, *Memberships
and the active organization*, *Scoping what is read*. Only the following implementation
boundaries change:

- **R11:** Move `src/Platform/Kmg.Lumini.Platform.Bff.Infrastructure/` into proposed
  `src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Bff.Infrastructure/`: context, sessions,
  factory, configuration, Data Protection and migrations together. Update both consumers,
  namespaces, test references and `Lumini.slnx`; remove the vacated project. Preserve
  `bff`, its tables/columns, migration IDs/history table, connection name `bff`, Data
  Protection application name `Kmg.Lumini` and existing hashes. There is one context and
  migration owner; no DDL/data migration is intended. A coordinated binary rollback reads
  the same schema. Verify discovery against both existing and empty databases.
- **R2-R6:** Adapt Platform's local `Auth/`, switcher, tree/dialog helpers and owned scripts
  into LeadGen namespaces; reuse BuildingBlocks APIs. Reference neither Platform.Web nor
  the executable Platform BFF. A configurable shared auth/UI framework is outside this spec.
- **R12:** Use `lumini.leadgen.session` and `lumini.leadgen.activeOrganization` consistently
  in the token store, broadcast and listener; leave Platform keys unchanged.
- **R13:** In `src/Host/Kmg.Lumini.AppHost/AppHost.cs`, wire `leadgenbff` to `bffDb`,
  `accessApi` and `leadGenSearchApi`, with dependency waits as Platform's BFF uses. Set the
  LeadGen application ID, `CallerToken:ServiceName=leadgen` and existing signing settings;
  add `lumini:leadgen` to Access's configured service issuers. In LeadGen dev values mount
  `bff-db` and `caller-token`, set `Services__accessapi__http__0=access:80` and
  `Services__leadgensearchapi__http__0=leadgensearch:80`; update Access's issuer allowlist
  there too. No signing key, credential or Places key reaches WASM configuration.
- **R10,R14:** Use the existing chart's `ingress.host`, `ingress.tls.enabled` and
  `ingress.tls.secretName` inputs. Effective controller timeouts and certificate trust
  are external deployment facts; document inspection and pilot checks in
  `docs/Selfhosted/01-K3s-Deployment.md` at implementation. Add no unsupported app-chart
  timeout annotation/value and do not make unit fixtures claim to validate live TLS.
- **R15:** Update `pipelines/leadgen-ci.yml`, `pipelines/leadgen.yml` and
  `terraform/azure-devops/project/` dependency filters for Access.Sdk, the shared BFF
  infrastructure and, when LG-007 lands, LeadGenSearch.Sdk. Preserve Platform gates.
- **R16:** Extend `tools/Kmg.Lumini.Tools.RepoLint/Rules.cs` active-spec matching before
  this implementation closes out. Section indexing already covers the new folder;
  numbering/archive policy is `docs/LeadGen/specs/README.md`.

## Acceptance

Names describe required observable tests; R references cover every rule. Port the existing
Platform auth/switcher test cases with adapted namespaces rather than re-listing unchanged
cases. Unit tests use fake clocks, handlers and stores; configuration files are embedded
resources, following Architecture 08, *Conventions for writing tests*.

`Kmg.Lumini.LeadGen.Bff.UnitTests`:

- SignIn_PlatformOnlyMembership_Returns403WithoutSession (R1)
- Session_OtherApplicationToken_IsSignedOut (R2)
- AuthEndpoints_EnabledSubset_PreservesPlatformContractsAndForcedChangeGate (R2,R3)
- AccountRecovery_Success_PreservesPlatformRevocationAndStatusRules (R3)
- SwitchOrganization_RefusalOrSuccess_ChangesSessionOnlyAfterAcceptance (R6)
- ProxyRoutes_MethodAndPath_AdmitOnlyDeclaredResources (R7)
- CallerToken_AnonymousOrSignedIn_StripsBearerAndUsesDestinationClaims (R7)
- ApiFallback_UnknownOrWrongMethod_NeverReturnsSpaHtml (R7)
- ApplicationCheck_LeadGenService_UsesConfiguredIdentityAndExistingRetryPolicy (R8)
- ConfigureAuth_MissingApplicationOrConnection_RefusesStartup (R8)
- CredentialClient_TransientFailure_DoesNotReplayPost (R9)
- CredentialClient_ResilienceRemoved_RetainsCallerTokenHandlerAndServiceDiscovery (R9)
- ProxyConfiguration_SearchCluster_Has180SecondActivityTimeoutWithoutReplay (R10)
- Hosting_AuthenticatedShell_PreservesCspNoCookiesAndNoindex (R13)
- DeploymentConfiguration_LeadGen_UsesDeclaredIdentityConnectionsAndDiscovery (R13)
- DeploymentConfiguration_CredentialIngress_DeclaresTlsInputsAndPilotGate (R14)
- BuildConfiguration_NewDependencies_AreCoveredByLeadGenAndPlatformGates (R15)

`Kmg.Lumini.LeadGen.Web.UnitTests` (new):

- AuthState_SearchReadOrWrite_IsReady (R4)
- AuthState_UnrelatedGrants_IsNoAccessWithSwitcher (R4)
- AuthState_ContextFailureOrMissingMembership_DisablesActionsAndOffersCorrectRecovery (R5)
- AuthState_SwitchSuccess_AnnouncesReloadWhileRefusalPreservesContext (R6)
- BrowserState_LeadGenKeys_DoNotUsePlatformKeysOrStoreProviderContent (R12)

`Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.UnitTests` (new):

- SessionPolicy_ExistingCases_PreserveLifecycleAndApplicationIsolation (R2,R11)
- PersistenceModel_ExtractedOwner_PreservesSchemaAndMigrationIdentifiers (R11)

Move the existing `Platform.Bff.UnitTests/Sessions/SessionPolicyTests.cs` cases to the shared
project rather than maintaining duplicate policy tests. Run existing Platform BFF/Web tests.

`Kmg.Lumini.Access.Application.UnitTests`:

- Authorize_ApplicationExists_AdmitsOnlyPlatformAndLeadGenServices (R8)

`Kmg.Lumini.BuildingBlocks.Sdk.UnitTests` (new, testable client-registration behavior):

- RegisterClients_ExistingOverloads_PreserveResourceAddressesAndSerialization (R9)
- RegisterClients_Callback_ExecutesOnceAfterDelegatingHandlerRegistration (R9)

`Kmg.Lumini.Tools.RepoLint.UnitTests`:

- IsActiveSpec_NewLeadGenAndLegacyPaths_RecognizesSpecsButNotCopyFiles (R16)
- CheckSpecBudget_NewLeadGenPath_EnforcesDeclaredTierLimit (R16)

At implementation, supplement units with both-BFF builds and a disposable-database check
of migration discovery, valid Platform session continuity and binary rollback (R11).
Smoke-test local AppHost sign-in, recovery, no-access switching in two tabs and forbidden
routes (R1-R10,R13). Separately, before deployed pilot authentication/search is enabled,
record trusted TLS evidence and the controlled delayed-route check for effective
ingress/proxy budgets (R10,R14). These deployment checks remain pending until performed;
their specified procedure is sufficient for planning, while unit doubles prove neither
browser trust nor installed controller timeouts.

## Architecture docs at merge

- `01-Solution-Structure.md`, `02-Service-Architecture.md`: shared BFF persistence owner and local frontend composition.
- `03-SDK-and-Contracts.md`: additive HTTP-client configuration callback overloads.
- `05-BFF-Topology.md`: authenticated LeadGen, readiness, exact routes and isolated browser keys.
- `09-Persistence-and-CQRS.md`: moved BFF context/migrations with unchanged schema/history.
- `10-Roles-and-Access.md`, `11-Authentication-and-Authorization.md`: existing Search grants, LeadGen startup service admission and caller path.
- `06-Orchestration.md`, `07-CICD-Pipelines.md`, `08-Testing-Strategy.md`: wiring, dependency gates and new/moved test projects.
- `docs/Selfhosted/01-K3s-Deployment.md`: trusted TLS input, session Secrets and discovery mappings.

## Plan

Start from implemented LG-001..005. The current LeadGen BFF/Web are placeholders;
Platform owns the auth precedent and the current session infrastructure. Build the
independent SDK/admission seam, shared persistence owner, browser auth core and lint
recognition first, then build switcher prerequisites and the edge, then endpoint flows,
account/shell composition and hosting.
The shared-project relocation is one coherent mechanical move, including its historical
migration files and consumer imports; do not split ownership across two contexts to reduce
the file count. Other tasks target about 12 files/1,500 changed lines; reuse decided
Platform behavior and avoid unrelated extraction.

SDK impact: additive callback overloads preserve existing signatures. Persistence impact:
move the existing migration owner, with no new migration/DDL/history reset. Before rollout,
check migration discovery on empty/existing disposable databases, Platform session continuity
and coordinated binary rollback. Deploy Access's service admission before starting LeadGen;
then compatible BFF binaries against the existing bff schema. Keep deployed auth/search
disabled until the release operator records trusted TLS and effective timeout evidence.

Every task builds and runs its named project's tests plus RepoLint. Run Platform BFF/Web
regressions with the shared move; AppHost/two-tab and controlled delayed-route checks remain
implementation/release gates from Acceptance, not extra task commits.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| TL-1 / PA-1 | tech-lead, plan-audit | Split the oversized UI port into auth core, measured tree/dialog prerequisites and account/shell composition; preserve eight tasks/three waves. TreeView follows Platform.Web/Organizations/OrganizationSwitcher.razor. |
| PA-2 | plan-audit | Disclose the bounded mechanical owner move: 16 existing files/1,149 source lines, with unchanged migration bodies and no safe split of the one owner. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1, 2, 3 - Wave 2: 4, 5 - Wave 3: 6, 7, 8.

Each unchecked item is one buildable commit with its tests and registrations.
Every Acceptance name is assigned exactly once. New test projects and moved files
are registered in Lumini.slnx; regenerate the docs index with documentation changes.
Independent tasks use distinct source/test files except solution registration.

- [x] 1. **Add SDK client customization, startup admission and spec discovery.**
  Add preserving callback overloads in BuildingBlocks.Sdk/HttpClient/HttpClientConfiguration and Access.Sdk/ConfigureSdk; admit leadgen on GetApplicationExistsQuery. Add the SDK test project and authorization cases. Extend RepoLint Rules.cs active-spec recognition and rule tests for new/legacy paths, copy exclusion and byte budgets. These small preflight changes are independently buildable.
  Tests shipped:
  - `Authorize_ApplicationExists_AdmitsOnlyPlatformAndLeadGenServices`
  - `RegisterClients_ExistingOverloads_PreserveResourceAddressesAndSerialization`
  - `RegisterClients_Callback_ExecutesOnceAfterDelegatingHandlerRegistration`
  - `IsActiveSpec_NewLeadGenAndLegacyPaths_RecognizesSpecsButNotCopyFiles`
  - `CheckSpecBudget_NewLeadGenPath_EnforcesDeclaredTierLimit`
  Depends on: none

- [x] 2. **Move the single BFF persistence owner into BuildingBlocks.**
  Move Platform.Bff.Infrastructure, including historical migrations, as one owner to BuildingBlocks.Bff.Infrastructure. Update Platform imports/references and move SessionPolicyTests into the shared test project. Preserve schema/history/hashes/Data Protection identity; no new migration. Estimated 16 existing production files / 1,149 source lines moved, plus consumer/test registrations; about 200 substantive edits. This exceeds the approximate file-count target but has no independently buildable split of the one context/migration owner; unchanged migration bodies need no redesign. Run existing Platform regressions and document disposable-DB discovery/session continuity/rollback verification.
  Tests shipped:
  - `SessionPolicy_ExistingCases_PreserveLifecycleAndApplicationIsolation`
  - `PersistenceModel_ExtractedOwner_PreservesSchemaAndMigrationIdentifiers`
  Mechanical: yes.
  Depends on: none

- [x] 3. **Port LeadGen browser auth and organization state.**
  Adapt Platform.Web/Auth/*.cs, including SwitchResult, token store/handler and organization broadcast, to LeadGen namespaces/keys. Add the Web test project and pure context/switch cases. Reserve Program.cs, App.razor and layout composition for task 7. The nearest source port is about 621 lines; keep the pure regression port bounded and omit Platform-only account administration.
  Tests shipped:
  - `AuthState_SearchReadOrWrite_IsReady`
  - `AuthState_UnrelatedGrants_IsNoAccessWithSwitcher`
  - `AuthState_ContextFailureOrMissingMembership_DisablesActionsAndOffersCorrectRecovery`
  - `AuthState_SwitchSuccess_AnnouncesReloadWhileRefusalPreservesContext`
  - `BrowserState_LeadGenKeys_DoNotUsePlatformKeysOrStoreProviderContent`
  Depends on: none

- [x] 4. **Port switcher tree and dialog prerequisites.**
  Adapt TreeView, Dialog, TreeModel, TreeNode, ITreeSource, OrganizationSearch, OrganizationNavigation and ReachableOrganizationTreeSource, plus only their required owned scripts. Copy the actual TreeView-based switcher prerequisites, not unused TreeGrid. About 1,052 source lines before the small script/test delta. Use task 3 SwitchResult; this task alone owns these helper files and their existing pure test ports. No Program/App/layout/account-page edits.
  Validation: build affected projects and run their existing regression tests.
  Depends on: 3

- [x] 5. **Compose the authenticated LeadGen edge and exact proxy.**
  Add BFF session/caller-token/startup-check support and ConfigureAuth, using the shared owner. Update BFF Program.cs, references and exact route table, keeping credential endpoints for task 6. Keep the named startup client separate, remove caller Access resilience, retain service discovery and the 180-second search activity timeout. Port the forced-password predicate needed by session middleware here; task 6 consumes it.
  Tests shipped:
  - `ProxyRoutes_MethodAndPath_AdmitOnlyDeclaredResources`
  - `CallerToken_AnonymousOrSignedIn_StripsBearerAndUsesDestinationClaims`
  - `ApiFallback_UnknownOrWrongMethod_NeverReturnsSpaHtml`
  - `ApplicationCheck_LeadGenService_UsesConfiguredIdentityAndExistingRetryPolicy`
  - `ConfigureAuth_MissingApplicationOrConnection_RefusesStartup`
  - `CredentialClient_TransientFailure_DoesNotReplayPost`
  - `CredentialClient_ResilienceRemoved_RetainsCallerTokenHandlerAndServiceDiscovery`
  - `ProxyConfiguration_SearchCluster_Has180SecondActivityTimeoutWithoutReplay`
  Depends on: 1, 2

- [x] 6. **Port the enabled account endpoint subset.**
  Adapt AuthEndpoints and invitation/reset helper decisions, rate limits and revocation; map the declared subset in BFF Program.cs after task 5. Use task 5 forced-password predicate, preserve Platform contracts and omit excluded endpoint families.
  Tests shipped:
  - `SignIn_PlatformOnlyMembership_Returns403WithoutSession`
  - `Session_OtherApplicationToken_IsSignedOut`
  - `AuthEndpoints_EnabledSubset_PreservesPlatformContractsAndForcedChangeGate`
  - `AccountRecovery_Success_PreservesPlatformRevocationAndStatusRules`
  - `SwitchOrganization_RefusalOrSuccess_ChangesSessionOnlyAfterAcceptance`
  Depends on: 5

- [x] 7. **Render account pages, switcher and authenticated shell.**
  Adapt the six declared account/no-access pages, AuthGate and OrganizationSwitcher using task 4 prerequisites. Own Web Program.cs, App.razor, MainLayout and shared Razor imports/composition here; reuse task 3 auth state and key isolation. The six pages, switcher and gate total about 890 existing lines; target under 1,500 including composition and bounded regressions. Port relevant existing account/switcher cases; no new Razor framework.
  Validation: build affected projects and run their existing regression tests.
  Depends on: 3, 4

- [x] 8. **Wire local and deployed auth dependencies and build gates.**
  Update AppHost.cs, LeadGen/Access dev values, LeadGen CI/CD and Terraform filters for SDK/shared dependencies and tests. Add embedded configuration/hosting cases. Document operator TLS-secret trust/ownership and effective ingress/deadline procedures in docs/Selfhosted/01-K3s-Deployment.md. Do not invent deployment evidence or chart timeout values.
  Tests shipped:
  - `Hosting_AuthenticatedShell_PreservesCspNoCookiesAndNoindex`
  - `DeploymentConfiguration_LeadGen_UsesDeclaredIdentityConnectionsAndDiscovery`
  - `DeploymentConfiguration_CredentialIngress_DeclaresTlsInputsAndPilotGate`
  - `BuildConfiguration_NewDependencies_AreCoveredByLeadGenAndPlatformGates`
  Depends on: 1, 2, 5

## Review

Round 1: security-reviewer only (review=none default, range touches auth): PASS, no findings. Not reviewed by code/ui/ux reviewers: review=none (owner's default).

Pending pre-pilot gates, not run at close-out: applying the migrations to a disposable database and continuing a Platform session across the persistence move; trusted TLS Secret verification and effective ingress/upstream deadline checks with a delayed-response test (`docs/Selfhosted/01-K3s-Deployment.md`, 4.4, values `pending`).

## Open questions

- Shared persistence owner? Move to BuildingBlocks with unchanged schema/history - decided by tech-lead; both BFFs need the existing store.
- Readiness and switching? Search-only baseline here; LG-009 adds Lead-only entry, with unchanged Platform recovery/reload - product-owner defaults, LG-DEC-11/12.
- Browser keys and API surface? LeadGen-specific keys and exact method/path entries above - decided by tech-lead; preserve application isolation.
- Timeout defaults? Keep proxy 180 s and browser 210 s over backend 120 s - default proposed by tech-lead; margins await effective-ingress verification, not performance promises.
- SDK customization and credential replay? Add callback overloads, remove resilience on LeadGen caller Access clients - decided by tech-lead; ServiceDefaults otherwise installs retries.
- Draft location? `docs/LeadGen/specs/`, existing archive unchanged - owner, 2026-11-01; R16 adds enforcement without production edits during drafting.
- TLS readiness? Existing chart Secret input plus release-operator trust/ownership evidence before deployed authentication, not before spec acceptance - confirmed by tech-lead; actual Secret and owner remain deployment inputs.
- Transport readiness? Proposed 180-second proxy/210-second browser budgets with recorded outer margin and controlled route verification before pilot search - confirmed by tech-lead; effective controller facts are not asserted verified.
