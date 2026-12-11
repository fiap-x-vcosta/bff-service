resource "google_compute_security_policy" "bff" {
  name        = var.armor_policy_name
  project     = var.project_id
  description = "Rate limit estrito de auth/upload no path público /bff (Gateway of GKE global)."

  rule {
    action      = "throttle"
    priority    = 1000
    description = "Auth, JWKS e POST upload — limite estrito por IP"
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

  rule {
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
