# ============================================================================
# MCC Video Call Module - Docker Build & Deploy Script
# ============================================================================
param(
    [ValidateSet("dev", "prod", "down", "build", "logs")]
    [string]$Action = "dev",

    [switch]$NoCache
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  MCC Video Call - Quick Deploy          " -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

Set-Location $PSScriptRoot

$buildArgs = @()
if ($NoCache) { $buildArgs += "--no-cache" }

switch ($Action) {
    "build" {
        Write-Host "[*] Building all images..." -ForegroundColor Yellow
        docker compose -f docker-compose.yml build @buildArgs
        Write-Host "[+] Build complete" -ForegroundColor Green
    }

    "dev" {
        Write-Host "[*] Starting..." -ForegroundColor Yellow
        docker compose -f docker-compose.yml up -d --force-recreate
        Write-Host "[+] Running on:" -ForegroundColor Green
        Write-Host "    API:      http://localhost:9900/swagger" -ForegroundColor White
        Write-Host "    Frontend: http://localhost:9901" -ForegroundColor White
        Write-Host "    SQL:      localhost:9902" -ForegroundColor White
    }

    "down" {
        Write-Host "[*] Stopping..." -ForegroundColor Yellow
        docker compose -f docker-compose.yml down -v
        Write-Host "[+] Stopped" -ForegroundColor Green
    }

    "logs" {
        docker compose -f docker-compose.yml logs -f
    }

    default {
        Write-Host "Usage: .\deploy.ps1 -Action [dev|build|down|logs] [-NoCache]" -ForegroundColor Yellow
    }
}
