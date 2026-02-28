# ============================================================
# Experiment 3 / PSM3 — Terraform: Local (Minikube) Environment
# Documents local Kubernetes infrastructure as code
# ============================================================

terraform {
  required_version = ">= 1.5.0"

  required_providers {
    kubernetes = {
      source  = "hashicorp/kubernetes"
      version = "~> 2.25"
    }
    null = {
      source  = "hashicorp/null"
      version = "~> 3.2"
    }
  }
}

# Local minikube provider configuration
provider "kubernetes" {
  config_path    = "~/.kube/config"
  config_context = "experiment3-phd"
}

# Variables
variable "namespace" {
  description = "Kubernetes namespace for the application"
  type        = string
  default     = "workersapp"
}

variable "app_replicas" {
  description = "Number of application replicas"
  type        = number
  default     = 2
}

variable "postgres_storage_size" {
  description = "PostgreSQL persistent volume size"
  type        = string
  default     = "5Gi"
}

variable "app_image" {
  description = "Application Docker image"
  type        = string
  default     = "workersapp:v3.0.0"
}

# Document the minikube cluster as a data source
resource "null_resource" "minikube_cluster" {
  triggers = {
    profile    = "experiment3-phd"
    driver     = "docker"
    cpus       = "4"
    memory     = "8192"
    disk_size  = "20g"
    k8s_version = "stable"
    addons     = "ingress,metrics-server"
  }

  provisioner "local-exec" {
    command = <<-EOT
      echo "Minikube cluster profile: experiment3-phd"
      echo "This resource documents the minikube cluster configuration"
      echo "Actual cluster is managed via minikube CLI"
    EOT
  }
}

# Apply Kustomize manifests
resource "null_resource" "k8s_deployment" {
  depends_on = [null_resource.minikube_cluster]

  triggers = {
    manifests_hash = filemd5("${path.module}/../../../k8s/kustomization.yaml")
  }

  provisioner "local-exec" {
    command     = "kubectl apply -k ../../../k8s/"
    working_dir = path.module
  }
}

# Outputs
output "environment" {
  value = "local-minikube"
}

output "namespace" {
  value = var.namespace
}

output "cluster_profile" {
  value = "experiment3-phd"
}

output "app_replicas" {
  value = var.app_replicas
}

output "notes" {
  value = <<-EOT
    Local environment uses minikube with Docker driver.
    K8s manifests are applied via Kustomize.
    Access the app via: minikube service workersapp --namespace workersapp --profile experiment3-phd
  EOT
}
