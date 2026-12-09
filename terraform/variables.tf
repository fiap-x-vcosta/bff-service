variable "project_id" {
  type        = string
  description = "GCP project ID da demo."
  default     = "fiap-x-vcosta"
}

variable "region" {
  type        = string
  description = "Região primária."
  default     = "us-central1"
}

variable "redis_name" {
  type        = string
  description = "Nome da instância Memorystore Redis do bff."
  default     = "bff-redis"
}

variable "redis_memory_size_gb" {
  type        = number
  description = "Tamanho da instância Memorystore (BASIC mínimo 1)."
  default     = 1
}

variable "armor_policy_name" {
  type        = string
  description = "Nome da Cloud Armor global security policy (GCPBackendPolicy + Gateway of GKE)."
  default     = "bff-armor"
}

variable "strict_rate_limit_count" {
  type        = number
  description = "Req/intervalo para auth, JWKS e POST /bff/videos."
  default     = 5
}

variable "default_rate_limit_count" {
  type        = number
  description = "Req/intervalo para demais rotas /bff."
  default     = 60
}

variable "rate_limit_interval_sec" {
  type        = number
  description = "Janela do rate limit Armor (segundos)."
  default     = 60
}
