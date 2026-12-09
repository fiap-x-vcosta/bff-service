resource "google_redis_instance" "cache" {
  name               = var.redis_name
  project            = var.project_id
  region             = var.region
  tier               = "BASIC"
  memory_size_gb     = var.redis_memory_size_gb
  redis_version      = "REDIS_7_0"
  display_name       = "FIAP X bff cache-aside"
  authorized_network = local.network_id
  connect_mode       = "PRIVATE_SERVICE_ACCESS"

  labels = {
    service = "bff-service"
  }
}
