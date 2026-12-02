data "azuredevops_project" "this" {
  name = var.project_name
}

# The Git repository that holds the committed pipeline YAML. For Azure Repos the
# repo_type is "TfsGit" and the repo is read as a data source (it already exists).
data "azuredevops_git_repository" "this" {
  project_id = data.azuredevops_project.this.id
  name       = var.repository_name
}

# YAML build definition. Terraform creates the pipeline and points it at the
# committed YAML file; CI triggers are defined inside that YAML (use_yaml = true).
# The Key Vault-linked variable group(s) are attached here, so the pipeline's
# variables are resolved from Key Vault at queue time.
resource "azuredevops_build_definition" "this" {
  project_id = data.azuredevops_project.this.id
  name       = var.pipeline_name
  path       = var.folder_path

  ci_trigger {
    use_yaml = true
  }

  repository {
    repo_type   = var.repository_type
    repo_id     = data.azuredevops_git_repository.this.id
    branch_name = var.branch_name
    yml_path    = var.yaml_path
  }

  # The provider requires at least one item when set, so omit the attribute
  # entirely (null) when no variable groups are linked — e.g. the project root,
  # whose YAMLs select their groups by name at runtime.
  variable_groups = length(var.variable_group_ids) > 0 ? var.variable_group_ids : null
}
