<#
.SYNOPSIS
    Compiles Rectify11 Neo's Light-Mode Native-Mica WPF Setup Wizard (src\ui\*.cs)
    into build\Rectify11-Neo-Stub.exe (and refreshes root Rectify11-Neo.exe when unlocked).
#>
$ErrorActionPreference = 'Stop'

$fwDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc   = Join-Path $fwDir 'csc.exe'
if (-not (Test-Path $csc)) { throw "C# compiler not found at $csc" }

$root     = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$uiDir    = Join-Path $root 'src\ui'
$buildDir = Join-Path $root 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

$manifest = Join-Path $uiDir 'App.manifest'
$icon     = Join-Path $root 'payload\Branding\AppIcon.ico'
$logoPng  = Join-Path $root 'payload\Branding\logo.png'
$stubExe  = Join-Path $buildDir 'Rectify11-Neo-Stub.exe'

$argsList = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$stubExe",
    "/win32manifest:$manifest",
    "/r:$fwDir\WPF\PresentationFramework.dll",
    "/r:$fwDir\WPF\PresentationCore.dll",
    "/r:$fwDir\WPF\WindowsBase.dll",
    "/r:$fwDir\System.Xaml.dll",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll'
)
if (Test-Path $icon)    { $argsList += "/win32icon:$icon" }
if (Test-Path $logoPng) { $argsList += "/resource:$logoPng,logo.png" }

# Package the Manrope and Inter faces as WPF resources so Control Center can preview them offline.
$manropeDir = Join-Path $root 'payload\Fonts\Manrope'
$interDir   = Join-Path $root 'payload\Fonts\Inter'
$fontResources = Join-Path $buildDir 'Rectify11-Neo-Stub.g.resources'
$fontWriter = New-Object System.Resources.ResourceWriter $fontResources
try {
    foreach ($weight in @('Regular', 'Medium', 'SemiBold')) {
        $font = Get-Item -LiteralPath (Join-Path $manropeDir "Manrope-$weight.ttf")
        $fontStream = [System.IO.File]::OpenRead($font.FullName)
        $fontWriter.AddResource("fonts/$($font.Name.ToLowerInvariant())", $fontStream, $true)
    }
    foreach ($weight in @('Regular', 'Medium', 'SemiBold')) {
        $interPath = Join-Path $interDir "Inter-$weight.ttf"
        if (Test-Path $interPath) {
            $font = Get-Item -LiteralPath $interPath
            $fontStream = [System.IO.File]::OpenRead($font.FullName)
            $fontWriter.AddResource("fonts/$($font.Name.ToLowerInvariant())", $fontStream, $true)
        }
    }
} finally {
    $fontWriter.Dispose()
}
$argsList += "/resource:$fontResources,Rectify11-Neo-Stub.g.resources"

$csFiles = Get-ChildItem $uiDir -Filter '*.cs' | Select-Object -ExpandProperty FullName
$argsList += $csFiles

& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }
Write-Output "[OK] Compiled stub: $stubExe ($([Math]::Round((Get-Item $stubExe).Length / 1KB, 1)) KB)"

# Also create a safe UI Preview copy (Rectify11-Neo-UI.exe) for fast visual testing
$uiPreviewExe = Join-Path $root 'Rectify11-Neo-UI.exe'
try {
    Copy-Item $stubExe $uiPreviewExe -Force -ErrorAction Stop
    Write-Output "[OK] Updated UI Preview: $uiPreviewExe"
} catch {
    Write-Output "[NOTE] $uiPreviewExe is currently open; close it to refresh."
}

# Also refresh dev-mode Rectify11-Neo.exe if not locked by an open window
$devExe = Join-Path $root 'Rectify11-Neo.exe'
try {
    Copy-Item $stubExe $devExe -Force -ErrorAction Stop
    Write-Output "[OK] Updated dev launcher: $devExe"
} catch {
    Write-Output "[NOTE] $devExe is currently open; stub compiled cleanly at $stubExe."
}
