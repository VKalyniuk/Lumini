# Remote state backend (Azure Storage) for the STG environment.
#   terraform init -reconfigure -backend-config=backend.stg.hcl
#
# Non-secret (state location only). The storage account + container must exist
# before init — see backend.hcl.example for bootstrap commands. The state key is
# distinct per environment, so the states never collide.

resource_group_name  = "rg-kmg-bootstrap-eu-w"
storage_account_name = "stkmginfratf"
container_name       = "tfstate"
key                  = "azure-infra/stg/terraform.tfstate"
