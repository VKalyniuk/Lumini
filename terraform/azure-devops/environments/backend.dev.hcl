# Remote state backend (Azure Storage) for the DEV environment.
#   terraform init -reconfigure -backend-config=backend.dev.hcl
#
# Non-secret (state location only). The storage account + container must exist
# before init — see backend.hcl.example for bootstrap commands.

resource_group_name  = "rg-kmg-bootstrap-eu-w"
storage_account_name = "stkmginfratf"
container_name       = "tfstate"
key                  = "azure-devops/dev/terraform.tfstate"
