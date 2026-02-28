# =============================================================================
# Experiment 3 (PSM3) - Screenshot Helper Script
# =============================================================================
# Run each command, pause for screenshot (Win+Shift+S), press Enter to continue.
# =============================================================================

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = "Continue"
$evidenceDir = "$PSScriptRoot\experiment3_evidence\screenshots"

if (-not (Test-Path $evidenceDir)) {
    New-Item -ItemType Directory -Path $evidenceDir -Force | Out-Null
}

# --- Find minikube ---
$minikubeExe = Get-Command minikube -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source
if (-not $minikubeExe) {
    $localMinikube = Join-Path $PSScriptRoot "minikube.exe"
    if (Test-Path $localMinikube) {
        $minikubeExe = $localMinikube
    } else {
        Write-Host "ERROR: minikube.exe not found in PATH or $PSScriptRoot" -ForegroundColor Red
        exit 1
    }
}
Write-Host "Minikube: $minikubeExe" -ForegroundColor DarkGray

function Show-Step {
    param(
        [string]$Number,
        [string]$Title,
        [string]$FileName
    )
    Write-Host ""
    Write-Host ("=" * 70) -ForegroundColor Cyan
    Write-Host "  STEP $Number - $Title" -ForegroundColor Yellow
    Write-Host "  Save as: $FileName" -ForegroundColor DarkGray
    Write-Host ("=" * 70) -ForegroundColor Cyan
    Write-Host ""
}

function Wait-ForScreenshot {
    param([string]$Number)
    Write-Host ""
    Write-Host "  >>> Take screenshot (Win+Shift+S), then press Enter <<<" -ForegroundColor Green
    Read-Host
}

# =============================================================================
# Pre-check: Docker Desktop
# =============================================================================
Write-Host ""
Write-Host ("=" * 70) -ForegroundColor Magenta
Write-Host "  EXPERIMENT 3 (PSM3) - SCREENSHOT SESSION" -ForegroundColor Magenta
Write-Host "  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor DarkGray
Write-Host ("=" * 70) -ForegroundColor Magenta
Write-Host ""

Write-Host "Checking Docker Desktop..." -ForegroundColor DarkGray
$dockerOk = docker info 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker Desktop is NOT running! Start it and wait until ready." -ForegroundColor Red
    Write-Host "Press Enter after Docker Desktop is ready." -ForegroundColor Yellow
    Read-Host
}

# =============================================================================
# Pre-check: Minikube cluster
# =============================================================================
Write-Host "Checking Minikube cluster status..." -ForegroundColor DarkGray

$clusterStatus = & $minikubeExe status -p experiment3-phd 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "Cluster is not running. Starting..." -ForegroundColor Red
    & $minikubeExe start -p experiment3-phd
    Write-Host "Loading Docker image into cluster..." -ForegroundColor DarkGray
    & $minikubeExe image load workersapp:v3.0.0 -p experiment3-phd
    Write-Host "Applying K8s manifests..." -ForegroundColor DarkGray
    kubectl apply -k "$PSScriptRoot\k8s\"
    Write-Host "Waiting for pods to be ready..." -ForegroundColor DarkGray
    kubectl wait --for=condition=ready pod -l app=workersapp -n workersapp --timeout=180s
    kubectl wait --for=condition=ready pod -l app=postgres -n workersapp --timeout=180s
}
Write-Host "Cluster is ready!" -ForegroundColor Green
Write-Host ""
Read-Host "Press Enter to start"

# =============================================================================
# 01 - Minikube Profile Status
# =============================================================================
Show-Step "01" "Minikube Profile Status" "01_minikube_status.png"
& $minikubeExe profile list
Write-Host ""
& $minikubeExe status -p experiment3-phd
Wait-ForScreenshot "01"

# =============================================================================
# 02 - Docker Image
# =============================================================================
Show-Step "02" "Docker Image Info" "02_docker_image.png"
docker images workersapp
Write-Host ""
Write-Host "--- Image History (top layers) ---" -ForegroundColor DarkGray
docker history workersapp:v3.0.0 | Select-Object -First 12
Wait-ForScreenshot "02"

# =============================================================================
# 03 - Kustomize Validation
# =============================================================================
Show-Step "03" "K8s Manifest Validation (Kustomize)" "03_kustomize_validation.png"
kubectl kustomize "$PSScriptRoot\k8s\" | Select-Object -First 50
Write-Host "... (truncated)" -ForegroundColor DarkGray
Wait-ForScreenshot "03"

# =============================================================================
# 04 - Namespace
# =============================================================================
Show-Step "04" "Kubernetes Namespace" "04_namespace.png"
kubectl get namespace workersapp -o wide --show-labels
Wait-ForScreenshot "04"

# =============================================================================
# 05 - Pod Readiness
# =============================================================================
Show-Step "05" "Pod Readiness & Status" "05_pod_readiness.png"
kubectl get pods -n workersapp -o wide --show-labels
Wait-ForScreenshot "05"

# =============================================================================
# 06 - Cluster Info
# =============================================================================
Show-Step "06" "Cluster Information" "06_cluster_info.png"
kubectl cluster-info
Write-Host ""
kubectl get nodes -o wide
Wait-ForScreenshot "06"

# =============================================================================
# 07 - Pods Detail
# =============================================================================
Show-Step "07" "Pods with IPs and Containers" "07_k8s_pods.png"
kubectl get pods -n workersapp -o wide
Write-Host ""
Write-Host "--- Container Images ---" -ForegroundColor DarkGray
kubectl get pods -n workersapp -o jsonpath='{range .items[*]}{.metadata.name}{"\t"}{.spec.containers[*].image}{"\n"}{end}'
Write-Host ""
Wait-ForScreenshot "07"

# =============================================================================
# 08 - Services
# =============================================================================
Show-Step "08" "Kubernetes Services" "08_k8s_services.png"
kubectl get svc -n workersapp -o wide
Wait-ForScreenshot "08"

# =============================================================================
# 09 - Persistent Volume Claims
# =============================================================================
Show-Step "09" "Persistent Volume Claims" "09_k8s_pvc.png"
kubectl get pvc -n workersapp
Write-Host ""
kubectl get pv
Wait-ForScreenshot "09"

# =============================================================================
# 10 - HPA (Horizontal Pod Autoscaler)
# =============================================================================
Show-Step "10" "Horizontal Pod Autoscaler" "10_k8s_hpa.png"
kubectl get hpa -n workersapp
Write-Host ""
Write-Host "--- HPA Details ---" -ForegroundColor DarkGray
kubectl describe hpa workersapp -n workersapp
Wait-ForScreenshot "10"

# =============================================================================
# 11 - Resource Usage
# =============================================================================
Show-Step "11" "Resource Usage (CPU / Memory)" "11_k8s_resources.png"
kubectl top nodes
Write-Host ""
kubectl top pods -n workersapp
Wait-ForScreenshot "11"

# =============================================================================
# 12 - Application Endpoint (Browser)
# =============================================================================
Show-Step "12" "Application Endpoint - Browser" "12_app_homepage.png"
$appUrl = $null

# minikube service --url with Docker driver creates a tunnel and blocks,
# so we run it as a background Job
Write-Host "Starting minikube service tunnel..." -ForegroundColor DarkGray
$tunnelJob = Start-Job -ScriptBlock {
    param($exe)
    & $exe service workersapp -n workersapp -p experiment3-phd --url 2>$null
} -ArgumentList $minikubeExe
Start-Sleep -Seconds 8
$jobOutput = Receive-Job $tunnelJob -ErrorAction SilentlyContinue
if ($jobOutput) {
    $appUrl = ($jobOutput | Where-Object { $_ -match '^http' } | Select-Object -First 1)
}

if (-not $appUrl) {
    # Fallback: get NodePort manually
    $nodePort = kubectl get svc workersapp -n workersapp -o jsonpath='{.spec.ports[0].nodePort}' 2>$null
    $nodeIp = & $minikubeExe ip -p experiment3-phd 2>$null
    if ($nodePort -and $nodeIp) {
        $appUrl = "http://${nodeIp}:${nodePort}"
    }
}

if ($appUrl) {
    Write-Host "Application URL: $appUrl" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Opening browser..." -ForegroundColor DarkGray
    Start-Process $appUrl
} else {
    Write-Host "Could not determine URL automatically." -ForegroundColor Red
    Write-Host "Open manually: & '$minikubeExe' service workersapp -n workersapp -p experiment3-phd" -ForegroundColor DarkGray
}
Write-Host "Take screenshot of the APPLICATION HOME PAGE in browser." -ForegroundColor Yellow
Wait-ForScreenshot "12"

# =============================================================================
# 13 - Database Connectivity (Tasks page)
# =============================================================================
Show-Step "13" "Database Connectivity - Tasks Page" "13_db_tasks_page.png"
if ($appUrl) {
    Write-Host "Opening Tasks page..." -ForegroundColor DarkGray
    Start-Process "$appUrl/Tasks"
    Write-Host "URL: $appUrl/Tasks" -ForegroundColor Yellow
} else {
    Write-Host "URL not available. Open /Tasks manually." -ForegroundColor Red
}
Write-Host "Take screenshot of Tasks page (data from PostgreSQL)." -ForegroundColor Yellow
Wait-ForScreenshot "13"

# =============================================================================
# 14 - Ingress Controller
# =============================================================================
Show-Step "14" "Ingress Controller" "14_ingress.png"
kubectl get ingress -n workersapp
Write-Host ""
Write-Host "--- Ingress Controller Pods ---" -ForegroundColor DarkGray
kubectl get pods -n ingress-nginx
Wait-ForScreenshot "14"

# =============================================================================
# 15 - Deployment Details & Rolling Update
# =============================================================================
Show-Step "15" "Deployment Details & Events" "15_deployment_details.png"
kubectl describe deployment workersapp -n workersapp
Write-Host ""
Write-Host "--- Rollout Status ---" -ForegroundColor DarkGray
kubectl rollout status deployment/workersapp -n workersapp
Wait-ForScreenshot "15"

# =============================================================================
# 16 - Health Checks
# =============================================================================
Show-Step "16" "Health Check Endpoints" "16_health_checks.png"
if ($appUrl) {
    Write-Host "Liveness probe:" -ForegroundColor Yellow
    try { Invoke-RestMethod -Uri "$appUrl/health/live" -TimeoutSec 10 } catch { Write-Host $_.Exception.Message -ForegroundColor Red }
    Write-Host ""
    Write-Host "Readiness probe:" -ForegroundColor Yellow
    try { Invoke-RestMethod -Uri "$appUrl/health/ready" -TimeoutSec 10 } catch { Write-Host $_.Exception.Message -ForegroundColor Red }
} else {
    Write-Host "URL not available. Run health checks manually." -ForegroundColor Red
}
Write-Host ""
Wait-ForScreenshot "16"

# =============================================================================
# 17 - k6 Load Test (shows previous results)
# =============================================================================
Show-Step "17" "k6 Load Test Results" "17_k6_load_test.png"
Write-Host "Previous test results:" -ForegroundColor Yellow
Write-Host ""
$k6OutputFile = "$PSScriptRoot\experiment3_evidence\screenshots\16_k6_load_test_output.txt"
if (Test-Path $k6OutputFile) {
    Get-Content $k6OutputFile | Select-Object -Last 40
} else {
    Write-Host "k6 output file not found." -ForegroundColor Red
}
Write-Host ""
Write-Host "To re-run the test (~5 min):" -ForegroundColor DarkGray
Write-Host "  .\k6-bin\k6-v0.54.0-windows-amd64\k6.exe run k6/load-test.js" -ForegroundColor DarkGray
Wait-ForScreenshot "17"

# =============================================================================
# 18 - Terraform Configuration
# =============================================================================
Show-Step "18" "Terraform - Multi-Cloud Configurations" "18_terraform_multicloud.png"
Write-Host "=== AWS EKS ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\terraform\environments\aws\main.tf" | Select-Object -First 30
Write-Host "..." -ForegroundColor DarkGray
Write-Host ""
Write-Host "=== Azure AKS ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\terraform\environments\azure\main.tf" | Select-Object -First 30
Write-Host "..." -ForegroundColor DarkGray
Wait-ForScreenshot "18"

# =============================================================================
# 19 - CI/CD Pipelines
# =============================================================================
Show-Step "19" "CI/CD Pipeline Configurations" "19_cicd_pipelines.png"
Write-Host "=== CI Pipeline ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\.github\workflows\ci.yml" | Select-Object -First 35
Write-Host "..." -ForegroundColor DarkGray
Write-Host ""
Write-Host "=== CD Pipeline (AWS) ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\.github\workflows\cd-aws.yml" | Select-Object -First 25
Write-Host "..." -ForegroundColor DarkGray
Wait-ForScreenshot "19"

# =============================================================================
# 20 - Vendor Lock-in Index
# =============================================================================
Show-Step "20" "Vendor Lock-in Index (VLI) Metrics" "20_vli_metrics.png"
Write-Host "=== Dissertation Metrics ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\experiment3_evidence\metrics\dissertation_metrics.json"
Write-Host ""
Write-Host "=== Vendor Lock-in Index ===" -ForegroundColor Yellow
Get-Content "$PSScriptRoot\experiment3_evidence\metrics\vendor_lockin_index.json"
Wait-ForScreenshot "20"

# =============================================================================
# Cleanup: stop background tunnel job
# =============================================================================
if ($tunnelJob) {
    Stop-Job $tunnelJob -ErrorAction SilentlyContinue
    Remove-Job $tunnelJob -ErrorAction SilentlyContinue
}

# =============================================================================
# DONE
# =============================================================================
Write-Host ""
Write-Host ("=" * 70) -ForegroundColor Magenta
Write-Host "  ALL STEPS COMPLETED!" -ForegroundColor Green
Write-Host "  Save screenshots to: $evidenceDir" -ForegroundColor DarkGray
Write-Host ("=" * 70) -ForegroundColor Magenta
Write-Host ""
