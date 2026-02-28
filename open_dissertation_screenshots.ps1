# =============================================================================
# Dissertation Screenshot Helper — Open All Required Windows
# =============================================================================
# This script opens all windows/pages needed for dissertation screenshots
# and displays a reference table mapping each screenshot to its figure number.
#
# Usage:  .\open_dissertation_screenshots.ps1
#         .\open_dissertation_screenshots.ps1 -GithubRepo "https://github.com/user/repo"
# =============================================================================

param(
    [string]$GithubRepo = ""
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = "Continue"
$ProjectRoot = $PSScriptRoot

# ── Detect text editor ─────────────────────────────────────────────────────

$script:Editor = $null
$script:EditorName = "notepad"

# Try VS Code from PATH
$codeCmd = Get-Command code -ErrorAction SilentlyContinue
if ($codeCmd) {
    $script:Editor = $codeCmd.Source
    $script:EditorName = "VS Code"
}

# Try common VS Code install locations
if (-not $script:Editor) {
    $vscodePaths = @(
        "$env:LOCALAPPDATA\Programs\Microsoft VS Code\Code.exe",
        "$env:ProgramFiles\Microsoft VS Code\Code.exe",
        "${env:ProgramFiles(x86)}\Microsoft VS Code\Code.exe"
    )
    foreach ($p in $vscodePaths) {
        if (Test-Path $p) {
            $script:Editor = $p
            $script:EditorName = "VS Code"
            break
        }
    }
}

# Try Notepad++
if (-not $script:Editor) {
    $nppPaths = @(
        "$env:ProgramFiles\Notepad++\notepad++.exe",
        "${env:ProgramFiles(x86)}\Notepad++\notepad++.exe"
    )
    foreach ($p in $nppPaths) {
        if (Test-Path $p) {
            $script:Editor = $p
            $script:EditorName = "Notepad++"
            break
        }
    }
}

# Fallback: notepad.exe (always available)
if (-not $script:Editor) {
    $script:Editor = "notepad.exe"
    $script:EditorName = "Notepad"
}

# ── Helpers ──────────────────────────────────────────────────────────────────

function Write-Header {
    param([string]$Text)
    Write-Host ""
    Write-Host ("=" * 78) -ForegroundColor Cyan
    Write-Host "  $Text" -ForegroundColor Yellow
    Write-Host ("=" * 78) -ForegroundColor Cyan
}

function Write-Item {
    param(
        [string]$Figure,
        [string]$Section,
        [string]$Description,
        [string]$WindowType
    )
    $fig = $Figure.PadRight(16)
    $sec = $Section.PadRight(12)
    Write-Host "  $fig" -ForegroundColor Green -NoNewline
    Write-Host "$sec" -ForegroundColor DarkGray -NoNewline
    Write-Host "$Description" -ForegroundColor White -NoNewline
    Write-Host "  [$WindowType]" -ForegroundColor DarkYellow
}

function Open-InEditor {
    param([string[]]$Files)
    foreach ($f in $Files) {
        $fullPath = Join-Path $ProjectRoot $f
        if (Test-Path $fullPath) {
            Start-Process $script:Editor -ArgumentList "`"$fullPath`""
            Start-Sleep -Milliseconds 300
        }
    }
}

# ── Minikube detection ───────────────────────────────────────────────────────

$minikubeExe = Get-Command minikube -ErrorAction SilentlyContinue |
               Select-Object -ExpandProperty Source
if (-not $minikubeExe) {
    $localMinikube = Join-Path $ProjectRoot "minikube.exe"
    if (Test-Path $localMinikube) { $minikubeExe = $localMinikube }
}

# =============================================================================
#  START
# =============================================================================

Clear-Host
Write-Host ""
Write-Host ("=" * 78) -ForegroundColor Magenta
Write-Host "  DISSERTATION SCREENSHOT HELPER" -ForegroundColor Magenta
Write-Host "  Stadnychenko — Experiment 3 (PSM3) Cloud-Agnostic Architecture" -ForegroundColor DarkGray
Write-Host "  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor DarkGray
Write-Host ("=" * 78) -ForegroundColor Magenta
Write-Host ""

# =============================================================================
#  REFERENCE TABLE — All dissertation figures requiring screenshots
# =============================================================================

Write-Header "REFERENCE TABLE: Screenshots Required for Dissertation"
Write-Host ""
Write-Host "  FIGURE          SECTION      DESCRIPTION                                  TYPE" -ForegroundColor DarkCyan
Write-Host "  $("-" * 74)" -ForegroundColor DarkGray

Write-Host ""
Write-Host "  --- Section 3.2.1.4: Tool 1 (Traditional Development, PSM1) ---" -ForegroundColor Magenta
Write-Item "Figure 3.1"  "s.3.2.1.4"  "Real-time messaging module (Chat)"            "Browser/App"
Write-Item "Figure 3.2"  "s.3.2.1.4"  "Task management module"                       "Browser/App"
Write-Item "Figure 3.3"  "s.3.2.1.4"  "Task detail: subtasks & comments"             "Browser/App"
Write-Item "Figure 3.4"  "s.3.2.1.4"  "Goals module with review mechanism"           "Browser/App"
Write-Item "Figure 3.5"  "s.3.2.1.4"  "File exchange module with versioning"         "Browser/App"

Write-Host ""
Write-Host "  --- Section 3.2.2.4: Tool 2 (Low-Code / Power Platform, PSM2) ---" -ForegroundColor Magenta
Write-Item "Figure 3.6"  "s.3.2.2.4"  "Chat list (Power Platform)"                  "Browser/PP"
Write-Item "Figure 3.7"  "s.3.2.2.4"  "Task management with color status"           "Browser/PP"
Write-Item "Figure 3.8"  "s.3.2.2.4"  "Task detail: subtasks & comments"            "Browser/PP"
Write-Item "Figure 3.9"  "s.3.2.2.4"  "File exchange with access control"           "Browser/PP"
Write-Item "Figure 3.10" "s.3.2.2.4"  "Goals with review & progress bars"           "Browser/PP"

Write-Host ""
Write-Host "  --- Section 3.2.3.4: Tool 3 (Cloud-Agnostic, PSM3) ---" -ForegroundColor Magenta
Write-Item "Figure 3.11" "s.3.2.3.4"  "Local deployment via Docker Compose"         "Terminal"
Write-Item "Figure 3.12" "s.3.2.3.4"  "CI Pipeline result (GitHub Actions)"         "Browser/GH"
Write-Item "Figure 3.13" "s.3.2.3.4"  "CD Pipeline result — Azure AKS"             "Browser/GH"
Write-Item "Figure 3.14" "s.3.2.3.4"  "K8s pods & HPA autoscaling status"           "Terminal"
Write-Item "Figure 3.15" "s.3.2.3.4"  "WorkersApp UI in Kubernetes cluster"         "Browser/App"
Write-Item "Figure 3.16" "s.3.2.3.4"  "k6 load test results"                        "Terminal"

Write-Host ""
Write-Host "  --- Section 4.2.1: Charts & Diagrams ---" -ForegroundColor Magenta
Write-Item "Figure 4.1"  "s.4.2.1"    "Grouped bar chart (normalized metrics)"      "Python/PNG"
Write-Item "Figure 4.2"  "s.4.2.1"    "Radar chart (efficiency profiles)"           "Python/PNG"
Write-Item "Figure 4.3"  "s.4.2.1"    "Box plot (response time, 50 VU)"             "Python/PNG"

Write-Host ""
Write-Host "  NOTE: Figures marked 3.X in the dissertation need final numbering." -ForegroundColor DarkYellow
Write-Host "  NOTE: Figures 3.6-3.10 require Power Platform (not opened by this script)." -ForegroundColor DarkYellow
Write-Host "  NOTE: Figures 4.1-4.3 are generated via Python matplotlib code." -ForegroundColor DarkYellow
Write-Host ""
Read-Host "Press Enter to start opening windows"

# =============================================================================
#  PHASE 1: Check prerequisites
# =============================================================================

Write-Header "PHASE 1: Checking Prerequisites"

# Docker
Write-Host "  Checking Docker Desktop..." -ForegroundColor DarkGray
$dockerOk = docker info 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "  [!] Docker Desktop is NOT running. Please start it first." -ForegroundColor Red
    Write-Host "      Press Enter after Docker Desktop is ready." -ForegroundColor Yellow
    Read-Host
} else {
    Write-Host "  [OK] Docker Desktop is running" -ForegroundColor Green
}

# Minikube
if ($minikubeExe) {
    Write-Host "  Checking Minikube cluster..." -ForegroundColor DarkGray
    $clusterStatus = & $minikubeExe status -p experiment3-phd 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Host "  [!] Minikube cluster is not running." -ForegroundColor Red
        Write-Host "      Starting cluster (this may take 1-2 minutes)..." -ForegroundColor Yellow
        & $minikubeExe start -p experiment3-phd
        & $minikubeExe image load workersapp:v3.0.0 -p experiment3-phd
        kubectl apply -k "$ProjectRoot\k8s\"
        Write-Host "  Waiting for pods to be ready..." -ForegroundColor DarkGray
        kubectl wait --for=condition=ready pod -l app=workersapp -n workersapp --timeout=180s 2>$null
        kubectl wait --for=condition=ready pod -l app=postgres -n workersapp --timeout=180s 2>$null
    } else {
        Write-Host "  [OK] Minikube cluster is running" -ForegroundColor Green
    }
} else {
    Write-Host "  [!] Minikube not found — K8s screenshots will need manual setup" -ForegroundColor Red
}

# =============================================================================
#  PHASE 2: Get application URL via minikube tunnel
# =============================================================================

Write-Header "PHASE 2: Obtaining Application URL"

$appUrl = $null

if ($minikubeExe) {
    Write-Host "  Starting minikube service tunnel..." -ForegroundColor DarkGray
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
        $nodePort = kubectl get svc workersapp -n workersapp -o jsonpath='{.spec.ports[0].nodePort}' 2>$null
        $nodeIp = & $minikubeExe ip -p experiment3-phd 2>$null
        if ($nodePort -and $nodeIp) {
            $appUrl = "http://${nodeIp}:${nodePort}"
        }
    }
}

if ($appUrl) {
    Write-Host "  [OK] Application URL: $appUrl" -ForegroundColor Green
} else {
    Write-Host "  [!] Could not determine app URL automatically." -ForegroundColor Red
    Write-Host "      You can set it manually later." -ForegroundColor DarkGray
}

# =============================================================================
#  PHASE 3: Open all windows for Experiment 3 screenshots
# =============================================================================

Write-Header "PHASE 3: Opening Windows for Section 3.2.3.4 (PSM3 Screenshots)"

$openedWindows = @()

# ── Figure 3.11: Docker Compose local deployment ────────────────────────────

Write-Host ""
Write-Host "  [1/6] Figure 3.11 — Docker Compose Local Deployment" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Terminal showing docker compose output" -ForegroundColor DarkGray

# Open a new terminal with docker compose up
$composeFile = Join-Path $ProjectRoot "docker-compose.yml"
if (Test-Path $composeFile) {
    Start-Process powershell -ArgumentList "-NoExit", "-Command",
        "Set-Location '$ProjectRoot'; Write-Host '=== Figure 3.11: Docker Compose Deployment ===' -ForegroundColor Yellow; Write-Host 'Section 3.2.3.4 | Take screenshot of this terminal' -ForegroundColor Cyan; Write-Host ''; docker compose up -d; docker compose ps; Write-Host ''; Write-Host 'Docker Compose containers are running.' -ForegroundColor Green; Write-Host 'Take screenshot now (Win+Shift+S)' -ForegroundColor Yellow"
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.11"
        Section = "s.3.2.3.4"
        Window = "PowerShell: docker compose ps"
        Description = "Local deployment via Docker Compose"
    }
    Write-Host "        -> Opened terminal with docker compose output" -ForegroundColor Green
} else {
    Write-Host "        [!] docker-compose.yml not found" -ForegroundColor Red
}

Start-Sleep -Seconds 2

# ── Figure 3.12: CI Pipeline (GitHub Actions) ───────────────────────────────

Write-Host ""
Write-Host "  [2/6] Figure 3.12 — CI Pipeline Result (GitHub Actions)" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Browser: GitHub Actions CI run page" -ForegroundColor DarkGray

if ($GithubRepo) {
    $ciUrl = "$GithubRepo/actions/workflows/ci.yml"
    Start-Process $ciUrl
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.12"
        Section = "s.3.2.3.4"
        Window = "Browser: $ciUrl"
        Description = "CI Pipeline result in GitHub Actions"
    }
    Write-Host "        -> Opened browser: $ciUrl" -ForegroundColor Green
} else {
    Write-Host "        [!] GitHub repo URL not provided." -ForegroundColor Red
    Write-Host "        Run with: -GithubRepo 'https://github.com/user/repo'" -ForegroundColor DarkGray
    Write-Host "        Or open manually: <your-repo>/actions/workflows/ci.yml" -ForegroundColor DarkGray
    Open-InEditor @(".github\workflows\ci.yml")
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.12"
        Section = "s.3.2.3.4"
        Window = "$script:EditorName`: .github/workflows/ci.yml (open GitHub Actions page manually)"
        Description = "CI Pipeline result in GitHub Actions"
    }
}

Start-Sleep -Seconds 1

# ── Figure 3.13: CD Pipeline Azure AKS ──────────────────────────────────────

Write-Host ""
Write-Host "  [3/6] Figure 3.13 — CD Pipeline Result (Azure AKS)" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Browser: GitHub Actions CD Azure run page" -ForegroundColor DarkGray

if ($GithubRepo) {
    $cdUrl = "$GithubRepo/actions/workflows/cd-azure.yml"
    Start-Process $cdUrl
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.13"
        Section = "s.3.2.3.4"
        Window = "Browser: $cdUrl"
        Description = "CD Pipeline result — Azure AKS"
    }
    Write-Host "        -> Opened browser: $cdUrl" -ForegroundColor Green
} else {
    Write-Host "        [!] GitHub repo URL not provided." -ForegroundColor Red
    Write-Host "        Or open manually: <your-repo>/actions/workflows/cd-azure.yml" -ForegroundColor DarkGray
    Open-InEditor @(".github\workflows\cd-azure.yml")
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.13"
        Section = "s.3.2.3.4"
        Window = "$script:EditorName`: .github/workflows/cd-azure.yml (open GitHub Actions page manually)"
        Description = "CD Pipeline result --- Azure AKS"
    }
}

Start-Sleep -Seconds 1

# ── Figure 3.14: K8s Pods & HPA ─────────────────────────────────────────────

Write-Host ""
Write-Host "  [4/6] Figure 3.14 — K8s Pods & HPA Autoscaling" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Terminal: kubectl get pods + hpa" -ForegroundColor DarkGray

Start-Process powershell -ArgumentList "-NoExit", "-Command",
    "Write-Host '=== Figure 3.14: Kubernetes Pods & Autoscaling ===' -ForegroundColor Yellow; Write-Host 'Section 3.2.3.4 | Take screenshot of this terminal' -ForegroundColor Cyan; Write-Host ''; Write-Host '--- Pods ---' -ForegroundColor Green; kubectl get pods -n workersapp -o wide; Write-Host ''; Write-Host '--- HPA (Horizontal Pod Autoscaler) ---' -ForegroundColor Green; kubectl get hpa -n workersapp; Write-Host ''; Write-Host '--- Services ---' -ForegroundColor Green; kubectl get svc -n workersapp -o wide; Write-Host ''; Write-Host '--- Node Resources ---' -ForegroundColor Green; kubectl top nodes 2>`$null; kubectl top pods -n workersapp 2>`$null; Write-Host ''; Write-Host 'Take screenshot now (Win+Shift+S)' -ForegroundColor Yellow"

$openedWindows += [PSCustomObject]@{
    Figure = "Figure 3.14"
    Section = "s.3.2.3.4"
    Window = "PowerShell: kubectl get pods/hpa/svc"
    Description = "K8s pods & HPA autoscaling status"
}
Write-Host "        -> Opened terminal with kubectl output" -ForegroundColor Green

Start-Sleep -Seconds 2

# ── Figure 3.15: WorkersApp UI in K8s ───────────────────────────────────────

Write-Host ""
Write-Host "  [5/6] Figure 3.15 — WorkersApp UI in Kubernetes" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Browser: application homepage" -ForegroundColor DarkGray

if ($appUrl) {
    Start-Process $appUrl
    Start-Sleep -Seconds 2
    # Also open sub-pages for Figures 3.1-3.5 (traditional app UI — same app)
    Start-Process "$appUrl/Chat"
    Start-Process "$appUrl/Tasks"
    Start-Process "$appUrl/Goals"
    Start-Process "$appUrl/FileExchange"

    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.15"
        Section = "s.3.2.3.4"
        Window = "Browser: $appUrl (Home)"
        Description = "WorkersApp homepage in K8s"
    }
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.1"
        Section = "s.3.2.1.4"
        Window = "Browser: $appUrl/Chat"
        Description = "Real-time messaging module"
    }
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.2"
        Section = "s.3.2.1.4"
        Window = "Browser: $appUrl/Tasks"
        Description = "Task management module"
    }
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.4"
        Section = "s.3.2.1.4"
        Window = "Browser: $appUrl/Goals"
        Description = "Goals module with review"
    }
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.5"
        Section = "s.3.2.1.4"
        Window = "Browser: $appUrl/FileExchange"
        Description = "File exchange module"
    }
    Write-Host "        -> Opened browser: Home, Chat, Tasks, Goals, FileExchange" -ForegroundColor Green
} else {
    Write-Host "        [!] App URL not available. Open the app manually." -ForegroundColor Red
}

Start-Sleep -Seconds 1

# ── Figure 3.16: k6 Load Test Results ───────────────────────────────────────

Write-Host ""
Write-Host "  [6/6] Figure 3.16 — k6 Load Test Results" -ForegroundColor Yellow
Write-Host "        Section 3.2.3.4 | Terminal: k6 output summary" -ForegroundColor DarkGray

$k6OutputFile = Join-Path $ProjectRoot "experiment3_evidence\screenshots\16_k6_load_test_output.txt"
if (Test-Path $k6OutputFile) {
    Start-Process powershell -ArgumentList "-NoExit", "-Command",
        "Write-Host '=== Figure 3.16: k6 Load Test Results ===' -ForegroundColor Yellow; Write-Host 'Section 3.2.3.4 | Take screenshot of this terminal' -ForegroundColor Cyan; Write-Host ''; Get-Content '$k6OutputFile' | Select-Object -Last 50; Write-Host ''; Write-Host 'Take screenshot now (Win+Shift+S)' -ForegroundColor Yellow"
    $openedWindows += [PSCustomObject]@{
        Figure = "Figure 3.16"
        Section = "s.3.2.3.4"
        Window = "PowerShell: k6 load test summary"
        Description = "k6 load test results (50 VU, 5 min)"
    }
    Write-Host "        -> Opened terminal with k6 results" -ForegroundColor Green
} else {
    Write-Host "        [!] k6 output file not found at: $k6OutputFile" -ForegroundColor Red
    Write-Host "        Run the test: .\k6-bin\k6-v0.54.0-windows-amd64\k6.exe run k6/load-test.js" -ForegroundColor DarkGray
}

# =============================================================================
#  PHASE 4: Open supplementary infrastructure files in VS Code
# =============================================================================

Write-Header "PHASE 4: Opening Infrastructure Files in $script:EditorName"

$infraFiles = @(
    "Dockerfile",
    "docker-compose.yml",
    "k8s\kustomization.yaml",
    "k8s\workersapp\deployment.yaml",
    "k8s\workersapp\hpa.yaml",
    "k8s\workersapp\service.yaml",
    "k8s\postgres\statefulset.yaml",
    "terraform\environments\aws\main.tf",
    "terraform\environments\azure\main.tf",
    ".github\workflows\ci.yml",
    ".github\workflows\cd-azure.yml",
    ".github\workflows\cd-aws.yml"
)

Open-InEditor $infraFiles
Write-Host "  [OK] Opened $($infraFiles.Count) infrastructure files in $script:EditorName" -ForegroundColor Green
Write-Host "       Dockerfile, K8s manifests, Terraform configs, CI/CD pipelines." -ForegroundColor DarkGray

# =============================================================================
#  PHASE 5: Open metrics files
# =============================================================================

Write-Header "PHASE 5: Opening Metrics & Evidence Files"

$metricsFiles = @(
    "experiment3_evidence\metrics\dissertation_metrics.json",
    "experiment3_evidence\metrics\vendor_lockin_index.json",
    "experiment3_evidence\metrics\k6_summary.json"
)

Open-InEditor $metricsFiles
Write-Host "  [OK] Opened metrics files (dissertation_metrics, VLI, k6_summary)" -ForegroundColor Green

# =============================================================================
#  SUMMARY: All opened windows
# =============================================================================

Write-Header "SUMMARY: All Opened Windows & Dissertation References"
Write-Host ""
Write-Host "  FIGURE           SECTION       WINDOW / ACTION" -ForegroundColor DarkCyan
Write-Host "  $("-" * 74)" -ForegroundColor DarkGray

foreach ($w in $openedWindows) {
    $fig = $w.Figure.PadRight(18)
    $sec = $w.Section.PadRight(13)
    Write-Host "  $fig" -ForegroundColor Green -NoNewline
    Write-Host "$sec" -ForegroundColor DarkGray -NoNewline
    Write-Host "$($w.Description)" -ForegroundColor White
    Write-Host "  $(' ' * 31)$($w.Window)" -ForegroundColor DarkYellow
}

Write-Host ""
Write-Host "  $("-" * 74)" -ForegroundColor DarkGray
Write-Host ""

# ── Remaining screenshots not opened by this script ─────────────────────────

Write-Host "  MANUAL SCREENSHOTS STILL NEEDED:" -ForegroundColor Red
Write-Host ""
Write-Host "  Figure 3.3   s.3.2.1.4   Task detail view (subtasks & comments)" -ForegroundColor DarkYellow
Write-Host "               -> Navigate to Tasks page, click on a specific task" -ForegroundColor DarkGray
Write-Host ""
Write-Host "  Figure 3.6   s.3.2.2.4   Power Platform: Chat list" -ForegroundColor DarkYellow
Write-Host "  Figure 3.7   s.3.2.2.4   Power Platform: Task management" -ForegroundColor DarkYellow
Write-Host "  Figure 3.8   s.3.2.2.4   Power Platform: Task detail" -ForegroundColor DarkYellow
Write-Host "  Figure 3.9   s.3.2.2.4   Power Platform: File exchange" -ForegroundColor DarkYellow
Write-Host "  Figure 3.10  s.3.2.2.4   Power Platform: Goals with review" -ForegroundColor DarkYellow
Write-Host "               -> Open https://apps.powerapps.com" -ForegroundColor DarkGray
Write-Host ""
Write-Host "  Figure 4.1   s.4.2.1     Grouped bar chart (Python matplotlib)" -ForegroundColor DarkYellow
Write-Host "  Figure 4.2   s.4.2.1     Radar chart (Python matplotlib)" -ForegroundColor DarkYellow
Write-Host "  Figure 4.3   s.4.2.1     Box plot (Python matplotlib)" -ForegroundColor DarkYellow
Write-Host "               -> Generate using Python code from Section 4.2.1" -ForegroundColor DarkGray

Write-Host ""
Write-Host ("=" * 78) -ForegroundColor Magenta
Write-Host "  SCREENSHOT CHECKLIST (use Win+Shift+S to capture)" -ForegroundColor Magenta
Write-Host ("=" * 78) -ForegroundColor Magenta
Write-Host ""
Write-Host "  [ ] Fig 3.1  — Chat module (browser tab: /Chat)" -ForegroundColor White
Write-Host "  [ ] Fig 3.2  — Tasks module (browser tab: /Tasks)" -ForegroundColor White
Write-Host "  [ ] Fig 3.3  — Task detail (click a task on /Tasks page)" -ForegroundColor White
Write-Host "  [ ] Fig 3.4  — Goals module (browser tab: /Goals)" -ForegroundColor White
Write-Host "  [ ] Fig 3.5  — File exchange (browser tab: /FileExchange)" -ForegroundColor White
Write-Host "  [ ] Fig 3.6  — Power Platform: Chat (apps.powerapps.com)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 3.7  — Power Platform: Tasks (apps.powerapps.com)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 3.8  — Power Platform: Task detail (apps.powerapps.com)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 3.9  — Power Platform: File exchange (apps.powerapps.com)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 3.10 — Power Platform: Goals (apps.powerapps.com)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 3.11 — Docker Compose (terminal window)" -ForegroundColor White
Write-Host "  [ ] Fig 3.12 — CI Pipeline (GitHub Actions page)" -ForegroundColor White
Write-Host "  [ ] Fig 3.13 — CD Azure AKS (GitHub Actions page)" -ForegroundColor White
Write-Host "  [ ] Fig 3.14 — K8s pods & HPA (terminal window)" -ForegroundColor White
Write-Host "  [ ] Fig 3.15 — WorkersApp in K8s (browser homepage)" -ForegroundColor White
Write-Host "  [ ] Fig 3.16 — k6 load test results (terminal window)" -ForegroundColor White
Write-Host "  [ ] Fig 4.1  — Bar chart (run Python script)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 4.2  — Radar chart (run Python script)" -ForegroundColor DarkGray
Write-Host "  [ ] Fig 4.3  — Box plot (run Python script)" -ForegroundColor DarkGray
Write-Host ""
Write-Host "  White = opened by this script  |  Gray = manual action required" -ForegroundColor DarkGray
Write-Host ""

# ── Cleanup note ─────────────────────────────────────────────────────────────

if ($tunnelJob) {
    Write-Host "  NOTE: Minikube tunnel is running in background." -ForegroundColor DarkYellow
    Write-Host "  When done, close this window to stop the tunnel." -ForegroundColor DarkYellow
    Write-Host ""
}

Write-Host ("=" * 78) -ForegroundColor Green
Write-Host "  ALL WINDOWS OPENED. Take your screenshots!" -ForegroundColor Green
Write-Host "  Use Win+Shift+S for screen capture." -ForegroundColor DarkGray
Write-Host ("=" * 78) -ForegroundColor Green
Write-Host ""
Write-Host "Press Enter to clean up and exit..." -ForegroundColor DarkGray
Read-Host

# Cleanup
if ($tunnelJob) {
    Stop-Job $tunnelJob -ErrorAction SilentlyContinue
    Remove-Job $tunnelJob -ErrorAction SilentlyContinue
}

# Remove temp files
$tempFiles = @(
    (Join-Path $ProjectRoot "extract_docx.ps1"),
    (Join-Path $ProjectRoot "dissertation_text.txt")
)
foreach ($tf in $tempFiles) {
    if (Test-Path $tf) { Remove-Item $tf -Force -ErrorAction SilentlyContinue }
}
