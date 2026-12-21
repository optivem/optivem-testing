#!/usr/bin/env pwsh

<#
.SYNOPSIS
    Publishes an npm package to npm.org with npm Trusted Publishing (OIDC).
    No token: npm exchanges the job's OIDC token, so the job needs id-token: write
    and the package needs this repo and workflow as its trusted publisher on npmjs.com.
    Provenance is generated automatically.

.PARAMETER PackagePath
    Path to the .tgz file to publish

.EXAMPLE
    .\publish-npm.ps1 -PackagePath "/tmp/rc-artifacts/optivem-optivem-testing-1.0.1.tgz"
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$PackagePath
)

Write-Host "📤 Publishing npm package to npm.org (Trusted Publishing)..." -ForegroundColor Blue
Write-Host "   Package: $PackagePath" -ForegroundColor Gray
Write-Host "" -ForegroundColor Gray

if (-not (Test-Path $PackagePath)) {
    Write-Host "❌ Package file not found: $PackagePath" -ForegroundColor Red
    exit 1
}

$packageFile = Get-Item $PackagePath
Write-Host "✅ Package file found" -ForegroundColor Green
Write-Host "   Size: $([math]::Round($packageFile.Length / 1KB, 2)) KB" -ForegroundColor Gray

if ([string]::IsNullOrWhiteSpace($env:ACTIONS_ID_TOKEN_REQUEST_URL)) {
    Write-Host "❌ No OIDC token available: the publishing job needs 'permissions: id-token: write' (and so does the job that calls its workflow)" -ForegroundColor Red
    exit 1
}

Write-Host "" -ForegroundColor Gray
Write-Host "🚀 Publishing to npm.org..." -ForegroundColor Blue

npm publish $PackagePath --access public --registry https://registry.npmjs.org/

if ($LASTEXITCODE -ne 0) {
    Write-Host "" -ForegroundColor Gray
    Write-Host "❌ Failed to publish package (check the package's trusted publisher on npmjs.com: repo and workflow file)" -ForegroundColor Red
    exit 1
}

Write-Host "" -ForegroundColor Gray
Write-Host "✅ Package published successfully!" -ForegroundColor Green
