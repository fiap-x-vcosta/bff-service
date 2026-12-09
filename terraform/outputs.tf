output "redis_host" {
  description = "Host Memorystore do bff."
  value       = google_redis_instance.cache.host
}

output "redis_port" {
  description = "Porta Memorystore do bff."
  value       = google_redis_instance.cache.port
}

output "redis_connection_string" {
  description = "Connection string host:port para StackExchange.Redis."
  value       = local.redis_connection
}

output "armor_policy_name" {
  description = "Nome da security policy regional (GCPBackendPolicy.spec.default.securityPolicy)."
  value       = google_compute_region_security_policy.bff.name
}

output "app_config_secret_id" {
  description = "Secret Manager id do JSON de app config do bff."
  value       = google_secret_manager_secret.app_config.secret_id
}

output "runtime_service_account_email" {
  description = "GSA de runtime do bff (WI no infra-k8s)."
  value       = local.runtime_sa_email
}
