<#
.SYNOPSIS
    Rectify11 Neo — Thorough 1-Click Uninstaller & Stock Windows 11 Restorer.
    Cleanly removes all Rectify11 Neo runtime files, portable tools, custom themes,
    helper DLLs, installed fonts (Manrope & BackIcons), cursors, wallpapers, shortcuts,
    and registry tweaks, and restores stock Windows 11 Light Mode, Bloom wallpaper,
    default cursors, and Segoe UI typography.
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

function Initialize-NativeHelpers {
    if ('R11UninstallNative' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("0646EBBE-C1B7-4045-8FD0-FFD65D3FC792"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IR11ThemeManager {
    [PreserveSig] int get_CurrentTheme(out IntPtr theme);
    [PreserveSig] int ApplyTheme([MarshalAs(UnmanagedType.BStr)] string bstrThemePath);
}

public static class R11UninstallNative {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr res);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, string pvParam, uint fWinIni);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    public static extern bool SystemParametersInfoPtr(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

    public static int ApplyThemeSilent(string themePath) {
        int hr = unchecked((int)0x80004005);
        var t = new Thread(() => {
            object obj = null;
            try {
                var comType = Type.GetTypeFromCLSID(new Guid("C04B329E-5823-4415-9C93-BA44688947B0"));
                if (comType == null) return;
                obj = Activator.CreateInstance(comType);
                var mgr = obj as IR11ThemeManager;
                if (mgr != null) hr = mgr.ApplyTheme(themePath);
            } catch (COMException cex) {
                hr = cex.ErrorCode;
            } catch {
                hr = unchecked((int)0x80004005);
            } finally {
                if (obj != null) { try { Marshal.ReleaseComObject(obj); } catch {} }
            }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
        t.Join(12000);
        return hr;
    }

    public static void SetWallpaperAndNotify(string wallpaperPath) {
        if (!string.IsNullOrEmpty(wallpaperPath)) {
            SystemParametersInfo(0x0014 /* SPI_SETDESKWALLPAPER */, 0, wallpaperPath, 3);
        }
        UIntPtr res;
        SendMessageTimeout((IntPtr)0xFFFF, 0x001A /* WM_SETTINGCHANGE */, UIntPtr.Zero, "ImmersiveColorSet", 2, 2000, out res);
    }

    public static void ReloadCursors() {
        SystemParametersInfoPtr(0x0057 /* SPI_SETCURSORS */, 0, IntPtr.Zero, 3);
    }
}
'@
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

function Restore-StockWin11Sounds {
    $schemesKey = 'HKCU:\AppEvents\Schemes'
    $curScheme  = (Get-ItemProperty -Path $schemesKey -ErrorAction SilentlyContinue).'(default)'
    $appsDefault = 'HKCU:\AppEvents\Schemes\Apps\.Default'

    if (Test-Path $appsDefault) {
        Get-ChildItem -Path $appsDefault -ErrorAction SilentlyContinue | ForEach-Object {
            $evPath = $_.PSPath
            Remove-Item -Path (Join-Path $evPath 'Recti0')    -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item -Path (Join-Path $evPath 'RectiDark') -Recurse -Force -ErrorAction SilentlyContinue

            $curPath = Join-Path $evPath '.Current'
            $defPath = Join-Path $evPath '.Default'
            $curVal  = (Get-ItemProperty -Path $curPath -ErrorAction SilentlyContinue).'(default)'
            if (($curScheme -match '^Recti') -or ([string]$curVal -match '\\Media\\Rectified\\')) {
                $defVal = (Get-ItemProperty -Path $defPath -ErrorAction SilentlyContinue).'(default)'
                if ([string]$defVal -match '\\Media\\Rectified\\') { $defVal = '' }
                New-Item -Path $curPath -Force | Out-Null
                Set-ItemProperty -Path $curPath -Name '(default)' -Value ([string]$defVal) -Force -ErrorAction SilentlyContinue
            }
        }
    }

    if ($curScheme -match '^Recti') {
        Set-ItemProperty -Path $schemesKey -Name '(default)' -Value '.Default' -Force -ErrorAction SilentlyContinue
    }
    Remove-Item -Path 'HKCU:\AppEvents\Schemes\Names\Recti0'    -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -Path 'HKCU:\AppEvents\Schemes\Names\RectiDark' -Recurse -Force -ErrorAction SilentlyContinue
    Remove-DirectoryReliable 'C:\Windows\Media\Rectified'
    Write-Output '[OK] Removed Rectify11 sound schemes and restored stock Windows Default sounds.'
}

function Restore-StockWin11Cursors {
    $curKey = 'HKCU:\Control Panel\Cursors'
    $cursorValues = @(
        'Arrow', 'Help', 'AppStarting', 'Wait', 'Crosshair', 'IBeam', 'NWPen',
        'No', 'SizeNS', 'SizeWE', 'SizeNWSE', 'SizeNESW', 'SizeAll', 'UpArrow',
        'Hand', 'Person', 'Pin'
    )
    $props = Get-ItemProperty -Path $curKey -ErrorAction SilentlyContinue
    $hasRectified = $false
    if ($props) {
        if (([string]$props.'(default)') -match 'Rectified') { $hasRectified = $true }
        foreach ($cv in $cursorValues) {
            if (([string]$props.$cv) -match 'Rectified') { $hasRectified = $true; break }
        }
    }

    if ($hasRectified) {
        Set-ItemProperty -Path $curKey -Name '(default)'     -Value '' -Force -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $curKey -Name 'Scheme Source' -Value 0  -Type DWord -Force -ErrorAction SilentlyContinue
        foreach ($cv in $cursorValues) {
            Set-ItemProperty -Path $curKey -Name $cv -Value '' -Force -ErrorAction SilentlyContinue
        }
        try {
            Initialize-NativeHelpers
            [R11UninstallNative]::ReloadCursors()
        } catch {}
        Write-Output '[OK] Cleared all 17 Rectify11 cursor entries and reloaded stock Windows 11 cursors.'
    } else {
        Write-Output '[OK] Cursor scheme is already stock Windows 11.'
    }
}

function Restore-StockWin11LightMode {
    $pKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    New-Item -Path $pKey -Force | Out-Null
    Set-ItemProperty -Path $pKey -Name 'AppsUseLightTheme'    -Value 1 -Type DWord -Force
    Set-ItemProperty -Path $pKey -Name 'SystemUsesLightTheme' -Value 1 -Type DWord -Force

    # Remove stale Windows wallpaper cache so deleted dark img19.png cannot linger after uninstall
    $themesCache = Join-Path $env:APPDATA 'Microsoft\Windows\Themes'
    Remove-Item (Join-Path $themesCache 'TranscodedWallpaper') -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $themesCache 'CachedFiles\*') -Force -ErrorAction SilentlyContinue

    try {
        Initialize-NativeHelpers

        $stockAero = 'C:\Windows\Resources\Themes\aero.theme'
        if (Test-Path $stockAero) {
            $hr = [R11UninstallNative]::ApplyThemeSilent($stockAero)
            if ($hr -ne 0) {
                Start-Process $stockAero
                Start-Sleep -Seconds 3
                Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
            }
        }

        # Re-enforce Light Mode + stock Windows 11 Light Bloom wallpaper and notify all windows
        Set-ItemProperty -Path $pKey -Name 'AppsUseLightTheme'    -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $pKey -Name 'SystemUsesLightTheme' -Value 1 -Type DWord -Force
        $stockWall = 'C:\Windows\Web\Wallpaper\Windows\img0.jpg'
        if (-not (Test-Path $stockWall)) { $stockWall = '' }
        [R11UninstallNative]::SetWallpaperAndNotify($stockWall)
        Write-Output '[OK] Restored stock Windows 11 Light Mode (aero.theme) and default Bloom wallpaper.'
    } catch {
        Write-Output "[WARN] Silent aero.theme apply fallback: $($_.Exception.Message)"
        if (Test-Path 'C:\Windows\Resources\Themes\aero.theme') {
            Start-Process 'C:\Windows\Resources\Themes\aero.theme'
            Start-Sleep -Seconds 3
            Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
        }
    }
}

function Remove-Rectify11Fonts {
    $fontsReg = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts'
    $fontNames = @(
        'BackIcons (TrueType)',
        'Manrope ExtraLight (TrueType)',
        'Manrope Light (TrueType)',
        'Manrope Regular (TrueType)',
        'Manrope Medium (TrueType)',
        'Manrope SemiBold (TrueType)',
        'Manrope Bold (TrueType)',
        'Manrope ExtraBold (TrueType)',
        'Inter Light (TrueType)',
        'Inter Regular (TrueType)',
        'Inter Medium (TrueType)',
        'Inter SemiBold (TrueType)',
        'Inter Bold (TrueType)'
    )
    foreach ($fn in $fontNames) {
        Remove-ItemProperty -Path $fontsReg -Name $fn -ErrorAction SilentlyContinue
    }

    $lockedAny = $false
    foreach ($file in @(
        'BackIcons.ttf',
        'Manrope-ExtraLight.ttf', 'Manrope-Light.ttf', 'Manrope-Regular.ttf', 'Manrope-Medium.ttf', 'Manrope-SemiBold.ttf', 'Manrope-Bold.ttf', 'Manrope-ExtraBold.ttf',
        'Inter-Light.ttf', 'Inter-Regular.ttf', 'Inter-Medium.ttf', 'Inter-SemiBold.ttf', 'Inter-Bold.ttf'
    )) {
        $fp = Join-Path 'C:\Windows\Fonts' $file
        if (Test-Path $fp) {
            Remove-Item $fp -Force -ErrorAction SilentlyContinue
            if (Test-Path $fp) { $lockedAny = $true }
        }
    }
    if ($lockedAny) {
        Write-Output '[OK] Unregistered bundled fonts (in-use font files queued for pre-logon deletion).'
    } else {
        Write-Output '[OK] Removed bundled Manrope, Inter & BackIcons fonts cleanly.'
    }
    return $lockedAny
}

function Remove-DirectoryReliable([string]$path) {
    if (-not (Test-Path $path)) { return }
    for ($i = 0; $i -lt 5; $i++) {
        Remove-Item $path -Recurse -Force -ErrorAction SilentlyContinue
        if (-not (Test-Path $path)) { return }
        Start-Sleep -Milliseconds 600
    }
}

function Register-PostRebootCleanupTask([string]$userLocalAppData, [bool]$uninstallStdWindhawk = $false) {
    $cleanupCmd = 'C:\Windows\Temp\Rectify11Neo-Cleanup.cmd'
    $expCache   = Join-Path $userLocalAppData 'Microsoft\Windows\Explorer'
    $whLocal    = Join-Path $userLocalAppData 'WindhawkR11'
    $stdWhLine  = if ($uninstallStdWindhawk) {
        'if exist "C:\Program Files\Windhawk\uninstall.exe" "C:\Program Files\Windhawk\uninstall.exe" /S'
    } else { '' }
    $cmdBody = @"
@echo off
$stdWhLine
rd /s /q "C:\ProgramData\Rectify11Neo" >nul 2>&1
rd /s /q "$whLocal" >nul 2>&1
del /f /q "C:\Windows\System32\duires.dll" >nul 2>&1
del /f /q "C:\Windows\SysWOW64\duires.dll" >nul 2>&1
del /f /q "C:\Windows\System32\ImmersiveFontHandler.dll" >nul 2>&1
del /f /q "C:\Windows\SysWOW64\ImmersiveFontHandler.dll" >nul 2>&1
del /f /q "C:\Windows\System32\twinuifonts.dll" >nul 2>&1
del /f /q "C:\Windows\SysWOW64\twinuifonts.dll" >nul 2>&1
del /f /q "C:\Windows\Fonts\BackIcons.ttf" >nul 2>&1
del /f /q "C:\Windows\Fonts\Manrope-*.ttf" >nul 2>&1
del /f /q "C:\Windows\Fonts\Inter-*.ttf" >nul 2>&1
del /f /q "$expCache\iconcache*.db" >nul 2>&1
del /f /q "$expCache\thumbcache*.db" >nul 2>&1
schtasks /Delete /TN "Rectify11Neo-Cleanup" /F >nul 2>&1
del /f /q "%~f0" >nul 2>&1
"@
    Set-Content -Path $cleanupCmd -Value $cmdBody -Encoding ASCII
    $action    = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument "/c `"$cleanupCmd`""
    $trigger   = New-ScheduledTaskTrigger -AtStartup
    $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    $settings  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
    Register-ScheduledTask -TaskName 'Rectify11Neo-Cleanup' -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
    Write-Output '[OK] Scheduled silent pre-logon cleanup task (Rectify11Neo-Cleanup) for next reboot.'
}

try {
    # 1. Disable Portable Windhawk Startup Safely (NEVER live-unload windhawk.dll mid-session!)
    # Calling 'windhawk.exe -exit' or killing windhawk.exe while windhawk.dll is injected into
    # active processes triggers a 0xC0000005 unload crash on Windows 11 26300+, killing both
    # this script and desktop shell processes. Disabling startup + deferring Windhawk folder
    # deletion to a pre-logon SYSTEM startup task prevents all crashes and black screens.
    Write-Status 'Disabling Portable Windhawk & removing startup tasks...'
    Unregister-ScheduledTask -TaskName 'Rectify11Neo-Windhawk' -Confirm:$false -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName 'Rectify11Neo-ApplyTheme' -Confirm:$false -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'Rectify11NeoApplyTheme' -ErrorAction SilentlyContinue

    $uninstKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rectify11Neo'
    $installedStdWhByNeo = ((Get-ItemProperty -Path $uninstKey -Name 'InstalledWindhawkByNeo' -ErrorAction SilentlyContinue).InstalledWindhawkByNeo -eq 1)
    $stdWhUninstaller = 'C:\Program Files\Windhawk\uninstall.exe'
    $shouldRemoveStdWh = $installedStdWhByNeo -and (Test-Path $stdWhUninstaller)

    $whRunning = [bool](Get-Process -Name 'windhawk' -ErrorAction SilentlyContinue)
    if ($whRunning) {
        Write-Output '[OK] Disabled Windhawk logon task (deferring locked Windhawk folder cleanup to reboot so no apps crash).'
    } else {
        Write-Output '[OK] Windhawk is not running; startup tasks removed.'
    }

    # Remove Rectify11 Neo mod keys from Standard Windhawk (leaves user's own mods untouched)
    if (Test-Path 'HKLM:\SOFTWARE\Windhawk\Engine\Mods') {
        $neoMods = @(
            'icon-resource-redirect', 'uxtheme-hook', 'logon-logoff-shutdown-sounds',
            'windows-11-file-explorer-styler', 'windows-11-taskbar-styler',
            'local@r11-dark-titlebar', 'local@r11-mica-textfix', 'local@r11-browser-fix', 'local@r11-listfix'
        )
        foreach ($mid in $neoMods) {
            Remove-Item "HKLM:\SOFTWARE\Windhawk\Engine\Mods\$mid" -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item "HKLM:\SOFTWARE\Windhawk\Engine\ModsWritable\$mid" -Recurse -Force -ErrorAction SilentlyContinue
        }
        Write-Output '[OK] Removed Rectify11 Neo mod registrations from Standard Windhawk.'
    }

    # 2. Unregister Portable Nilesoft Shell
    Write-Status 'Unregistering Portable Nilesoft Shell...'
    $pShellExe = Join-Path $NeoDataRoot 'Shell\shell.exe'
    if (Test-Path $pShellExe) {
        Start-Process $pShellExe -ArgumentList '-u -s' -WindowStyle Hidden -Wait -ErrorAction SilentlyContinue
        Write-Output '[OK] Unregistered Portable Nilesoft Shell.'
    }

    # 3. Revert to Stock Windows 11 Light Theme (aero.theme), Default Bloom Wallpaper & Stock Colors
    Write-Status 'Restoring stock Windows 11 Light theme, wallpaper & colors...'
    Restore-StockWin11LightMode
    Restore-StockWin11Colors

    # 4. Restore Stock Segoe UI Typography, Cursors, FontSubstitutes & MMC Settings
    Write-Status 'Restoring Segoe UI font, stock cursors & registry settings...'
    $fontScript = Join-Path $PSScriptRoot 'Set-SystemFont.ps1'
    if (Test-Path $fontScript) {
        & $fontScript -FontPreset SegoeUI
    }
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes' -Name 'MS Shell Dlg' -Value 'Microsoft Sans Serif' -Force
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes' -Name 'MS Shell Dlg 2' -Value 'Tahoma' -Force
    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\SideBySide' -Name 'PreferExternalManifest' -Value 0 -Type DWord -Force
    Remove-Item 'C:\Windows\System32\mmc.exe.manifest' -Force -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Name 'C:\Windows\System32\mmc.exe' -ErrorAction SilentlyContinue
    Restore-StockWin11Cursors
    Restore-StockWin11Sounds

    # 5. Remove Rectify11 Neo Files, Fonts, Themes, Cursors, Shortcuts & Registry Entries
    Write-Status 'Removing Rectify11 Neo runtime, fonts, themes, cursors & wallpaper...'
    Stop-Process -Name 'MicaForEveryone.App' -Force -ErrorAction SilentlyContinue
    Stop-Process -Name 'Rectify11-Neo-ControlCenter' -Force -ErrorAction SilentlyContinue

    $needsPreLogonCleanup = $whRunning
    if (-not $whRunning) {
        Stop-Process -Name 'explorer' -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
        Remove-DirectoryReliable $NeoDataRoot
        Remove-DirectoryReliable (Join-Path $env:LOCALAPPDATA 'WindhawkR11')
        if (Test-Path $NeoDataRoot) { $needsPreLogonCleanup = $true }
    } else {
        foreach ($sub in @('Icons', 'Scripts', 'Rectify11-Neo-ControlCenter.exe', 'AppIcon.ico', 'ApplyPendingTheme.ps1')) {
            Remove-Item (Join-Path $NeoDataRoot $sub) -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    foreach ($dll in @('duires.dll', 'ImmersiveFontHandler.dll', 'twinuifonts.dll')) {
        foreach ($dir in @('C:\Windows\System32', 'C:\Windows\SysWOW64')) {
            $dp = Join-Path $dir $dll
            if (Test-Path $dp) {
                Remove-Item $dp -Force -ErrorAction SilentlyContinue
                if (Test-Path $dp) { $needsPreLogonCleanup = $true }
            }
        }
    }

    if (Remove-Rectify11Fonts) { $needsPreLogonCleanup = $true }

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
    Remove-Item 'C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Rectify11 Neo Control Center.lnk' -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Control Center.lnk') -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Rectify11 Neo Control Center.lnk') -Force -ErrorAction SilentlyContinue

    $ccGuid = '{8F4B9A21-3C7D-4E5A-9B12-6D1E4F8C1101}'
    Remove-Item "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\ControlPanel\NameSpace\$ccGuid" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item "HKLM:\SOFTWARE\Classes\CLSID\$ccGuid" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rectify11Neo' -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item 'HKCU:\Software\Rectify11Neo' -Recurse -Force -ErrorAction SilentlyContinue

    if ($shouldRemoveStdWh -and (-not $whRunning)) {
        Start-Process -FilePath $stdWhUninstaller -ArgumentList '/S' -Wait -ErrorAction SilentlyContinue
        Write-Output '[OK] Uninstalled Standard Windhawk (installed by Rectify11 Neo).'
        $shouldRemoveStdWh = $false
    } elseif ($shouldRemoveStdWh) {
        $needsPreLogonCleanup = $true
        Write-Output '[OK] Queued Standard Windhawk silent uninstall for next reboot.'
    }

    if ($needsPreLogonCleanup) {
        Register-PostRebootCleanupTask $env:LOCALAPPDATA $shouldRemoveStdWh
    }
    Write-Output '[OK] Removed all Rectify11 Neo files, Control Center, themes, helper DLLs, fonts, cursors & wallpaper.'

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

    # 7. Clear Icon Cache & Restart Explorer (only if Explorer was stopped)
    if (-not $whRunning) {
        Write-Status 'Clearing icon cache & restarting Explorer...'
        $expCache = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Explorer'
        Get-ChildItem $expCache -Filter 'iconcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        Get-ChildItem $expCache -Filter 'thumbcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        Start-Process 'explorer.exe'
    } else {
        Write-Status 'Finalizing uninstall (restart required to complete cleanup)...'
    }

    Write-Status 'Stock Windows 11 restored.'
    Write-Output '[DONE] Rectify11 Neo uninstalled cleanly. Restart your PC to complete cleanup.'
}
finally {
    Stop-Transcript | Out-Null
}
exit 0
