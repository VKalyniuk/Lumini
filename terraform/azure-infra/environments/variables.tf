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
  description = "Azure region for the resource group, Key Vault and App Configuration."
  type        = string
  default     = "westeurope"
}

variable "app_configuration_sku" {
  description = "App Configuration pricing tier: free or standard. Free is limited to one store per subscription."
  type        = string
  default     = "standard"
}

variable "tags" {
  description = "Tags applied to every Azure resource."
  type        = map(string)
  default = {
    project   = "lumini"
    managedBy = "terraform"
    component = "azure-infra"
  }
}

###############################################################################
# Azure subscription / identity
###############################################################################

variable "azure_subscription_id" {
  description = "Target Azure subscription id for the resource group and its resources."
  type        = string
}

variable "azure_tenant_id" {
  description = "Azure AD tenant id."
  type        = string
}

###############################################################################
# Optional app runtime access
###############################################################################

variable "app_reader_object_ids" {
  description = "Object ids of app runtime identities granted Key Vault Secrets User + App Configuration Data Reader. Empty until a workload identity exists."
  type        = list(string)
  default     = []
}
