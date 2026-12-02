variable "project_name" {
  description = "Azure DevOps project name that owns the pipeline."
  type        = string
}

variable "pipeline_name" {
  description = "Name of the build definition (pipeline) to create."
  type        = string
}

variable "folder_path" {
  description = "Pipeline folder path within the project (e.g. \\\\Platform)."
  type        = string
  default     = "\\"
}

variable "repository_name" {
  description = "Name of the Git repository that holds the pipeline YAML."
  type        = string
}

variable "repository_type" {
  description = "Repository type: TfsGit (Azure Repos) or GitHub."
  type        = string
  default     = "TfsGit"
}

variable "branch_name" {
  description = "Default branch the pipeline runs against, e.g. refs/heads/main."
  type        = string
}

variable "yaml_path" {
  description = "Path to the pipeline YAML within the repository."
  type        = string
}

variable "variable_group_ids" {
  description = "Ids of variable groups linked to the pipeline (e.g. the Key Vault-linked group)."
  type        = list(number)
  default     = []
}
