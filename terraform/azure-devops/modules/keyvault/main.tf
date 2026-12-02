resource "azurerm_key_vault" "this" {
  name                = var.name
  resource_group_name = var.resource_group_name
  location            = var.location
  tenant_id           = var.tenant_id
  sku_name            = "standard"

  # RBAC-based authorization (preferred over legacy access policies).
  rbac_authorization_enabled = true

  # Allow Azure DevOps hosted agents to reach the vault. Tighten with
  # network_acls / private endpoints once a fixed egress range is known.
  public_network_access_enabled = true

  purge_protection_enabled   = true
  soft_delete_retention_days = 7

  tags = var.tags
}

# The principal running Terraform must be able to write secrets.
resource "azurerm_role_assignment" "deployer_secrets_officer" {
  scope                = azurerm_key_vault.this.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = var.deployer_object_id
}

# Read-only access for consumers (the identity behind an Azure DevOps service connection).
# Keyed by the caller's static labels: a principal id is unknown until apply when
# its identity is created in the same run, and for_each keys must be known at plan.
resource "azurerm_role_assignment" "readers_secrets_user" {
  for_each             = var.readers
  scope                = azurerm_key_vault.this.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = each.value
}

resource "azurerm_key_vault_secret" "this" {
  # Iterate over the secret NAMES, which are non-sensitive: var.secrets is
  # marked sensitive (it holds secret values), and Terraform forbids sensitive
  # values as for_each keys. The names are safe to declassify; only the value
  # (looked up below) stays sensitive.
  for_each     = nonsensitive(toset(keys(var.secrets)))
  name         = each.value
  value        = var.secrets[each.value]
  key_vault_id = azurerm_key_vault.this.id

  # Secrets can only be written after the deployer has the Secrets Officer role.
  depends_on = [azurerm_role_assignment.deployer_secrets_officer]
}
