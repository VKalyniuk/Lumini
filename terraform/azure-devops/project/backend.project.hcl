# Remote state backend (Azure Storage) for the project-scoped pipelines.
#   terraform init -reconfigure -backend-config=backend.project.hcl
#
# Non-secret (state location only). The storage account + container must exist
# before init — reuse the same account/container as the environments root, with
# a distinct state key so the project state stays isolated from the env states.

resource_group_name  = "rg-kmg-bootstrap-eu-w"
storage_account_name = "stkmginfratf"
container_name       = "tfstate"
key                  = "azure-devops/project/terraform.tfstate"
