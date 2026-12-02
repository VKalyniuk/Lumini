# Azure DevOps infrastructure (Terraform)

Terraform that manages the Lumini Azure DevOps setup. It is split into two roots
so that **project-scoped** resources (the pipelines) are created once, while
**per-environment** resources (Key Vault + variable group) stay isolated with
their own state.

```
azure-devops/
├── modules/
│   ├── keyvault/                      # vault + RBAC + secrets
│   ├── azuredevops-variable-group/    # WIF service connection + its federated credential + linked variable group
│   └── azuredevops-pipeline/          # build definition from a committed YAML
├── environments/                      # PER-ENV root (own state per env)
│   ├── *.tf, providers, variables, outputs
│   ├── backend.dev.hcl                # per-env state location (committed)
│   └── terraform.dev.tfvars           # per-env non-secret config (committed)
└── project/                           # PROJECT root (single state)
    ├── *.tf                           # "Azure DevOps" + per-service CD/CI pipelines + PR branch policies + deployer connection
    └── backend.project.hcl            # project state location (committed)
```

## Roots

### `environments/` — per environment (currently dev only)

One isolated copy per environment (own state key + `terraform.<env>.tfvars`).
The code is environment-agnostic; add an env by adding its `backend.<env>.hcl` +
`terraform.<env>.tfvars` and a stage in `pipelines/azure-devops.yml`.
`environment` drives every resource name (`rg-lumini-<env>-devops`,
`kv-lumini-<env>`, `kv-lumini-<env>-app`, `id-lumini-keyvault-<env>`), and the
variable-group / service-connection names carry the env suffix so they don't
collide within the shared Azure DevOps project.

| Resource | Provider | Purpose |
| --- | --- | --- |
| Resource group `rg-lumini-<env>-devops` | `azurerm` | Hosts both Key Vaults and both identities |
| User-assigned managed identities `id-lumini-keyvault-<env>`, `id-lumini-keyvault-secrets-<env>` | `azurerm` | The identities behind the two Key Vault service connections, one each; neither has a secret |
| Key Vault `kv-lumini-<env>` (RBAC auth) | `azurerm` | Stores the registry secrets `docker-registry-server` / `-username` / `-password` |
| Key Vault `kv-lumini-<env>-app` (RBAC auth) | `azurerm` + `random` | Stores the ten application secrets Bootstrap turns into cluster Secrets: `postgres-password`, `rabbitmq-password`, `caller-token-signing-key` and `cache-access-password`, `cache-customer-password`, `cache-notifications-password`, `cache-quant-password`, `cache-leadgensearch-password` (generated; specs 017, 022, 030), `platform-administrator-password` and `places-api-key` (supplied as `TF_VAR_*`) |
| Role assignments | `azurerm` | Deployer → Key Vault Secrets Officer on both vaults; `id-lumini-keyvault-<env>` → Secrets User on `kv-lumini-<env>` only; `id-lumini-keyvault-secrets-<env>` → Secrets User on `kv-lumini-<env>-app` only |
| Azure RM service connections `lumini-keyvault-<env>`, `lumini-keyvault-secrets-<env>` (workload identity federation) | `azuredevops` | Let each variable group read its own vault, each as its own identity |
| Federated identity credentials, one per identity | `azurerm` | Make each identity trust its connection's issuer and subject (audience `api://AzureADTokenExchange`); held by `modules/azuredevops-variable-group` next to the connection |
| Variable group `docker-registry-<env>` (linked to `kv-lumini-<env>`, `allow_access`) | `azuredevops` | Exposes the registry secrets to every pipeline; its connection is authorized project-wide |
| Variable group `secrets-<env>` (linked to `kv-lumini-<env>-app`) + pipeline authorizations | `azuredevops` | Exposes the application secrets to `Bootstrap <ENV>` only: the group and its connection are each authorized for that pipeline alone |
| Branch checks `main only` on `lumini-keyvault-secrets-<env>` and `secrets-<env>` | `azuredevops` | `Bootstrap <ENV>` queued on any branch but `main` cannot read the application secrets |

Secrets are read from the vault **at pipeline queue time** — the vault is the
single source of truth; values are never copied into Azure DevOps.

### `project/` — project-scoped, created once

Creates, from committed YAML: the `Azure DevOps` pipeline, and — for every
entry in `local.services` (`project/main.tf`) via `for_each` — a service's **CD
pipeline** (`<Service>` → `pipelines/<svc>.yml`, build + deploy on `main`; only for
an entry whose `cd_yaml` is set), its
**CI pipeline** (`<Service> CI` → `pipelines/<svc>-ci.yml`, build + test), and a
**branch-policy build validation** on `main` that blocks merging a PR until that
CI is green (path-scoped to the service's code + shared deps — see
`docs/Architecture/07-CICD-Pipelines.md`). The pipelines do **not** link variable
groups: the CD YAML selects each environment's `docker-registry-<env>` group by
name (authorized project-wide via `allow_access = true` in the environments
root).

It also creates the **deployer service connection** `lumini-terraform-deployer`
(Azure RM, workload identity federation): the identity the three Terraform
pipelines `Azure DevOps`, `Azure Infra` and `Terraform CI` run as, for the
providers and the state backend, through `AzureCLI@2` in
`pipelines/steps/terraform-plan-apply.yml`. It points at the existing deployer app
registration (`deployer_client_id` in `project/variables.tf`) and is authorized
for those three pipelines only. The app registration trusts the connection
through a federated credential created by hand from the root's
`deployer_federation_issuer` / `deployer_federation_subject` outputs - this root
has no `azurerm` provider (*Bootstrap order*, step 3). For the connection the
root takes `azure_subscription_id` and `azure_tenant_id`, which have no
defaults.

It also creates the **ADO deployment environments** (`azuredevops_environment` in
`local.deploy_environments`) that the pipelines' deployment jobs target — one per
tier: **`dev`, `stg`, `prod`** — each authorized project-wide so the first deploy
needs no manual "Permit". Every pipeline deploying to a tier (Access, Platform,
azure-infra, Bootstrap) targets the same environment, so a single approval/check
on `stg`/`prod` gates all deploys to that tier. The project root itself has no
environment — its azure-devops Project stage applies as a plain job.

Alongside the service pipelines it creates the **`Terraform CI`** pipeline
(`pipelines/terraform-ci.yml`) and its own blocking branch policy, scoped by
`var.terraform_path_filters` to every Terraform root plus the pipeline files that
plan and apply them. That gate runs `fmt -check`, `validate` and a `plan` for each
root on the PR — the plan is read there, before the merge, because the `Project`
stage applies straight away once merged.

Add a new service by adding one `local.services` entry in `project/main.tf`
(`cd_yaml`, `ci_yaml`), its zone in `pipelines/test-zones.json` (the branch
policy's path filters are derived from that map, spec 031) plus its two thin
YAMLs — `for_each`
generates the CD pipeline, CI pipeline, and branch policy, and authorizes both
pipelines on the self-hosted `SH-Ubuntu` pool, so a new service's first run does
not wait on a manual "Permit". The tier environments are shared, so nothing to
add there. A service that is
built and tested but not deployed sets `cd_yaml = null` and has only its CI YAML:
`module.service_cd` iterates only over the entries that set it. None does today:
`platform`, `access` and `customer` have both.

Renaming a service's key re-keys its state with a `moved` block, so its
definitions are updated in place and keep their run history: when Customer's
code became Access (spec 014), `module.service_cd["customer"]` moved to
`["access"]`. Only an address that is no longer declared can be moved, so
`service_ci["customer"]` and its policy stayed as the skeleton's gate and
Access's CI and policy were created new. That `moved` block was removed once
applied, when Customer got a CD of its own (spec 015): `service_cd["customer"]`
is declared again, and terraform refuses a declared address as a move's source.

## Provider lock files

`.terraform.lock.hcl` is **committed** for every root, locked for `linux_amd64`
(the pipeline agents) and `windows_amd64` (local dev), so every `terraform init`
resolves the same provider builds. After changing a provider constraint in
`versions.tf`, refresh it and commit the result:

```bash
terraform providers lock -platform=linux_amd64 -platform=windows_amd64
```

## Prerequisites

These must exist **before** the first `terraform init` / `apply` — Terraform
does not bootstrap them.

- Terraform >= 1.11.2, the first release whose azurerm backend refreshes an Azure
  DevOps OIDC token (the pipelines pin 1.17.1)
- An Azure subscription, and an Azure DevOps organization **connected to the
  deployer's Entra tenant**: the `azuredevops` provider authenticates with an
  Entra token - the deployer connection's OIDC token in a pipeline, `az login`
  locally - never with a personal access token
- An **existing Azure DevOps project** (`azure_devops_project_name`) and **Git
  repository** (`azure_devops_repository_name`) — read as data sources
- The **deployer app registration** (`deployer_client_id` in
  `project/variables.tf`) with, on the target subscription: `Contributor` +
  `User Access Administrator` (or `Owner`; the AD role is required for Key Vault
  role assignments), plus `Storage Blob Data Contributor` on the state container.
  It has no client secret: it trusts `lumini-terraform-deployer` through a
  federated credential (*Bootstrap order*, step 3)
- The deployer's service principal **added to the Azure DevOps organization**
  with **Basic** access and to Lumini's **Project Administrators** group, by hand,
  once: in a pipeline the `azuredevops` provider acts as the deployer and creates
  the pipelines, service connections, variable groups, checks and branch policies
- Remote state storage account/container (see `environments/backend.hcl.example`).
  The `project` root reuses the same account/container with a distinct state key
- For a local run, an `az login` as a person with the same Azure roles who is a
  Project Administrator of Lumini (see *Local runs*)

The Key Vault service connections need nothing beforehand: their identities and
federated credentials are created by the environments root.

## Bootstrap order (first time)

Two things in the `project` root are a chicken-and-egg: the `Azure DevOps`
pipeline is **created by** the root it later applies, and the `dev`/`stg`/`prod`
**ADO environments** are created by that root yet are **needed by** the pipeline
(its Dev stage is a `deployment` job targeting `dev`). ADO resolves environments
before a run starts, so the pipeline can't create what it needs to launch. The
same holds for `lumini-terraform-deployer`: every Terraform pipeline runs on it,
and it works only once the deployer app registration trusts it. Break all three
once, locally — the local `apply` of the project root creates the pipelines,
the environments **and** the deployer connection:

1. **By hand:** add the deployer's service principal to the organization (Basic)
   and to Lumini's Project Administrators (*Prerequisites*).
2. **Locally:** apply the project root.
3. **By hand:** create the deployer's federated credential from the root's
   outputs. Until it exists, every Terraform pipeline fails to sign in.
4. **Locally:** apply each environment's root.

```bash
az login   # into the deployer's tenant; no personal access token
export TF_VAR_azure_subscription_id="..."   # = ARM_SUBSCRIPTION_ID
export TF_VAR_azure_tenant_id="..."         # = ARM_TENANT_ID

# 2. Pipelines, ADO environments and lumini-terraform-deployer (project root).
#    The rest of its config is in variable defaults; the backend and both
#    providers authenticate with your az login.
cd project
terraform init -backend-config=backend.project.hcl
terraform apply

# 3. The deployer app registration trusts lumini-terraform-deployer.
#    DEPLOYER_CLIENT_ID is deployer_client_id's default in project/variables.tf.
ISSUER=$(terraform output -raw deployer_federation_issuer)
SUBJECT=$(terraform output -raw deployer_federation_subject)
az ad app federated-credential create --id "$DEPLOYER_CLIENT_ID" --parameters "{
  \"name\": \"lumini-terraform-deployer\",
  \"issuer\": \"$ISSUER\",
  \"subject\": \"$SUBJECT\",
  \"audiences\": [\"api://AzureADTokenExchange\"]
}"

# 4. Each environment's Key Vaults, identities, connections and variable groups
#    (see Usage below for the other TF_VAR_* it needs).
cd ../environments
terraform init -backend-config=backend.dev.hcl
terraform apply -var-file=terraform.dev.tfvars
```

After that, all changes flow through the `Azure DevOps` pipeline:
`Project → Dev` (see `pipelines/README.md`). The Project stage re-applies the
project root idempotently, so the already-created environments are a no-op.

> **Do not hand-create the environments in the ADO UI.** They are managed by the
> project root, so a manual one is "already exists" to Terraform on the next
> apply (it isn't in state). If you already created them (e.g. trying to unblock
> the pipeline), **import** them instead of deleting — Terraform then adopts them:
>
> ```bash
> cd project
> terraform init -backend-config=backend.project.hcl
> PROJ_ID=$(az devops project show --project Lumini --query id -o tsv)
> # environment ids: ADO → Pipelines → Environments → open → .../_environments/<ID>, or:
> #   az devops invoke --area distributedtask --resource environments \
> #     --route-parameters project=Lumini --api-version 7.1 --query 'value[].{name:name,id:id}' -o table
> terraform import 'azuredevops_environment.this["dev"]'  $PROJ_ID/<devId>
> terraform import 'azuredevops_environment.this["stg"]'  $PROJ_ID/<stgId>
> terraform import 'azuredevops_environment.this["prod"]' $PROJ_ID/<prodId>
> terraform apply   # reconciles (creates the pipeline authorizations, etc.)
> ```

## Local runs

A local run authenticates with `az login` alone, into the deployer's tenant:
azurerm, its state backend and `azuredevops` (`use_cli`, on by default) all use
the Azure CLI, and both roots take only `TF_VAR_azure_subscription_id` and
`TF_VAR_azure_tenant_id` besides what *Usage* lists. No personal access token
and no client secret is needed, and none is set anywhere. The precondition is
an organization connected to the deployer's Entra tenant (*Prerequisites*).

> **A local plan of the environments root is not the pipeline's plan.** Both
> vaults grant Key Vault Secrets Officer to whoever runs Terraform
> (`deployer_secrets_officer`, from `azurerm_client_config`), so a local plan
> shows that role assignment moving from the deployer to you on both vaults, and
> reading the secrets needs a Key Vault data role on both vaults that your user
> does not have. Review a change through `Terraform CI` on the PR and apply it
> through the `Azure DevOps` pipeline. A first-time local apply (*Bootstrap
> order*, step 4) grants the role to you; the pipeline's next apply moves it to
> the deployer.

## Usage (environments root)

```bash
cd environments

# az login first (see Local runs). Secrets + external dependencies supplied
# out-of-band (NOT in the tfvars).
export TF_VAR_azure_subscription_id="..."            # = ARM_SUBSCRIPTION_ID
export TF_VAR_azure_tenant_id="..."                  # = ARM_TENANT_ID
export TF_VAR_docker_registry_server="registry.example.com"
export TF_VAR_docker_registry_username="..."               # secret
export TF_VAR_docker_registry_password="..."               # secret
export TF_VAR_platform_administrator_password="..."        # secret
export TF_VAR_places_api_key="..."                         # secret

# Run against one environment, using its committed backend + tfvars
terraform init -reconfigure -backend-config=backend.dev.hcl
terraform plan  -var-file=terraform.dev.tfvars
terraform apply -var-file=terraform.dev.tfvars
```

> `backend.dev.hcl` is committed (state location only, no secrets). In CI the
> `Azure DevOps` pipeline runs the `Dev` stage gated by its ADO environment.

## Consuming the variable group in a pipeline

```yaml
variables:
  - group: docker-registry-dev   # docker-registry-<env>

steps:
  - script: docker login $(docker-registry-server) -u $(docker-registry-username) --password-stdin
```

> Key Vault secret names allow only alphanumerics and dashes, so pipeline
> variables use the dashed names exactly (`$(docker-registry-password)`). These
> are Key Vault-backed, hence always secret — map them into scripts via `env:`.
