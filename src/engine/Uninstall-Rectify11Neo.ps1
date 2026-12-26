<#
.SYNOPSIS
    Rectify11 Neo — Thorough 1-Click Uninstaller & Stock Windows 11 Restorer.
    Cleanly stops and deletes all portable tools, custom themes, helper DLLs, fonts,
    cursors, wallpapers, shortcuts, registry tweaks, and restores exact stock Windows 11 defaults.
#>
[CmdletBinding()]
param([switch]$UninstallApps)

$ErrorActionPreference = 'Continue'
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) { Write-Error 'Administrator privileges are required.'; exit 1 }

$NeoDataRoot = 'C:\ProgramData\Rectify11Neo'
$LogFile     = Join-Path $env:TEMP 'Rectify11-Neo-Uninstall.log'
Start-Transcript -Path $LogFile -Force | Out-Null

function Write-Status([string]$msg) {
    Write-Output "[STATUS] $msg"
}

function Restore-StockWin11Colors {
    $k = 'HKCU:\Control Panel\Colors'
    $defaults = @{
        'Window'       = '255 255 255'
        'ButtonFace'   = '240 240 240'
        'Menu'         = '240 240 240'
        'WindowText'   = '0 0 0'
        'ButtonText'   = '0 0 0'
        'MenuText'     = '0 0 0'
        'Hilight'      = '0 120 212'
        'HilightText'  = '255 255 255'
        'MenuHilight'  = '0 120 212'
        'GrayText'     = '109 109 109'
    }
    foreach ($name in $defaults.Keys) {
        Set-ItemProperty -Path $k -Name $name -Value $defaults[$name] -Force -ErrorAction SilentlyContinue
    }
    Write-Output '[OK] Restored stock Windows 11 Control Panel\Colors.'
}

function Remove-DirectoryReliable([string]$path) {
    if (-not (Test-Path $path)) { return }
    for ($i = 0; $i -lt 5; $i++) {
        Remove-Item $path -Recurse -Force -ErrorAction SilentlyContinue
        if (-not (Test-Path $path)) { return }
        Start-Sleep -Milliseconds 600
    }
}

try {
    # 1. Stop Portable Windhawk & Remove Scheduled Task
    Write-Status 'Stopping Portable Windhawk & removing startup task...'
    $pWhExe = Join-Path $NeoDataRoot 'Windhawk\windhawk.exe'
    if (Test-Path $pWhExe) {
        Start-Process $pWhExe -ArgumentList '-exit -wait' -Wait -ErrorAction SilentlyContinue
    }
    Get-Process -Name 'windhawk' -ErrorAction SilentlyContinue | Where-Object {
        $_.Path -and ($_.Path -like "$NeoDataRoot*")
    } | Stop-Process -Force -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName 'Rectify11Neo-Windhawk' -Confirm:$false -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'Rectify11NeoApplyTheme' -ErrorAction SilentlyContinue
    Write-Output '[OK] Portable Windhawk stopped and task removed.'

    # 2. Unregister Portable Nilesoft Shell
    Write-Status 'Unregistering Portable Nilesoft Shell...'
    $pShellExe = Join-Path $NeoDataRoot 'Shell\shell.exe'
    if (Test-Path $pShellExe) {
        Start-Process $pShellExe -ArgumentList '-u -s' -Wait -ErrorAction SilentlyContinue
        Write-Output '[OK] Unregistered Portable Nilesoft Shell.'
    }

    # 3. Revert to Stock Windows 11 Dark Theme & Stock System Colors
    Write-Status 'Restoring stock Windows 11 theme & colors...'
    if (Test-Path 'C:\Windows\Resources\Themes\dark.theme') {
        Start-Process 'C:\Windows\Resources\Themes\dark.theme'
        Start-Sleep -Seconds 3
        Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
    }
    Restore-StockWin11Colors

    # 4. Restore Stock Segoe UI Typography, FontSubstitutes, Cursors & MMC Settings
    Write-Status 'Restoring Segoe UI font, cursors & registry settings...'
    $fontScript = Join-Path $PSScriptRoot 'Set-SystemFont.ps1'
    if (Test-Path $fontScript) {
        & $fontScript -FontPreset SegoeUI
    }
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes' -Name 'MS Shell Dlg' -Value 'Microsoft Sans Serif' -Force
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes' -Name 'MS Shell Dlg 2' -Value 'Tahoma' -Force
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\SideBySide' -Name 'PreferExternalManifest' -Value 0 -Type DWord -Force
    Remove-Item 'C:\Windows\System32\mmc.exe.manifest' -Force -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Name 'C:\Windows\System32\mmc.exe' -ErrorAction SilentlyContinue

    # Reset cursor scheme if currently pointing at WindowsRectified
    $curKey = 'HKCU:\Control Panel\Cursors'
    $curVal = (Get-ItemProperty $curKey -ErrorAction SilentlyContinue).'(default)'
    if ($curVal -match 'Rectified') {
        Set-ItemProperty -Path $curKey -Name '(default)' -Value '' -Force -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $curKey -Name 'Scheme Source' -Value 0 -Type DWord -Force -ErrorAction SilentlyContinue
    }

    # 5. Stop Explorer to Unlock DLLs & Delete All Rectify11 Neo Files
    Write-Status 'Removing Rectify11 Neo runtime, themes, cursors & wallpaper...'
    Stop-Process -Name 'MicaForEveryone.App' -Force -ErrorAction SilentlyContinue
    Stop-Process -Name 'explorer' -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2

    Remove-DirectoryReliable $NeoDataRoot
    Remove-DirectoryReliable (Join-Path $env:LOCALAPPDATA 'WindhawkR11')

    foreach ($dll in @('duires.dll', 'ImmersiveFontHandler.dll', 'twinuifonts.dll')) {
        Remove-Item "C:\Windows\System32\$dll" -Force -ErrorAction SilentlyContinue
        Remove-Item "C:\Windows\SysWOW64\$dll" -Force -ErrorAction SilentlyContinue
    }

    Remove-Item 'C:\Windows\Fonts\BackIcons.ttf' -Force -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts' -Name 'BackIcons (TrueType)' -ErrorAction SilentlyContinue

    foreach ($td in @('Rectified', 'RectifiedLegacy')) {
        Remove-DirectoryReliable "C:\Windows\Resources\Themes\$td"
    }
    Get-ChildItem 'C:\Windows\Resources\Themes' -Filter '*.theme' -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -match '^(black|darkcolorized|darkpartial|darkrectified|darkredux|lightrectified)\.theme$'
    } | Remove-Item -Force -ErrorAction SilentlyContinue

    Remove-DirectoryReliable 'C:\Windows\Cursors\WindowsRectified'
    Remove-DirectoryReliable 'C:\Windows\Cursors\WindowsRectifiedDark'
    Remove-DirectoryReliable 'C:\Windows\Web\Wallpaper\Rectified'
    Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'MicaForEveryone.lnk') -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'AccentColorizer.lnk') -Force -ErrorAction SilentlyContinue
    Write-Output '[OK] Removed all Rectify11 Neo files, themes, helper DLLs, cursors & wallpaper.'

    # 6. Optional: Uninstall MicaForEveryone & SecureUxTheme 4.0
    if ($UninstallApps) {
        Write-Status 'Uninstalling MicaForEveryone & SecureUxTheme 4.0...'
        Get-AppxPackage '*MicaForEveryone*' -ErrorAction SilentlyContinue | Remove-AppxPackage -ErrorAction SilentlyContinue
        $sux = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
               Where-Object { $_.DisplayName -match 'SecureUxTheme' } | Select-Object -First 1
        if ($sux -and $sux.PSChildName) {
            Start-Process 'msiexec.exe' -ArgumentList "/x $($sux.PSChildName) /qn /norestart" -Wait -ErrorAction SilentlyContinue
            Write-Output '[OK] Uninstalled SecureUxTheme.'
        }
    }

    # 7. Clear Icon Cache & Restart Explorer
    Write-Status 'Clearing icon cache & restarting Explorer...'
    $expCache = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Explorer'
    Get-ChildItem $expCache -Filter 'iconcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
    Get-ChildItem $expCache -Filter 'thumbcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
    Start-Process 'explorer.exe'

    Write-Status 'Stock Windows 11 restored.'
    Write-Output '[DONE] Rectify11 Neo uninstalled cleanly. Reboot recommended.'
}
finally {
    Stop-Transcript | Out-Null
}
exit 0
