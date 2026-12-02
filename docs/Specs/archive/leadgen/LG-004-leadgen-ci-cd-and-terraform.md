# LG-004 - LeadGen CI/CD, Terraform and dev deployment

- **Status:** Implemented
- **Tier:** 2
- **Services:** LeadGen (LeadGen.Bff), LeadGenSearch, CI/CD (pipelines, Terraform azure-devops), deploy (values)
- **Architecture docs:** docs/Architecture/07-CICD-Pipelines.md, docs/Architecture/05-BFF-Topology.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2: it touches deployment - four new Azure DevOps pipelines created through Terraform,
two new Helm releases and one Ingress on a new host, and two new branch policies.

Sibling specs of the same PR: LG-001 (LeadGen in Access), LG-002 (the frontend zone
`src/LeadGen/`: `LeadGen.Bff`, `LeadGen.Web`), LG-003 (the empty backend zone
`src/LeadGenSearch/`). This spec assumes their project paths and does nothing before they land.
It lives in the `LG-` stream that LG-001 (*Tooling*) registers in the same PR, and is one of
the four specs the Owner put on one branch and one PR (LG-001, *Open questions*).

## Problem

After LG-002 and LG-003, LeadGen exists only locally under the Aspire AppHost. Nothing builds it
on a PR, nothing deploys it. `terraform/azure-devops/project/main.tf` has `local.services` entries
for `platform`, `access`, `customer`, `notifications` and `quant` only; `pipelines/` has no
`leadgen*` or `leadgensearch*` file and `deploy/values/` no overlay for either. A change to
`src/LeadGen/**` or `src/LeadGenSearch/**` would merge with no service build gate (RepoLint
still runs on every PR), because a branch policy exists only for a service listed in
`local.services`.

## Outcome

- A PR touching LeadGen's or LeadGenSearch's code, or the shared code they compile against, can
  only merge once that service's CI pipeline is green: `LeadGen CI` and `LeadGenSearch CI`, each
  a blocking build-validation policy scoped by path, as for the other services.
- A merge to `main` touching a service's paths builds its image once, runs its tests, packages
  `lumini/leadgen` or `lumini/leadgensearch`, and deploys it to dev behind the `dev` environment
  gate: pipelines `LeadGen` and `LeadGenSearch`, created by Terraform.
- `https://leadgen-vkalyniukkuber.sharpminds.com/` (dev, internal DNS) serves LeadGen's
  placeholder page (LG-002) at the root of its own origin, from a `leadgen` Helm release in
  namespace `lumini-dev`, with Traefik's self-signed default certificate.
- The `leadgensearch` release runs in `lumini-dev` with no Ingress and no Secret: only the
  cluster reaches it, and nothing calls it yet.
- On the dev host every page keeps `noindex` (LG-002), sets no cookie, and `/health` and
  `/alive` are not reachable through the ingress: they answer only on the in-pod management
  port, and on the app port with 404 and an empty body (`ServiceDefaults` `RestrictToPort`).
  An unknown path answers 200 with `index.html`, the client rendering "Page not found" (LG-002,
  as Platform). Platform's and Quant's dev hosts still serve Platform and Quant.

## Out of scope

- **The public launch**: product name and domain, a trusted certificate, removing `noindex`,
  `stg`/`prod` stages. The dev host is a working name (product-owner: "LeadGen" is a working name).
- **The internal DNS record** for the new host: a manual prerequisite (see *Prerequisites*).
- **Bootstrap DEV and the AppHost**: no change. Neither release mounts a Secret, so no Bootstrap
  run is needed before the first deploy and `bootstrap-dev.yml` and `environments/main.tf` stay
  as they are (no cache user, no database). The first LeadGenSearch feature spec adds them.
- **A shared Tailwind `.targets`** or any refactor of the Quant and Platform pipelines.
- **Fixing stale headers** of `platform.yml` and `quant-ci.yml`: not touched, the new files do not
  repeat them.
- **Service-to-service wiring**: no `Services__*`, no `CallerToken__*`; `LeadGen.Bff` has no
  proxy and LeadGenSearch no endpoint (LG-002, LG-003).

## Contracts

No `*.Sdk`, no endpoint, no route. The contract is the deployment shape below and one HTTP
behaviour LG-002 must carry.

### Sources of the copies

- **LeadGen** (`LeadGen.Web` is a standalone WASM client hosted by `LeadGen.Bff`, built with
  Tailwind through npm): the CD and CI pipelines copy `quant.yml` and `quant-ci.yml`, not
  `platform.yml`: same Node + Tailwind build and the same shape, minus Platform's SDK path
  entries, which LeadGen does not compile against. The values overlay copies `quant-dev.yaml`
  (public, no Secret), not `platform-dev.yaml` (which mounts `bff-db` and `caller-token` and
  maps three services).
- **LeadGenSearch** (a plain service, no npm): copies `notifications.yml`, `notifications-ci.yml`
  and `notifications-dev.yaml`, minus everything Notifications needs for its database, broker,
  cache and SMTP.

### CD pipelines

`pipelines/leadgen.yml`, a copy of `pipelines/quant.yml` with:

- `bffProject: src/LeadGen/Kmg.Lumini.LeadGen.Bff/Kmg.Lumini.LeadGen.Bff.csproj`,
  `containerRepository: lumini/leadgen`, `imageArchive: leadgen.tar.gz`;
- test paths `test/LeadGen`, `test/BuildingBlocks`, `test/Host`;
- trigger on `main` for `src/LeadGen/**`, `src/BuildingBlocks/**`,
  `src/Host/Kmg.Lumini.ServiceDefaults/**`, `pipelines/leadgen.yml`,
  `pipelines/steps/dotnet-test.yml`, `pipelines/templates/container-deploy-stage.yml`,
  `deploy/charts/**`, `deploy/values/leadgen-dev.yaml`;
- `UseNode@1` and the empty `DOCKER_CONFIG` step kept, pool `SH-Ubuntu`, `pr: none`;
- deploy stage `DeployDev` with `releaseName: leadgen`, `namespace: lumini-dev`,
  `environmentSlug: dev`, `variableGroup: docker-registry-dev`, `deployEnvironment: dev`.

`pipelines/leadgensearch.yml`, a copy of `pipelines/notifications.yml` with:

- `apiProject: src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Api/Kmg.Lumini.LeadGenSearch.Api.csproj`,
  `containerRepository: lumini/leadgensearch`, `imageArchive: leadgensearch.tar.gz`; no Node;
- test paths `test/LeadGenSearch`, `test/BuildingBlocks`, `test/Host`;
- trigger paths `src/LeadGenSearch/**`, `src/BuildingBlocks/**`,
  `src/Host/Kmg.Lumini.ServiceDefaults/**`, its own YAML, the two shared pipeline files,
  `deploy/charts/**`, `deploy/values/leadgensearch-dev.yaml`; none of Notifications' Access SDK
  paths, because LeadGenSearch references no other service zone (LG-003);
- `releaseName: leadgensearch`; header comments written fresh, not copied with Notifications'
  "Bootstrap DEV" lines.

### CI pipelines

`pipelines/leadgen-ci.yml` is a copy of `quant-ci.yml` (Microsoft-hosted `ubuntu-latest`,
`useNode: true`, `bffProject` as above, test paths `test/LeadGen`, `test/BuildingBlocks`,
`test/Host`). `pipelines/leadgensearch-ci.yml` is a copy of `notifications-ci.yml` (pool
`SH-Ubuntu`, no Node, `apiProject` as above, test paths `test/LeadGenSearch`,
`test/BuildingBlocks`, `test/Host`). Both keep `trigger: none` and `pr: none`. The rule is the
repo's: frontend CI on hosted agents, backend CI and all CD on `SH-Ubuntu` (decided by
tech-lead, D5). `LeadGen CI` joins the one free hosted job (1800 min a month) that Quant CI,
RepoLint, Terraform CI and Azure DevOps share; if queueing there becomes a bottleneck, moving
`leadgen-ci` to `SH-Ubuntu` is a one-line change.

### Terraform `terraform/azure-devops/project/main.tf`

Two entries in `local.services`, with comments written for LeadGen:

| Key | pipeline_name | cd_yaml / ci_yaml | path_filters |
|---|---|---|---|
| `leadgen` | `LeadGen` | `pipelines/leadgen.yml` / `pipelines/leadgen-ci.yml` | `/src/LeadGen/*`, `/src/BuildingBlocks/*`, `/src/Host/Kmg.Lumini.ServiceDefaults/*`, `/test/LeadGen/*`, `/test/BuildingBlocks/*`, `/test/Host/*` |
| `leadgensearch` | `LeadGenSearch` | `pipelines/leadgensearch.yml` / `pipelines/leadgensearch-ci.yml` | the same with `LeadGenSearch` for `LeadGen` |

`folder_path = "\\"` as the others. The path filter `/src/LeadGen/*` requires the prefix
`/src/LeadGen/`, which `/src/LeadGenSearch/` does not have, so the two gates are independent
(the point `Q-002` makes for `QuantCompute`); the filter and the YAML trigger
(`src/LeadGen/**`) must keep the trailing slash. Nothing else in the file changes:
the generic `service_cd`, `service_ci`, branch policy and queue-authorization blocks cover the
new entries. Per new service the plan adds one CD and one CI build definition, one branch policy
and two `self_hosted_queue` authorizations (`<key>-cd`, `<key>-ci`): "Plan: 10 to add, 0 to
change, 0 to destroy" for both services; the PR's `Terraform CI` plan is where this is read.

### Values

Named exactly `deploy/values/<release>-dev.yaml`, because the deploy template derives the path.

`deploy/values/leadgen-dev.yaml`, a copy of `quant-dev.yaml` with:

- `replicaCount: 1`;
- `ingress`: `enabled: true`, `className: traefik`, `host: leadgen-vkalyniukkuber.sharpminds.com`,
  `path: /`, `tls.enabled: true`, `tls.secretName: ""` (Traefik's self-signed default; acceptable
  while LeadGen carries no password, bearer or cookie - the comment says it stops being so when
  sign-in arrives);
- `env: ASPNETCORE_ENVIRONMENT: Dev` (a deployed environment, not `Development`, which keeps the
  WASM debugging proxy off a reachable pod);
- no `Services__*`, no `CallerToken__*`, no `envFromSecrets` (Quant's `quant-cache` is dropped);
  `managementPort` at the chart default (8081).

`deploy/values/leadgensearch-dev.yaml`, a copy of `notifications-dev.yaml` reduced to:
`replicaCount: 1`, `ingress.enabled: false`, `env: ASPNETCORE_ENVIRONMENT: Dev`. No `Smtp__*`,
`Email__*`, `Frontend__*`, `CallerToken__*`, `Services__*`, no `envFromSecrets`.

The chart `deploy/charts/lumini-service` needs no change.

### HTML caching (carried by LG-002, checked here)

`LeadGen.Bff` serves `index.html` (the SPA entry point) with `Cache-Control: no-cache`, as
`Platform.Bff`'s `SpaEntryPoint` does, and LG-002 copies that class unchanged. No `private` rule
and no nonce middleware are needed: the page carries no per-response nonce (the CSP admits
`index.html`'s inline import map by hash and the runtime as `'self'`, `BuildingBlocks.Bff`
`ContentSecurityPolicy`), so a shared cache replaying it leaks nothing. This spec only asserts
the header on the deployed host (*Acceptance*, 6).

### Prerequisites

- An internal-DNS A record `leadgen-vkalyniukkuber.sharpminds.com` to the node's private address
  (the address of `vkalyniukkuber.sharpminds.com`), created by the owner of the `sharpminds.com`
  internal zone. A single-label sibling of the other hosts so a `*.sharpminds.com` certificate
  would cover it. It blocks neither the merge nor the deploy - Helm installs the Ingress
  regardless - only the browser check; until then curl uses `--resolve`.
- **Terraform apply is the merge's, not a PR step**: the merge triggers `Azure DevOps`
  (`pipelines/azure-devops.yml`, trigger on `terraform/azure-devops/**`), whose Project stage
  applies the `project` root with no environment gate. The four pipelines exist only after that
  apply, so no service build gate covers this PR's LeadGen and LeadGenSearch code: none of the
  existing path filters includes `src/LeadGen`, `src/LeadGenSearch` or the AppHost (only LG-001's
  Access change triggers Access CI). The pre-PR checks below stand in for it. Once the apply is
  green, each of the four pipelines is queued once by hand on `main`, and any permission prompt
  on that first run is approved. `Bootstrap DEV` is not run first (no Secret).

## Domain

No aggregate, no persistence, no migration, no Secret.

## Acceptance

No unit-testable decision lives here: YAML, Terraform and values are wiring, and the one
behaviour (`no-cache` on `index.html`) is a test of LG-002's host. The gates are these checks,
run before the PR is opened (1-4) and after the first deploy (5-11). Every curl check uses
`GET` (`curl -ki`), never `curl -I`.

1. `terraform fmt -check -recursive` and `terraform validate` pass in
   `terraform/azure-devops/project` (Terraform is installed on the agent; `init -backend=false`
   for validate).
2. `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- check` passes: every new file is
   registered in `Lumini.slnx` at the matching folder (`/pipelines/`, `/deploy/values/`).
3. Each new pipeline YAML parses: its `template:` references and parameters exist (compared with
   the copied file; the `Terraform CI` plan on the PR reads "Plan: 10 to add, 0 to change,
   0 to destroy" with the resource addresses of the two services in *Terraform*).
4. Both `bffProject` and `apiProject` build in Release locally with Node on the path, which is
   what the new CIs will run (no existing CI covers them on this PR), and `dotnet test` exits 0
   on LG-003's `Domain.UnitTests`, which holds no test (LG-003 pins that check; this spec adds
   no post-merge fallback).
5. `LeadGen`, `LeadGenSearch`, `LeadGen CI` and `LeadGenSearch CI` run green on `main` after the
   manual queue.
6. `kubectl -n lumini-dev get svc leadgen leadgensearch` shows `ClusterIP`;
   `get ingress leadgen` exists with host `leadgen-vkalyniukkuber.sharpminds.com` and
   `get ingress leadgensearch` returns NotFound (`platform` and `quant` Ingresses stay); both
   pods are Ready.
7. `curl -ki https://leadgen-vkalyniukkuber.sharpminds.com/` (with `--resolve` until the DNS
   record exists) answers 200 with LG-002's placeholder, `noindex`, a `Content-Security-Policy`,
   `Cache-Control: no-cache` on `index.html`, and no `Set-Cookie`.
8. `curl -ki https://leadgen-vkalyniukkuber.sharpminds.com/nope` answers 200 with the same
   `index.html` (the client renders "Page not found"), as Platform does.
9. `/health` and `/alive` through the ingress answer 404 with an empty body (`ServiceDefaults`
   `RestrictToPort`: they are served only on the management port, 8081).
10. `https://vkalyniukkuber.sharpminds.com/` still serves Platform and
    `https://quant-vkalyniukkuber.sharpminds.com/` still serves Quant.
11. In a browser, once the DNS record exists: no CSP violation in the console and no stored
    cookie.

## Architecture docs at merge

- `docs/Architecture/07-CICD-Pipelines.md`: add `LeadGen`, `LeadGenSearch` and their CI
  pipelines to the pipeline list and the "created by Terraform" list; zone-scoping paragraph
  (`src/LeadGen/**`, `src/LeadGenSearch/**`, and that `/src/LeadGen/*` does not match
  `LeadGenSearch`); Node is named by Platform's, Quant's and LeadGen's pipelines; the new-service
  first-deploy paragraph gains LeadGen as a no-Secret example.
- `docs/Architecture/05-BFF-Topology.md`: *Current state* host list gains the LeadGen dev host
  and the certificate bullet counts three; a line that `/health` and `/alive` answer 404 on the
  app port (check 9).
- `pipelines/README.md`: file tree and service table rows for the four pipelines.
- `docs/Selfhosted/01-K3s-Deployment.md`: line 25 ("The two BFFs (Platform, Quant)") becomes
  three BFFs; line 31 gains the `leadgen` and `leadgensearch` releases; section 4.2 gains an
  entry for `leadgen-dev.yaml` (with the DNS prerequisite, as for `quant-dev.yaml`) and one for
  `leadgensearch-dev.yaml`.

## Plan

Four commits in two waves. LG-001..LG-003 land first in the same PR, so every project path the
YAML names exists when these tasks run. The three wiring tasks touch disjoint files (apart from
`Lumini.slnx`, resolved at integration) and run in parallel; the documentation task follows
them. No task has a unit test: `Acceptance` is the gate list, and checks 1-4 run on each
task's output before the PR, 5-11 after the first deploy. No migration, no published contract,
and the only ordering is the one in *Prerequisites* (merge, Terraform apply, manual queue).

## Tasks

Wave 1: 1, 2, 3 - Wave 2: 4

- [x] 1. LeadGen BFF wiring: `pipelines/leadgen.yml`, `pipelines/leadgen-ci.yml`,
  `deploy/values/leadgen-dev.yaml` as *CD pipelines*, *CI pipelines* and *Values* say, each
  registered in `Lumini.slnx`; ends with RepoLint `check` and a local Release build of
  `bffProject` with Node (checks 2, 3, 4) - Depends on: none - Mechanical: yes
- [x] 2. LeadGenSearch wiring: `pipelines/leadgensearch.yml`, `pipelines/leadgensearch-ci.yml`,
  `deploy/values/leadgensearch-dev.yaml`, registered in `Lumini.slnx`; ends with RepoLint
  `check`, a local Release build of `apiProject` and `dotnet test` exit 0 on LG-003's
  `Domain.UnitTests` (checks 2, 3, 4) - Depends on: none - Mechanical: yes
- [x] 3. Terraform: the `leadgen` and `leadgensearch` entries of `local.services` in
  `terraform/azure-devops/project/main.tf`, comments written for LeadGen; ends with
  `terraform fmt -check -recursive` and `terraform validate` after `init -backend=false`
  (check 1) - Depends on: none - Mechanical: yes
- [x] 4. Documentation: the four files of *Architecture docs at merge*
  (`07-CICD-Pipelines.md`, `05-BFF-Topology.md`, `pipelines/README.md`,
  `docs/Selfhosted/01-K3s-Deployment.md`); regenerate the docs index, RepoLint `check` -
  Depends on: 1, 2, 3 - Mechanical: yes

## Review

Round 1 (range 7a31983d..9d2ea6cc): security-reviewer only (review=none; selected by pipelines, values and Terraform) - PASS, no findings. Local gates: terraform fmt -check and validate (init -backend=false), RepoLint check, Release builds of both projects. Post-merge checks 5-11 (deployed host, ingress, headers) need the Terraform apply and DNS record and are not run here. code/ui/ux reviewers did not run: review=none (owner default).

## Open questions

- Which BFF pipeline is the copy source? Quant's, not Platform's: same Node/Tailwind build,
  no SDK paths. Decided by tech-lead (Q4: one-to-one copies of the Quant files).
- Is `Cache-Control private, no-cache` needed (Q-004's rule)? No: it answered a per-response CSP
  nonce, which Platform-style hosting does not have; `no-cache` on `index.html` stays. Follows
  from tech-lead D1 (LG-002 copies `SpaEntryPoint` unchanged).
- Dev host name and the split into two releases: decided by tech-lead (Q4).
- Does `/health` on the app port answer 404 as on Quant? Yes: routed endpoints beat the SPA
  fallback and `RestrictToPort` answers 404 with an empty body off the management port. Settled
  by spec-review from `Extensions.cs` and `ManagementPort.cs`.
- CI pools: `leadgen-ci` hosted, `leadgensearch-ci` and all CD on `SH-Ubuntu`. Decided by
  tech-lead (D5).
