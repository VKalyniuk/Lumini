output "resource_group_name" {
  description = "Resource group hosting the Key Vault."
  value       = azurerm_resource_group.this.name
}

output "key_vault_name" {
  description = "Name of the Key Vault holding the docker registry secrets."
  value       = module.key_vault.name
}

output "key_vault_uri" {
  description = "URI of the Key Vault holding the docker registry secrets."
  value       = module.key_vault.vault_uri
}

output "docker_registry_secret_names" {
  description = "Secret names exposed to pipelines via the docker registry variable group."
  value       = keys(local.docker_registry_secrets)
}

output "variable_group_id" {
  description = "Id of the Key Vault-linked variable group."
  value       = module.docker_registry_variable_group.variable_group_id
}

output "service_connection_id" {
  description = "Id of the Azure RM service connection used to read the Key Vault."
  value       = module.docker_registry_variable_group.service_connection_id
}

output "app_secrets_variable_group_id" {
  description = "Id of the Key Vault-linked application secrets variable group."
  value       = module.app_secrets_variable_group.variable_group_id
}

output "app_key_vault_name" {
  description = "Name of the Key Vault holding the application secrets."
  value       = module.app_key_vault.name
}

output "app_secret_names" {
  description = "Secret names exposed to Bootstrap via the application secrets variable group."
  value       = keys(local.app_secrets)
}
