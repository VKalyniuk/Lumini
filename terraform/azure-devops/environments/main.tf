data "azurerm_client_config" "current" {}

locals {
  name_suffix = "${var.project_name}-${var.environment}"

  # Key Vault names: 3-24 chars, alphanumerics and dashes, globally unique.
  # The registry secrets and the application secrets live in separate vaults,
  # so each service connection's identity reads only its own (spec 032).
  key_vault_name     = "kv-${local.name_suffix}"
  app_key_vault_name = "kv-${local.name_suffix}-app"

  resource_group_name = "rg-${local.name_suffix}-devops"

  # Key Vault secret names allow only alphanumerics and dashes. When the
  # variable group is linked to the vault, pipeline variables take these exact
  # names — reference them as $(docker-registry-password) etc.
  docker_registry_secrets = {
    "docker-registry-server"   = var.docker_registry_server
    "docker-registry-username" = var.docker_registry_username
    "docker-registry-password" = var.docker_registry_password
  }

  # The application secrets Bootstrap DEV turns into cluster Secrets (spec 017).
  # Their own vault and variable group, readable only by the secrets identity.
  app_secrets = {
    "postgres-password"               = random_password.postgres.result
    "rabbitmq-password"               = random_password.rabbitmq.result
    "caller-token-signing-key"        = random_password.caller_token_signing_key.result
    "platform-administrator-password" = var.platform_administrator_password
    "cache-access-password"           = random_password.cache["access"].result
    "cache-customer-password"         = random_password.cache["customer"].result
    "cache-notifications-password"    = random_password.cache["notifications"].result
    "cache-quant-password"            = random_password.cache["quant"].result
    "cache-leadgensearch-password"    = random_password.cache["leadgensearch"].result
    "places-api-key"                  = var.places_api_key
  }
}

# Generated, so no person needs to know them; rotate with
#   terraform apply -replace=random_password.postgres
# then run Bootstrap DEV. No special characters: the password goes into an
# Npgsql connection string and an SQL string literal.
resource "random_password" "postgres" {
  length  = 48
  special = false
}

# The message broker's password (spec 022); rotate the same way. No special characters: it goes
# into an amqp:// URI as the userinfo.
resource "random_password" "rabbitmq" {
  length  = 48
  special = false
}

# The shared cache's ACL users, one per service (spec 030); rotate one with
#   terraform apply -replace='random_password.cache["access"]'
# then run Bootstrap DEV. No special characters: the password goes into a StackExchange.Redis
# connection string, where a comma or an equals sign would end it.
resource "random_password" "cache" {
  for_each = toset(["access", "customer", "notifications", "quant", "leadgensearch"])
  length   = 48
  special  = false
}

resource "random_password" "caller_token_signing_key" {
  length  = 64
  special = false
}

resource "azurerm_resource_group" "this" {
  name     = local.resource_group_name
  location = var.location
  tags     = var.tags
}

# The identities behind the two Key Vault service connections. Each trusts its
# own connection through a federated credential the variable-group module holds.
resource "azurerm_user_assigned_identity" "keyvault" {
  name                = "id-${var.project_name}-keyvault-${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tags                = var.tags
}

resource "azurerm_user_assigned_identity" "keyvault_secrets" {
  name                = "id-${var.project_name}-keyvault-secrets-${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tags                = var.tags
}

module "key_vault" {
  source = "../modules/keyvault"

  name                = local.key_vault_name
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tenant_id           = var.azure_tenant_id
  tags                = var.tags

  deployer_object_id = data.azurerm_client_config.current.object_id
  readers = {
    keyvault = azurerm_user_assigned_identity.keyvault.principal_id
  }

  secrets = local.docker_registry_secrets
}

module "app_key_vault" {
  source = "../modules/keyvault"

  name                = local.app_key_vault_name
  resource_group_name = azurerm_resource_group.this.name
  location            = var.location
  tenant_id           = var.azure_tenant_id
  tags                = var.tags

  deployer_object_id = data.azurerm_client_config.current.object_id
  readers = {
    keyvault_secrets = azurerm_user_assigned_identity.keyvault_secrets.principal_id
  }

  secrets = local.app_secrets
}

module "docker_registry_variable_group" {
  source = "../modules/azuredevops-variable-group"

  project_name            = var.azure_devops_project_name
  service_connection_name = var.service_connection_name
  variable_group_name     = var.variable_group_name

  key_vault_name = module.key_vault.name
  # Taken from the module output so the group waits for the secrets and the
  # reader's role to exist (the variable group validates them at apply).
  secret_names = module.key_vault.secret_names

  azure_subscription_id   = var.azure_subscription_id
  azure_subscription_name = "${var.project_name}-${var.environment}"
  tenant_id               = var.azure_tenant_id
  identity_id             = azurerm_user_assigned_identity.keyvault.id
  identity_client_id      = azurerm_user_assigned_identity.keyvault.client_id
}

module "app_secrets_variable_group" {
  source = "../modules/azuredevops-variable-group"

  project_name                   = var.azure_devops_project_name
  service_connection_name        = var.app_secrets_service_connection_name
  service_connection_description = "Reads the application secrets from Key Vault for the ${var.app_secrets_variable_group_name} variable group."
  variable_group_name            = var.app_secrets_variable_group_name
  variable_group_description     = "Application secrets Bootstrap DEV turns into cluster Secrets, backed by Azure Key Vault."

  # Only the pipeline authorized below may use the group.
  allow_access = false

  key_vault_name = module.app_key_vault.name
  secret_names   = module.app_key_vault.secret_names

  azure_subscription_id   = var.azure_subscription_id
  azure_subscription_name = "${var.project_name}-${var.environment}"
  tenant_id               = var.azure_tenant_id
  identity_id             = azurerm_user_assigned_identity.keyvault_secrets.id
  identity_client_id      = azurerm_user_assigned_identity.keyvault_secrets.client_id

  # Only Bootstrap DEV may use the connection, not every pipeline.
  authorized_pipeline_id = data.azuredevops_build_definition.bootstrap.id
}

data "azuredevops_project" "this" {
  name = var.azure_devops_project_name
}

# Created by terraform/azure-devops/project, which is applied before this root.
data "azuredevops_build_definition" "bootstrap" {
  project_id = data.azuredevops_project.this.id
  name       = var.bootstrap_pipeline_name
  path       = "\\"
}

resource "azuredevops_pipeline_authorization" "app_secrets_bootstrap" {
  project_id  = data.azuredevops_project.this.id
  resource_id = module.app_secrets_variable_group.variable_group_id
  type        = "variablegroup"
  pipeline_id = data.azuredevops_build_definition.bootstrap.id
}

# Bootstrap DEV queued from any branch but main cannot read the application
# secrets: one check on the connection and one on the group.
resource "azuredevops_check_branch_control" "app_secrets_endpoint" {
  project_id           = data.azuredevops_project.this.id
  display_name         = "main only"
  target_resource_id   = module.app_secrets_variable_group.service_connection_id
  target_resource_type = "endpoint"
  allowed_branches     = "refs/heads/main"
}

resource "azuredevops_check_branch_control" "app_secrets_group" {
  project_id           = data.azuredevops_project.this.id
  display_name         = "main only"
  target_resource_id   = module.app_secrets_variable_group.variable_group_id
  target_resource_type = "variablegroup"
  allowed_branches     = "refs/heads/main"
}
