resource "azurerm_app_configuration" "this" {
  name                = var.name
  resource_group_name = var.resource_group_name
  location            = var.location
  sku                 = var.sku

  # AAD / RBAC data-plane authorization only — no access keys handed out.
  local_auth_enabled = false

  # System-assigned identity the store uses to resolve Key Vault references at
  # read time (it must hold Key Vault Secrets User on the referenced vault).
  identity {
    type = "SystemAssigned"
  }

  tags = var.tags
}

# The principal running Terraform must own the data plane to write key-values.
resource "azurerm_role_assignment" "deployer_data_owner" {
  scope                = azurerm_app_configuration.this.id
  role_definition_name = "App Configuration Data Owner"
  principal_id         = var.deployer_object_id
}

# The store's identity reads the referenced secrets from the Key Vault at the
# moment a client fetches a Key Vault reference.
resource "azurerm_role_assignment" "store_kv_secrets_user" {
  scope                = var.key_vault_id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_app_configuration.this.identity[0].principal_id
}

# Read-only data-plane access for app runtime identities (optional).
resource "azurerm_role_assignment" "readers_data_reader" {
  for_each             = toset(var.reader_object_ids)
  scope                = azurerm_app_configuration.this.id
  role_definition_name = "App Configuration Data Reader"
  principal_id         = each.value
}

# Key Vault reference key-values. Each maps an App Configuration key to a vault
# secret; the value is never stored in App Configuration, only the reference.
resource "azurerm_app_configuration_key" "vault_reference" {
  for_each               = var.key_vault_references
  configuration_store_id = azurerm_app_configuration.this.id
  key                    = each.key
  type                   = "vault"
  vault_key_reference    = each.value

  # Writing key-values requires the deployer's data-plane ownership first.
  depends_on = [azurerm_role_assignment.deployer_data_owner]
}
