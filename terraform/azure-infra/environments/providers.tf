provider "azurerm" {
  features {}

  # Authentication is resolved from the environment (Azure CLI, env vars, or a
  # service principal in CI). Pin the subscription explicitly:
  subscription_id = var.azure_subscription_id
}
