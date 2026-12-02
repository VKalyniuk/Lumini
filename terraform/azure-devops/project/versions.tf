terraform {
  required_version = ">= 1.11.2"

  required_providers {
    azuredevops = {
      source  = "microsoft/azuredevops"
      version = "~> 1.11"
    }
  }

  # Remote state in Azure Storage. Supplied at init time:
  #   terraform init -backend-config=backend.project.hcl
  # See backend.hcl.example for the expected keys.
  backend "azurerm" {}
}
