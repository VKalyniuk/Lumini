output "resource_group_name" {
  description = "Resource group hosting the Key Vault and App Configuration."
  value       = azurerm_resource_group.this.name
}

output "key_vault_name" {
  description = "Key Vault name."
  value       = module.key_vault.name
}

output "key_vault_uri" {
  description = "Key Vault URI."
  value       = module.key_vault.vault_uri
}

output "app_configuration_name" {
  description = "App Configuration store name."
  value       = module.app_configuration.name
}

output "app_configuration_endpoint" {
  description = "App Configuration store endpoint consumed by the application."
  value       = module.app_configuration.endpoint
}

output "app_configuration_keys" {
  description = "App Configuration keys exposed as Key Vault references."
  value       = module.app_configuration.key_names
}
