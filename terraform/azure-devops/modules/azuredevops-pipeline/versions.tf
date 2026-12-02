# This module uses azuredevops_* resources. The provider lives in the
# microsoft/ namespace, not the default hashicorp/, so it must be declared
# here too — otherwise Terraform assumes hashicorp/azuredevops for this module
# and init fails ("does not have a provider named .../hashicorp/azuredevops").
terraform {
  required_providers {
    azuredevops = {
      source  = "microsoft/azuredevops"
      version = "~> 1.11"
    }
  }
}
