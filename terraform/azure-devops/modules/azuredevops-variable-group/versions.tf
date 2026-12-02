# This module uses azuredevops_* resources. The provider lives in the
# microsoft/ namespace, not the default hashicorp/, so it must be declared
# here too — otherwise Terraform assumes hashicorp/azuredevops for this module
# and init fails ("does not have a provider named .../hashicorp/azuredevops").
# azurerm holds the federated credential that trusts the service connection.
terraform {
  required_providers {
    azuredevops = {
      source  = "microsoft/azuredevops"
      version = "~> 1.11"
    }
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
  }
}
