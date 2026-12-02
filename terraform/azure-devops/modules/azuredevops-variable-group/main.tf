data "azuredevops_project" "this" {
  name = var.project_name
}

# Azure RM service connection the variable group uses to read Key Vault secrets.
# Workload identity federation: Azure DevOps signs a token for the connection,
# and the managed identity trusts it through the federated credential below.
resource "azuredevops_serviceendpoint_azurerm" "keyvault" {
  project_id                             = data.azuredevops_project.this.id
  service_endpoint_name                  = var.service_connection_name
  description                            = var.service_connection_description
  service_endpoint_authentication_scheme = "WorkloadIdentityFederation"

  credentials {
    serviceprincipalid = var.identity_client_id
  }

  azurerm_spn_tenantid      = var.tenant_id
  azurerm_subscription_id   = var.azure_subscription_id
  azurerm_subscription_name = var.azure_subscription_name
}

# The identity trusts tokens Azure DevOps issues for this connection only.
resource "azurerm_federated_identity_credential" "keyvault" {
  name                      = var.service_connection_name
  user_assigned_identity_id = var.identity_id
  issuer                    = azuredevops_serviceendpoint_azurerm.keyvault.workload_identity_federation_issuer
  subject                   = azuredevops_serviceendpoint_azurerm.keyvault.workload_identity_federation_subject
  audience                  = ["api://AzureADTokenExchange"]
}

# Variable group linked to the Key Vault. With a key_vault block the variable
# names map 1:1 to secret names; values are resolved from the vault at queue time.
resource "azuredevops_variable_group" "this" {
  project_id   = data.azuredevops_project.this.id
  name         = var.variable_group_name
  description  = var.variable_group_description
  allow_access = var.allow_access

  key_vault {
    name                = var.key_vault_name
    service_endpoint_id = azuredevops_serviceendpoint_azurerm.keyvault.id
  }

  dynamic "variable" {
    for_each = toset(var.secret_names)
    content {
      name = variable.value
    }
  }

  # The group validates its secrets through the connection at apply, so the
  # identity must trust the connection first.
  depends_on = [azurerm_federated_identity_credential.keyvault]
}

# Authorize the service connection. A null authorized_pipeline_id grants every
# pipeline in the project (the "Grant access permission to all pipelines"
# toggle); a pipeline id scopes the grant to that pipeline.
resource "azuredevops_pipeline_authorization" "keyvault_endpoint" {
  project_id  = data.azuredevops_project.this.id
  resource_id = azuredevops_serviceendpoint_azurerm.keyvault.id
  type        = "endpoint"
  pipeline_id = var.authorized_pipeline_id
}
