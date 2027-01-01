<#
.SYNOPSIS
    Captures your live PC's working Windhawk runtime (~15 MB, precompiled & pre-enabled) and
    live Portable Nilesoft Shell (~2.2 MB, exact Acrylic & cleaned menu config) into
    A:\Themes\Rectify11-Neo\payload\Portable\ — plus optional uxtheme-hook from Rectify11 Beta.
#>
$ErrorActionPreference = 'Stop'

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Error 'Please run Export-FromLivePC.ps1 as Administrator.'
    exit 1
}

$neoRoot     = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$portableDir = Join-Path $neoRoot 'payload\Portable'
$whDst       = Join-Path $portableDir 'Windhawk'
$shellDst    = Join-Path $portableDir 'Shell'
$betaMods    = if (Test-Path 'A:\Themes\Folder\Release\Rectify11\Files\Mods') { 'A:\Themes\Folder\Release\Rectify11\Files\Mods' } elseif (Test-Path 'A:\Themes\Folder\Release\Rectify11\Mods') { 'A:\Themes\Folder\Release\Rectify11\Mods' } else { 'A:\Themes\Release\Rectify11\Files\Mods' }

Write-Output '=== 1. Exporting Portable Windhawk Runtime (~15 MB, Precompiled & Pre-Enabled) ==='
$whProg = 'C:\Program Files\Windhawk'
$whData = 'C:\ProgramData\Windhawk'
if (-not (Test-Path "$whProg\windhawk.exe")) { throw 'Windhawk is not installed on this PC.' }

if (Test-Path $whDst) { Remove-Item $whDst -Recurse -Force }
New-Item -ItemType Directory -Path "$whDst\AppData\Engine\Mods\32" -Force | Out-Null
New-Item -ItemType Directory -Path "$whDst\AppData\Engine\Mods\64" -Force | Out-Null
New-Item -ItemType Directory -Path "$whDst\AppData\ModsSource"     -Force | Out-Null

Copy-Item "$whProg\windhawk.exe"            "$whDst\" -Force
Copy-Item "$whProg\windhawk-x64-helper.exe" "$whDst\" -Force
Copy-Item "$whProg\Engine"                  "$whDst\Engine" -Recurse -Force

$engVer = (Get-ChildItem "$whDst\Engine" -Directory | Select-Object -First 1).Name
New-Item -ItemType Directory -Path "$whDst\Compiler", "$whDst\UI" -Force | Out-Null
# IMPORTANT: Use -Encoding Unicode (UTF-16 LE), NEVER -Encoding UTF8 (PS 5.1 UTF-8 BOM breaks Win32 GetPrivateProfileStringW!)
Set-Content -Path "$whDst\windhawk.ini" -Value "[Storage]`r`nPortable=1`r`nAppDataPath=AppData`r`nEnginePath=Engine\$engVer`r`nCompilerPath=Compiler`r`nUIPath=UI`r`n" -Encoding Unicode
Set-Content -Path "$whDst\Engine\$engVer\engine.ini" -Value "[Storage]`r`nPortable=1`r`nAppDataPath=..\..\AppData\Engine`r`n" -Encoding Unicode
Set-Content -Path "$whDst\AppData\Engine\settings.ini" -Value "[Engine]`r`nDisableSymbolsCleanup=1`r`n" -Encoding Unicode
Set-Content -Path "$whDst\AppData\settings.ini" -Value "[Settings]`r`nDisableUpdateCheck=1`r`nHideTrayIcon=1`r`nDontAutoShowToolkit=1`r`nModTasksDialogDelay=3600000`r`n" -Encoding Unicode

foreach ($arch in @('32', '64')) {
    $srcArch = Join-Path $whData "Engine\Mods\$arch"
    if (Test-Path $srcArch) { Copy-Item "$srcArch\*" "$whDst\AppData\Engine\Mods\$arch\" -Force }
}
if (Test-Path "$whData\ModsSource") {
    Copy-Item "$whData\ModsSource\*.wh.cpp" "$whDst\AppData\ModsSource\" -Force -ErrorAction SilentlyContinue
}

# Export live HKLM Windhawk mod entries into Portable .ini files with C:\ProgramData\Rectify11Neo paths
Get-ChildItem 'HKLM:\SOFTWARE\Windhawk\Engine\Mods' | ForEach-Object {
    $modId = $_.PSChildName
    $modProps = Get-ItemProperty $_.PSPath
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('[Mod]')
    foreach ($p in $modProps.PSObject.Properties) {
        if ($p.Name -match '^PS') { continue }
        $lines.Add("$($p.Name)=$($p.Value)")
    }
    if ($modId -eq 'windows-11-taskbar-styler') {
        # Keep taskbar styler clean (TranslucentTaskbar, zero StartOrbs / Windows 12 references)
        $lines.Add('')
        $lines.Add('[Settings]')
        $lines.Add('theme=TranslucentTaskbar')
        $lines.Add('clickThroughTaskbar=0')
        $lines.Add('xamlDiagnosticsHandling=alert')
    } elseif (Test-Path "$($_.PSPath)\Settings") {
        $lines.Add('')
        $lines.Add('[Settings]')
        $setProps = Get-ItemProperty "$($_.PSPath)\Settings"
        foreach ($s in $setProps.PSObject.Properties) {
            if ($s.Name -match '^PS') { continue }
            $val = [string]$s.Value
            $val = $val -replace '(?i)[A-Z]:\\Users\\[^\\]+\\AppData\\Local\\WindhawkR11\\WindhawkR11\\theme\.ini', 'C:\ProgramData\Rectify11Neo\Icons\theme.ini'
            $lines.Add("$($s.Name)=$val")
        }
    }
    Set-Content -Path "$whDst\AppData\Engine\Mods\$modId.ini" -Value ($lines -join "`r`n") -Encoding Unicode
    Write-Output "[OK] Exported portable mod: $modId.ini"
}

# Optional: Stage uxtheme-hook (cpanelFix=1, preventSettings=1) from Rectify11 Beta (disabled by default until opted-in)
if (Test-Path "$betaMods\64\uxtheme-hook_1.3_296161.dll") {
    Copy-Item "$betaMods\64\uxtheme-hook_1.3_296161.dll" "$whDst\AppData\Engine\Mods\64\" -Force
    if (Test-Path "$betaMods\32\uxtheme-hook_1.3_296161.dll") {
        Copy-Item "$betaMods\32\uxtheme-hook_1.3_296161.dll" "$whDst\AppData\Engine\Mods\32\" -Force
    }
    $uxIni = @"
[Mod]
LibraryFileName=uxtheme-hook_1.3_296161.dll
Disabled=0
Include=winlogon.exe|explorer.exe|systemsettings.exe|logonui.exe|rundll32.exe
Exclude=
Architecture=
Version=1.3

[Settings]
cpanelFix=1
preventSettings=1
"@
    Set-Content -Path "$whDst\AppData\Engine\Mods\uxtheme-hook.ini" -Value $uxIni -Encoding Unicode
    Write-Output '[OK] Bundled uxtheme-hook (cpanelFix=1, preventSettings=1) into Portable Windhawk!'
}

Write-Output '=== 2. Exporting Portable Nilesoft Shell (~2.2 MB) ==='
$nsSrc = 'C:\Program Files\Nilesoft Shell'
if (-not (Test-Path "$nsSrc\shell.exe")) { throw 'Nilesoft Shell is not installed on this PC.' }
if (Test-Path $shellDst) { Remove-Item $shellDst -Recurse -Force }
New-Item -ItemType Directory -Path $shellDst -Force | Out-Null
Copy-Item "$nsSrc\*" "$shellDst\" -Recurse -Force
Remove-Item "$shellDst\shell.log", "$shellDst\imports\*.bak" -Force -ErrorAction SilentlyContinue

$whMB = [Math]::Round(((Get-ChildItem $whDst -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB, 2)
$nsMB = [Math]::Round(((Get-ChildItem $shellDst -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB, 2)
Write-Output "[DONE] Exported Portable Windhawk ($whMB MB) + Portable Nilesoft Shell ($nsMB MB) into payload\Portable\!"
