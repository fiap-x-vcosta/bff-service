terraform {
  backend "gcs" {
    bucket = "fiap-x-vcosta-tfstate"
    prefix = "bff-service"
  }
}
