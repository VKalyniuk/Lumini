###############################################################################
# Naming / placement
###############################################################################

variable "project_name" {
  description = "Short project slug used to compose resource names."
  type        = string
  default     = "lumini"
}

variable "environment" {
  description = "Environment slug (dev, stg, prod) used in resource names. Canonical list: docs/Architecture/07-CICD-Pipelines.md."
  type        = string
  default     = "shared"
}

variable "location" {
  description = "Azure region for the resource group and Key Vault."
  type        = string
  default     = "westeurope"
}

variable "tags" {
  description = "Tags applied to every Azure resource."
  type        = map(string)
  default = {
    project   = "lumini"
    managedBy = "terraform"
    component = "azure-devops"
  }
}

###############################################################################
# Azure subscription / identity
###############################################################################

variable "azure_subscription_id" {
  description = "Target Azure subscription id for the Key Vault and its secrets."
  type        = string
}

###############################################################################
# Azure DevOps
###############################################################################

variable "azure_devops_org_url" {
  description = "Azure DevOps organization URL, e.g. https://dev.azure.com/my-org."
  type        = string
}

variable "azure_devops_project_name" {
  description = "Name of the Azure DevOps project that owns the variable group and service connection."
  type        = string
}

variable "variable_group_name" {
  description = "Name of the Key Vault-linked variable group consumed by pipelines."
  type        = string
  default     = "docker-registry"
}

###############################################################################
# Azure DevOps -> Key Vault service connections
###############################################################################

variable "service_connection_name" {
  description = "Display name of the Azure RM service connection used to read Key Vault secrets."
  type        = string
  default     = "lumini-keyvault"
}

variable "azure_tenant_id" {
  description = "Azure AD tenant id for the service connection."
  type        = string
}

###############################################################################
# Docker registry credentials (external registry) -> stored as Key Vault secrets
###############################################################################

variable "docker_registry_server" {
  description = "Docker registry login server / URL, e.g. index.docker.io or registry.example.com."
  type        = string
}

variable "docker_registry_username" {
  description = "Docker registry username."
  type        = string
  sensitive   = true
}

variable "docker_registry_password" {
  description = "Docker registry password or access token."
  type        = string
  sensitive   = true
}

###############################################################################
# Application secrets (spec 017) -> Key Vault, exposed as the secrets-<env> group
###############################################################################

variable "app_secrets_variable_group_name" {
  description = "Name of the Key Vault-linked variable group holding the application secrets Bootstrap reads."
  type        = string
}

variable "app_secrets_service_connection_name" {
  description = "Display name of the Azure RM service connection the application secrets group reads the Key Vault through."
  type        = string
}

variable "bootstrap_pipeline_name" {
  description = "Name of the Bootstrap pipeline (created by terraform/azure-devops/project), the only pipeline authorized on the application secrets group."
  type        = string
}

variable "platform_administrator_password" {
  description = "First password of the seeded platform administrator. Applied only while that account has no usable hash."
  type        = string
  sensitive   = true
}

variable "places_api_key" {
  description = "Google Places API (New) key the LeadGenSearch service searches with (spec LG-005). Restrict it to Places API (New) in Google Cloud."
  type        = string
  sensitive   = true
}
