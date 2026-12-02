output "azure_devops_pipeline_id" {
  description = "Id of the Azure DevOps infrastructure (Terraform) pipeline."
  value       = module.azure_devops_pipeline.pipeline_id
}

output "azure_infra_pipeline_id" {
  description = "Id of the application infrastructure (Terraform) pipeline."
  value       = module.azure_infra_pipeline.pipeline_id
}

output "terraform_ci_pipeline_id" {
  description = "Id of the Terraform PR-validation pipeline."
  value       = module.terraform_ci_pipeline.pipeline_id
}

output "terraform_build_validation_policy_id" {
  description = "Id of the main-branch build-validation policy scoped to the Terraform paths."
  value       = azuredevops_branch_policy_build_validation.terraform_ci.id
}

output "repo_lint_pipeline_id" {
  description = "Id of the RepoLint PR-validation pipeline."
  value       = module.repo_lint_pipeline.pipeline_id
}

output "repo_lint_build_validation_policy_id" {
  description = "Id of the main-branch build-validation policy that runs RepoLint on every PR."
  value       = azuredevops_branch_policy_build_validation.repo_lint.id
}

output "service_cd_pipeline_ids" {
  description = "Map of service key -> CD (build + deploy) pipeline id."
  value       = { for k, m in module.service_cd : k => m.pipeline_id }
}

output "service_ci_pipeline_ids" {
  description = "Map of service key -> CI (build + test) pipeline id."
  value       = { for k, m in module.service_ci : k => m.pipeline_id }
}

output "build_validation_policy_ids" {
  description = "Map of service key -> main-branch build-validation policy id."
  value       = { for k, p in azuredevops_branch_policy_build_validation.ci : k => p.id }
}

output "environment_ids" {
  description = "Map of deployment environment name -> ADO environment id."
  value       = { for name, e in azuredevops_environment.this : name => e.id }
}

output "deployer_federation_issuer" {
  description = "Issuer of lumini-terraform-deployer, for the deployer app registration's federated credential."
  value       = azuredevops_serviceendpoint_azurerm.deployer.workload_identity_federation_issuer
}

output "deployer_federation_subject" {
  description = "Subject of lumini-terraform-deployer, for the deployer app registration's federated credential."
  value       = azuredevops_serviceendpoint_azurerm.deployer.workload_identity_federation_subject
}
