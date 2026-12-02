# Azure application infrastructure (Terraform)

Terraform that provisions the **application's** Azure infrastructure (as opposed
to `azure-devops/`, which manages the Azure DevOps setup). Per environment it
creates a resource group holding a Key Vault and an App Configuration store —
the foundation the application's config/secrets will sit on.

> **Current state:** the Key Vault and App Configuration store are provisioned
> but **empty** (no secrets / no keys yet). The Customer DB password does **not**
> flow through here — it lives in the `secrets-<env>` variable group and reaches
> the container directly via the `Bootstrap DEV` pipeline (see *Where the DB
> password comes from* below). The vault/store are kept ready for config that
> genuinely belongs in Azure (shared, non-secret settings; secrets consumed by a
> future Azure-hosted workload).

```
azure-infra/
├── modules/
│   ├── keyvault/             # vault + RBAC (+ secrets when added)
│   └── app-configuration/    # store (system identity) + RBAC (+ Key Vault-reference keys when added)
└── environments/             # PER-ENV root (own state per env)
    ├── *.tf, providers, variables, outputs
    ├── backend.<env>.hcl       # per-env state location, dev/stg/prod (committed)
    └── terraform.<env>.tfvars  # per-env non-secret config, dev/stg/prod (committed)
```

## What it creates (per environment)

| Resource | Name (dev) | Purpose |
| --- | --- | --- |
| Resource group | `rg-lumini-dev-infra` | Hosts the app infra for the env |
| Key Vault (RBAC) | `kv-lumini-dev-infra` | Secret store (empty for now) |
| App Configuration | `appcs-lumini-dev` | App config store, RBAC data plane, system identity (empty for now; dev: Free tier) |
| Role assignments | — | Deployer → Secrets Officer + App Config Data Owner; App Config identity → Key Vault Secrets User |

The App Configuration store's system identity already holds **Key Vault Secrets
User**, so the moment you add a Key Vault-reference key (`key_vault_references`
in `main.tf`) it can resolve the secret itself — no app-side Key Vault access
needed.

The App Configuration pricing tier is per-env via `app_configuration_sku`
(default `standard`); dev runs on `free`. **Free is limited to one store per
subscription**, so if stg/prod share dev's subscription they must stay on
`standard`.

## Environments

The pipeline runs only `Dev`. The `Stg` and `Prod` stages are written in
`pipelines/azure-infra.yml` but commented out, though their committed
`backend.<env>.hcl` + `terraform.<env>.tfvars` are already in `environments/`.
Uncommented, they run `Dev -> Stg -> Prod` (chained via `dependsOn`). Each
environment has isolated state (`azure-infra/<env>/terraform.tfstate`). Gate
promotion by attaching an approval check to the `stg` / `prod` ADO environments
(shared per tier across all pipelines, created by `terraform/azure-devops/project`).

The code is **environment-agnostic** — `var.environment` drives every resource
name (`rg-lumini-<env>-infra`, `kv-lumini-<env>-infra`, `appcs-lumini-<env>`).
Adding a further environment is purely additive (no `.tf` changes):

1. `environments/backend.<env>.hcl` — its own state key (`azure-infra/<env>/terraform.tfstate`).
2. `environments/terraform.<env>.tfvars` — `environment = "<env>"` (+ any non-secret overrides).
3. A `lumini-terraform-azure-<env>` group providing `ARM_SUBSCRIPTION_ID` /
   `ARM_TENANT_ID` (the deployer itself signs in through its service connection).
4. A stage in `pipelines/azure-infra.yml` (copy the commented-out `Stg` stage, swap backend/tfvars/group).

## Where the app secrets come from

They do **not** go through this Terraform. Every one of them is a secret in the
**`secrets-<env>`** variable group — `postgres-password`, `rabbitmq-password`,
`caller-token-signing-key`, `platform-administrator-password` — and the
**`Bootstrap DEV`** pipeline (`pipelines/bootstrap-dev.yml`) turns them into
Kubernetes Secrets (`access-db`, `customer-db` and `bff-db` connection strings,
`caller-token`, `access-admin`, `rabbitmq`, `messaging`), which the service charts mount via `envFromSecrets`. See
`docs/Selfhosted/01-K3s-Deployment.md` §3. So nothing here needs those values,
and this root takes no secret inputs.

## Prerequisites

- Terraform >= 1.11.2, an Azure subscription
- A **deployer identity** with, on the subscription: `Contributor` + `User Access
  Administrator` (the AD role is required for the Key Vault / App Configuration
  role assignments), plus `Storage Blob Data Contributor` on the state container.
  It is the deployer app registration behind `lumini-terraform-deployer`, with no
  client secret; its setup is in `terraform/azure-devops/README.md`
  (*Prerequisites*, *Bootstrap order*)
- Remote state storage account/container (see `environments/backend.hcl.example`)

## Usage (environments root)

```bash
cd environments

# az login first: azurerm and its state backend use the Azure CLI.
# External deps supplied out-of-band (NOT in the tfvars). No secrets needed.
export TF_VAR_azure_subscription_id="..."   # = ARM_SUBSCRIPTION_ID
export TF_VAR_azure_tenant_id="..."         # = ARM_TENANT_ID

terraform init -reconfigure -backend-config=backend.dev.hcl
terraform plan  -var-file=terraform.dev.tfvars
terraform apply -var-file=terraform.dev.tfvars
```

In CI the `Azure Infra` pipeline runs the `Dev` stage; ARM auth is the
`lumini-terraform-deployer` service connection's OIDC token
(`pipelines/steps/terraform-plan-apply.yml`), and the
`lumini-terraform-azure-dev` variable group supplies only `ARM_SUBSCRIPTION_ID` /
`ARM_TENANT_ID`.

## Consuming the config in the application

App Configuration is currently empty, so the app reads nothing from it yet — the
Customer DB connection string comes from the `customer-db` Kubernetes Secret (see
above). When shared config does move into the store:

- **AAD/RBAC (preferred):** point the app at the endpoint (output
  `app_configuration_endpoint`) using a managed/workload identity granted **App
  Configuration Data Reader** (+ **Key Vault Secrets User** if it also reads the
  vault directly); add its object id to `app_reader_object_ids`.
- Add the keys themselves as `key_vault_references` (Key Vault-backed) or plain
  key-values in `main.tf`.
