# CI/CD Pipelines (trunk-based, multi-stage)

ADR — one decision, recorded with context, decision, and consequences.

**Status:** Accepted · **Applies to:** `pipelines/`, `terraform/azure-devops/`, `terraform/azure-infra/`, `deploy/`

## Context

Lumini runs on Azure DevOps Pipelines, with Terraform managing the Azure DevOps
setup (Key Vault-backed Docker registry credentials, variable groups, and the
pipeline definitions themselves). Two questions had to be settled as the number
of services grows:

1. **How environments map to source control.** An earlier iteration used
   *branch-per-environment*: long-lived `dev`/`stg`/`prod` branches, each
   triggering the same YAML and selecting its environment at compile time.
   Promotion meant merging a branch forward. This couples "where code lives" to
   "where it deploys", multiplies branches per environment, and makes it possible
   for environments to drift (a fix merged to `dev` but not forward).

2. **How service pipelines are named and scoped.** Pipelines should be named per
   service (`Platform`, not `Platform-dev`), but they must serve all
   environments without colliding across the per-environment Terraform states.

## Decision

### Trunk-based + multi-stage

A single default branch (`main`) is the trunk. Each pipeline triggers on
commits to the trunk, builds/plans **once**, then promotes that single result
through environment stages, each behind its Azure DevOps **environment**
approval gate (`dev` may run unattended).

> **Current scope: `dev` only.** The stage templates and build-once model are
> designed for promotion `dev → stg → prod`, but only the `dev` stage is wired
> up today. Adding `stg`/`prod` is the planned next step — a parameterized stage
> per environment (its gate, variable group, and ADO environment), no structural
> change. The rest of this document describes that design; references to
> `stg`/`prod` are the intended target, not the current state.

- **`Azure DevOps`** (`pipelines/azure-devops.yml`) — applies the
  Terraform. Stages: `Project → Dev` (then `Stg → Prod` once added). Each stage
  plans and applies its root in **one job** via the reusable
  `pipelines/templates/terraform-stage.yml`, so the applied plan is exactly the
  planned one without the plan file leaving the agent (see *Plans are not
  artifacts* below).
- **`Azure Infra`** (`pipelines/azure-infra.yml`) — applies the **application's**
  Azure infrastructure (`terraform/azure-infra`: a resource group + Key Vault +
  App Configuration per env), separate from the Azure DevOps setup. Same
  `terraform-stage.yml` plan+apply model, stages `Dev → Stg → Prod`. See
  [`../../terraform/azure-infra/README.md`](../../terraform/azure-infra/README.md).
- **`Terraform CI`** (`pipelines/terraform-ci.yml`) — PR validation for **every**
  Terraform root: `fmt -check`, `validate`, and a real `plan` per root, with no
  apply, no state lock and no plan artifact. It is the branch-policy gate for
  `terraform/**` and is where a human reads the plan, before the merge.
- **`Platform`** / **`Access`** / **`Customer`** / **`Notifications`** / **`Quant`** / **`LeadGen`** / **`LeadGenSearch`** (`pipelines/platform.yml`, `access.yml`, `customer.yml`, `notifications.yml`, `quant.yml`, `leadgen.yml`, `leadgensearch.yml`) —
  build a service. Stage `Build` compiles, tests, and packages the container
  image **once** (via the .NET SDK's container publish into a tarball artifact —
  no Dockerfile). Stage `DeployDev` loads that artifact and deploys it to k3s via
  `pipelines/templates/container-deploy-stage.yml` (`DeployStg/Prod` follow the
  same template once those environments exist).
- **`LeadGen CI`** (`pipelines/leadgen-ci.yml`) and **`LeadGenSearch CI`**
  (`pipelines/leadgensearch-ci.yml`) (spec LG-004) - the PR gates of LeadGen's two
  zones. `LeadGen CI` is a copy of `Quant CI` (hosted `ubuntu-latest`, `useNode: true`,
  builds `LeadGen.Bff`, tests `test/LeadGen`, `test/BuildingBlocks`, `test/Host`; since
  spec LG-006 its triggers and the Terraform branch-policy filters include
  `src/Access/Kmg.Lumini.Access.Sdk/**` and the shared BFF persistence owner under
  `src/BuildingBlocks/`);
  `LeadGenSearch CI` is a copy of `Notifications CI` but on hosted `ubuntu-latest` (no Node, builds
  `LeadGenSearch.Api`, tests `test/LeadGenSearch`, `test/BuildingBlocks`, `test/Host`).
  Their CD pipelines, `LeadGen` (`pipelines/leadgen.yml`, release `leadgen`, image
  `lumini/leadgen`, its own ingress host) and `LeadGenSearch`
  (`pipelines/leadgensearch.yml`, release `leadgensearch`, image `lumini/leadgensearch`,
  no ingress), deploy to dev from `main` with `deploy/values/leadgen-dev.yaml` and
  `leadgensearch-dev.yaml`. `LeadGen` mounts `bff-db` and `caller-token` (spec LG-006); `LeadGenSearch` mounts `leadgensearch-db`, `caller-token`, `messaging`, `leadgensearch-cache` and `leadgensearch-places` (spec LG-005) and sets `CallerToken__Audience: lumini:leadgensearch` and `Services__accessapi__http__0: access:80`.
- **`Quant CI`** (`pipelines/quant-ci.yml`) — the PR gate for Quant's frontend
  (spec Q-002): it builds `Quant.Bff`, which builds `Quant.Web` and its Tailwind
  CSS (`useNode: true`), and runs `test/Quant`, `test/BuildingBlocks` and
  `test/Host`. No image and no deploy: those are the CD pipeline `Quant`'s
  (`pipelines/quant.yml`, spec Q-004), which on `main` runs the same test set,
  packages `lumini/quant` and deploys it to dev as the Helm release `quant`, on its
  own ingress host (see
  [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md)).
  The lab engine `Quant.LabEngine` (spec Q-003), which nothing in the
  deployable references yet, is built and tested through its test project under
  `test/Quant`, with no pipeline change.
- **`Bootstrap DEV`** (`pipelines/bootstrap-dev.yml`) — manually-queued, stands up
  the stateful / one-off cluster resources kept out of per-service CD (in-cluster
  PostgreSQL and RabbitMQ, the Mailpit mail catcher, and the `postgres`, `access-db`,
  `customer-db`, `notifications-db`, `leadgensearch-db`, `leadgensearch-places`, `bff-db`,
  `caller-token`, `access-admin`, `rabbitmq` and `messaging` Secrets, and the cache ACL user
  `leadgensearch` with its `leadgensearch-cache` Secret seeded from the Key Vault-linked `secrets-dev` variable group,
  which only this pipeline may use).
  Every run also sets the database role's and the broker user's passwords and
  restarts the deployments, so it is how a rotated value takes effect. Access and
  Customer mount `messaging`, so a fresh environment needs this run before their
  first deploy succeeds (spec 022); Notifications mounts `notifications-db` and
  `messaging` likewise (spec 023), and `caller-token` (spec 026). See
  [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md).

Pipelines are **created by Terraform**, one per service/concern, named after it.
The `module "azuredevops-pipeline"` build definition points at the committed
multi-stage YAML.

### Environment names (canonical)

There are exactly three environment slugs, in promotion order:

| Slug | Meaning |
|---|---|
| `dev` | Development (currently the only one wired up) |
| `stg` | Staging / pre-production |
| `prod` | Production |

**Use `stg`, never `test`.** This slug is the single source of truth for every
per-environment name across the repo, so it must match exactly:

- Resource names — `rg-lumini-<env>-infra`, `kv-lumini-<env>-infra`, `appcs-lumini-<env>`, …
- Terraform per-env files — `backend.<env>.hcl`, `terraform.<env>.tfvars`, state key `*/<env>/terraform.tfstate`
- ADO environments — exactly `<env>` (`dev`/`stg`/`prod`), one per tier, shared by every pipeline that deploys to it (not per service)
- Variable groups — `lumini-terraform-azure-<env>`, `secrets-<env>`, `docker-registry-<env>`

The project-scoped Terraform auth group is the only infra group without an env
suffix: `lumini-terraform-azure-project`.

### Two Terraform roots: `project` + `environments`

`terraform/azure-devops/` is split so that project-scoped resources are created
once while per-environment resources stay isolated:

| Root | State | Creates |
|---|---|---|
| `project/` | single | The pipelines (`Azure DevOps`, `Platform`, …); the `lumini-terraform-deployer` Azure RM service connection |
| `environments/` | one per env | Resource group `rg-lumini-<env>-devops`; two user-assigned identities (`id-lumini-keyvault-<env>`, `id-lumini-keyvault-secrets-<env>`); two vaults (`kv-lumini-<env>` for the registry secrets, `kv-lumini-<env>-app` for the application secrets) with their secrets and RBAC; per vault one Azure RM service connection (`lumini-keyvault-<env>`, `lumini-keyvault-secrets-<env>`) and its Key Vault-linked variable group (`docker-registry-<env>`, `secrets-<env>`) |

**No Azure credential is a stored secret** (spec 032). Every Azure RM service
connection uses `WorkloadIdentityFederation`:

- `lumini-terraform-deployer` (`project/main.tf`) is the existing deployer app
  registration (`deployer_client_id`). Its federated credential is created by hand
  from the root's `deployer_federation_issuer`/`_subject` outputs, since the
  `project` root has no `azurerm` provider. It is authorized for `Azure DevOps`,
  `Azure Infra` and `Terraform CI` only. `steps/terraform-plan-apply.yml` runs
  `init`, `plan` and `apply` as `AzureCLI@2` tasks on it and hands the connection
  to Terraform with `ARM_USE_OIDC=true` and `ARM_OIDC_REQUEST_TOKEN`; `azurerm`, its
  state backend and `azuredevops` all authenticate from those `ARM_*` variables,
  and neither `providers.tf` sets an auth argument.
- The two Key Vault connections each federate to their own managed identity:
  `modules/azuredevops-variable-group` creates the connection, an
  `azurerm_federated_identity_credential` on the identity from the connection's
  issuer and subject, and the group. Each vault has one reader
  (Key Vault Secrets User): `kv-lumini-<env>` the `keyvault` identity,
  `kv-lumini-<env>-app` the `keyvault-secrets` identity. The principal running
  Terraform is Secrets Officer on both.
- A local run needs only `az login` plus `TF_VAR_azure_subscription_id` and
  `TF_VAR_azure_tenant_id` (`azuredevops` uses the CLI, `use_cli`); see
  `terraform/azure-devops/README.md`.

RepoLint's `static-credential` rule keeps it so: `ARM_CLIENT_SECRET`,
`AZDO_PERSONAL_ACCESS_TOKEN`, `serviceprincipalkey` and
`service_connection_sp_client_secret` may not appear in a `*.yml`, `*.yaml`,
`*.tf`, `*.tfvars` or `*.hcl` file under `pipelines/` or `terraform/`.

The single-name pipeline (`Platform`) lives in the `project` root, so it is
created exactly once. It does **not** link variable groups in Terraform; the
multi-stage YAML selects each environment's `docker-registry-<env>` group **by
name**, authorized project-wide via `allow_access = true` in the environments
root. This keeps the project root free of any cross-state dependency on the
per-environment states. The `project` root also creates the per-tier ADO
deployment environments (`dev`/`stg`/`prod`) and the other pipelines (`Access`,
`Customer`, `Customer CI`, `Notifications`, `Notifications CI`, `Quant`, `Quant CI`, `LeadGen`,
`LeadGen CI`, `LeadGenSearch`, `LeadGenSearch CI`, `Azure Infra`,
`Bootstrap DEV`).

**A new service's first deploy is by hand.** Its pipelines exist only once the
`Azure DevOps` pipeline has applied the Terraform that declares them, which happens on
the merge - so the merge commit itself triggers no CD for it. After that apply, run
`Bootstrap DEV` for the Secrets it mounts, queue its CD by hand, and "Permit" the first
deploy on the `dev` environment (Customer, spec 015; Notifications, spec 023). A
service that mounts no Secret skips the `Bootstrap DEV` run (Quant, spec Q-004). LeadGen mounts `bff-db` and `caller-token` since spec LG-006, so it needs it.

**LeadGenSearch's rollout order** (spec LG-005): `terraform apply` with `places_api_key` supplied
(`TF_VAR_places_api_key`; it adds `cache-leadgensearch-password` and `places-api-key` to the
`secrets-dev` group), deploy Access (the new `Search` grants and audience), run `Bootstrap DEV`,
deploy LeadGenSearch, then flush the authorization cache so cached contexts gain the `Search`
grant (`kubectl -n lumini-dev rollout restart deployment/cache`). The key is restricted to Places
API (New) in Google Cloud, which also holds the budget alert and a request cap; the free
allowance is per billing account.
A CI pipeline appears the same way: on the PR that adds it, nothing runs it, so the
PR is gated by the other services' CI for the shared code it touches; once the merge's
apply has created it, it is queued once by hand on `main` to show it green (Quant CI,
spec Q-002).

The **application's** Azure infrastructure is a separate concern with its own
root, `terraform/azure-infra/` (one `environments/` state per env), applied by
the `Azure Infra` pipeline — not part of these two azure-devops roots. See
[`../../terraform/azure-infra/README.md`](../../terraform/azure-infra/README.md).

### Per-env registry, build-once-compile

The image is compiled once in `Build`; each deploy stage pushes that same image
to its environment's registry using credentials from that environment's Key
Vault-linked variable group, then deploys it with `helm upgrade --install` of the
generic `deploy/charts/lumini-service` chart into the self-hosted k3s cluster,
with `deploy/values/<release>-<env>.yaml` and the pushed image (`--wait`, so a pod
that never becomes ready fails the stage; on failure it collects diagnostics, then
rolls back to the previous revision, if there is one)
(`pipelines/templates/container-deploy-stage.yml`; see
[`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md)).

### Path-scoped triggers

Each service pipeline triggers only on its own code plus the shared code it
compiles against - e.g. the Platform pipeline watches `src/Platform/**` (the BFF,
its infrastructure and Web), `src/BuildingBlocks/**`,
`src/Host/Kmg.Lumini.ServiceDefaults/**`, and
`src/Access/Kmg.Lumini.Access.Sdk/**` and the Customer and Notifications SDKs, but
**not** the rest of Access or other services. The CD trigger, the PR merge gate (below)
and the test selection all follow one zone map, `pipelines/test-zones.json`.

**Scoped by zone.** Every service is a zone of its own (spec 020), so its trigger,
path filter and test set name the zone folder - `src/Access/**` and `test/Access`,
`src/Customer/**` and `test/Customer`, `src/Notifications/**` and `test/Notifications`,
`src/Platform/**` and `test/Platform`, `src/Quant/**` and `test/Quant`,
`src/LeadGen/**` and `test/LeadGen`, `src/LeadGenSearch/**` and `test/LeadGenSearch` - plus
the projects of other zones it compiles against: the Access SDK for Platform, Customer,
Notifications and LeadGen; `Access.Sdk.Gate` for Customer and Notifications; the Customer and
Notifications SDKs for Platform (spec 026); and `LeadGenSearch.Sdk` with its unit tests for
LeadGen (specs LG-007, LG-009). A change to Access's internals then gates and deploys only
Access. `Access.Sdk.Gate.UnitTests` lives under `test/Access` and runs in the Access CI.
Quant's filter, `/src/Quant/*`, does not match the future `src/QuantCompute/` zone. LeadGen's
filter, `/src/LeadGen/*`, requires the prefix `/src/LeadGen/`, which `/src/LeadGenSearch/`
does not have, so the two gates are independent; the filter and the YAML trigger keep the
trailing slash.

#### The zone map

`pipelines/test-zones.json` is the one source of each zone's code, tests and dependencies
(spec 031). It has three parts:

- `zones` - one entry per zone (Platform, Access, Customer, Notifications, Quant, LeadGen,
  LeadGenSearch, Tools): its `sources`, its `tests`, and the `shared` groups it compiles
  against. A zone's name lower-cased is its `local.services` key in `project/main.tf`.
- `shared` - groups several zones depend on (`BuildingBlocks`, `ServiceDefaults`,
  `LeadGenSearchSdk`), each with its own `sources` and `tests`.
- `alwaysFull` - the files the selection itself depends on: the map, `steps/dotnet-ci.yml`,
  `steps/dotnet-test.yml`, `test/Directory.Build.props` and the selector's files in RepoLint.

A path is repo-root-relative; a directory ends in `/` and matches by prefix, a file matches
exactly. The pure rules live in `tools/Kmg.Lumini.Tools.RepoLint/TestZones.cs`, the git and
process I/O in `TestZonesCommand.cs`, behind RepoLint's `tests` command.

#### Which tests a pipeline runs

Every CI and CD pipeline passes only its `zone` to `steps/dotnet-ci.yml` /
`steps/dotnet-test.yml`; no pipeline lists test paths. The step builds RepoLint and asks
`tests <zone>` for the test projects: every `*.UnitTests.csproj` and
`*.IntegrationTests.csproj` under the selected test paths, found recursively, each run on
its own (the first integration project is `Quant.Bff.IntegrationTests`, see
[08-Testing-Strategy.md](08-Testing-Strategy.md)).

- **On a PR** (`Build.Reason` `PullRequest`, `--pr`): the zone's own tests always, and a
  shared group's tests only when the PR changes a file under that group's `sources` or
  `tests`. The changes are `git diff HEAD^1 HEAD` on the build-validation merge commit;
  `steps/dotnet-ci.yml` checks out with `fetchDepth: 2` so the first parent exists.
- **Fail-safe.** The PR selection falls back to the zone's full set, with the reason in the
  log, when the changes cannot be read (no two-parent `HEAD`, a git failure), the change
  list is empty, or a changed file is in `alwaysFull`. A failure costs time, never coverage.
- **On CD** the zone's full set runs - its tests plus every shared group it lists - on the
  commit it ships, which catches a break between two PRs that each passed a narrower
  selection.

`test/Platform` builds `Platform.Web.UnitTests`, `test/Quant` builds `Quant.Web` through
`Quant.Bff`, and `test/LeadGen` builds `LeadGen.Web`; all need npm for their MSBuild targets,
which only those zones' pipelines provide.

Opt-in container checks are outside this discovery: the LeadGen pilot check runner
`Kmg.Lumini.LeadGen.Pilot.Checks` (spec LG-036; its `retention` and `authorization` suites,
spec LG-037, its multi-phase `quota` suite, spec LG-038, its `cleanup` suite, spec LG-039, and its
multi-phase `budgets` suite, spec LG-040) is
an executable, not a
`*.UnitTests` or `*.IntegrationTests` project, and no pipeline runs it, so no PR gate needs a
container runtime; only its pure `Pilot.Checks.UnitTests` is discovered. The quota suite's
PostgreSQL races run only when someone starts it with `start.ps1 -CheckSuite quota`, the
organization deletion cleanup over RabbitMQ with its pilot host restart only with
`start.ps1 -CheckSuite cleanup`, and the Search budget, deadline, disconnect and workload checks
only with `start.ps1 -CheckSuite budgets`.

### Merge gating — branch-policy build validation

A PR into `main` can only merge once the affected service's build + tests pass.
This is an Azure DevOps **branch policy → build validation** (`blocking`), not a
YAML trigger — so the service YAML keeps `pr: none` (enabling `pr` would
double-run it).

- Each service has a thin, build-and-test-only **CI pipeline** (`<svc>-ci.yml`,
  sharing `pipelines/steps/dotnet-ci.yml`) — no image packaging, no deploy.
  That keeps PR feedback fast and separate from the CD pipeline.
- Each build-validation policy is **path-scoped** (`filename_patterns`) to the
  service's own code plus the shared code it compiles against - the zone's paths in
  the zone map. A PR that does not touch those paths leaves the policy *not
  applicable*, so it does not block. This is what keeps the gate cheap as the
  number of services grows: only affected services validate.
- The CD pipeline, CI pipeline, and build-validation policy for every service are
  generated together from one `local.services` entry in `project/main.tf` via
  `for_each`. Its policy's `filename_patterns` is `local.path_filters[<key>]`, derived
  from `pipelines/test-zones.json`, not written out: per zone, the `sources` and `tests`
  of the zone and of the shared groups it lists, plus every `alwaysFull` file (`/dir/*` for
  a directory, `/file` for a file). `local.zones` is indexed by the service key with no
  default, so a service without a zone fails the plan, and because `alwaysFull` gates every
  service, a change to the map or the test step runs every CI on its full set. The same entry authorizes its CD and CI pipelines on
  the self-hosted `SH-Ubuntu` pool, per pipeline rather than project-wide: the pool
  runs on the cluster node, so it stays closed to pipelines nobody declared.
- **A service may have CI and no CD.** An entry's `cd_yaml` is optional:
  `module.service_cd` iterates only over the entries that set it, while
  `module.service_ci` and the policy cover every entry. No entry uses it today:
  `quant` did (`cd_yaml = null`, spec Q-002) until its CD pipeline arrived
  (`cd_yaml = "pipelines/quant.yml"`, spec Q-004).
- **Renaming a service keeps its history with `moved`.** When Customer's code
  became Access (spec 014), a `moved` block re-keyed `module.service_cd["customer"]`
  to `["access"]`, so the CD definition and its deploy history were updated in
  place as `Access`. Only the CD moved: the key `customer` is still declared for
  the skeleton's CI, and Terraform refuses to move an address that is still
  declared, so `Customer CI` and its policy stayed in place as the skeleton's
  gate and `Access CI` was created new. Once applied, the block was removed: when
  Customer got a CD of its own (spec 015), `service_cd["customer"]` was declared
  again, and Terraform refuses a declared address as the source of a move.
- **A path filter follows every project reference across a service line.**
  Platform.Web references `Customer.Sdk` and `Notifications.Sdk`, so Platform's
  filter and trigger carry them; the Infrastructure of Customer and of Notifications
  references `Access.Sdk.Gate` (and through it `Access.Sdk`), so theirs carry both
  (spec 026).
- **Terraform is gated the same way.** `Terraform CI` has its own blocking
  policy, scoped by `var.terraform_path_filters` to every Terraform root plus the
  pipeline files that plan and apply them, plus `pipelines/test-zones.json`, from which
  the project root derives the service filters; `pipelines/azure-devops.yml` triggers on the
  map too, so a merged map change re-applies the branch policies. Terraform previously had *no* PR
  validation at all: the first plan of a change ran after the merge, with apply
  already queued behind it — and for the `Project` stage, applying with no
  environment gate at all. The plan is now read at review time, where it can
  still change the outcome.
- **Repository rules gate every PR.** The `RepoLint` pipeline
  (`pipelines/repo-lint.yml`, Microsoft-hosted) builds and unit-tests
  `tools/Kmg.Lumini.Tools.RepoLint`, then runs its `check`: the generated docs index
  `docs/.index/` matches the docs; no section of `docs/Architecture/**` or
  `docs/Quant/spec/**` passes 8,000 bytes, ID table rows not counted; an active spec
  stays inside its tier's size budget in bytes with LF line endings, its `Plan`, `Tasks`
  and `Review` sections not counted (Tier 1: 17 500, Tier 2: 28 000); a `| DEC-NN |` row
  stays at or under 600 characters; `Lumini.slnx` mirrors the disk; no Moq or
  FluentAssertions package is referenced; a `[Fact]`/`[Theory]` name has 2 to 4
  underscore-separated parts; `zone-map`: every test project under `test/` is covered by
  a zone's or shared group's `tests`, every mapped path exists, a zone names only known
  shared groups, and an existing directory path ends in `/`. Its blocking build-validation policy on `main` is a
  resource in `terraform/azure-devops/project` with no path filter. Locally:
  `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- check`; `-- index`
  regenerates the index, committed with any change under `docs/`.

### Plans are not artifacts

A Terraform plan file stores every variable value in cleartext — `sensitive = true`
masks CLI *output*, not the file. These roots take no Azure credential (the pipelines
authenticate through workload identity federation, spec 032), but they do take
registry credentials and application secrets (`TF_VAR_docker_registry_password`,
`TF_VAR_platform_administrator_password`, `TF_VAR_places_api_key`) as inputs and
generate the rest, so publishing the plan as a pipeline artifact would
hand those to anyone with read access to the run. Plan and apply therefore share a
single job (`steps/terraform-plan-apply.yml`): the plan is written locally, applied
in place, and deleted. `-detailed-exitcode` skips the apply when nothing changed.

The review the artifact was meant to enable happens on the PR instead, in
`Terraform CI`, where the plan appears as masked log output rather than a
downloadable file.

### Provider versions are locked

`.terraform.lock.hcl` is committed for every root (for `linux_amd64` and
`windows_amd64`), so a local run, the PR plan and the apply resolve the same
provider builds. The constraints in `versions.tf` are ranges - `azuredevops`
`~> 1.11` (ADO OIDC and `use_cli`), `azurerm` `~> 4.0` - and every root requires
Terraform `>= 1.11.2`, the first release whose `azurerm` backend refreshes an ADO
OIDC token; the pipelines install `1.17.1` (`terraformVersion`). Without the lock
file each `terraform init` was free to pick a newer provider.
Refresh with `terraform providers lock -platform=linux_amd64 -platform=windows_amd64`.

## Consequences

- **Single source of truth for environment promotion.** One commit on trunk
  flows through the environment stages in order (today just `dev`; `stg`/`prod`
  slot in as added stages); there is no per-environment branch to keep in sync.
  Gates, not merges, control progression.
- **Pipelines scale by service.** Adding a service is one `local.services` entry
  in `project/main.tf` (consumed by `for_each`) plus its two thin YAMLs
  (`<svc>.yml` + `<svc>-ci.yml`, or only `<svc>-ci.yml` with `cd_yaml = null` for
  a service that is not deployed); that one entry generates the CD pipeline, the
  CI pipeline, and the main-branch build-validation policy. The name stays clean
  (`<Service>` / `<Service> CI`), with no per-environment duplication.
- **Bootstrap is a known chicken-and-egg.** The `Azure DevOps` pipeline is
  created by the `project` root it later applies (and that root also creates the
  ADO environments the pipeline targets), so the `project` root must be applied
  **once locally** first. See `terraform/azure-devops/README.md`.
- **One-time Azure DevOps setup per stage.** Each stage's ADO **environment**
  (the gate target) is created by the `project` root (`azuredevops_environment`,
  authorized project-wide), so it needs no manual creation. What still needs
  manual setup is the **variable group**:
  `lumini-terraform-azure-project` (project root) /
  `lumini-terraform-azure-<env>` (shared with the `Azure Infra` pipeline) for
  infra - `ARM_SUBSCRIPTION_ID`, `ARM_TENANT_ID` and the `TF_VAR_` inputs, no
  Azure credential - and `platform-*` for Platform. Once, by hand, the deployer's
  service principal is added to the organization (Basic) and to the project's
  Project Administrators, and after the first apply of the `project` root its
  federated credential is created on the deployer app registration
  (`az ad app federated-credential create`, from the `deployer_federation_*`
  outputs); see `terraform/azure-devops/README.md`.
- **Reusable stage templates** (`terraform-stage.yml`,
  `container-deploy-stage.yml`) keep the per-stage YAML DRY and make a new
  environment a parameter, not a copy.
- **The runtime target is the self-hosted k3s cluster.** The deploy step in
  `container-deploy-stage.yml` pushes the image to the environment's registry and
  runs `helm upgrade --install` of `deploy/charts/lumini-service` against k3s, on
  the agent that shares the node. See
  [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md).
- ✅ **The application secrets are in Key Vault** (spec 017, own vault since
  spec 032). The ten values the `Bootstrap DEV` pipeline turns into cluster
  `Secret`s (`local.app_secrets` in `terraform/azure-devops/environments/main.tf`:
  `postgres-password`, `rabbitmq-password`, `caller-token-signing-key`,
  `platform-administrator-password`, five `cache-<service>-password`s and
  `places-api-key`) live in `kv-lumini-<env>-app`, apart from the registry
  credentials in `kv-lumini-<env>`, and reach the pipeline through the
  Key Vault-linked `secrets-<env>` group, resolved at queue time. Terraform
  generates the database, broker and cache passwords and the signing key (`random_password`,
  no special characters, since they end up in connection strings, an `amqp://` URI or
  SQL); the
  administrator's first password is supplied as
  `TF_VAR_platform_administrator_password`, the Places key as `TF_VAR_places_api_key`. Rotation: `terraform apply
  -replace=random_password.<name>`, then a `Bootstrap DEV` run.
- **Through Azure DevOps the application secrets are reachable only via
  `lumini-keyvault-secrets-<env>` and via the deployer** (spec 032). That
  connection's identity is the only reader of `kv-lumini-<env>-app`; the
  connection and `secrets-<env>` are authorized for `Bootstrap DEV` alone
  (`allow_access = false`, `authorized_pipeline_id`) and each carries a branch
  control allowing `refs/heads/main` only. The registry connection
  `lumini-keyvault-<env>` stays authorized project-wide, but its identity reads
  only `kv-lumini-<env>`. `lumini-terraform-deployer` is Secrets Officer on both
  vaults and its federated subject is per connection, not per branch, so a PR plan
  in `Terraform CI` keeps those rights.
- **Debt: one deployer connection for every environment.** The pipelines name
  `lumini-terraform-deployer` literally; a `stg`/`prod` environment gets its own
  `lumini-terraform-deployer-<env>`, which turns the name into a template
  parameter.

## Alternatives considered

- **Branch-per-environment (previous model).** Rejected: couples code location to
  deployment target, multiplies branches, and risks environment drift on
  forward-merge.
- **One pipeline per service per environment (`Platform-dev`, …).** Rejected:
  pollutes the pipeline list and contradicts per-service naming.
- **Single consolidated Terraform state for all environments + pipelines.**
  Rejected: one blast radius across every environment; the per-environment state
  isolation is deliberate.
