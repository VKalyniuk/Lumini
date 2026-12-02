data "azurerm_client_config" "current" {}

locals {
  name_suffix = "${var.project_name}-${var.environment}"

  # rg-lumini-<env>-infra — hosts the app's Key Vault + App Configuration.
  resource_group_name = "rg-${local.name_suffix}-infra"

  # Key Vault name: 3-24 chars, alphanumerics and dashes, globally unique.
  # kv-lumini-<env>-infra is distinct from the azure-devops root's kv-lumini-<env>.
  key_vault_name = "kv-${local.name_suffix}-infra"

  # App Configuration store name: 5-50 chars, globally unique.
  app_config_name = "appcs-${local.name_suffix}"
}

resource "azurerm_resource_group" "this" {
  name     = local.resource_group_name
  location = var.location
  tags     = var.tags
}

module "key_vault" {
  source = "../modules/keyvault"

  name                = local.key_vault_name
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tenant_id           = var.azure_tenant_id
  tags                = var.tags

  deployer_object_id = data.azurerm_client_config.current.object_id
  # The App Configuration store identity is granted Secrets User inside its own
  # module (it needs the store's principal id, created there). Extra app runtime
  # identities can be added via var.app_reader_object_ids.
  reader_object_ids = var.app_reader_object_ids

  # No secrets managed here yet. The application secrets Bootstrap uses
  # (postgres-password, ...) live in kv-lumini-<env> from
  # terraform/azure-devops/environments, behind the secrets-<env> variable group
  # (spec 017), not in this vault. The vault is kept for future secrets.
  secrets = {}
}

module "app_configuration" {
  source = "../modules/app-configuration"

  name                = local.app_config_name
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tags                = var.tags
  sku                 = var.app_configuration_sku

  deployer_object_id = data.azurerm_client_config.current.object_id
  reader_object_ids  = var.app_reader_object_ids

  # Kept (empty) for now — App Configuration holds no keys yet. Add Key Vault
  # reference keys here once the app reads shared config from the store.
  key_vault_id         = module.key_vault.id
  key_vault_references = {}
}
