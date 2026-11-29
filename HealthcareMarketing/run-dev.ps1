$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "Starting MediVantage API on http://localhost:5101 ..." -ForegroundColor Cyan
Start-Process -FilePath 'dotnet' `
    -ArgumentList @('run', '--project', "`"$root\src\HealthcareMarketing.Api\HealthcareMarketing.Api.csproj`"") `
    -NoNewWindow

Write-Host "Starting MediVantage website on http://localhost:5100 ..." -ForegroundColor Cyan
Start-Process -FilePath 'dotnet' `
    -ArgumentList @('run', '--project', "`"$root\src\HealthcareMarketing.Web\HealthcareMarketing.Web.csproj`"") `
    -NoNewWindow

Write-Host "Website: http://localhost:5100" -ForegroundColor Green
Write-Host "Admin:   http://localhost:5100/admin" -ForegroundColor Green
Write-Host "API:     http://localhost:5101/health" -ForegroundColor Green
