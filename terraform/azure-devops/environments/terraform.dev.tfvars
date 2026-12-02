# DEV environment config — non-secret, environment-defining inputs only.
# Committed to git. For local runs:  terraform apply -var-file=terraform.dev.tfvars
#
# The pipeline reads this file via -var-file, so it is the single source of truth
# for the environment's config — for both CI and local runs.
#
# Anything that is a SECRET or an EXTERNAL DEPENDENCY is intentionally NOT here;
# it comes from the pipeline variable group (ARM_* / AZDO_* / TF_VAR_*), or for
# local runs is exported as TF_VAR_* env vars. The full list is at the bottom.

# --- Environment (naming / placement) ---
project_name = "lumini"
environment  = "dev"
location     = "westeurope"

# --- Azure DevOps (stable, non-secret org/project this env targets) ---
azure_devops_org_url      = "https://dev.azure.com/KMGroup"
azure_devops_project_name = "Lumini"

# --- Names of the Azure DevOps resources this config creates (env-scoped) ---
variable_group_name     = "docker-registry-dev"
service_connection_name = "lumini-keyvault-dev"

# Application secrets group (spec 017): Key Vault-linked, Bootstrap DEV only.
app_secrets_variable_group_name     = "secrets-dev"
app_secrets_service_connection_name = "lumini-keyvault-secrets-dev"
bootstrap_pipeline_name             = "Bootstrap DEV"

###############################################################################
# Supplied via the pipeline variable group — do NOT set here.
# (For a local run, export each as a TF_VAR_* env var.)
#
# External dependencies (identifiers of things outside this Terraform):
#   azure_subscription_id            <- ARM_SUBSCRIPTION_ID
#   azure_tenant_id                  <- ARM_TENANT_ID
#   docker_registry_server           <- TF_VAR_docker_registry_server
#
# Secrets:
#   docker_registry_username            <- TF_VAR_docker_registry_username
#   docker_registry_password            <- TF_VAR_docker_registry_password
#   platform_administrator_password     <- TF_VAR_platform_administrator_password
#   places_api_key                      <- TF_VAR_places_api_key
###############################################################################
