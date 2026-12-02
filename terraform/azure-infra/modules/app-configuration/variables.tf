variable "name" {
  description = "App Configuration store name (globally unique, 5-50 chars, alphanumerics and dashes)."
  type        = string
}

variable "resource_group_name" {
  description = "Resource group that hosts the App Configuration store."
  type        = string
}

variable "location" {
  description = "Azure region."
  type        = string
}

variable "tags" {
  description = "Resource tags."
  type        = map(string)
  default     = {}
}

variable "sku" {
  description = "App Configuration pricing tier: free or standard. Free is limited to one store per subscription."
  type        = string
  default     = "standard"

  validation {
    condition     = contains(["free", "standard"], var.sku)
    error_message = "sku must be either \"free\" or \"standard\"."
  }
}

variable "deployer_object_id" {
  description = "Object id of the principal running Terraform; granted App Configuration Data Owner so it can write key-values."
  type        = string
}

variable "reader_object_ids" {
  description = "Object ids granted read-only data-plane access (App Configuration Data Reader), e.g. app runtime identities."
  type        = list(string)
  default     = []
}

variable "key_vault_id" {
  description = "Id of the Key Vault the store's identity is granted Secrets User on (so it can resolve Key Vault references)."
  type        = string
}

variable "key_vault_references" {
  description = "Map of App Configuration key => versionless Key Vault secret id, exposed as Key Vault reference key-values."
  type        = map(string)
  default     = {}
}
