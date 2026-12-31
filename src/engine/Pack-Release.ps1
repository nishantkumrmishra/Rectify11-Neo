<#
.SYNOPSIS
    Builds a 100% standalone, single-file offline Windows installer:
    release\Rectify11-Neo-Setup.exe (contains UI + 7z.exe + 7z.dll + Payload.7z with PE EOF trailer).
.DESCRIPTION
    Zero external files, zero internet required. Double-click Rectify11-Neo-Setup.exe on any
    Windows 11 PC and it self-extracts to a temporary workspace, runs the setup wizard, and cleans up.
#>
[CmdletBinding()]
param(
    [string]$OutExe
)

$ErrorActionPreference = 'Stop'

$neoRoot  = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$sevenZip = Join-Path $neoRoot 'tools\7zip\7z.exe'
$sevenDll = Join-Path $neoRoot 'tools\7zip\7z.dll'
$stubExe  = Join-Path $neoRoot 'build\Rectify11-Neo-Stub.exe'

if (-not (Test-Path $sevenZip)) { throw "7z.exe not found at $sevenZip" }
if (-not (Test-Path $sevenDll)) { throw "7z.dll not found at $sevenDll" }
if (-not (Test-Path "$neoRoot\payload")) { throw "payload\ directory not found." }
if (-not (Test-Path $stubExe)) {
    & (Join-Path $PSScriptRoot 'Build-Neo.ps1')
}

# Stage lightweight Control Center executable inside payload\Branding\ so Install-Rectify11Neo.ps1 can register it
$ccStage = Join-Path $neoRoot 'payload\Branding\Rectify11-Neo-ControlCenter.exe'
Copy-Item $stubExe $ccStage -Force
Write-Output "[OK] Staged Control Center binary: $ccStage"

$releaseDir = Join-Path $neoRoot 'release'
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
if (-not $OutExe) { $OutExe = Join-Path $releaseDir 'Rectify11-Neo-Setup.exe' }

$payload7z = Join-Path $neoRoot 'build\Payload.7z'
if (Test-Path $payload7z) { Remove-Item $payload7z -Force }

Write-Output '=== 1. Compressing payload\, configs\ & src\engine\ into Payload.7z (LZMA2) ==='
Push-Location $neoRoot
try {
    & $sevenZip a -t7z -m0=lzma2 -mx=7 -mmt=on "$payload7z" 'payload' 'configs' 'src\engine\Install-Rectify11Neo.ps1' 'src\engine\Uninstall-Rectify11Neo.ps1' 'src\engine\Set-SystemFont.ps1' 'src\engine\Strip-BrokenUiFiles.ps1' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "7z compression failed with exit code $LASTEXITCODE" }
} finally {
    Pop-Location
}

$arcMB = [Math]::Round((Get-Item $payload7z).Length / 1MB, 2)
Write-Output "[OK] Payload.7z compressed ($arcMB MB)"

Write-Output "=== 2. Stitching Single-File Standalone EXE -> $OutExe ==="
$outStream = [System.IO.File]::Create($OutExe)
try {
    $copyFile = {
        param([string]$srcPath, [System.IO.Stream]$dst)
        $fs = [System.IO.File]::OpenRead($srcPath)
        try { $fs.CopyTo($dst) } finally { $fs.Dispose() }
    }

    # [Stub EXE]
    & $copyFile $stubExe $outStream

    # [7z.exe]
    [long]$off7z = $outStream.Position
    & $copyFile $sevenZip $outStream
    [long]$len7z = $outStream.Position - $off7z

    # [7z.dll]
    [long]$offDll = $outStream.Position
    & $copyFile $sevenDll $outStream
    [long]$lenDll = $outStream.Position - $offDll

    # [Payload.7z]
    [long]$offArc = $outStream.Position
    & $copyFile $payload7z $outStream
    [long]$lenArc = $outStream.Position - $offArc

    # [64-byte RECTIFY11_NEO_V1 EOF Trailer]
    $magic = [System.Text.Encoding]::ASCII.GetBytes('RECTIFY11_NEO_V1')
    $outStream.Write($magic, 0, 16)
    foreach ($val in @($off7z, $len7z, $offDll, $lenDll, $offArc, $lenArc)) {
        $b = [BitConverter]::GetBytes([long]$val)
        $outStream.Write($b, 0, 8)
    }
} finally {
    $outStream.Dispose()
}

$finalMB = [Math]::Round((Get-Item $OutExe).Length / 1MB, 2)
Write-Output "[OK] Built standalone installer: $OutExe ($finalMB MB)"

# Also copy a convenient top-level Rectify11-Neo-Setup.exe if unlocked
$topCopy = Join-Path $neoRoot 'Rectify11-Neo-Setup.exe'
try {
    Copy-Item $OutExe $topCopy -Force -ErrorAction Stop
    Write-Output "[OK] Copied standalone installer to: $topCopy"
} catch {
    Write-Output "[NOTE] $topCopy is locked; fresh standalone installer is ready at $OutExe."
}
