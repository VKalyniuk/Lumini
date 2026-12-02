variable "name" {
  description = "Key Vault name (globally unique, 3-24 chars, alphanumerics and dashes)."
  type        = string
}

variable "resource_group_name" {
  description = "Resource group that hosts the Key Vault."
  type        = string
}

variable "location" {
  description = "Azure region."
  type        = string
}

variable "tenant_id" {
  description = "Azure AD tenant id."
  type        = string
}

variable "tags" {
  description = "Resource tags."
  type        = map(string)
  default     = {}
}

variable "deployer_object_id" {
  description = "Object id of the principal running Terraform; granted Secrets Officer so it can write secrets."
  type        = string
}

variable "reader_object_ids" {
  description = "Object ids granted read access to secrets (e.g. the App Configuration store identity, app runtime identities)."
  type        = list(string)
  default     = []
}

variable "secrets" {
  description = "Map of secret name => secret value to store in the vault."
  type        = map(string)
  sensitive   = true
}
