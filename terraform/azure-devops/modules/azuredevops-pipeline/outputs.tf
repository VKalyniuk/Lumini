output "pipeline_id" {
  description = "Id of the created build definition (pipeline)."
  value       = azuredevops_build_definition.this.id
}

# Same value as pipeline_id, exposed under the name the branch-policy build
# validation resource expects (settings.build_definition_id) for readability.
output "build_definition_id" {
  description = "Build definition id, for branch-policy build validation references."
  value       = azuredevops_build_definition.this.id
}

output "pipeline_name" {
  description = "Name of the created build definition (pipeline)."
  value       = azuredevops_build_definition.this.name
}
