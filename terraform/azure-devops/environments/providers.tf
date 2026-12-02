provider "azurerm" {
  features {}

  # Authentication is resolved from the environment: the deployer connection's
  # OIDC token in a pipeline (pipelines/steps/terraform-plan-apply.yml), the
  # Azure CLI locally. Pin the subscription explicitly:
  subscription_id = var.azure_subscription_id
}

provider "azuredevops" {
  # No auth argument here: the provider takes it from the same ARM_* variables
  # as azurerm (ARM_USE_OIDC, ARM_CLIENT_ID, ARM_TENANT_ID,
  # ARM_OIDC_AZURE_SERVICE_CONNECTION_ID) in a pipeline, and from `az login`
  # (use_cli, on by default) locally.
  org_service_url = var.azure_devops_org_url
}
