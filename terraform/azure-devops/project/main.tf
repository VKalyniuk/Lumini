# Project-scoped Azure DevOps pipelines. Each service / concern gets a single
# pipeline named after it (Infrastructure, Platform, ...), created once from its
# committed multi-stage YAML. The YAML deploys one build to dev behind an
# approval gate and references the environment's Key Vault-linked variable group
# by name (that group is created in the environments root with allow_access =
# true, so it is authorized for these pipelines).

###############################################################################
# Service registry
#
# One entry per microservice. Adding a service = one block here, its zone in
# pipelines/test-zones.json (+ its thin committed YAML files); the CD pipeline,
# CI pipeline and the main-branch build-validation policy are all generated from
# it via for_each below.
#
#   cd_yaml      — multi-stage build + deploy pipeline (runs on main); null for a
#                  service that is built and tested but not deployed
#   ci_yaml      — build + test-only pipeline used for PR build validation
#
# The paths whose changes require a service's CI to pass before a PR can merge
# are not written here: local.path_filters derives them from the zone map,
# pipelines/test-zones.json, the one source of which code and tests each zone
# covers (spec 031). The map is the source; the CI reads the same map to choose
# its tests, and the CD runs the zone's full set.
###############################################################################

locals {
  services = {
    # The frontend zone (the BFF, its infrastructure and Web) and the SDKs it calls.
    platform = {
      pipeline_name = "Platform"
      folder_path   = "\\"
      cd_yaml       = "pipelines/platform.yml"
      ci_yaml       = "pipelines/platform-ci.yml"
    }

    # The service that owns users, organizations, roles and the authorization cache. Its CD
    # definition was Customer's, re-keyed with the `moved` block below (spec 014).
    access = {
      pipeline_name = "Access"
      folder_path   = "\\"
      cd_yaml       = "pipelines/access.yml"
      ci_yaml       = "pipelines/access-ci.yml"
    }

    # The Customer domain service (subscriptions, spec 015). Its CI definition and policy are
    # the ones Customer always had; its CD is new.
    customer = {
      pipeline_name = "Customer"
      folder_path   = "\\"
      cd_yaml       = "pipelines/customer.yml"
      ci_yaml       = "pipelines/customer-ci.yml"
    }

    # The Notifications service (email, spec 023). It compiles against the Access SDK for the
    # messages it consumes (spec 024), and the Access-backed gate sources (spec 026).
    notifications = {
      pipeline_name = "Notifications"
      folder_path   = "\\"
      cd_yaml       = "pipelines/notifications.yml"
      ci_yaml       = "pipelines/notifications-ci.yml"
    }

    # The Quant frontend zone (spec Q-002): its BFF and WASM client. Built and tested on a PR;
    # its CD (spec Q-004) deploys it to dev on its own host.
    quant = {
      pipeline_name = "Quant"
      folder_path   = "\\"
      cd_yaml       = "pipelines/quant.yml"
      ci_yaml       = "pipelines/quant-ci.yml"
    }

    # The LeadGen frontend zone (spec LG-004): its BFF and WASM client. Built and tested on a PR;
    # its CD deploys it to dev on its own host. Its map paths keep the trailing slash so they do
    # not match LeadGenSearch.
    # Since spec LG-006 it compiles against the Access SDK and the shared BFF persistence owner
    # (under /src/BuildingBlocks/). Since specs LG-007 and LG-009 its Web client compiles against
    # the LeadGenSearch SDK (Search and Lead clients), so that SDK and its tests gate LeadGen too;
    # the rest of LeadGenSearch stays out.
    leadgen = {
      pipeline_name = "LeadGen"
      folder_path   = "\\"
      cd_yaml       = "pipelines/leadgen.yml"
      ci_yaml       = "pipelines/leadgen-ci.yml"
    }

    # The LeadGenSearch service (spec LG-004): LeadGen's search backend. Its own gate; the
    # trailing slash of src/LeadGenSearch/ keeps it independent of LeadGen's paths.
    leadgensearch = {
      pipeline_name = "LeadGenSearch"
      folder_path   = "\\"
      cd_yaml       = "pipelines/leadgensearch.yml"
      ci_yaml       = "pipelines/leadgensearch-ci.yml"
    }
  }

  # The zone map (spec 031), keyed by the service key: the zone name lower-cased.
  test_zones = jsondecode(file("${path.module}/../../../pipelines/test-zones.json"))
  zones      = { for k, v in local.test_zones.zones : lower(k) => v }

  # Per service: the zone's sources and tests, the sources and tests of the shared groups it
  # lists, and the alwaysFull files, as ADO filename patterns ("/dir/*" for a directory, which
  # ends in "/" in the map, "/file" for a file). local.zones is indexed with no default, so a
  # service without a zone fails the plan. The alwaysFull files gate every service, so a change
  # to the map or the test step runs every CI on its full set.
  path_filters = {
    for key, service in local.services : key => distinct([
      for p in concat(
        local.zones[key].sources,
        flatten([for g in local.zones[key].shared : local.test_zones.shared[g].sources]),
        local.zones[key].tests,
        flatten([for g in local.zones[key].shared : local.test_zones.shared[g].tests]),
        local.test_zones.alwaysFull,
      ) : endswith(p, "/") ? "/${p}*" : "/${p}"
    ])
  }
}

# Project + repository, read once for the branch-policy scope below.
data "azuredevops_project" "this" {
  name = var.azure_devops_project_name
}

data "azuredevops_git_repository" "this" {
  project_id = data.azuredevops_project.this.id
  name       = var.azure_devops_repository_name
}

###############################################################################
# Azure DevOps infrastructure (Terraform) pipeline — applies terraform/azure-devops.
# Not a service, kept standalone.
###############################################################################

module "azure_devops_pipeline" {
  source = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = var.azure_devops_pipeline_name
  folder_path     = var.azure_devops_pipeline_folder
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = var.azure_devops_pipeline_yaml_path
}

###############################################################################
# Application infrastructure (Terraform) pipeline — provisions the app's Azure
# resources (resource group + Key Vault + App Configuration per env). Not a
# service. Selects its variable group (lumini-terraform-azure-<env>) by name at
# runtime, so no group is attached here.
###############################################################################

module "azure_infra_pipeline" {
  source = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = var.azure_infra_pipeline_name
  folder_path     = var.azure_infra_pipeline_folder
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = var.azure_infra_pipeline_yaml_path
}

###############################################################################
# Terraform CI pipeline + its branch policy — PR validation for infrastructure.
#
# Without this, a Terraform change merged to main with no automated check at all:
# the first plan ran after the merge, with apply already queued behind it. Now a
# PR touching any Terraform root (or the pipeline files that apply it) must pass
# fmt + validate + plan first, which is also where a human reads the plan.
#
# Selects its variable groups (lumini-terraform-azure-*) by name at runtime, so
# no group is attached here.
###############################################################################

module "terraform_ci_pipeline" {
  source = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = var.terraform_ci_pipeline_name
  folder_path     = var.terraform_ci_pipeline_folder
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = var.terraform_ci_pipeline_yaml_path
}

resource "azuredevops_branch_policy_build_validation" "terraform_ci" {
  project_id = data.azuredevops_project.this.id

  enabled  = true
  blocking = true

  settings {
    display_name        = "Terraform: fmt, validate & plan must pass"
    build_definition_id = module.terraform_ci_pipeline.build_definition_id
    # Minutes a green result stays valid; after this a stale PR is re-queued so
    # it revalidates against newer main. Shorter than the service gate: a plan
    # goes stale as soon as anything else applies.
    valid_duration = 240
    # Re-queue on pushes to the PR source (default); paired with the path scope.
    queue_on_source_update_only = true
    filename_patterns           = var.terraform_path_filters

    scope {
      repository_id  = data.azuredevops_git_repository.this.id
      repository_ref = var.default_branch
      match_type     = "Exact"
    }
  }
}

###############################################################################
# Deployer service connection — the identity the three Terraform pipelines above
# run as (provider and state backend auth, through AzureCLI@2 in
# pipelines/steps/terraform-plan-apply.yml).
#
# Workload identity federation: Azure DevOps signs a token for this connection
# and the deployer app registration trusts it through a federated credential.
# That credential is created by hand from the deployer_federation_* outputs:
# this root has no azurerm provider. Authorized per pipeline, for those three
# only.
###############################################################################

resource "azuredevops_serviceendpoint_azurerm" "deployer" {
  project_id                             = data.azuredevops_project.this.id
  service_endpoint_name                  = "lumini-terraform-deployer"
  description                            = "Deployer identity of the Terraform pipelines (managed by Terraform)."
  service_endpoint_authentication_scheme = "WorkloadIdentityFederation"

  credentials {
    serviceprincipalid = var.deployer_client_id
  }

  # trimspace: a group value once carried a leading space.
  azurerm_spn_tenantid      = trimspace(var.azure_tenant_id)
  azurerm_subscription_id   = trimspace(var.azure_subscription_id)
  azurerm_subscription_name = "lumini"
}

resource "azuredevops_pipeline_authorization" "deployer_endpoint" {
  for_each = {
    azure-devops = module.azure_devops_pipeline.pipeline_id
    azure-infra  = module.azure_infra_pipeline.pipeline_id
    terraform-ci = module.terraform_ci_pipeline.pipeline_id
  }

  project_id  = data.azuredevops_project.this.id
  resource_id = azuredevops_serviceendpoint_azurerm.deployer.id
  type        = "endpoint"
  pipeline_id = each.value
}

###############################################################################
# RepoLint pipeline + its branch policy — PR validation for the repository's
# mechanical rules (tools/Kmg.Lumini.Tools.RepoLint): the generated docs index is
# fresh, docs sections and specs stay within budget, Lumini.slnx mirrors the disk,
# no banned test packages, test names follow the convention.
#
# Not path-scoped: the rules span docs/, the solution file, every csproj and every
# test zone, so the policy has no filename_patterns and gates every PR. Runs on the
# Microsoft-hosted pool, so no self-hosted queue authorization is needed.
###############################################################################

module "repo_lint_pipeline" {
  source = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = var.repo_lint_pipeline_name
  folder_path     = var.repo_lint_pipeline_folder
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = var.repo_lint_pipeline_yaml_path
}

resource "azuredevops_branch_policy_build_validation" "repo_lint" {
  project_id = data.azuredevops_project.this.id

  enabled  = true
  blocking = true

  settings {
    display_name        = "RepoLint: docs index and repo rules must pass"
    build_definition_id = module.repo_lint_pipeline.build_definition_id
    # Minutes a green result stays valid; after this a stale PR is re-queued so
    # it revalidates against newer main (the index must match the merged docs).
    valid_duration = 720
    # Re-queue on pushes to the PR source (default). No filename_patterns: every PR.
    queue_on_source_update_only = true

    scope {
      repository_id  = data.azuredevops_git_repository.this.id
      repository_ref = var.default_branch
      match_type     = "Exact"
    }
  }
}

###############################################################################
# Bootstrap (dev) pipeline — one-off stateful cluster resources (in-cluster
# PostgreSQL). Not a service; manual trigger. Selects the secrets-dev variable
# group by name at runtime; the environments root creates that group and
# authorizes this pipeline, and only this one, on it. No group is attached here.
###############################################################################

module "bootstrap_pipeline" {
  source = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = var.bootstrap_pipeline_name
  folder_path     = var.bootstrap_pipeline_folder
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = var.bootstrap_pipeline_yaml_path
}

###############################################################################
# Per-service pipelines (generated from local.services)
###############################################################################

# CD: the multi-stage build + deploy pipeline that runs on main, for every service that
# is deployed.
module "service_cd" {
  for_each = { for key, service in local.services : key => service if service.cd_yaml != null }
  source   = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = each.value.pipeline_name
  folder_path     = each.value.folder_path
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = each.value.cd_yaml
}

# CI: the build + test-only pipeline used for PR build validation.
module "service_ci" {
  for_each = local.services
  source   = "../modules/azuredevops-pipeline"

  project_name    = var.azure_devops_project_name
  pipeline_name   = "${each.value.pipeline_name} CI"
  folder_path     = each.value.folder_path
  repository_name = var.azure_devops_repository_name
  branch_name     = var.default_branch
  yaml_path       = each.value.ci_yaml
}

# Branch policy: a PR into main cannot merge until the service's CI pipeline is
# green. filename_patterns scopes the gate to the service's paths (local.path_filters,
# derived from pipelines/test-zones.json), so a PR that does not touch them leaves
# this policy "not applicable" (does not block) —
# this is what keeps the gate cheap as the number of services grows.
resource "azuredevops_branch_policy_build_validation" "ci" {
  for_each   = local.services
  project_id = data.azuredevops_project.this.id

  enabled  = true
  blocking = true

  settings {
    display_name        = "${each.value.pipeline_name}: build & tests must pass"
    build_definition_id = module.service_ci[each.key].build_definition_id
    # Minutes a green result stays valid; after this a stale PR is re-queued so
    # it revalidates against newer main. 0 = never expires.
    valid_duration = 720
    # Re-queue on pushes to the PR source (default); paired with the path scope.
    queue_on_source_update_only = true
    filename_patterns           = local.path_filters[each.key]

    scope {
      repository_id  = data.azuredevops_git_repository.this.id
      repository_ref = var.default_branch
      match_type     = "Exact"
    }
  }
}

# Self-hosted agent pool: every service's CD and CI pipeline runs on SH-Ubuntu (the k3s VM
# agent), and a pipeline may only use the pool once it is authorized for it. Without this a
# new service's first run waits on a manual "Permit" - Customer's first deploy did (spec 015).
# Authorized per pipeline rather than project-wide: the pool runs on the cluster node, so it
# stays closed to any pipeline this file does not declare.
data "azuredevops_agent_queue" "self_hosted" {
  project_id = data.azuredevops_project.this.id
  name       = "SH-Ubuntu"
}

resource "azuredevops_pipeline_authorization" "self_hosted_queue" {
  for_each = merge(
    { for key, pipeline in module.service_cd : "${key}-cd" => pipeline.pipeline_id },
    { for key, pipeline in module.service_ci : "${key}-ci" => pipeline.pipeline_id },
  )

  project_id  = data.azuredevops_project.this.id
  resource_id = data.azuredevops_agent_queue.self_hosted.id
  type        = "queue"
  pipeline_id = each.value
}

# State continuity: the Platform CD pipeline existed as a single module call
# before the for_each refactor. Re-key it instead of destroy/recreate.
moved {
  from = module.platform_pipeline
  to   = module.service_cd["platform"]
}

# The block that re-keyed module.service_cd["customer"] to ["access"] (spec 014) is gone:
# it was applied, and service_cd["customer"] is declared again for Customer's own CD
# (spec 015), which terraform refuses as the source of a move.

# State continuity: the azure-devops pipeline was module.infra_pipeline before the
# rename (azure-devops-infra -> azure-devops). Re-key it instead of recreate; the
# pipeline name + yaml path update in place.
moved {
  from = module.infra_pipeline
  to   = module.azure_devops_pipeline
}

###############################################################################
# Deployment environments
#
# ADO Environments targeted by the pipelines' deployment jobs. Created here so
# they don't rely on auto-creation (which needs Create permission on
# Environments and is unreliable for Terraform-managed pipelines run by a
# service identity — it fails with "environment ... could not be found").
#
# One environment per tier (not per service) — every pipeline deploying to a tier
# targets the same environment, so a single approval/check on `stg`/`prod` gates
# all deploys to that tier and the deploy history is unified. Names match the
# `environment:` / `deployEnvironment:` values in the pipeline YAML.
#
# The project root itself has no environment: its azure-devops Project stage
# applies as a plain job (gated by PR review), not through a tier environment.
#
# Attach approval/checks (e.g. on prod) in the ADO UI or via azuredevops_check_*
# resources — those gate a deploy and are separate from the access grant below.
###############################################################################

locals {
  deploy_environments = toset(["dev", "stg", "prod"])
}

resource "azuredevops_environment" "this" {
  for_each   = local.deploy_environments
  project_id = data.azuredevops_project.this.id
  name       = each.value
}

# Authorize every pipeline in the project to use the environment (the "Open
# access" toggle), so the first deployment run doesn't need a manual "Permit".
# Project-wide (no pipeline_id), matching how the variable-group service
# connection is authorized. Approval checks still gate deploys independently.
resource "azuredevops_pipeline_authorization" "environment" {
  for_each    = azuredevops_environment.this
  project_id  = data.azuredevops_project.this.id
  resource_id = each.value.id
  type        = "environment"
}
