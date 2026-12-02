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

variable "readers" {
  description = "Principals granted read access to secrets, as a static label => principal object id (e.g. the identity behind an Azure DevOps service connection). The labels are the for_each keys and must be known at plan; the ids may be unknown until apply."
  type        = map(string)
  default     = {}
}

variable "secrets" {
  description = "Map of secret name => secret value to store in the vault."
  type        = map(string)
  sensitive   = true
}
