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
  # not secret (only the values are), and consumers use them as variable-group
  # variable names / dynamic for_each keys, which forbid sensitive values.
  value = nonsensitive(keys(var.secrets))

  # Known at plan time, but a consumer that reads it waits for the secrets to be
  # written and for the readers' role. That lets a variable group depend on both
  # without a module-level depends_on, which would defer every data source in the
  # consuming module to apply time and force its resources to be replaced.
  depends_on = [azurerm_key_vault_secret.this, azurerm_role_assignment.readers_secrets_user]
}
