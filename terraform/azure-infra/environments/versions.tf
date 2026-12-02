terraform {
  required_version = ">= 1.11.2"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
  }

  # Remote state in Azure Storage.
  # The backend block cannot use variables, so values are supplied at init time:
  #   terraform init -backend-config=backend.dev.hcl
  # See backend.hcl.example for the expected keys.
  backend "azurerm" {}
}
