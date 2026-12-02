output "id" {
  description = "Key Vault resource id."
  value       = azurerm_key_vault.this.id
}

output "name" {
  description = "Key Vault name."
  value       = azurerm_key_vault.this.name
}

output "vault_uri" {
  description = "Key Vault URI."
  value       = azurerm_key_vault.this.vault_uri
}

output "secret_names" {
  description = "Names of the secrets stored in the vault."
  # var.secrets is sensitive, so keys() of it is sensitive too. The names are
  # not secret (only the values are), and consumers use them as dynamic for_each
  # keys, which forbid sensitive values.
  value = nonsensitive(keys(var.secrets))
}

output "secret_versionless_ids" {
  description = "Map of secret name => versionless Key Vault secret id (used by App Configuration Key Vault references so they always resolve the latest version)."
  value       = { for name, s in azurerm_key_vault_secret.this : name => s.versionless_id }
}
