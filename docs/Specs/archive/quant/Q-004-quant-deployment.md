# Q-004 - Quant deployment to dev

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff), CI/CD (pipelines, Terraform azure-devops), deploy (values)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/07-CICD-Pipelines.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2: it touches deployment - a new CD pipeline through Terraform, a new Helm release and
Ingress on a new host - and changes Quant.Bff's HTTP caching (decided by tech-lead).

## Problem

Quant's frontend (`src/Quant/Kmg.Lumini.Quant.Bff`, spec Q-002) runs only locally under the
Aspire AppHost. It has a PR gate, `pipelines/quant-ci.yml`, and no deployment:
`terraform/azure-devops/project/main.tf` declares `local.services.quant` with
`cd_yaml = null`, there is no `pipelines/quant.yml` and no `deploy/values/quant-dev.yaml`.
`docs/Architecture/07-CICD-Pipelines.md` says "its deployment is a spec of its own".

`docs/Architecture/05-BFF-Topology.md` (*Quant frontend*, "Caching, and a note for the
deployment spec") leaves one question to this spec: every server-rendered page carries its own
Content Security Policy nonce and is cacheable (it has no `Cache-Control` at all), so a shared
HTTP cache in front of Quant could replay one page - and with it one nonce - to many visitors,
and a nonce everybody has seen admits an injected script.

## Outcome

- `https://quant-vkalyniukkuber.sharpminds.com/` (dev, internal DNS) serves Quant's
  placeholder page at the root of its own origin (DEC-18), from a `quant` Helm release in
  namespace `lumini-dev`, with Traefik's self-signed default certificate - the browser warns
  on first visit, as for Platform's dev host.
- Every `text/html` response from Quant.Bff - pages and the 404 page - carries
  `Cache-Control: private, no-cache`, never `no-store`. Static assets keep the caching
  `MapStaticAssets` gives them and are not marked `private`.
- A merge to `main` touching Quant's code builds Quant.Bff once, runs `test/Quant`,
  `test/BuildingBlocks` and `test/Host`, packages the image `lumini/quant`, and deploys it to
  dev behind the `dev` environment gate - pipeline `Quant`, created by Terraform.
- On the dev host every page keeps `<meta name="robots" content="noindex">` (DEC-17), sets
  no cookie, answers 404 for an unknown path, and `/health` and `/alive` are not reachable
  through the ingress: they answer only on the in-pod management port, and on the app port
  they answer 404 with the "Page not found" page (the management-port restriction sets a bare
  404, which status-code re-execution renders).
- Platform's dev host still serves Platform.
- The page shows exactly what the Q-002 placeholder shows locally: no environment marker
  (DEC-23).

## Out of scope

- **The public launch**: the product name and domain (O-03), a trusted certificate, removing
  `noindex` with real titles, descriptions and preview images (DEC-09, DEC-17), a CDN, and
  `stg`/`prod` stages. A later launch spec; the dev host name is a working name and binds
  nothing there (decided by product-owner).
- **The internal DNS record** for the new host: a manual prerequisite outside the repository,
  created by the owner (see *Prerequisites*).
- **Fixing `platform.yml`'s stale header** ("Runtime deployment is a placeholder"): a Tier 0
  change, not touched here. The same stale sentence in `07-CICD-Pipelines.md` is corrected at
  this merge, since that document is edited anyway.
- **Bootstrap DEV and the AppHost**: no change. Quant mounts no Secret, so no Bootstrap run is
  needed before its first deploy; a later run restarting `quant` with the rest is harmless.

## Contracts

No `*.Sdk`, no endpoint, no route. The contract is the HTTP behaviour of Quant.Bff's responses
and the deployment shape below.

### Cache-Control on HTML (Quant.Bff)

`UseContentSecurityPolicyNonce` (`src/Quant/Kmg.Lumini.Quant.Bff/Hosting/ContentSecurityPolicyNonce.cs`),
the middleware that makes the request's nonce, also registers `Response.OnStarting`: when the
response's media type is `text/html` - parsed with `MediaTypeHeaderValue.TryParse`, compared
case-insensitively, parameters such as `charset` ignored - it sets
`Cache-Control: private, no-cache`, overwriting any value already set. Static assets
(`text/javascript`, `text/css`, ...) and responses with no content type are untouched.

- **The 404 page is covered** because the callback is registered on the original response
  and the status-code re-execution writes its page to that same response; the nonce
  middleware sits before `UseStatusCodePagesWithReExecute` and does not run again.
- **The hook stays first in the pipeline.** ASP.NET Core runs `OnStarting` callbacks in
  reverse order of registration, so the one registered first runs last and its value wins
  over anything a later component sets in its own callback. Moving the hook later would
  break "overwriting any value already set"; the code comment says so.

- `private` forbids storage by any shared cache (RFC 9111 5.2.2.7), so a CDN or caching proxy
  added later cannot replay a page and its nonce without anyone remembering a rule.
- `no-cache` makes the browser revalidate before reuse; `no-store` is not used, so the Q-002
  test `Get_Page_HasNoCacheControlNoStore` stays and pages stay eligible for the
  back/forward cache.

### CD pipeline `pipelines/quant.yml`

A copy of `pipelines/platform.yml` with:

- `bffProject: src/Quant/Kmg.Lumini.Quant.Bff/Kmg.Lumini.Quant.Bff.csproj`,
  `containerRepository: lumini/quant`, `imageArchive: quant.tar.gz`;
- test paths `test/Quant`, `test/BuildingBlocks`, `test/Host` (the PR gate's set);
- `UseNode@1` and the empty `DOCKER_CONFIG` step kept; pool `SH-Ubuntu`; `pr: none`;
- trigger on `main` for `src/Quant/**`, `src/BuildingBlocks/**`,
  `src/Host/Kmg.Lumini.ServiceDefaults/**`, `pipelines/quant.yml`,
  `pipelines/steps/dotnet-test.yml`, `pipelines/templates/container-deploy-stage.yml`,
  `deploy/charts/**`, `deploy/values/quant-dev.yaml`;
- deploy stage `DeployDev` from `templates/container-deploy-stage.yml` with
  `releaseName: quant`, `namespace: lumini-dev`, `environmentSlug: dev`,
  `variableGroup: docker-registry-dev`, `deployEnvironment: dev`;
- a header comment that does not repeat Platform's stale "placeholder" line.

### Terraform `terraform/azure-devops/project/main.tf`

`local.services.quant.cd_yaml = "pipelines/quant.yml"`, with the entry's comment rewritten.
`path_filters` unchanged (they are the PR gate for code and tests; Platform's carry no
`deploy/**` either). The plan reads "Plan: 2 to add, 0 to change, 0 to destroy":
`module.service_cd["quant"].azuredevops_build_definition.this` and
`azuredevops_pipeline_authorization.self_hosted_queue["quant-cd"]`.

`pipelines/quant-ci.yml`'s header ("no image, no deploy - Quant has no CD pipeline yet") is
rewritten to point at `pipelines/quant.yml`; nothing else in it changes.

Consequences: the `main` trigger is first exercised by the first merge after this one that
touches `src/Quant/**` (the first run is queued by hand); and, as with Platform, every change
to BuildingBlocks, ServiceDefaults, `deploy/charts/**` or the deploy template now also queues
a `Quant` run on the single `SH-Ubuntu` agent, and a chart change redeploys `quant`.

### Values `deploy/values/quant-dev.yaml`

Named exactly so, because the deploy template derives `deploy/values/$RELEASE-dev.yaml`.

- `replicaCount: 1`.
- `ingress`: `enabled: true`, `className: traefik`,
  `host: quant-vkalyniukkuber.sharpminds.com`, `path: /`, `tls.enabled: true`,
  `tls.secretName: ""` (Traefik's self-signed default; acceptable because Quant carries no
  password, bearer or cookie).
- `env`: `ASPNETCORE_ENVIRONMENT: Dev` - a deployed environment, not ASP.NET's
  `Development`, which keeps `UseWebAssemblyDebugging` off (`Program.cs`).
- No `Services__*`, no `CallerToken__*`, no `envFromSecrets`; `managementPort` left at the
  chart default (8081), so `/health` and `/alive` answer only inside the pod.
- The chart (`deploy/charts/lumini-service`) and the Quant.Bff csproj need no change.

### Prerequisites

- An internal-DNS A record `quant-vkalyniukkuber.sharpminds.com` pointing at the node's
  private address (the same as `vkalyniukkuber.sharpminds.com`), created by the owner of the
  `sharpminds.com` internal zone. A single-label sibling, not `quant.vkalyniukkuber...`, so
  that a `*.sharpminds.com` certificate, if one is used later, covers it. The record blocks
  neither the merge nor the deploy - Helm installs the Ingress regardless - only the browser
  check; until it exists, the curl checks use
  `--resolve quant-vkalyniukkuber.sharpminds.com:443:172.20.0.242` (the node's private
  address, 05-BFF-Topology *Current state*; confirmed against Platform's host before use).
- After the merge's `Azure DevOps` apply creates the pipeline, `Quant` is queued once by hand
  on `main`, and any check or permission prompt Azure DevOps shows on that first run is
  approved. Terraform already authorizes the pool per pipeline and opens the environments and
  the variable group project-wide, so there may be none. No Bootstrap DEV run first.

## Domain

No aggregate, no persistence, no migration, no Secret.

## Acceptance

Automated, in the in-process host tier (the `OnStarting` hook does not fire on a
`DefaultHttpContext`, so it is host behaviour):

```
Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests
- Get_Page_IsPrivateAndNoCache
- Get_UnknownPath_IsPrivateAndNoCache
- Get_StaticAsset_IsNotMarkedPrivate               (the hook leaves a non-HTML response alone;
                                                    the host tests run in Development, where
                                                    MapStaticAssets disables caching, so the
                                                    deployed caching is checked by hand, 6)
- Get_HealthOnAppPortWithManagementPort_RendersNotFoundPage
                                                   (a factory with ManagementPort set: GET
                                                    /health on the app port answers 404 with
                                                    the not-found page)
- Get_Page_HasNoCacheControlNoStore                (existing, unchanged)
```

Manual, after the first deploy - the shape of Q-002's acceptance; YAML, Terraform and values
are wiring and get no unit test. Every curl check uses GET (`curl -ki`), never `curl -I`: a
component endpoint may not accept HEAD.

1. The PR's `Terraform CI` plan for `project` reads "Plan: 2 to add, 0 to change, 0 to
   destroy" with the two addresses in *Terraform*.
2. `Quant` runs green on `main` after the manual queue (any first-run prompt approved).
3. `kubectl -n lumini-dev get svc quant` shows `ClusterIP`; `get ingress quant` shows the
   Quant host; the pod is Ready.
4. `curl -ki https://quant-vkalyniukkuber.sharpminds.com/` (with `--resolve` until the DNS
   record exists) answers 200 with the same heading, text, title and `noindex` that
   `Get_Home_RendersPlaceholderTextAndNoindexOnTheServer` asserts and nothing more (no
   environment marker, DEC-23), a `Content-Security-Policy` with a nonce,
   `Cache-Control: private, no-cache`, and no `Set-Cookie`; two requests carry different
   nonces.
5. `/no-such-page` answers 404 with "Page not found"; `/health` and `/alive` through the
   ingress answer 404 with the same "Page not found" page (not a bare 404).
6. `/js/theme.js` answers 200 and is not `private`; the fingerprinted URL the served page names
   for `theme.js` answers with a long-lived immutable `Cache-Control`, not `private` - the
   exact values `MapStaticAssets` sends are read from this first deploy and recorded in
   05-BFF-Topology.
7. `https://vkalyniukkuber.sharpminds.com/` still serves Platform.
8. In a browser, once the DNS record exists: no CSP violation in the console, no stored
   cookie, the theme switcher works. (Waits on the DNS record.)

## Architecture docs at merge

- `05-BFF-Topology.md` - *Quant frontend*: the caching bullet says HTML is
  `private, no-cache`, never `no-store`, set by the nonce middleware, and static assets keep
  `MapStaticAssets` caching; the *Tests* bullet names the new tests; *Current state*: Quant is
  deployed to dev at its own host, and the trusted-certificate note covers both dev hosts.
- `07-CICD-Pipelines.md` - Quant has CD (`Quant`, `pipelines/quant.yml`): the Quant CI
  bullet ("Quant has **no CD pipeline**"), the service-pipeline bullet, the list of pipelines
  the project root creates, the first-deploy-by-hand sentence, and the `cd_yaml = null` bullet
  (an option with no current user); replace both stale placeholder claims - "the actual
  runtime deploy is a placeholder" and, under *Consequences*, "Deferred until runtime infra
  exists: the real deploy step" - with what `container-deploy-stage.yml` does (helm upgrade
  --install to k3s).
- `08-Testing-Strategy.md` - the integration-tier list of the Quant host tests' caching
  assertions gains the four new tests.
- `docs/Selfhosted/01-K3s-Deployment.md` - section 4 lists `quant-dev.yaml` in its file tree
  and in 4.2 with its host and the DNS prerequisite; "the BFF is the only publicly exposed
  service" becomes "the two BFFs are the only exposed services, each through the Traefik
  ingress on its own host".

## Plan

Two independent slices. No migration, no SDK contract.

1. **The header.** The `Cache-Control` hook in Quant.Bff with its host tests - code, gated by
   Quant CI.
2. **The deployment wiring.** The CD pipeline, the dev values, the CI header and the Terraform
   entry - gated by Terraform CI (the plan in *Acceptance* 1).

**Deployment order (flagged):** nothing deploys on the PR. After the merge the `Azure DevOps`
pipeline applies the Terraform that creates `Quant`; only then is `Quant` queued by hand and
the manual checks of *Acceptance* run. The deploy itself carries task 1's header, so both land
before the first deploy. Parallel wave: {1, 2}.

## Tasks

- [x] 1. `Cache-Control: private, no-cache` on every HTML response from Quant.Bff, set by an
  `OnStarting` hook in `UseContentSecurityPolicyNonce` (media type parsed, hook kept first,
  comment saying why). Tests: `Get_Page_IsPrivateAndNoCache`,
  `Get_UnknownPath_IsPrivateAndNoCache`, `Get_StaticAsset_IsNotMarkedPrivate`,
  `Get_HealthOnAppPortWithManagementPort_RendersNotFoundPage` in `QuantBffHostTests`;
  `Get_Page_HasNoCacheControlNoStore` stays green unchanged. - Depends on: none
- [x] 2. Quant CD wiring: `pipelines/quant.yml`, `deploy/values/quant-dev.yaml`, the rewritten
  header of `pipelines/quant-ci.yml`, and `cd_yaml = "pipelines/quant.yml"` with its comment in
  `terraform/azure-devops/project/main.tf` (`terraform fmt -check` clean), each file in
  `Lumini.slnx` where its folder is mirrored. No tests (wiring; manual *Acceptance* 1-8 after
  the merge). Deployment order as in *Plan*. - Depends on: none

## Open questions

Answered:

1. **Deploy before O-03?** Yes, to dev only, `noindex` kept; the public launch is a later
   spec. Decided by product-owner (O-03 blocks only the public launch; DEC-17 already covers
   every environment).
2. **Environment marker on the page?** None; the host name identifies the environment, as for
   Platform. Default proposed by product-owner - DEC-23.
3. **Working name in the dev host?** Yes, "quant"; it does not bind the public domain. Decided
   by product-owner.
4. **Origin in dev.** A second host name on the same node, routed by Traefik by Host; not a
   port (node config outside Helm) and not a path prefix (DEC-18). Decided by tech-lead; the
   exact name `quant-vkalyniukkuber.sharpminds.com` default proposed by tech-lead (a sibling a
   wildcard certificate would cover).
5. **Cache vs per-request nonce.** `Cache-Control: private, no-cache` on every HTML response,
   in code, rather than a deployment rule nobody enforces. Decided by tech-lead (RFC 9111;
   05-BFF-Topology note).
6. **CD shape.** Mirror Platform's pipeline, values and Terraform entry; no Bootstrap or
   AppHost change; first deploy by hand. Decided by tech-lead (Lumini precedent).
7. **Tests.** Three host tests for the header; the deployment checked by hand as in Q-002.
   Decided by tech-lead.
8. **Tier.** Tier 2. Decided by tech-lead.
9. **Review findings, spec-review 2026-10-15** (main agent and tech-lead), all applied: the
   real reason the 404 is covered and why the hook stays first (`OnStarting` order); media
   type parsed, not string-compared; static-asset caching verified on the deployed host, since
   the Development host tests cannot see it; `/health` through the ingress answers the
   not-found page, with a host test for it; `quant-ci.yml`'s stale header; every document
   that becomes false listed under *Architecture docs at merge*; the exact Terraform plan
   line; no promised "Permit"; GET-only curl checks; DEC-23 checked against the placeholder
   test's assertions; the `--resolve` address named. Decided by tech-lead.

Open: none. The DNS record is a prerequisite for the browser check, not an open question.
