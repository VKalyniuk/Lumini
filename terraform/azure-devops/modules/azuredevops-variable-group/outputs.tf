output "variable_group_id" {
  description = "Id of the Key Vault-linked variable group."
  value       = azuredevops_variable_group.this.id
}

output "service_connection_id" {
  description = "Id of the Azure RM service connection."
  value       = azuredevops_serviceendpoint_azurerm.keyvault.id
}
