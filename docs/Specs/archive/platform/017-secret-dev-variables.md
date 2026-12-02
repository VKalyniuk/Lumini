# 017 - The dev application secrets in Key Vault

- **Status:** Implemented
- **Tier:** 2
- **Services:** none (Terraform `azure-devops/environments`, the `Bootstrap DEV` and `Azure DevOps` pipelines)
- **Architecture docs:** docs/Architecture/07-CICD-Pipelines.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2 because it changes deployment: where the cluster's secrets come from, the Terraform
that creates them, and the pipeline that turns them into Kubernetes `Secret`s.

## Problem

`secrets-dev` is an Azure DevOps variable group created by hand. No Terraform root
creates it. It holds three variables as plain, unflagged values:

| Variable | Becomes |
|---|---|
| `postgres-password` | the `postgres`, `access-db`, `customer-db` and `bff-db` Secrets |
| `caller-token-signing-key` | the `caller-token` Secret |
| `platform-administrator-password` | the `access-admin` Secret |

`pipelines/bootstrap-dev.yml` selects the group (`- group: secrets-dev`) and reads the
three as `$(postgres-password)`, `$(caller-token-signing-key)` and
`$(platform-administrator-password)`.

A plain variable that is not flagged secret is returned by the variable group REST API to
anyone with read access to the project. So every reader of the `Lumini` project can read
the database password, the key that signs every caller token, and the administrator's
first password. Both `07-CICD-Pipelines.md` and `01-K3s-Deployment.md` §3.1 record this as
not yet implemented, and both say the values must be rotated when it is fixed.

The registry credentials already avoid this. In `terraform/azure-devops/environments`:

- `module.key_vault` (`modules/keyvault`) creates the vault `kv-lumini-dev` and writes
  `local.docker_registry_secrets` into it from the sensitive variables
  `docker_registry_server`, `docker_registry_username` and `docker_registry_password`;
- `module.docker_registry_variable_group` (`modules/azuredevops-variable-group`) creates
  the service connection `lumini-keyvault-dev` and the Key Vault-linked group
  `docker-registry-dev`, whose values are resolved from the vault at queue time;
- the `Azure DevOps` pipeline's Dev stage applies that root, taking the values from the
  `lumini-terraform-azure-dev` group as `TF_VAR_*` (`pipelines/steps/terraform-plan-apply.yml`).

The variables of a Key Vault-linked group are secret. The REST API does not return them,
and pipeline logs mask them.

Three facts complicate a rotation:

- **The database password only applies at first start.** `deploy/postgres/postgres.dev.yaml`
  passes `POSTGRES_PASSWORD` to the official image, which uses it only when it initializes
  an empty data directory. With the PVC in place, a new value in the `postgres` Secret does
  not change the `lumini` role's password. The connection strings would then carry a
  password the database refuses.
- **Services read their Secrets at start.** The chart mounts them with `envFrom`
  (`deploy/charts/lumini-service/templates/deployment.yaml`), so an updated Secret reaches
  a pod only when it restarts. `Bootstrap DEV` restarts nothing.
- **The administrator password is a first password.** Access applies
  `PlatformAdministrator__Password` only while the seeded administrator has no usable hash.
  A new value changes nothing for an administrator that already exists.

## Outcome

- `secrets-dev` is a Key Vault-linked variable group created by Terraform in
  `terraform/azure-devops/environments`, as `docker-registry-dev` is. Its three variables
  keep their names, so `bootstrap-dev.yml` reads them unchanged.
- The variable group REST API returns no value for any of the three, to anyone.
- Reading a value takes a pipeline run, not project read access. Only `Bootstrap DEV` may
  use the `secrets-dev` group. This is not a boundary around the values themselves: the
  service principal behind both service connections reads the whole vault, and the
  connections are authorized for every pipeline in the project, so whoever can create or
  edit a pipeline can read the secrets through an `AzureKeyVault` task. That residual risk
  is accepted for dev (Open question 5).
- The values that were exposed no longer work anywhere:
  - the `lumini` role's password is a new one, and every connection string carries it;
  - the caller token is signed and validated with a new key;
  - nobody can sign in with the old administrator password.
- `Bootstrap DEV` makes the `lumini` role's password equal to `postgres-password` on
  every run, so rotating it is a change of the value and a run of the pipeline (Open
  question 4).
- `Bootstrap DEV` restarts the deployments that mount a Secret it applied, so a run takes
  effect without a manual restart (Open question 4).
- The `docker-registry-dev` group, its service connection and the vault are neither
  replaced nor changed in substance. `terraform plan` shows no replace or destroy for them.

An observer checks it so:

- `GET .../distributedtask/variablegroups?groupName=secrets-dev` shows the three variables
  and returns a value for none of them;
- a `Bootstrap DEV` run succeeds;
- every pod in `lumini-dev` restarts and stays ready;
- sign-in on dev works with the administrator's current password;
- `psql` with the old `postgres-password` is refused.

## Out of scope

- **Production and staging.** There is no `stg`/`prod` stage yet (`07-CICD-Pipelines.md`).
  The same root and group pattern serves them when they come.
- **A database user per service.** All services still connect as `lumini`. That split is
  the later spec named in `11-Authentication-and-Authorization.md`.
- **The secrets in `lumini-terraform-azure-dev`** (deployer credentials, PAT, the
  service-connection secret). They are already flagged secret; moving them is a change to
  how Terraform itself authenticates.
- **Terraform state.** Values given to `azurerm_key_vault_secret` are stored in the remote
  state, as the registry credentials already are. The state container's access control is
  the boundary for both; changing that is a change of its own.
- **Reading secrets inside a pipeline.** A pipeline authorized for the group can still
  print a value in a transformed form (masking matches the exact string). Who may run
  which pipeline is the control here, see Open question 5.
- **A vault and a service principal for the application secrets alone.** That is what
  would make "only `Bootstrap DEV`" hold for the values and not only for the group. It
  needs a second, hand-made service principal; Open question 5 declines it for dev. A
  `stg`/`prod` environment should not inherit the decision without making it again.
- **Serving the filled `index.html` from the published BFF image.** Found while checking
  spec 016 on dev; a separate change.

## Contracts

No `*.Sdk` surface changes, and no route is added or changed. The contracts are the names
pipelines and Terraform agree on.

**Unchanged:**

- The group name `secrets-dev`.
- The variable names `postgres-password`, `caller-token-signing-key` and
  `platform-administrator-password`. They are also valid Key Vault secret names.

**Terraform, `terraform/azure-devops/environments`:**

- `random_password.postgres` (length 48) and `random_password.caller_token_signing_key`
  (length 64) generate two of the values, both with `special = false`. The database
  password is written into an Npgsql connection string (`Password=...;`) and into an SQL
  string literal, where `;` or `'` would break it; letters and digits still give well over
  the 32 bytes the signing key needs. A new sensitive variable
  `platform_administrator_password` supplies the third (Open question 2).
- `versions.tf` requires `hashicorp/random`, and the committed `.terraform.lock.hcl` of the
  root records it, with hashes for the platforms the pipelines and developers run on
  (`terraform providers lock -platform=...`).
- `local.app_secrets`: the three secrets, by those names.
- `module.key_vault` gets `merge(local.docker_registry_secrets, local.app_secrets)`.
- **Each group names its own secrets.** `module.docker_registry_variable_group` is given
  only the names in `local.docker_registry_secrets`, not every name in
  `module.key_vault.secret_names`. Today it gets every name in the vault, so without
  this change it would also expose the application secrets. The names are still read
  through `module.key_vault.secret_names`, filtered, so the group waits for the secrets.
- **No module-level `depends_on` on either group.** It defers every data source in the
  module (its `azuredevops_project`) to apply time whenever the vault has a change, and
  the unknown `project_id` then forces the group, its service connection and its
  authorization to be replaced; the first Terraform CI plan of this change showed
  exactly that for `docker-registry-dev`. The ordering comes instead from
  `modules/keyvault`'s `secret_names` output, which gains
  `depends_on = [azurerm_key_vault_secret.this]`: known at plan time, but written
  only after the secrets.
- `module.app_secrets_variable_group`, a second instance of
  `modules/azuredevops-variable-group`:
  - group `secrets-dev` (a new variable `app_secrets_variable_group_name`, set in
    `terraform.dev.tfvars`);
  - its own service connection `lumini-keyvault-secrets-dev`, over the same service
    principal, which already has Key Vault Secrets User on the vault;
  - the names in `local.app_secrets`, read the same way.

**Module, `modules/azuredevops-variable-group`:**

- new variables `variable_group_description` and `service_connection_description`. Both
  default to today's hard-coded text ("Docker registry credentials, ...", "Reads Docker
  registry secrets ..."), so `docker-registry-dev` and `lumini-keyvault-dev` do not
  change.
- a new variable `allow_access`, default `true`, replacing the hard-coded value.
  `secrets-dev` sets it to `false`, and the root authorizes only `Bootstrap DEV` on the
  group (Open question 5). The service connection's own authorization stays
  project-wide, as today.
- No resource address changes, so no `moved` block is needed.

**Pipelines:**

- `pipelines/steps/terraform-plan-apply.yml` passes `TF_VAR_platform_administrator_password`
  through, as it does `TF_VAR_docker_registry_*`.
- `pipelines/bootstrap-dev.yml` gains two steps after the workload rollout:
  - `ALTER ROLE lumini WITH PASSWORD` from `postgres-password`. It runs
    `kubectl exec -i postgres-0 -- psql -v ON_ERROR_STOP=1 -U lumini -d postgres` over the
    pod's local socket, which the official image trusts, so it does not need the old
    password and works when nobody knows it (verified on the first run). The SQL arrives
    on stdin, built by the shell from the step's environment; the password is never in an
    argument list, neither of `kubectl` nor of `psql`. The step fails the run if `psql`
    fails;
  - `kubectl rollout restart` of the deployments in the namespace.

**Deployment order.** Manual steps, in this order:

1. Before the PR's first Terraform CI run: add `TF_VAR_platform_administrator_password`,
   flagged secret, to `lumini-terraform-azure-dev`. If it is missing, Azure DevOps leaves
   the macro unexpanded and Terraform receives the literal text
   `$(TF_VAR_platform_administrator_password)` as the password; `plan` passes and nothing
   warns.
2. Before the first apply (the merge to `main`): delete the hand-made `secrets-dev`, or
   Terraform fails on a duplicate name (Open question 3). Between its removal and the
   apply, `Bootstrap DEV` cannot run; nothing else uses the group.
3. After the apply: run `Bootstrap DEV`, then the administrator check (Open question 6).

## Domain

None. No aggregate, no domain event, no database migration.

The data in the in-cluster PostgreSQL is untouched. The `ALTER ROLE` changes only the
password of the role, and is idempotent.

## Acceptance

No unit tests. The change touches no `*.Domain`, `*.Application` or BuildingBlocks
project, and it holds no logic that runs without I/O (`08-Testing-Strategy.md`). Terraform
and pipeline YAML have no test project here.

The checks instead:

- **Terraform CI** (`pipelines/terraform-ci.yml`): `fmt`, `validate` and `plan` pass on
  the branch.
- **Plan review** of the Dev stage:
  - creates the three Key Vault secrets, the service connection and the `secrets-dev`
    group;
  - leaves `docker-registry-dev` as it is (its variable list is the same three names);
  - replaces and destroys nothing.
- **REST check**: the group API lists the three variables of `secrets-dev` and returns
  no value for any of them.
- **Access check**: `secrets-dev`'s pipeline permissions list only `Bootstrap DEV`.
- **Registry check**: `docker-registry-dev` still lists only its three variables.
- **Bootstrap DEV run**:
  - succeeds;
  - the `ALTER ROLE` step runs;
  - every deployment restarts and becomes ready.
- **Rotation check**:
  - `psql` as `lumini` with the old password is refused, and with the new one accepted;
  - sign-in on dev works;
  - a page that calls Access and one that calls Customer both load. That proves the new
    signing key is on both sides.
- **Administrator check**: a sign-in with the exposed first password is refused (Open
  question 6).

## Close-out

When this merges, these describe the old state and change with it:

- `docs/Architecture/07-CICD-Pipelines.md`: the not-yet-implemented marker for
  `secrets-dev`, and the sentence naming the `azure-infra` vault (Open question 1).
- `docs/Selfhosted/01-K3s-Deployment.md` sections 3.1 and 3.2: the instruction to create
  the group by hand, and the rotation it asks for.
- `pipelines/README.md`: the variable group tables, including
  `TF_VAR_platform_administrator_password` in `lumini-terraform-azure-dev`.
- `terraform/azure-devops/README.md`: what the environments root creates.
- Comments: the header of `pipelines/bootstrap-dev.yml`;
  `terraform/azure-devops/project/main.tf` near line 188, which already claims the group
  is authorized in the environments root; `terraform/azure-infra/environments/main.tf`,
  which says `secrets-dev` may move to its vault.

## Plan

No .NET project changes, so the layering order does not apply. The order is inside out
over Terraform and YAML: the module first, then the root that uses it, then the pipeline
that reads the group. Each task is checked with `terraform fmt -check` and
`terraform validate` on the roots it touches (and `dotnet build`/`dotnet test` stay
untouched and green); the plan and run checks under *Acceptance* happen in the PR and
after merge.

1. **Module.** `modules/azuredevops-variable-group` gains `variable_group_description`,
   `service_connection_description` and `allow_access`, each defaulting to today's
   value. The only caller passes none of them, so its plan is empty; nothing is
   deployed by this task alone.
2. **Root.** `terraform/azure-devops/environments`: the `random` provider and lock file,
   the two `random_password` resources, the `platform_administrator_password` variable,
   `local.app_secrets`, the merged vault secrets, the registry group's own names, the
   `secrets-dev` module instance, the `Bootstrap DEV` data source and the group's
   pipeline authorization; `app_secrets_variable_group_name` in `terraform.dev.tfvars`;
   and the `TF_VAR_platform_administrator_password` pass-through in
   `pipelines/steps/terraform-plan-apply.yml`. One commit, because the new variable has
   no default: the root without the pass-through, or the pass-through without the root,
   breaks the plan on its own.
3. **Bootstrap.** `pipelines/bootstrap-dev.yml`: the `ALTER ROLE` step and the rollout
   restart after `Apply PostgreSQL workload`, and its header comment. The restart skips
   an empty namespace (a first bootstrap, before the `Platform` pipeline has deployed
   anything) and waits for every deployment it restarted.

The close-out (*Close-out*) follows the tasks, as `/implement` closes every spec.

**Flags.**

- No migration. No published SDK contract changes.
- **Deployment order: yes.** Task 2 needs the manual steps under *Contracts*, in order:
  `TF_VAR_platform_administrator_password` in `lumini-terraform-azure-dev` before the PR's
  first Terraform CI run; the hand-made `secrets-dev` deleted before the merge applies;
  `Bootstrap DEV` and the administrator check after it. Each is a write to Azure DevOps
  and is done by, or with the consent of, the user.
- Task 3 changes what a `Bootstrap DEV` run does to a running environment: it restarts
  every deployment in `lumini-dev`.

## Tasks

- [x] 1. Add `variable_group_description`, `service_connection_description` and
  `allow_access` to `modules/azuredevops-variable-group`, defaulting to today's values.
  Checks: `terraform fmt -check`, `terraform validate` of the environments root.
- [x] 2. Create `secrets-dev` as a Key Vault-linked group in
  `terraform/azure-devops/environments`, usable by `Bootstrap DEV` only, and pass
  `TF_VAR_platform_administrator_password` through `terraform-plan-apply.yml`.
  **Deployment order** (*Contracts*). Checks: `fmt`, `validate`, the lock file holds
  `hashicorp/random`; Terraform CI and the plan review in the PR.
- [x] 3. Make `Bootstrap DEV` set the `lumini` role's password and restart the
  deployments. Checks: the Bootstrap DEV run, rotation and administrator checks after
  merge.

## Open questions

All answered: each proposal was accepted (2026-10-08).

1. **Which vault?** *Answered: `kv-lumini-dev`.* `07-CICD-Pipelines.md` named "the
   environment's vault (`terraform/azure-infra`)", that is `kv-lumini-dev-infra`. The
   registry credentials, though, are in `kv-lumini-dev`, from
   `terraform/azure-devops/environments`, and that root has the same module, service
   principal and pipeline stage, and its service principal already reads the vault. The
   `azure-infra` root has no `azuredevops` provider, and its vault grants read only to
   `app_reader_object_ids`, so the group would be made in one root over a vault owned by
   another. The sentence in `07-CICD-Pipelines.md` is corrected when this closes.
2. **Where do the values come from?** *Answered: generated, except the administrator's.*
   `postgres-password` and `caller-token-signing-key` are `random_password` resources in
   the root: no person needs to know them, and rotation is
   `terraform apply -replace=...`. `platform-administrator-password` is supplied as
   `TF_VAR_platform_administrator_password`, flagged secret in
   `lumini-terraform-azure-dev`, because a person signs in with it. The root gains the
   `hashicorp/random` provider.
3. **The hand-made `secrets-dev`.** *Answered: delete it before the first apply.* Its
   values are being rotated, so nothing in it is worth keeping, and importing a plain
   group into a Key Vault-linked resource would change its type in place, which the API
   may refuse. The deletion is a manual step, ordered in *Contracts*.
4. **Does `Bootstrap DEV` own the rotation?** *Answered: yes.* It runs `ALTER ROLE` and a
   rollout restart on every run. Without that, a run that changes `postgres-password`
   breaks every service until someone runs `ALTER ROLE` and restarts by hand. A re-run
   with unchanged values restarts every service once, which on dev is acceptable.
5. **Who may use the group?** *Answered: `Bootstrap DEV` only, with the residual risk
   accepted.* `allow_access = false` on `secrets-dev`, and an
   `azuredevops_pipeline_authorization` for that one pipeline, whose id the environments
   root reads with an `azuredevops_build_definition` data source by the name
   `Bootstrap DEV` and `path = "\\"` (the project root creates it first). The registry
   group keeps its project-wide access. Review found that this restricts the group, not
   the values: the shared service principal holds Key Vault Secrets User on the whole
   vault, and both service connections are authorized project-wide, so any pipeline can
   read the secrets with an `AzureKeyVault` task. A separate vault and service principal
   would close that; it was declined for dev (2026-10-08), see *Out of scope*.
6. **The administrator.** *Answered: checked at rollout.* If dev's administrator still
   signs in with the exposed first password, it is changed through the app (the user's
   own change, or another administrator's "Set password") before this change counts as
   done. If not, the exposed value is already dead. Either way the supplied value only
   matters for a new environment.
