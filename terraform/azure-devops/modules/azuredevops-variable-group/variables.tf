variable "project_name" {
  description = "Azure DevOps project name that owns the resources."
  type        = string
}

variable "service_connection_name" {
  description = "Display name of the Azure RM service connection used to read the Key Vault."
  type        = string
}

variable "variable_group_name" {
  description = "Name of the Key Vault-linked variable group."
  type        = string
}

variable "variable_group_description" {
  description = "Description shown on the variable group."
  type        = string
  default     = "Docker registry credentials, backed by Azure Key Vault."
}

variable "service_connection_description" {
  description = "Description shown on the service connection."
  type        = string
  default     = "Reads Docker registry secrets from Key Vault for pipeline variable groups."
}

variable "allow_access" {
  description = "Whether every pipeline in the project may use the variable group. When false, the caller authorizes the pipelines it chooses with azuredevops_pipeline_authorization."
  type        = bool
  default     = true
}

variable "key_vault_name" {
  description = "Name of the Key Vault the variable group links to."
  type        = string
}

variable "secret_names" {
  description = "Secret names exposed to pipelines through the variable group (must already exist in the Key Vault)."
  type        = list(string)
}

variable "azure_subscription_id" {
  description = "Azure subscription id for the service connection."
  type        = string
}

variable "azure_subscription_name" {
  description = "Display name for the subscription shown on the service connection."
  type        = string
}

variable "tenant_id" {
  description = "Azure AD tenant id for the service connection."
  type        = string
}

variable "identity_id" {
  description = "Resource id of the user-assigned managed identity backing the service connection; it gets the connection's federated credential."
  type        = string
}

variable "identity_client_id" {
  description = "Client id of the user-assigned managed identity backing the service connection."
  type        = string
}

variable "authorized_pipeline_id" {
  description = "Id of the only pipeline authorized on the service connection. Null authorizes every pipeline in the project."
  type        = number
  default     = null
}
