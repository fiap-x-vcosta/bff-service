resource "google_compute_region_security_policy" "bff" {
  name        = var.armor_policy_name
  project     = var.project_id
  region      = var.region
  type        = "CLOUD_ARMOR"
  description = "Rate limit do path público /bff (Gateway of GKE)."

  rules {
    action      = "throttle"
    priority    = 1000
    description = "Auth, JWKS e POST upload — 5 req / 60 s por IP"
    match {
      expr {
        expression = "request.path.matches('^/bff/auth/') || request.path == '/bff/.well-known/jwks.json' || (request.path == '/bff/videos' && request.method == 'POST')"
      }
    }
    rate_limit_options {
      conform_action = "allow"
      exceed_action  = "deny(429)"
      enforce_on_key = "IP"
      rate_limit_threshold {
        count        = var.strict_rate_limit_count
        interval_sec = var.rate_limit_interval_sec
      }
    }
  }

  rules {
    action      = "throttle"
    priority    = 2000
    description = "Demais rotas /bff — 60 req / 60 s por IP"
    match {
      expr {
        expression = "request.path.startsWith('/bff')"
      }
    }
    rate_limit_options {
      conform_action = "allow"
      exceed_action  = "deny(429)"
      enforce_on_key = "IP"
      rate_limit_threshold {
        count        = var.default_rate_limit_count
        interval_sec = var.rate_limit_interval_sec
      }
    }
  }

  rules {
    action      = "allow"
    priority    = 2147483647
    description = "default"
    match {
      versioned_expr = "SRC_IPS_V1"
      config {
        src_ip_ranges = ["*"]
      }
    }
  }
}
