# DEV environment config — non-secret, environment-defining inputs only.
# Committed to git. For local runs:  terraform apply -var-file=terraform.dev.tfvars
#
# The pipeline reads this file via -var-file, so it is the single source of truth
# for the environment's config — for both CI and local runs.
#
# Anything that is a SECRET or an EXTERNAL DEPENDENCY is intentionally NOT here;
# it comes from a pipeline variable group, or for local runs is exported as a
# TF_VAR_* env var. The full list is at the bottom.

# --- Environment (naming / placement) ---
project_name = "lumini"
environment  = "dev"
location     = "westeurope"

# --- App Configuration pricing tier (dev runs on Free) ---
app_configuration_sku = "free"

###############################################################################
# Supplied via the pipeline variable groups — do NOT set here.
# (For a local run, export each as a TF_VAR_* env var.)
#
# External dependencies (identifiers of things outside this Terraform):
#   azure_subscription_id   <- ARM_SUBSCRIPTION_ID   (group: lumini-terraform-azure-dev)
#   azure_tenant_id         <- ARM_TENANT_ID         (group: lumini-terraform-azure-dev)
###############################################################################
