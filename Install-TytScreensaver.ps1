<#
.SYNOPSIS
    Builds, publishes and installs the TRUST YOUR TECHNOLUST screensaver as a
    system-wide .scr file in %WINDIR%\System32.

.DESCRIPTION
    The script:
      1. Requires PowerShell 5.1+ or PowerShell 7+ on Windows 11.
      2. Self-elevates to Administrator if not already elevated.
      3. Publishes a self-contained Release build via 'dotnet publish'.
      4. Copies and renames the output EXE to TytScreensaver.scr.
      5. Copies the .scr file to %WINDIR%\System32\ (requires elevation).
      6. Optionally opens the Screen Saver Settings dialog.

.NOTES
    Run from the workspace root:
        .\Install-TytScreensaver.ps1

    To uninstall:
        Remove-Item "$env:WINDIR\System32\TytScreensaver.scr" -Force
#>

#Requires -Version 5.1

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ── Configuration ─────────────────────────────────────────────────────────────

$ProjectPath   = Join-Path $PSScriptRoot 'TytScreensaver\TytScreensaver.csproj'
$PublishDir    = Join-Path $PSScriptRoot 'TytScreensaver\bin\Release\publish'
$PublishedExe  = Join-Path $PublishDir   'TytScreensaver.exe'
$ScrLocal      = Join-Path $PSScriptRoot 'TytScreensaver.scr'
$ScrSystem     = Join-Path $env:WINDIR   'System32\TytScreensaver.scr'
$DotnetRuntime = 'win-x64'

# ── Self-elevation ────────────────────────────────────────────────────────────

function Test-Administrator {
    $current = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
    $current.IsInRole([Security.Principal.WindowsBuiltinRole]::Administrator)
}

if (-not (Test-Administrator)) {
    Write-Host "Requesting administrator elevation..." -ForegroundColor Yellow
    $pwsh    = if ($PSVersionTable.PSEdition -eq 'Core') { 'pwsh' } else { 'powershell' }
    $argList = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    $proc    = Start-Process $pwsh -ArgumentList $argList -Verb RunAs -Wait -PassThru
    if ($proc.ExitCode -ne 0) {
        Write-Error "Elevated process exited with code $($proc.ExitCode)."
    }
    exit $proc.ExitCode
}

# ── Helpers ───────────────────────────────────────────────────────────────────

function Write-Step([string]$msg) {
    Write-Host ""
    Write-Host "  $msg" -ForegroundColor Cyan
}

function Assert-DotNet {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Error "The .NET SDK was not found. Install it from https://dot.net and re-run this script."
    }
    $version = (dotnet --version 2>&1).Trim()
    Write-Host "  Using .NET SDK $version" -ForegroundColor DarkGray
}

# ── Main ──────────────────────────────────────────────────────────────────────

Write-Host ""
Write-Host " =================================================" -ForegroundColor Magenta
Write-Host "  TRUST YOUR TECHNOLUST — Screensaver Installer  " -ForegroundColor Cyan
Write-Host " =================================================" -ForegroundColor Magenta

# 1. Validate prerequisites
Write-Step "Step 1/4 — Checking prerequisites"
Assert-DotNet

if (-not (Test-Path $ProjectPath)) {
    Write-Error "Project file not found at: $ProjectPath`nRun this script from the workspace root."
}

# 2. Publish — self-contained single-file so the .scr works with no runtime dependency
Write-Step "Step 2/4 — Publishing single-file self-contained (Release, $DotnetRuntime)"
& dotnet publish $ProjectPath `
    --configuration Release `
    --runtime $DotnetRuntime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    --output $PublishDir `
    --verbosity minimal

if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet publish failed with exit code $LASTEXITCODE."
}

if (-not (Test-Path $PublishedExe)) {
    Write-Error "Expected output not found: $PublishedExe"
}

Write-Host "  Published to: $PublishDir" -ForegroundColor DarkGray

# 3. Copy and rename to .scr (workspace root)
Write-Step "Step 3/4 — Creating TytScreensaver.scr"
Copy-Item -Path $PublishedExe -Destination $ScrLocal -Force
Write-Host "  Created: $ScrLocal" -ForegroundColor DarkGray

# 4. Copy to System32
Write-Step "Step 4/4 — Installing to $ScrSystem"
Copy-Item -Path $ScrLocal -Destination $ScrSystem -Force
Write-Host "  Installed: $ScrSystem" -ForegroundColor Green

# Single-file build: no extra files needed alongside the .scr

# ── Done ──────────────────────────────────────────────────────────────────────

Write-Host ""
Write-Host " =================================================" -ForegroundColor Magenta
Write-Host "  Installation complete!                          " -ForegroundColor Green
Write-Host " =================================================" -ForegroundColor Magenta
Write-Host ""
Write-Host "  Next steps:" -ForegroundColor White
Write-Host "    1. Open Settings > Personalization > Lock screen > Screen saver" -ForegroundColor DarkGray
Write-Host "    2. Select 'TytScreensaver' from the dropdown" -ForegroundColor DarkGray
Write-Host "    3. Click Settings... to customise, or Preview to test" -ForegroundColor DarkGray
Write-Host ""

$openSettings = Read-Host "  Open Screen Saver Settings now? [Y/n]"
if ($openSettings -notmatch '^[Nn]') {
    # Opens the classic Screen Saver Settings dialog (tab index 1 of desk.cpl)
    Start-Process 'control.exe' -ArgumentList 'desk.cpl,,1'
}
