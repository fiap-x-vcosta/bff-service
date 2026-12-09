data "terraform_remote_state" "bootstrap" {
  backend = "gcs"

  config = {
    bucket = "fiap-x-vcosta-tfstate"
    prefix = "infra-bootstrap"
  }
}

locals {
  runtime_sa_email = data.terraform_remote_state.bootstrap.outputs.runtime_service_account_emails["bff-service"]
  network_id       = data.terraform_remote_state.bootstrap.outputs.network_id
}
