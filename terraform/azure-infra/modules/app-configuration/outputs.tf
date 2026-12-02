output "id" {
  description = "App Configuration store resource id."
  value       = azurerm_app_configuration.this.id
}

output "name" {
  description = "App Configuration store name."
  value       = azurerm_app_configuration.this.name
}

output "endpoint" {
  description = "App Configuration store endpoint (used by clients to connect)."
  value       = azurerm_app_configuration.this.endpoint
}

output "principal_id" {
  description = "Object id of the store's system-assigned identity (granted Key Vault Secrets User)."
  value       = azurerm_app_configuration.this.identity[0].principal_id
}

output "key_names" {
  description = "App Configuration keys created as Key Vault references."
  value       = keys(var.key_vault_references)
}
