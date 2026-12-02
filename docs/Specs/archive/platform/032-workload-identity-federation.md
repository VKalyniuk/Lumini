# 032 - Workload identity federation for pipelines and service connections

- **Status:** Implemented
- **Tier:** 2 - touches auth and deployment: every Azure credential the pipelines and the Azure DevOps Terraform hold
- **Services:** none (Terraform `terraform/azure-devops/*`, `terraform/azure-infra/environments`, `pipelines/`, RepoLint)
- **Architecture docs:** docs/Architecture/07-CICD-Pipelines.md

## Problem

Every Azure credential the delivery chain uses is a long-lived secret:

- `modules/azuredevops-variable-group/main.tf` creates both Key Vault service connections
  (`lumini-keyvault-<env>`, `lumini-keyvault-secrets-<env>`) with
  `service_endpoint_authentication_scheme = "ServicePrincipal"` and a `credentials` block fed
  by `var.service_connection_sp_client_secret` (`environments/variables.tf`), passed as
  `TF_VAR_service_connection_sp_client_secret` by `pipelines/steps/terraform-plan-apply.yml`.
  The secret lives in a variable group and in Terraform state, and both connections break when
  it expires.
- `terraform-plan-apply.yml` hands `ARM_CLIENT_ID`/`ARM_CLIENT_SECRET` of the deployer service
  principal from the manual groups `lumini-terraform-azure-project` and
  `lumini-terraform-azure-<env>` to `terraform init/plan/apply` as plain env vars, so no
  service connection, check or authorization applies to them.
- The `azuredevops` provider (`environments/providers.tf`, `project/providers.tf`)
  authenticates with `AZDO_PERSONAL_ACCESS_TOKEN`, a person's token with Build, Code, Library
  and Service Connections write.
- `secrets-<env>` is limited to `Bootstrap DEV`, but the values are not: one service principal
  holds Key Vault Secrets User on all of `kv-lumini-<env>`, and the module authorizes both
  endpoints for every pipeline (`azuredevops_pipeline_authorization.keyvault_endpoint`, no
  `pipeline_id`). Any pipeline can read `postgres-password`, `caller-token-signing-key` and the
  rest with an `AzureKeyVault` task through `lumini-keyvault-<env>`. Spec 017 (Open question 5)
  accepted this for dev; `07-CICD-Pipelines.md` (*Consequences*, last bullet) records it.

## Outcome

No pipeline, Terraform root or variable group holds an Azure or Azure DevOps secret for
authentication. Every Azure RM service connection reports `WorkloadIdentityFederation`.
Through a Key Vault service connection the application secrets are readable only by
`id-lumini-keyvault-secrets-<env>`, whose connection only `Bootstrap DEV` on `main` may use;
the deployer keeps Secrets Officer on both vaults (Open question 6). No root needs a PAT,
locally or in a pipeline, and RepoLint fails a change that brings a static credential back.

## Out of scope

- The external registry login (`docker login` in `templates/container-deploy-stage.yml`): a
  registry credential, not Azure auth.
- `stg`/`prod` environments: they get their own deployer connection
  (`lumini-terraform-deployer-<env>`) when added, which turns R11's connection name into a
  template parameter.
- Restricting what a PR plan may do: the federated subject is per connection, not per branch,
  so `Terraform CI` keeps the deployer's rights - Secrets Officer on both vaults included - as
  it has today with the secret (Open question 6).
- Network restrictions on the vaults (`public_network_access_enabled` stays).

## Contracts

No `*.Sdk` change. The surface that changes is Terraform and pipeline YAML.

### Key Vault identities and vaults (`terraform/azure-devops/environments`)

- R1. Two user-assigned managed identities in `rg-lumini-<env>-devops`:
  `id-lumini-keyvault-<env>` and `id-lumini-keyvault-secrets-<env>`.
- R2. `modules/azuredevops-variable-group` takes `identity_id` and `identity_client_id` in
  place of `service_principal_id`/`service_principal_key`, declares `hashicorp/azurerm`, and
  holds: the endpoint with `service_endpoint_authentication_scheme = "WorkloadIdentityFederation"`
  and `credentials { serviceprincipalid = var.identity_client_id }`; one
  `azurerm_federated_identity_credential` on `var.identity_id` whose `issuer`/`subject` are the
  endpoint's `workload_identity_federation_issuer`/`_subject` and whose `audience` is
  `["api://AzureADTokenExchange"]`; and the group, with `depends_on` on that credential.
- R3. The registry secrets stay in `kv-lumini-<env>` (`module.key_vault`, only
  `local.docker_registry_secrets`); its only reader is `id-lumini-keyvault-<env>`'s
  `principal_id`.
- R4. The application secrets (`local.app_secrets`) move to a second instance of
  `modules/keyvault`, `kv-lumini-<env>-app` (`module.app_key_vault`); its only reader is
  `id-lumini-keyvault-secrets-<env>`'s `principal_id`. `secrets-<env>` links to this vault and
  takes its `secret_names` from `module.app_key_vault.secret_names`.
- R5. `modules/azuredevops-variable-group` takes a nullable `authorized_pipeline_id`: null
  keeps today's project-wide endpoint authorization (the registry connection), a value scopes
  it to that pipeline. `secrets-<env>` passes the `Bootstrap DEV` build id
  (`data.azuredevops_build_definition.bootstrap`).
- R6. `modules/keyvault`'s `secret_names` output depends on its reader role assignments, so a
  group that consumes it waits for the role; no module-level `depends_on`.
- R7. The root variables `service_connection_sp_client_id`, `_client_secret` and `_object_id`,
  their `TF_VAR_` mappings in `terraform-plan-apply.yml`, their comments in
  `terraform.dev.tfvars` and the README's usage exports are removed.
- R8. `lumini-keyvault-secrets-<env>` and `secrets-<env>` each carry an
  `azuredevops_check_branch_control` allowing `refs/heads/main` only, so `Bootstrap DEV`
  queued on another branch cannot read the application secrets.

### Deployer (`terraform/azure-devops/project`)

- R9. One Azure RM service connection `lumini-terraform-deployer`,
  `WorkloadIdentityFederation`, whose `serviceprincipalid` is the existing deployer app
  registration's client id (a new variable `deployer_client_id` in `project/variables.tf`, its
  value as the default, like the root's other config). The root declares
  `azure_subscription_id` and `azure_tenant_id` without defaults, fed by the
  `TF_VAR_azure_subscription_id`/`_tenant_id` mapping `terraform-plan-apply.yml` already
  passes from the stage group's `ARM_SUBSCRIPTION_ID`/`ARM_TENANT_ID` (one subscription for the
  project and dev groups); `azurerm_subscription_name` is a literal. The step's comment that
  the project root ignores them is corrected.
- R10. The connection is authorized, each with a `pipeline_id`, for `Azure DevOps`
  (`module.azure_devops_pipeline`), `Azure Infra` (`module.azure_infra_pipeline`) and
  `Terraform CI` (`module.terraform_ci_pipeline`) only.
- R11. The root outputs the connection's `workload_identity_federation_issuer` and `_subject`
  (`deployer_federation_issuer`, `deployer_federation_subject`) for the manual federated
  credential (*Rollout*, step 3).

### Pipelines

- R12. `steps/terraform-plan-apply.yml` runs `init`, `plan` and `apply` as three `AzureCLI@2`
  tasks (`azureSubscription: lumini-terraform-deployer`, `scriptType: bash`,
  `scriptLocation: inlineScript`, `addSpnToEnvironment: false`), keeping
  `terraformHasChanges` and the apply condition. Each exports
  `ARM_CLIENT_ID=$AZURESUBSCRIPTION_CLIENT_ID`, `ARM_TENANT_ID=$AZURESUBSCRIPTION_TENANT_ID`,
  `ARM_OIDC_AZURE_SERVICE_CONNECTION_ID=$AZURESUBSCRIPTION_SERVICE_CONNECTION_ID` and
  `ARM_USE_OIDC=true`, with `ARM_OIDC_REQUEST_TOKEN: $(System.AccessToken)` and
  `ARM_SUBSCRIPTION_ID: $(ARM_SUBSCRIPTION_ID)` in `env`; `ARM_USE_AZUREAD` stays.
- R13. No step maps `ARM_CLIENT_SECRET`, `AZDO_PERSONAL_ACCESS_TOKEN` or
  `TF_VAR_service_connection_sp_*`, and no comment in `pipelines/` or `terraform/` names a
  credential R16 bans. The `azuredevops` provider takes its auth from the same `ARM_*`
  variables; neither `providers.tf` sets an auth argument.
- R14. `terraformVersion` is `1.17.1` in `azure-devops.yml`, `azure-infra.yml` and
  `terraform-ci.yml`; every root's `versions.tf` has `required_version = ">= 1.11.2"` (the
  first release whose azurerm backend refreshes an ADO OIDC token); the `azuredevops`
  constraint is `~> 1.11` (ADO OIDC and `use_cli`) in both roots and both modules that declare
  it. The locks already pin `azuredevops` 1.16.0 and `azurerm` 4.81.0, so `terraform init`
  only rewrites their `constraints` lines (no `-upgrade`).

### Local runs

- R15. A local run authenticates with `az login` alone, plus `TF_VAR_azure_subscription_id`
  and `_tenant_id`: azurerm, its backend and `azuredevops` (`use_cli`, default true) all use
  the CLI. Precondition: the organization is connected to the deployer's Entra tenant.
  `terraform/azure-devops/README.md` drops the PAT and the service-connection service
  principal from its prerequisites, and warns that a local plan of the environments root needs
  a Key Vault data role the user lacks and shows `deployer_secrets_officer` moving to the user
  (true today already).

### RepoLint

- R16. A rule `static-credential` fails on any of `ARM_CLIENT_SECRET`,
  `AZDO_PERSONAL_ACCESS_TOKEN`, `serviceprincipalkey`, `service_connection_sp_client_secret`
  (case-sensitive substring, so a `TF_VAR_` prefix counts) in a `*.yml`, `*.yaml`, `*.tf`,
  `*.tfvars` or `*.hcl` file under `pipelines/` or `terraform/`, one violation per occurrence
  with its line. As `banned-package`: `Rules.CheckStaticCredentials` is a function of the
  content and `Rules.IsStaticCredentialFile` selects the files through `ForFiles` in
  `Program.cs`; the rule is in `Rules.All` and in the usage text.

### Rollout

The order, so no pipeline is broken between merge and finish (decided by tech-lead). Every
write to Azure or Azure DevOps is done by, or with the consent of, the user:

0. Manual, at once (Open question 11): in the four `lumini-terraform-azure-*` groups mark
   `ARM_CLIENT_SECRET` and `TF_VAR_service_connection_sp_client_secret` secret; reset the
   deployer's and the old Key Vault service principal's client secrets
   (`az ad app credential reset`) and store the new values as secret; put the new Key Vault
   key into `lumini-keyvault-dev` and `lumini-keyvault-secrets-dev`; check one `Bootstrap DEV`
   and one CD run still resolve their groups.
1. Manual: add the deployer's service principal to the organization (Basic) and to Lumini's
   Project Administrators (Open question 5).
2. Local, from the branch, `az login`: targeted apply of the project root for
   `lumini-terraform-deployer` and its three authorizations. The root's state is then ahead of
   `main`: until step 5 no other change that triggers `Azure DevOps` (its trigger paths in
   `azure-devops.yml`) merges; other PRs' Terraform CI plans showing the connection's destroy
   are expected; if such a change did merge, step 2 is re-run.
3. Manual: `az ad app federated-credential create` on the deployer app from the R11 outputs.
4. Push the PR: `Terraform CI` planning through OIDC proves the deployer connection; its
   project-root plan shows no change before the merge.
5. Merge: `Azure DevOps` applies Project, then Dev (the Key Vault connections are replaced:
   the scheme is ForceNew; the groups update in place); `Azure Infra` runs through OIDC. If the
   Dev apply fails on role or credential propagation (a group validates its secrets through
   its connection), re-run it. If Azure DevOps refuses to delete an old connection a group
   still references, `terraform state rm` it, re-run, and delete it by hand.
6. Verify (*Acceptance*).
7. Only then: delete the deployer's client secret; remove `ARM_CLIENT_ID`,
   `ARM_CLIENT_SECRET`, `AZDO_PERSONAL_ACCESS_TOKEN` and `TF_VAR_service_connection_sp_*`
   from the four `lumini-terraform-azure-*` groups (`ARM_TENANT_ID`, `ARM_SUBSCRIPTION_ID`
   stay; the stg/prod groups are kept for the planned stages); delete the old Key Vault service
   principal after checking its client id is not the deployer's; revoke the PAT.
7a. Delete the unused `lumini-keyvault-stg` and `lumini-keyvault-prod` connections (no code
   names them, and they die with the old service principal), and `docker-registry-stg`/`-prod`
   only if they are Key Vault-linked to them (decided by tech-lead).

## Domain

No aggregate, event or migration. State changes: the two Key Vault endpoints and their
authorizations are replaced; the ten application secrets are destroyed in `kv-lumini-<env>`
(soft-deleted, 7 days) and recreated with the same values in `kv-lumini-<env>-app` - the
`random_password` values stay in state and the supplied two come from `TF_VAR`, so nothing
rotates and no cluster Secret changes.

## Acceptance

```
Kmg.Lumini.Tools.RepoLint.UnitTests
- CheckStaticCredentials_PipelineWithClientSecret_Reports
- CheckStaticCredentials_TerraformWithServicePrincipalKey_Reports
- CheckStaticCredentials_EachBannedName_Reports            (theory over the four names, R16)
- CheckStaticCredentials_PrefixedName_Reports
- CheckStaticCredentials_TwoOccurrences_ReportsEachLine
- CheckStaticCredentials_OidcStep_Passes
- IsStaticCredentialFile_ExtensionsAndFolders_ReturnsTrue  (theory: R16's extensions and folders)
- IsStaticCredentialFile_FileOutsidePipelinesAndTerraform_ReturnsFalse
```

The Terraform and YAML rules (R1-R15) have no test project (`08-Testing-Strategy.md`); they
are checked as spec 017 checked its own:

- **Static:** `terraform fmt -check` and `terraform validate` on every root it touches;
  RepoLint `check` clean on the branch, which proves the secret half of R7 and R13 by R16;
  the `_client_id`/`_object_id` removal is checked by `validate` and review.
- **Terraform CI** on the PR plans all three roots through `lumini-terraform-deployer`
  (R9, R12, R14).
- **Plan review, Dev:** creates the two identities, two federated credentials,
  `kv-lumini-dev-app`, its role assignments and the two branch checks; replaces the two Key
  Vault endpoints; moves the ten application secrets; leaves the three registry secrets and
  both groups' names.
- **REST check:** every Azure RM endpoint in the project reports
  `WorkloadIdentityFederation`; `lumini-keyvault-secrets-dev` is authorized for
  `Bootstrap DEV` only and `lumini-terraform-deployer` for the three pipelines of R10 only.
- **Run checks:** `Azure DevOps` and `Azure Infra` apply on `main` through OIDC; a
  `Bootstrap DEV` run on `main` resolves `secrets-dev`; one CD run (`Platform`) resolves
  `docker-registry-dev` and deploys.
- **Isolation check:** an `AzureKeyVault` read of `kv-lumini-dev-app` through
  `lumini-keyvault-dev` is refused (R3, R4); `Bootstrap DEV` queued on a non-`main` branch is
  refused by the branch check (R8).
- **Rotation check:** a login with the deployer's pre-rotation secret is refused (Rollout 0).
- **Local check:** `terraform plan` of the project root with `az login`, the two `TF_VAR`s
  and no `AZDO_PERSONAL_ACCESS_TOKEN` shows no change (R15).

## Architecture docs at merge

- `docs/Architecture/07-CICD-Pipelines.md`: *Two Terraform roots* (the table: identities, two
  vaults, the deployer connection), *Plans are not artifacts* (no service-principal secret is
  an input any more), *Provider versions are locked* (the new constraints), and in
  *Consequences* the one-time setup bullet (deployer as an ADO user, its federated credential)
  and the last bullet, rewritten: through Azure DevOps the application secrets are reachable
  only via `lumini-keyvault-secrets-<env>` (Bootstrap DEV on `main`) and via the deployer; the
  stg/prod template parameter noted as debt; the application secrets list (four named, ten in
  code) corrected.
- Outside `docs/Architecture/`, updated in the same change: `pipelines/README.md` (variable
  group tables), `terraform/azure-devops/README.md` (prerequisites, what each root creates,
  bootstrap order with the federated-credential step, the R15 warning), the comments in both
  `providers.tf` and the headers of `terraform-plan-apply.yml` and `azure-infra.yml`.

## Plan

No .NET project changes outside RepoLint, so the layering order does not apply. Four slices:
the environments root with its two modules, the project root with the pipelines, RepoLint, and
the READMEs that describe the first two. Each Terraform task is checked with
`terraform fmt -check -recursive terraform` and `terraform init -backend=false` +
`terraform validate` of the roots it touches; the RepoLint task with its unit tests. The plan,
REST and run checks under *Acceptance* happen in the PR and after merge.

1. **Environments root** (R1-R8, R14 for its files): the identities, the second vault, the
   WIF endpoints with their federated credentials, the scoped authorization and the branch
   checks; the module inputs replaced; the `service_connection_sp_*` variables gone. A
   plain `TF_VAR_` env var for an undeclared variable is ignored, so this task does not
   need the pipeline change to validate.
2. **Project root and pipelines** (R9-R14): the deployer connection, its authorizations and
   outputs, the new project inputs, `AzureCLI@2` in `terraform-plan-apply.yml`, the versions
   in all three YAMLs and in `azure-infra/environments/versions.tf` and
   `modules/azuredevops-pipeline/versions.tf`, both `providers.tf` comments, the
   `azure-infra.yml` header.
3. **READMEs** (R7's usage exports, R15): `pipelines/README.md`,
   `terraform/azure-devops/README.md`; written from the code of 1 and 2.
4. **RepoLint** `static-credential` (R16) with its tests. Independent of the others, but
   numbered last so it lands after 1 and 2 and `check` stays clean on the branch.

`docs/Architecture/07-CICD-Pipelines.md` changes in the close-out (*Architecture docs at
merge*).

**Flags.**

- No migration. No published SDK contract changes.
- **Deployment order: yes** (*Rollout*). Task 2's `Terraform CI` run on the PR needs Rollout
  steps 1-3 done first: the deployer in the organization, `lumini-terraform-deployer` applied
  from the branch, its federated credential. Each is a write to Azure or Azure DevOps by, or
  with the consent of, the user. From step 2 until the merge, no other change that triggers
  `Azure DevOps` merges.
- The merge replaces dev's Key Vault connections and moves the application secrets to a new
  vault; Rollout step 7 deletes the old credentials only after the run checks.

## Tasks

Wave 1: 1, 2, 4 - Wave 2: 3

- [x] 1. Environments root on workload identity: two managed identities, `kv-lumini-<env>-app`
  for the application secrets, WIF Key Vault connections with module-held federated
  credentials, `secrets-<env>`'s connection scoped to `Bootstrap DEV` with branch checks on
  `main`, the `service_connection_sp_*` inputs removed (R1-R8; R14 for
  `environments/versions.tf` and `modules/azuredevops-variable-group/versions.tf`). Checks:
  `fmt`, `validate` of the environments root, lock file constraints. Depends on: none
- [x] 2. Project root deployer connection and OIDC pipelines: `lumini-terraform-deployer`
  with its three authorizations and federation outputs, `azure_subscription_id`/
  `azure_tenant_id`/`deployer_client_id` inputs, `AzureCLI@2` init/plan/apply in
  `terraform-plan-apply.yml` without static credentials, Terraform 1.17.1 and the provider
  constraints (R9-R14). **Deployment order** (*Rollout* 1-3). Checks: `fmt`, `validate` of
  the project and azure-infra roots, lock file constraints. Depends on: none
- [x] 3. READMEs: `pipelines/README.md` variable group tables without the secrets, the
  service-connection SP and the PAT; `terraform/azure-devops/README.md` prerequisites, what
  each root creates, the bootstrap order with the federated-credential step and the R15
  warning; R7's usage exports removed. Depends on: 1, 2
- [x] 4. RepoLint rule `static-credential` (R16): `Rules.CheckStaticCredentials`,
  `Rules.IsStaticCredentialFile`, `Rules.All`, `Program.cs` dispatch and usage text, with
  every test under *Acceptance* in `Kmg.Lumini.Tools.RepoLint.UnitTests`. Checks: the
  RepoLint tests; `check` clean once 1 and 2 have landed. Depends on: none

## Review

`review=none` (owner's default); the range touches authentication and secrets, so
`security-reviewer` ran. No change under `src/`, so no other reviewer was selected.

| Round | Reviewer | Verdict | Findings |
|---|---|---|---|
| 1 | security-reviewer | PASS | none |

Not reviewable from the code, and checked in *Rollout* and *Acceptance* instead: the deployer's
federated credential, the rotation of the exposed secrets (Rollout step 0), any Key Vault role
the old service principal holds outside Terraform, and the deployer's Azure DevOps rights.
PR plans keeping the deployer's rights is Open question 6, decided.

## Open questions

All answered by tech-lead (2026-11-10).

1. Identity for the Key Vault connections? Terraform-managed user-assigned identities with
   federated credentials inside the variable-group module (R1, R2) - decided by tech-lead; no
   Graph rights needed, and the credential follows its endpoint without a cycle.
2. Isolate the app secrets by per-secret RBAC or a separate vault? Separate vault (R4) -
   default proposed by tech-lead; a linked group needs vault-level List, which a per-secret
   role cannot give. Overrides spec 017's decline at the owner's request of 2026-11-10.
3. Deployer identity? Keep the existing app registration plus a manually created federated
   credential; one connection in the project root, authorized for three pipelines (R9-R11) -
   decided by tech-lead; a new identity would need its subscription roles granted again.
4. Mechanism and versions? Three `AzureCLI@2` tasks with ADO OIDC env vars, Terraform 1.17.1,
   `azuredevops ~> 1.11` (R12-R14) - decided by tech-lead; the declared connection is
   authorized at queue time, and 1.11.2 is the first backend with token refresh.
5. The deployer as an Azure DevOps user? Basic access, Project Administrators of Lumini, a
   manual one-time step - decided by tech-lead; if no free Basic seat is left, the paid seat is
   the user's to confirm at rollout.
6. Do PR plans keep the deployer's rights? Yes, as today - decided by tech-lead; an ADO
   subject cannot distinguish branches, so this is unchanged posture, not a new risk.
7. Local runs? `az login` alone, PAT removed (R15) - decided by tech-lead.
8. Cutover? The order under *Rollout* - decided by tech-lead; the scheme change replaces
   each endpoint, so the old secrets go only after the run checks pass.
9. Verification and split? Spec 017's checks plus RepoLint `static-credential` (R16), one
   spec - default proposed by tech-lead; the deployer and Key Vault cutovers share steps 5-7.
10. Branch control on the application secrets? Yes, on the connection and the group (R8) -
    default proposed by tech-lead in review; which of the two ADO evaluates for a linked group
    is settled by the isolation check.
11. Incident, found while implementing (2026-11-10): in the four `lumini-terraform-azure-*`
    groups the deployer's and the Key Vault service principal's client secrets were stored as
    plain, non-secret variables, readable with Library read, and a read of the groups put them
    in an agent transcript. Rotate them at once (Rollout step 0) rather than wait for step 7 -
    decided by tech-lead; a disclosed credential is revoked now, and step 7 can be days away.
