###############################################################################
# Azure DevOps (project-scoped)
###############################################################################

variable "azure_devops_org_url" {
  description = "Azure DevOps organization URL, e.g. https://dev.azure.com/my-org."
  type        = string
  default     = "https://dev.azure.com/KMGroup"
}

variable "azure_devops_project_name" {
  description = "Name of the Azure DevOps project that owns the pipelines."
  type        = string
  default     = "Lumini"
}

variable "azure_devops_repository_name" {
  description = "Name of the Azure Repos Git repository that holds the pipeline YAML files."
  type        = string
  default     = "Lumini"
}

variable "default_branch" {
  description = "Default branch the pipelines run against (trunk-based)."
  type        = string
  default     = "refs/heads/main"
}

###############################################################################
# Deployer service connection (lumini-terraform-deployer)
#
# Subscription and tenant have no default: pipelines/steps/terraform-plan-apply.yml
# passes them as TF_VAR_azure_subscription_id / TF_VAR_azure_tenant_id from the
# stage group's ARM_SUBSCRIPTION_ID / ARM_TENANT_ID; a local run exports them.
###############################################################################

variable "azure_subscription_id" {
  description = "Azure subscription the deployer service connection targets."
  type        = string
}

variable "azure_tenant_id" {
  description = "Entra tenant of the deployer app registration."
  type        = string
}

variable "deployer_client_id" {
  description = "Client (app) id of the deployer app registration the Terraform pipelines run as."
  type        = string
  default     = "b3ff959e-bd09-4cd9-855c-83094c464707"
}

###############################################################################
# Pipeline definitions
#
# Pipelines are project-scoped and created once (one per service / concern),
# regardless of environment. The multi-stage YAML deploys a single build to dev
# behind an approval gate, selecting the environment's Key Vault-linked variable
# group by name (authorized project-wide).
###############################################################################

variable "azure_devops_pipeline_name" {
  description = "Name of the Azure DevOps infrastructure (Terraform) pipeline."
  type        = string
  default     = "Azure DevOps"
}

variable "azure_devops_pipeline_folder" {
  description = "Folder path for the azure-devops pipeline within the project."
  type        = string
  default     = "\\"
}

variable "azure_devops_pipeline_yaml_path" {
  description = "Path to the azure-devops pipeline YAML within the repository."
  type        = string
  default     = "pipelines/azure-devops.yml"
}

variable "azure_infra_pipeline_name" {
  description = "Name of the application infrastructure (Terraform) pipeline."
  type        = string
  default     = "Azure Infra"
}

variable "azure_infra_pipeline_folder" {
  description = "Folder path for the application infrastructure pipeline within the project."
  type        = string
  default     = "\\"
}

variable "azure_infra_pipeline_yaml_path" {
  description = "Path to the application infrastructure pipeline YAML within the repository."
  type        = string
  default     = "pipelines/azure-infra.yml"
}

variable "terraform_ci_pipeline_name" {
  description = "Name of the Terraform PR-validation pipeline (fmt + validate + plan, no apply)."
  type        = string
  default     = "Terraform CI"
}

variable "terraform_ci_pipeline_folder" {
  description = "Folder path for the Terraform CI pipeline within the project."
  type        = string
  default     = "\\"
}

variable "terraform_ci_pipeline_yaml_path" {
  description = "Path to the Terraform CI pipeline YAML within the repository."
  type        = string
  default     = "pipelines/terraform-ci.yml"
}

variable "terraform_path_filters" {
  description = <<-EOT
    Repo-root-relative paths whose changes require the Terraform CI pipeline to
    pass before a PR can merge: every Terraform root plus the pipeline files that
    plan and apply them, plus pipelines/test-zones.json: the project root derives
    the service gates' path filters from that zone map (spec 031), so a map change
    is a change to the project root's plan. Mirrors the trigger paths of
    azure-devops.yml and azure-infra.yml — keep in sync.
  EOT
  type        = list(string)
  default = [
    "/terraform/*",
    "/pipelines/test-zones.json",
    "/pipelines/terraform-ci.yml",
    "/pipelines/azure-devops.yml",
    "/pipelines/azure-infra.yml",
    "/pipelines/templates/terraform-stage.yml",
    "/pipelines/steps/terraform-plan-apply.yml",
    "/pipelines/steps/install-terraform.yml",
  ]
}

variable "repo_lint_pipeline_name" {
  description = "Name of the RepoLint PR-validation pipeline (docs index freshness and the mechanical repo rules)."
  type        = string
  default     = "RepoLint"
}

variable "repo_lint_pipeline_folder" {
  description = "Folder path for the RepoLint pipeline within the project."
  type        = string
  default     = "\\"
}

variable "repo_lint_pipeline_yaml_path" {
  description = "Path to the RepoLint pipeline YAML within the repository."
  type        = string
  default     = "pipelines/repo-lint.yml"
}

variable "bootstrap_pipeline_name" {
  description = "Name of the dev bootstrap pipeline (one-off stateful cluster resources, e.g. in-cluster PostgreSQL)."
  type        = string
  default     = "Bootstrap DEV"
}

variable "bootstrap_pipeline_folder" {
  description = "Folder path for the bootstrap pipeline within the project."
  type        = string
  default     = "\\"
}

variable "bootstrap_pipeline_yaml_path" {
  description = "Path to the bootstrap pipeline YAML within the repository."
  type        = string
  default     = "pipelines/bootstrap-dev.yml"
}

# Per-service pipeline config (Platform, ...) lives in local.services in main.tf,
# generated via for_each — not as individual variables.
