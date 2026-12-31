locals {
  redis_connection = "${google_redis_instance.cache.host}:${google_redis_instance.cache.port}"

  app_config = jsonencode({
    Downstream__Autenticacao__BaseUrl         = "http://autenticacao-service.fiap-x.svc.cluster.local"
    Downstream__Upload__BaseUrl               = "http://upload-service.fiap-x.svc.cluster.local"
    Downstream__Processamento__BaseUrl        = "http://processamento-api.fiap-x.svc.cluster.local"
    Downstream__Assinatura__BaseUrl           = "http://assinatura-service.fiap-x.svc.cluster.local"
    Downstream__Autenticacao__TimeoutSeconds  = "5"
    Downstream__Upload__TimeoutSeconds        = "30"
    Downstream__Processamento__TimeoutSeconds = "3"
    Downstream__Assinatura__TimeoutSeconds    = "5"
    Redis__ConnectionString                   = local.redis_connection
    Redis__UseInMemory                        = "false"
    ProgressCache__TtlSeconds                 = "3"
  })
}

resource "google_secret_manager_secret" "app_config" {
  secret_id = "bff-service-app-config"
  project   = var.project_id

  labels = {
    service = "bff-service"
  }

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "app_config" {
  secret      = google_secret_manager_secret.app_config.id
  secret_data = local.app_config
}
