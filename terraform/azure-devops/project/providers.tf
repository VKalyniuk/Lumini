provider "azuredevops" {
  # No auth argument here: the provider takes it from the environment. In a
  # pipeline that is the deployer connection's OIDC token (ARM_USE_OIDC,
  # ARM_CLIENT_ID, ARM_TENANT_ID, ARM_OIDC_AZURE_SERVICE_CONNECTION_ID, set by
  # pipelines/steps/terraform-plan-apply.yml); locally it is `az login`
  # (use_cli, on by default).
  org_service_url = var.azure_devops_org_url
}
