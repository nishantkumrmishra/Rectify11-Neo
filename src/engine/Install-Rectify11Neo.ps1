<#
.SYNOPSIS
    Rectify11 Neo — Modular, Non-Destructive, 100% Offline Windows 11 Refinement Engine.
#>
[CmdletBinding()]
param(
    [switch]$CreateRestorePoint,
    [switch]$InstallSecureUxTheme,
    [switch]$InstallThemes,
    [switch]$InstallWindhawkAndIcons,
    [switch]$InstallMicaForEveryone,
    [switch]$InstallNilesoftShell,
    [switch]$InstallExtras,
    [switch]$InstallSounds,
    [switch]$EnableDarkTitlebars,
    [switch]$EnableTranslucentTaskbar,
    [switch]$EnableExplorerMicaBar,
    [switch]$ShowWindhawkTray,
    [ValidateSet('Standard', 'Portable')]
    [string]$WindhawkMode = 'Standard',
    [switch]$StageCompanionMods,
    [switch]$EnableMicaTextFix,
    [switch]$EnableBrowserFix,
    [switch]$EnableListFix,
    [switch]$CleanContextMenu,
    [switch]$CreateDesktopShortcut,
    [ValidateSet('Rectify11NeoDark', 'Rectify11NeoLight', 'Rectify11NeoBlack', 'Rectify11NeoColorized', 'Rectify11NeoRedux', 'None')]
    [string]$ApplyTheme = 'Rectify11NeoDark',
    [ValidateSet('Manrope', 'Inter', 'SegoeUI', 'SegoeUIVariable', 'Bahnschrift', 'KeepCurrent')]
    [string]$SystemFont = 'Manrope',
    [ValidateSet('Compact', 'Medium', 'Wide')]
    [string]$ContextMenuSize = 'Wide',
    [ValidateSet('Balanced', 'Ultra', 'Power', 'Classic')]
    [string]$ContextMenuPreset = 'Balanced',
    [ValidateSet('Acrylic', 'Blur', 'Transparent', 'Solid')]
    [string]$ContextMenuMaterial = 'Acrylic',
    [ValidateSet('Auto', 'NeutralDark', 'OledBlack', 'MidnightBlue', 'SlateGray')]
    [string]$ContextMenuTint = 'Auto',
    [ValidateRange(55, 100)]
    [int]$ContextMenuOpacity = 88,
    [ValidateSet('Dark', 'Light', 'Default')]
    [string]$CursorScheme = 'Dark',
    [ValidateSet('RectiDark', 'Recti0', 'Default')]
    [string]$SoundScheme = 'RectiDark',
    [switch]$InstallAll,
    [switch]$NoRestartExplorer
)

$ErrorActionPreference = 'Continue'

$anySelected = $CreateRestorePoint -or $InstallSecureUxTheme -or $InstallThemes -or $InstallWindhawkAndIcons -or
               $InstallMicaForEveryone -or $InstallNilesoftShell -or $InstallExtras -or $InstallSounds -or $EnableDarkTitlebars -or
               $EnableTranslucentTaskbar -or $EnableExplorerMicaBar -or $StageCompanionMods -or
               $EnableMicaTextFix -or $EnableBrowserFix -or $EnableListFix -or $CleanContextMenu -or $CreateDesktopShortcut
if ($InstallAll -or -not $anySelected) {
    $CreateRestorePoint       = $true
    $InstallSecureUxTheme     = $true
    $InstallThemes            = $true
    $InstallWindhawkAndIcons  = $true
    $InstallMicaForEveryone   = $true
    $InstallNilesoftShell     = $true
    $InstallExtras            = $true
    $InstallSounds            = $true
    $EnableDarkTitlebars      = $true
    $EnableTranslucentTaskbar = $true
    $EnableExplorerMicaBar  = $true
    $StageCompanionMods       = $true
    $EnableMicaTextFix        = $true
    $EnableBrowserFix         = $true
    $EnableListFix            = $true
    $CleanContextMenu         = $true
    $CreateDesktopShortcut    = $true
} elseif ($StageCompanionMods -and (-not $EnableMicaTextFix) -and (-not $EnableBrowserFix) -and (-not $EnableListFix)) {
    $EnableMicaTextFix = $true
    $EnableBrowserFix  = $true
    $EnableListFix     = $true
}

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Error 'Administrator privileges are required. Please run Rectify11 Neo as Administrator.'
    exit 1
}

$RootDir      = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$TempExtract  = $null
$PayloadDir   = Join-Path $RootDir 'payload'
$ConfigsDir   = Join-Path $RootDir 'configs'
$NeoDataRoot  = 'C:\ProgramData\Rectify11Neo'
$NeoIconsDir  = Join-Path $NeoDataRoot 'Icons'
$NeoWhDir     = Join-Path $NeoDataRoot 'Windhawk'
$NeoShellDir  = Join-Path $NeoDataRoot 'Shell'
$installedWindhawkByNeo = $false
$LogFile      = Join-Path $env:TEMP 'Rectify11-Neo-Install.log'
Start-Transcript -Path $LogFile -Force | Out-Null

function Write-Status([string]$msg) {
    Write-Output "[STATUS] $msg"
}

# Fallback extraction if invoked beside loose Payload.7z
if (-not (Test-Path $PayloadDir)) {
    $arc = Join-Path $RootDir 'Payload.7z'
    $z7  = if (Test-Path "$RootDir\7z.exe") { "$RootDir\7z.exe" } else { "$RootDir\tools\7zip\7z.exe" }
    if ((Test-Path $arc) -and (Test-Path $z7)) {
        $TempExtract = Join-Path $env:TEMP ('Rectify11Neo_Stage_' + [Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $TempExtract -Force | Out-Null
        Write-Status 'Unpacking release archive...'
        & $z7 x "$arc" "-o$TempExtract" -y | Out-Null
        $PayloadDir = Join-Path $TempExtract 'payload'
        $ConfigsDir = Join-Path $TempExtract 'configs'
        Write-Output '[OK] Unpacked Payload.7z to temporary workspace.'
    } else {
        Write-Error "Neither payload\ nor Payload.7z was found in $RootDir."
        Stop-Transcript | Out-Null
        exit 1
    }
}

function Apply-SmoothDarkSysColors {
    $k = 'HKCU:\Control Panel\Colors'
    Set-ItemProperty -Path $k -Name 'Window'      -Value '32 32 32'    -Force
    Set-ItemProperty -Path $k -Name 'ButtonFace'  -Value '32 32 32'    -Force
    Set-ItemProperty -Path $k -Name 'Menu'        -Value '38 38 38'    -Force
    Set-ItemProperty -Path $k -Name 'WindowText'  -Value '240 240 240' -Force
    Set-ItemProperty -Path $k -Name 'ButtonText'  -Value '255 255 255' -Force
    Set-ItemProperty -Path $k -Name 'MenuText'    -Value '240 240 240' -Force
    Write-Output '[OK] Applied smooth #202020 dark Win32 system colors.'
}

function Set-WindowsThemeMode([bool]$darkMode, [string]$wallpaperPath) {
    $pKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    New-Item -Path $pKey -Force | Out-Null
    $val = if ($darkMode) { 0 } else { 1 }
    Set-ItemProperty -Path $pKey -Name 'AppsUseLightTheme'    -Value $val -Type DWord -Force
    Set-ItemProperty -Path $pKey -Name 'SystemUsesLightTheme' -Value $val -Type DWord -Force
    Set-ItemProperty -Path $pKey -Name 'EnableTransparency'   -Value 1 -Type DWord -Force
    try {
        if (-not ('R11NativeNotify' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class R11NativeNotify {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr res);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, string pvParam, uint fWinIni);
}
'@
        }
        $outRes = [UIntPtr]::Zero
        [R11NativeNotify]::SendMessageTimeout([IntPtr]0xFFFF, 0x001A, [UIntPtr]::Zero, 'ImmersiveColorSet', 2, 2000, [ref]$outRes) | Out-Null
        if ($wallpaperPath -and (Test-Path $wallpaperPath)) {
            [R11NativeNotify]::SystemParametersInfo(0x0014, 0, $wallpaperPath, 3) | Out-Null
        }
    } catch {}
    $modeLabel = if ($darkMode) { 'Dark Mode (AppsUseLightTheme=0)' } else { 'Light Mode (AppsUseLightTheme=1)' }
    Write-Output "[OK] Switched Windows to $modeLabel."
}

function Register-PortableWindhawkTask([string]$whExePath) {
    $taskName  = 'Rectify11Neo-Windhawk'
    $action    = New-ScheduledTaskAction -Execute $whExePath -Argument '-tray-only' -WorkingDirectory (Split-Path -Parent $whExePath)
    $trigger   = New-ScheduledTaskTrigger -AtLogOn
    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Highest
    $settings  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
    Write-Output "[OK] Registered silent logon Scheduled Task: $taskName"
}

try {
    # Safety Guard: Block stacking SecureUxTheme over UltraUXThemePatcher
    if ($InstallSecureUxTheme) {
        $ultra = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
                 Where-Object { $_.DisplayName -match 'UltraUXThemePatcher' }
        if ($ultra) {
            Write-Error 'BLOCKING CONFLICT: UltraUXThemePatcher is installed. Uninstall it & reboot first.'
            exit 2
        }
    }

    $acLnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'AccentColorizer.lnk'
    if (Test-Path $acLnk) { Remove-Item $acLnk -Force -ErrorAction SilentlyContinue; Write-Output '[FIX] Removed AccentColorizer startup entry.' }

    # Official Rectify11 v3/v4 auto-heal: remove dead leftover files, startup keys & duplicate uninstall entries
    $runKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run'
    $asdfVal = (Get-ItemProperty -Path $runKey -Name 'ASDF' -ErrorAction SilentlyContinue).ASDF
    if ($asdfVal -and ($asdfVal -match 'AccentColorizer')) {
        Stop-Process -Name 'AccentColorizer' -Force -ErrorAction SilentlyContinue
        Remove-ItemProperty -Path $runKey -Name 'ASDF' -ErrorAction SilentlyContinue
        Write-Output '[FIX] Removed legacy Official Rectify11 AccentColorizer (Run\ASDF) entry.'
    }
    if (Test-Path 'C:\Windows\Rectify11') {
        Write-Status 'Cleaning legacy Official Rectify11 leftovers...'
        Stop-Process -Name 'AccentColorizer' -Force -ErrorAction SilentlyContinue
        Remove-Item 'C:\Windows\Rectify11' -Recurse -Force -ErrorAction SilentlyContinue
        if (-not (Test-Path 'C:\Windows\Rectify11')) {
            Write-Output '[FIX] Removed leftover C:\Windows\Rectify11 directory.'
        } else {
            Write-Output '[WARN] Partially cleaned C:\Windows\Rectify11 (some files were in use).'
        }
    }
    if (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rectify') {
        Remove-Item 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rectify' -Recurse -Force -ErrorAction SilentlyContinue
        Write-Output '[FIX] Removed leftover Official Rectify11 uninstall entry.'
    }
    if (Test-Path 'C:\Windows\segoe_r11.ttf') {
        Remove-Item 'C:\Windows\segoe_r11.ttf' -Force -ErrorAction SilentlyContinue
        Write-Output '[FIX] Removed leftover C:\Windows\segoe_r11.ttf.'
    }

    # Clear any pending post-uninstall cleanup tasks so a fresh install is never wiped on next boot
    Unregister-ScheduledTask -TaskName 'Rectify11Neo-Cleanup' -Confirm:$false -ErrorAction SilentlyContinue
    Remove-Item 'C:\Windows\Temp\Rectify11Neo-Cleanup.cmd' -Force -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName 'Clean-R11V4-PostReboot' -Confirm:$false -ErrorAction SilentlyContinue
    Remove-Item 'C:\Windows\Temp\Clean-R11V4-PostReboot.cmd' -Force -ErrorAction SilentlyContinue

    New-Item -ItemType Directory -Path $NeoDataRoot -Force | Out-Null
    $rebootNeeded = $false

    $realBuild = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -ErrorAction SilentlyContinue).CurrentBuildNumber
    Write-Output "Rectify11 Neo Installer (Standalone Offline Engine)"
    Write-Output "Windows Build  : $realBuild"
    Write-Output "Runtime Root   : $NeoDataRoot"

    # 1. System Restore Point
    if ($CreateRestorePoint) {
        Write-Status 'Creating System Restore Point...'
        try {
            Enable-ComputerRestore -Drive 'C:\' -ErrorAction SilentlyContinue
            Checkpoint-Computer -Description 'Before Rectify11 Neo' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop
            Write-Output '[OK] System Restore Point created.'
        } catch {
            Write-Output "[WARN] Restore point skipped: $($_.Exception.Message)"
        }
    }

    # 2. SecureUxTheme 4.0 (Auto-heal legacy SecureUxTheme v3.x leftovers so MSI never fails with Error 1603)
    if ($InstallSecureUxTheme) {
        Write-Status 'Installing SecureUxTheme 4.0...'
        $suxMsi = Join-Path $PayloadDir 'SecureUxTheme\SecureUxTheme_x64.msi'

        # Clean up legacy SecureUxTheme v3.x (SecureUxTheme.dll + stale IFEO GlobalFlag/VerifierDlls)
        # Left behind by official Rectify11 v3.x / v4.2 Beta uninstallers; blocks SecureUxTheme 4.0 MSI with 1603!
        $legacySuxPaths = @(
            'C:\Windows\System32\SecureUxTheme.dll',
            'C:\Windows\SysWOW64\SecureUxTheme.dll'
        )
        $hadLegacySux = $false
        foreach ($exeName in @('winlogon.exe', 'LogonUI.exe', 'SystemSettings.exe', 'explorer.exe', 'rundll32.exe')) {
            $ifeoKey = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\$exeName"
            if (Test-Path $ifeoKey) {
                $ifeoProps = Get-ItemProperty -Path $ifeoKey -ErrorAction SilentlyContinue
                $vDlls = [string]$ifeoProps.VerifierDlls
                $gFlag = $ifeoProps.GlobalFlag
                $hasLegacyRef = ($vDlls -match '(?i)(^|[\s,;])SecureUxTheme\.dll([\s,;]|$)')
                $hasOrphanFlag = ((-not (Test-Path 'C:\Windows\System32\SecureUxTheme4.dll')) -and ($gFlag -eq 256) -and ([string]::IsNullOrWhiteSpace($vDlls)))
                if ($hasLegacyRef -or $hasOrphanFlag) {
                    if ($hasLegacyRef) {
                        Remove-ItemProperty -Path $ifeoKey -Name 'VerifierDlls' -ErrorAction SilentlyContinue
                    }
                    if ($gFlag -eq 256) {
                        Remove-ItemProperty -Path $ifeoKey -Name 'GlobalFlag' -ErrorAction SilentlyContinue
                    }
                    $hadLegacySux = $true
                    Write-Output "[FIX] Cleared legacy SecureUxTheme v3 IFEO hook on $exeName."
                }
            }
        }
        foreach ($oldDll in $legacySuxPaths) {
            if (Test-Path $oldDll) {
                $hadLegacySux = $true
                Remove-Item $oldDll -Force -ErrorAction SilentlyContinue
                if (Test-Path $oldDll) {
                    # In-use by winlogon.exe: rename out of the MSI's AppSearch path and delete on next reboot
                    $bakDll = "$oldDll.r11neo_old"
                    Remove-Item $bakDll -Force -ErrorAction SilentlyContinue
                    try {
                        Move-Item -Path $oldDll -Destination $bakDll -Force -ErrorAction Stop
                        if (-not ('R11PendingDel' -as [type])) {
                            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class R11PendingDel {
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool MoveFileExW(string src, string dst, int flags);
}
'@
                        }
                        [R11PendingDel]::MoveFileExW($bakDll, $null, 4) | Out-Null # MOVEFILE_DELAY_UNTIL_REBOOT
                        Write-Output "[FIX] Moved locked legacy $oldDll aside (queued for deletion on reboot)."
                    } catch {
                        Write-Output "[WARN] Could not remove or move legacy ${oldDll}: $($_.Exception.Message)"
                    }
                } else {
                    Write-Output "[FIX] Removed legacy SecureUxTheme v3 DLL: $oldDll"
                }
            }
        }
        if ($hadLegacySux) { $rebootNeeded = $true }

        if (Test-Path 'C:\Windows\System32\SecureUxTheme4.dll') {
            Write-Output '[OK] SecureUxTheme 4.0 is already installed.'
        } elseif (Test-Path $suxMsi) {
            $suxLog = Join-Path $env:TEMP 'Rectify11-Neo-SecureUxTheme.log'
            $p = Start-Process 'msiexec.exe' -ArgumentList "/i `"$suxMsi`" /qn /norestart /l*v `"$suxLog`"" -Wait -PassThru
            if (($p.ExitCode -eq 0 -or $p.ExitCode -eq 3010) -and (Test-Path 'C:\Windows\System32\SecureUxTheme4.dll')) {
                $rebootNeeded = $true
                Write-Output "[OK] SecureUxTheme 4.0 installed (exit code $($p.ExitCode))."
            } else {
                Write-Output "[ERROR] SecureUxTheme 4.0 MSI failed (exit code $($p.ExitCode)). Check $suxLog"
                if (Test-Path 'C:\Windows\System32\SecureUxTheme.dll') {
                    Write-Output '[ERROR] Legacy C:\Windows\System32\SecureUxTheme.dll is still present and blocked v4.0.'
                }
                $rebootNeeded = $true
            }
        }
    }

    # 3. Visual Styles (Unified Dark-Only Rectify11 Neo Themes)
    if ($InstallThemes) {
        Write-Status 'Installing Rectify11 Neo dark themes...'
        $themesSrc = Join-Path $PayloadDir 'Themes'
        $themesDst = 'C:\Windows\Resources\Themes'
        if (Test-Path $themesSrc) {
            Get-ChildItem $themesSrc -Directory | ForEach-Object {
                Copy-Item $_.FullName -Destination (Join-Path $themesDst $_.Name) -Recurse -Force
            }
            Get-ChildItem $themesSrc -Filter '*.theme' | Copy-Item -Destination $themesDst -Force
            Get-ChildItem $themesDst -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
            Write-Output '[OK] All dark themes installed and unblocked.'
        }
    }

    # 4. System32 DLLs + BackIcons.ttf + Pre-Patched Icons + Portable Windhawk
    if ($InstallWindhawkAndIcons) {
        Write-Status 'Deploying Portable Windhawk & patched icons...'

        $sys32Src = Join-Path $PayloadDir 'System32'
        if (Test-Path $sys32Src) {
            Get-ChildItem $sys32Src -Filter '*.dll' | ForEach-Object {
                Copy-Item $_.FullName -Destination 'C:\Windows\System32\' -Force
                Copy-Item $_.FullName -Destination 'C:\Windows\SysWOW64\' -Force
            }
            Write-Output '[OK] Installed helper DLLs to System32 & SysWOW64.'
        }
        $backIcons = Join-Path $PayloadDir 'Fonts\BackIcons.ttf'
        if (Test-Path $backIcons) {
            Copy-Item $backIcons 'C:\Windows\Fonts\BackIcons.ttf' -Force
            New-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts' -Name 'BackIcons (TrueType)' -Value 'BackIcons.ttf' -PropertyType String -Force | Out-Null
            Write-Output '[OK] Installed and registered BackIcons.ttf.'
        }

        $iconsSrc = Join-Path $PayloadDir 'Icons'
        if (Test-Path $iconsSrc) {
            New-Item -ItemType Directory -Path $NeoIconsDir -Force | Out-Null
            Copy-Item "$iconsSrc\*" -Destination $NeoIconsDir -Recurse -Force
            # Ensure theme.ini never has a UTF-8 BOM (breaks Win32 GetPrivateProfileSectionW in Resource Redirect!)
            $liveThemeIni = Join-Path $NeoIconsDir 'theme.ini'
            if (Test-Path $liveThemeIni) {
                $iniTxt = [System.IO.File]::ReadAllText($liveThemeIni, [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText($liveThemeIni, $iniTxt, (New-Object System.Text.UTF8Encoding($false)))
            }
            Get-ChildItem $NeoIconsDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
            Write-Output "[OK] Deployed pre-patched icons to $NeoIconsDir"
        }

        $portableWhSrc  = Join-Path $PayloadDir 'Portable\Windhawk'
        $stdWhSetup     = Join-Path $PayloadDir 'Windhawk\windhawk_setup.exe'
        $stdWhExe       = 'C:\Program Files\Windhawk\windhawk.exe'
        $hasStdWindhawk = Test-Path $stdWhExe

        # Prefer real non-portable Standard Windhawk 2.0 Beta when selected (visible tray icon, UI, Ctrl+Win+W toolkit)
        if ((-not $hasStdWindhawk) -and ($WindhawkMode -eq 'Standard') -and (Test-Path $stdWhSetup)) {
            Write-Status 'Installing Windhawk 2.0 Beta (Standard)...'
            Unregister-ScheduledTask -TaskName 'Rectify11Neo-Windhawk' -Confirm:$false -ErrorAction SilentlyContinue
            Unblock-File $stdWhSetup -ErrorAction SilentlyContinue
            $whProc = Start-Process -FilePath $stdWhSetup -ArgumentList '/S /STANDARD /D=C:\Program Files\Windhawk' -Wait -PassThru -ErrorAction SilentlyContinue
            Start-Sleep -Seconds 2
            if (Test-Path $stdWhExe) {
                $hasStdWindhawk = $true
                $installedWindhawkByNeo = $true
                Write-Output "[OK] Installed Standard Windhawk 2.0 Beta at C:\Program Files\Windhawk (exit $($whProc.ExitCode))."
            } else {
                Write-Output "[WARN] Standard Windhawk 2.0 Beta install did not complete (exit $($whProc.ExitCode)) — falling back to bundled Portable Windhawk 1.7.3."
            }
        }

        if ((-not $hasStdWindhawk) -and (Test-Path "$portableWhSrc\windhawk.exe")) {
            $whAlreadyRunning = [bool](Get-Process -Name 'windhawk' -ErrorAction SilentlyContinue)
            New-Item -ItemType Directory -Path $NeoWhDir -Force | Out-Null
            if ($whAlreadyRunning) {
                # Never call 'windhawk.exe -exit' mid-session (avoids windhawk.dll live-unload crash on Windows 11 26300+).
                # Update unlocked config/mod files in place and require a restart to refresh running engine binaries.
                Copy-Item "$portableWhSrc\*" -Destination $NeoWhDir -Recurse -Force -ErrorAction SilentlyContinue
                $rebootNeeded = $true
            } else {
                Copy-Item "$portableWhSrc\*" -Destination $NeoWhDir -Recurse -Force
            }
            Get-ChildItem $NeoWhDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue

            $tbIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\windows-11-taskbar-styler.ini'
            if (Test-Path $tbIni) {
                $tbVal = if ($EnableTranslucentTaskbar) { 'Disabled=0' } else { 'Disabled=1' }
                Set-Content $tbIni -Value ((Get-Content $tbIni -Raw) -replace 'Disabled=\d+', $tbVal) -Encoding Unicode
            }
            $exIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\windows-11-file-explorer-styler.ini'
            if (Test-Path $exIni) {
                $exVal = if ($EnableExplorerMicaBar) { 'Disabled=0' } else { 'Disabled=1' }
                Set-Content $exIni -Value ((Get-Content $exIni -Raw) -replace 'Disabled=\d+', $exVal) -Encoding Unicode
            }
            $dtIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\local@r11-dark-titlebar.ini'
            if (Test-Path $dtIni) {
                $dtVal = if ($EnableDarkTitlebars) { 'Disabled=0' } else { 'Disabled=1' }
                Set-Content $dtIni -Value ((Get-Content $dtIni -Raw) -replace 'Disabled=\d+', $dtVal) -Encoding Unicode
            }
            $sndIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\logon-logoff-shutdown-sounds.ini'
            if (Test-Path $sndIni) {
                $sndVal = if ($InstallSounds) { 'Disabled=0' } else { 'Disabled=1' }
                Set-Content $sndIni -Value ((Get-Content $sndIni -Raw) -replace 'Disabled=\d+', $sndVal) -Encoding Unicode
            }
            if (($EnableMicaTextFix -or $EnableBrowserFix -or $EnableListFix) -and (Test-Path (Join-Path $PayloadDir 'WindhawkMods'))) {
                Copy-Item (Join-Path $PayloadDir 'WindhawkMods\*.wh.cpp') "$NeoWhDir\AppData\ModsSource\" -Force
            }
            $companionMap = @{
                'local@r11-mica-textfix' = $EnableMicaTextFix
                'local@r11-browser-fix'  = $EnableBrowserFix
                'local@r11-listfix'      = $EnableListFix
            }
            foreach ($cid in $companionMap.Keys) {
                $cIni = Join-Path $NeoWhDir "AppData\Engine\Mods\$cid.ini"
                if (Test-Path $cIni) {
                    $cVal = if ($companionMap[$cid]) { 'Disabled=0' } else { 'Disabled=1' }
                    Set-Content $cIni -Value ((Get-Content $cIni -Raw) -replace 'Disabled=\d+', $cVal) -Encoding Unicode
                }
            }
            $whSettingsIni = Join-Path $NeoWhDir 'AppData\settings.ini'
            if (Test-Path $whSettingsIni) {
                $hasWhUi = [bool](Get-ChildItem (Join-Path $NeoWhDir 'UI') -Filter '*.exe' -ErrorAction SilentlyContinue | Select-Object -First 1)
                $hideTrayVal = if ($ShowWindhawkTray -and $hasWhUi) { 0 } else { 1 }
                if ($ShowWindhawkTray -and (-not $hasWhUi)) {
                    Write-Output '[NOTE] Windhawk UI is not bundled in offline headless mode; keeping tray icon hidden.'
                }
                $sTxt = Get-Content $whSettingsIni -Raw
                if ($sTxt -match '(?m)^HideTrayIcon=\d+') {
                    $sTxt = $sTxt -replace '(?m)^HideTrayIcon=\d+', "HideTrayIcon=$hideTrayVal"
                } else {
                    $sTxt += "`r`nHideTrayIcon=$hideTrayVal"
                }
                if (-not $hasWhUi) {
                    if ($sTxt -match '(?m)^DontAutoShowToolkit=\d+') {
                        $sTxt = $sTxt -replace '(?m)^DontAutoShowToolkit=\d+', 'DontAutoShowToolkit=1'
                    } else {
                        $sTxt += "`r`nDontAutoShowToolkit=1"
                    }
                    if ($sTxt -match '(?m)^ModTasksDialogDelay=\d+') {
                        $sTxt = $sTxt -replace '(?m)^ModTasksDialogDelay=\d+', 'ModTasksDialogDelay=3600000'
                    } else {
                        $sTxt += "`r`nModTasksDialogDelay=3600000"
                    }
                }
                Set-Content $whSettingsIni -Value ($sTxt.TrimEnd() + "`r`n") -Encoding Unicode
            }

            Register-PortableWindhawkTask "$NeoWhDir\windhawk.exe"
            if (-not $whAlreadyRunning) {
                Start-Process "$NeoWhDir\windhawk.exe" -ArgumentList '-tray-only' -WorkingDirectory $NeoWhDir
            }
            Write-Output "[OK] Portable Windhawk deployed & configured at $NeoWhDir"
        } elseif ($hasStdWindhawk) {
            Write-Output '[INFO] Existing Standard Windhawk detected — merging all precompiled mods & settings cleanly.'
            $pModsRoot = "$portableWhSrc\AppData\Engine\Mods"
            if (Test-Path $pModsRoot) {
                foreach ($arch in @('32', '64')) {
                    if (Test-Path "$pModsRoot\$arch") {
                        Copy-Item "$pModsRoot\$arch\*" "C:\ProgramData\Windhawk\Engine\Mods\$arch\" -Force -ErrorAction SilentlyContinue
                    }
                }
                if (Test-Path "$portableWhSrc\AppData\ModsSource") {
                    New-Item -ItemType Directory -Path 'C:\ProgramData\Windhawk\ModsSource' -Force | Out-Null
                    Copy-Item "$portableWhSrc\AppData\ModsSource\*.wh.cpp" 'C:\ProgramData\Windhawk\ModsSource\' -Force -ErrorAction SilentlyContinue
                }
                # Import every bundled mod .ini ([Mod] + [Settings]) into HKLM:\SOFTWARE\Windhawk\Engine\Mods\<modId>
                $companionModIds = @('local@r11-mica-textfix', 'local@r11-browser-fix', 'local@r11-listfix')
                $dwordKeys = @(
                    'Disabled', 'SettingsChangeTime', 'disableThumbnails', 'allResourceRedirect',
                    'explorerFrameContainerHeight', 'clickThroughTaskbar', 'cpanelFix', 'preventSettings',
                    'enabled', 'fixDarkDialogs', 'fixMsiInstallers', 'fixDisabledEmboss', 'cleanWin32Menus',
                    'fixExplorerNavPaneMica', 'fixBrandingBanner', 'preserveFileDialogs',
                    'fixPaleBlueHighlights', 'fixGdiPlusFills'
                )
                Get-ChildItem $pModsRoot -Filter '*.ini' | ForEach-Object {
                    $modId = $_.BaseName
                    if ($modId -eq 'windows-11-taskbar-styler' -and (-not $EnableTranslucentTaskbar)) { return }
                    if ($modId -eq 'windows-11-file-explorer-styler' -and (-not $EnableExplorerMicaBar)) { return }
                    if ($modId -eq 'local@r11-dark-titlebar' -and (-not $EnableDarkTitlebars)) { return }
                    if ($modId -eq 'logon-logoff-shutdown-sounds' -and (-not $InstallSounds)) { return }
                    if ($modId -eq 'local@r11-mica-textfix' -and (-not $EnableMicaTextFix)) { return }
                    if ($modId -eq 'local@r11-browser-fix' -and (-not $EnableBrowserFix)) { return }
                    if ($modId -eq 'local@r11-listfix' -and (-not $EnableListFix)) { return }
                    $modReg = "HKLM:\SOFTWARE\Windhawk\Engine\Mods\$modId"
                    $setReg = "$modReg\Settings"
                    New-Item -Path $modReg, $setReg -Force | Out-Null
                    $section = ''
                    foreach ($rawLine in (Get-Content $_.FullName)) {
                        $line = $rawLine.Trim()
                        if (-not $line -or $line.StartsWith(';')) { continue }
                        if ($line -match '^\[(.+)\]$') { $section = $Matches[1]; continue }
                        $eq = $line.IndexOf('=')
                        if ($eq -lt 1) { continue }
                        $k = $line.Substring(0, $eq)
                        $v = $line.Substring($eq + 1)
                        $targetKey = if ($section -eq 'Settings') { $setReg } else { $modReg }
                        if (($k -in $dwordKeys) -and ($v -match '^\d+$')) {
                            Set-ItemProperty -Path $targetKey -Name $k -Value ([int]$v) -Type DWord
                        } else {
                            Set-ItemProperty -Path $targetKey -Name $k -Value $v -Type String
                        }
                    }
                    # Sanitize dangerous official Rectify11 v4.2 settings (svchost.exe injection & legacy themeFolder)
                    if ($modId -eq 'icon-resource-redirect') {
                        Remove-ItemProperty -Path $modReg -Name 'IncludeCustom' -ErrorAction SilentlyContinue
                        Set-ItemProperty -Path $setReg -Name 'themeFolder' -Value '' -Type String -Force
                        Set-ItemProperty -Path $setReg -Name 'allResourceRedirect' -Value 0 -Type DWord -Force
                    }
                }
                # Import bundled ModsWritable [SymbolCache] entries so matching builds resolve offline in 0ms
                $pMwRoot = "$portableWhSrc\AppData\Engine\ModsWritable"
                if (Test-Path $pMwRoot) {
                    Get-ChildItem $pMwRoot -Filter '*.ini' | ForEach-Object {
                        $modId = $_.BaseName
                        $cacheReg = "HKLM:\SOFTWARE\Windhawk\Engine\ModsWritable\$modId\SymbolCache"
                        New-Item -Path $cacheReg -Force | Out-Null
                        $inSym = $false
                        foreach ($rawLine in (Get-Content $_.FullName)) {
                            $line = $rawLine.Trim()
                            if (-not $line -or $line.StartsWith(';')) { continue }
                            if ($line -match '^\[(.+)\]$') { $inSym = ($Matches[1] -eq 'SymbolCache'); continue }
                            if (-not $inSym) { continue }
                            $eq = $line.IndexOf('=')
                            if ($eq -lt 1) { continue }
                            $k = $line.Substring(0, $eq)
                            $v = $line.Substring($eq + 1)
                            $existing = (Get-ItemProperty -Path $cacheReg -Name $k -ErrorAction SilentlyContinue).$k
                            if (-not $existing -or ($existing -match '^error:')) {
                                Set-ItemProperty -Path $cacheReg -Name $k -Value $v -Type String -Force
                            }
                        }
                    }
                    Write-Output '[OK] Imported pre-cached Windhawk symbol offsets into Standard Windhawk.'
                }
                if ($installedWindhawkByNeo) {
                    New-Item -Path 'HKLM:\SOFTWARE\Windhawk\Settings' -Force | Out-Null
                    $stdHideTray = if ($ShowWindhawkTray) { 0 } else { 1 }
                    Set-ItemProperty -Path 'HKLM:\SOFTWARE\Windhawk\Settings' -Name 'HideTrayIcon' -Value $stdHideTray -Type DWord -Force
                }
                $rebootNeeded = $true
                Write-Output '[OK] Merged all Rectify11 Neo mods & settings into Standard Windhawk (restart to activate).'
            }
            if ($StageCompanionMods -and (Test-Path (Join-Path $PayloadDir 'WindhawkMods'))) {
                New-Item -ItemType Directory -Path 'C:\ProgramData\Windhawk\ModsSource' -Force | Out-Null
                Copy-Item (Join-Path $PayloadDir 'WindhawkMods\*.wh.cpp') 'C:\ProgramData\Windhawk\ModsSource\' -Force
            }
        }
    }

    # 5. Portable Nilesoft Shell
    if ($InstallNilesoftShell) {
        Write-Status 'Setting up Acrylic context menu (Nilesoft Shell)...'
        $portableShellSrc = Join-Path $PayloadDir 'Portable\Shell'
        if (Test-Path "$portableShellSrc\shell.exe") {
            if (Test-Path 'C:\Program Files\Nilesoft Shell\shell.exe') {
                Start-Process 'C:\Program Files\Nilesoft Shell\shell.exe' -ArgumentList '-u -s' -Wait -ErrorAction SilentlyContinue
            }
            New-Item -ItemType Directory -Path $NeoShellDir -Force | Out-Null
            Copy-Item "$portableShellSrc\*" -Destination $NeoShellDir -Recurse -Force
            Get-ChildItem $NeoShellDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
            $nsCfgDir = Join-Path $ConfigsDir 'nilesoft'
            if (Test-Path "$nsCfgDir\shell.nss")    { Copy-Item "$nsCfgDir\shell.nss"    (Join-Path $NeoShellDir 'shell.nss') -Force }
            if (Test-Path "$nsCfgDir\theme.nss")    { Copy-Item "$nsCfgDir\theme.nss"    (Join-Path $NeoShellDir 'imports\theme.nss') -Force }
            if (Test-Path "$nsCfgDir\modify.nss")   { Copy-Item "$nsCfgDir\modify.nss"   (Join-Path $NeoShellDir 'imports\modify.nss') -Force }
            if (Test-Path "$nsCfgDir\tools.nss")    { Copy-Item "$nsCfgDir\tools.nss"    (Join-Path $NeoShellDir 'imports\tools.nss') -Force }
            if (Test-Path "$nsCfgDir\terminal.nss") { Copy-Item "$nsCfgDir\terminal.nss" (Join-Path $NeoShellDir 'imports\terminal.nss') -Force }
            if ($CleanContextMenu) {
                $nsMod = Join-Path $NeoShellDir 'imports\modify.nss'
                if ((Test-Path $nsMod) -and ((Get-Content $nsMod -Raw) -notmatch 'open git bash here')) {
                    Add-Content -Path $nsMod -Value ("`r`n" + (Get-Content (Join-Path $nsCfgDir 'modify-clean.nss') -Raw)) -Encoding UTF8
                }
            }

            # Apply selected Context Menu Size (Compact / Medium / Wide) & Layout Preset
            $nssView = switch ($ContextMenuSize) {
                'Compact' { 'view.compact' }
                'Medium'  { 'view.medium' }
                default   { 'view.wide' }
            }
            $padL, $padT, $padR = switch ($ContextMenuSize) {
                'Compact' { 7, 4, 10 }
                'Medium'  { 9, 5, 12 }
                default   { 10, 5, 14 }
            }
            $nssEffect = switch ($ContextMenuMaterial) {
                'Blur'        { 2 }
                'Transparent' { 1 }
                'Solid'       { 0 }
                default       { 3 }
            }
            $nssColor = switch ($ContextMenuTint) {
                'NeutralDark'  { '#1E1E1E' }
                'OledBlack'    { '#0D0D0D' }
                'MidnightBlue' { '#101622' }
                'SlateGray'    { '#1C2128' }
                default        { 'auto' }
            }
            $themeNssPath = Join-Path $NeoShellDir 'imports\theme.nss'
            if (Test-Path $themeNssPath) {
                $tTxt = Get-Content $themeNssPath -Raw
                $tTxt = [regex]::Replace($tTxt, 'view\s*=\s*view\.\w+', "view = $nssView")
                $tTxt = [regex]::Replace($tTxt, '(?s)(background\s*\{)[^}]*(\})', "`$1`r`n`t`tcolor = $nssColor`r`n`t`topacity = $ContextMenuOpacity`r`n`t`teffect = $nssEffect`r`n`t`$2")
                $tTxt = [regex]::Replace($tTxt, '(?s)(item\s*\{.*?padding\s*\{)[^}]*(\})', "`$1`r`n`t`t`tleft = $padL`r`n`t`t`ttop = $padT`r`n`t`t`tright = $padR`r`n`t`t`tbottom = $padT`r`n`t`t`$2")
                [System.IO.File]::WriteAllText($themeNssPath, $tTxt, (New-Object System.Text.UTF8Encoding($false)))
            }
            if ($ContextMenuPreset -eq 'Classic') {
                $shellNssContent = @"
settings
{
	priority=1
	exclude.where = !process.is_explorer
	showdelay = 200
	modify.remove.duplicate=1
	tip.enabled=true
}

import 'imports/theme.nss'
import 'imports/images.nss'
import 'imports/modify.nss'

menu(mode="multiple" title="Pin/Unpin" image=icon.pin) {}
menu(mode="multiple" title=title.more_options image=icon.more_options) {}

import 'imports/terminal.nss'
import 'imports/file-manage.nss'
import 'imports/develop.nss'
import 'imports/goto.nss'
import 'imports/taskbar.nss'
"@
                [System.IO.File]::WriteAllText((Join-Path $NeoShellDir 'shell.nss'), $shellNssContent, (New-Object System.Text.UTF8Encoding($false)))
            } elseif ($ContextMenuPreset -eq 'Ultra') {
                $shellNssContent = @"
settings
{
	priority=1
	exclude.where = !process.is_explorer
	showdelay = 200
	modify.remove.duplicate=1
	tip.enabled=true
}

import 'imports/theme.nss'
import 'imports/images.nss'
import 'imports/modify.nss'
import 'imports/tools.nss'

menu(mode="multiple" title=title.more_options image=icon.more_options) {}

import 'imports/develop.nss'
import 'imports/taskbar.nss'
"@
                [System.IO.File]::WriteAllText((Join-Path $NeoShellDir 'shell.nss'), $shellNssContent, (New-Object System.Text.UTF8Encoding($false)))
            } elseif ($ContextMenuPreset -eq 'Power') {
                $nsMod = Join-Path $NeoShellDir 'imports\modify.nss'
                if (Test-Path $nsMod) {
                    $mTxt = Get-Content $nsMod -Raw
                    $mTxt = [regex]::Replace($mTxt, '(?m)^modify\(where=this\.id==id\.copy_as_path menu="Tools"\)', '// Copy as path kept at top level (Power User preset)')
                    [System.IO.File]::WriteAllText($nsMod, $mTxt, (New-Object System.Text.UTF8Encoding($false)))
                }
            }

            Start-Process "$NeoShellDir\shell.exe" -ArgumentList '-r -s' -Wait
            Write-Output "[OK] Portable Nilesoft Shell registered at $NeoShellDir (Size: $ContextMenuSize, Preset: $ContextMenuPreset)"
        }
    }

    # 6. MicaForEveryone 2.0 (100% Offline MSIX first, GitHub fallback only if absent)
    if ($InstallMicaForEveryone) {
        Write-Status 'Installing MicaForEveryone 2.0 (dark titlebars)...'
        $mfePkg = Get-AppxPackage '*MicaForEveryone*' -ErrorAction SilentlyContinue
        if (-not $mfePkg) {
            $offlineMfe = Join-Path $PayloadDir 'MicaForEveryone'
            $rtLocal = Get-ChildItem $offlineMfe -Filter '*WindowsAppRuntime*.msix' -ErrorAction SilentlyContinue | Select-Object -First 1
            $bdLocal = Get-ChildItem $offlineMfe -Filter '*.msixbundle' -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($bdLocal) {
                if ($rtLocal) {
                    Add-AppxPackage -Path $rtLocal.FullName -ErrorAction SilentlyContinue
                }
                Add-AppxPackage -Path $bdLocal.FullName -ErrorAction SilentlyContinue
                $mfePkg = Get-AppxPackage '*MicaForEveryone*' -ErrorAction SilentlyContinue
                if ($mfePkg) { Write-Output '[OK] Installed MicaForEveryone 2.0 offline from bundled MSIX.' }
            }
            if (-not $mfePkg) {
                try {
                    $rel = Invoke-RestMethod 'https://api.github.com/repos/MicaForEveryone/MicaForEveryone/releases/latest'
                    $tmpMfe = Join-Path $env:TEMP 'Rectify11Neo-MFE'
                    New-Item -ItemType Directory -Path $tmpMfe -Force | Out-Null
                    $rtAsset = $rel.assets | Where-Object { $_.name -match 'WindowsAppRuntime.*x64\.msix$' } | Select-Object -First 1
                    $bdAsset = $rel.assets | Where-Object { $_.name -match '\.msixbundle$' } | Select-Object -First 1
                    if ($rtAsset) { Invoke-WebRequest $rtAsset.browser_download_url -OutFile "$tmpMfe\$($rtAsset.name)"; Add-AppxPackage -Path "$tmpMfe\$($rtAsset.name)" -ErrorAction SilentlyContinue }
                    if ($bdAsset) { Invoke-WebRequest $bdAsset.browser_download_url -OutFile "$tmpMfe\$($bdAsset.name)"; Add-AppxPackage -Path "$tmpMfe\$($bdAsset.name)" }
                    $mfePkg = Get-AppxPackage '*MicaForEveryone*' -ErrorAction SilentlyContinue
                } catch {
                    Write-Output "[WARN] MicaForEveryone install skipped: $($_.Exception.Message)"
                }
            }
        }
        if ($mfePkg) {
            $mfeState = Join-Path $env:LOCALAPPDATA "Packages\$($mfePkg.PackageFamilyName)\LocalState"
            New-Item -ItemType Directory -Path $mfeState -Force | Out-Null
            Copy-Item (Join-Path $ConfigsDir 'micaforeveryone\settings.json') (Join-Path $mfeState 'settings.json') -Force
            $ws = New-Object -ComObject WScript.Shell
            $sc = $ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Startup')) 'MicaForEveryone.lnk'))
            $sc.TargetPath = 'explorer.exe'
            $sc.Arguments  = "shell:AppsFolder\$($mfePkg.PackageFamilyName)!App"
            $sc.Save()
            Stop-Process -Name 'MicaForEveryone.App' -Force -ErrorAction SilentlyContinue
            Start-Sleep -Seconds 1
            Start-Process "shell:AppsFolder\$($mfePkg.PackageFamilyName)!App" -ErrorAction SilentlyContinue
            Write-Output "[OK] MicaForEveryone $($mfePkg.Version) configured with Dark titlebars."
        }
    }

    # 7. Extras (Cursors, Wallpaper, Avatars, System Font, MMC DPI Fix)
    if ($InstallExtras) {
        Write-Status 'Installing wallpaper, cursors, font & MMC fix...'
        Get-ChildItem (Join-Path $PayloadDir 'Cursors') -Directory -ErrorAction SilentlyContinue | ForEach-Object {
            Copy-Item $_.FullName -Destination (Join-Path 'C:\Windows\Cursors' $_.Name) -Recurse -Force
        }
        Get-ChildItem (Join-Path $PayloadDir 'Wallpapers') -Directory -ErrorAction SilentlyContinue | ForEach-Object {
            $wDst = Join-Path 'C:\Windows\Web\Wallpaper' $_.Name
            New-Item -ItemType Directory -Path $wDst -Force | Out-Null
            Copy-Item "$($_.FullName)\*" -Destination $wDst -Force
        }
        $avDst = 'C:\ProgramData\Microsoft\User Account Pictures\Default Pictures'
        New-Item -ItemType Directory -Path $avDst -Force | Out-Null
        Copy-Item (Join-Path $PayloadDir 'Avatars\*') -Destination $avDst -Force -ErrorAction SilentlyContinue

        & (Join-Path $PSScriptRoot 'Set-SystemFont.ps1') -FontPreset $SystemFont -FontsAssetDir (Join-Path $PayloadDir 'Fonts')

        Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\SideBySide' -Name 'PreferExternalManifest' -Value 1 -Type DWord -Force
        $mmcSrc = Join-Path $PayloadDir 'System32\mmc.exe.manifest'
        if (Test-Path $mmcSrc) { Copy-Item $mmcSrc 'C:\Windows\System32\mmc.exe.manifest' -Force }
        New-Item -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Force | Out-Null
        Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Name 'C:\Windows\System32\mmc.exe' -Value '~ HIGHDPIAWARE' -Force

        # Apply chosen cursor scheme immediately
        $curKey = 'HKCU:\Control Panel\Cursors'
        if ($CursorScheme -eq 'Default') {
            Set-ItemProperty -Path $curKey -Name '(default)' -Value 'Windows Default' -Force
            Set-ItemProperty -Path $curKey -Name 'Scheme Source' -Value 2 -Type DWord -Force
            foreach ($cv in @('Arrow','Help','AppStarting','Wait','Crosshair','IBeam','NWPen','No','SizeNS','SizeWE','SizeNWSE','SizeNESW','SizeAll','UpArrow','Hand','Person','Pin')) {
                Set-ItemProperty -Path $curKey -Name $cv -Value '' -Force -ErrorAction SilentlyContinue
            }
        } else {
            $cDir = if ($CursorScheme -eq 'Light') { '%SystemRoot%\Cursors\WindowsRectified' } else { '%SystemRoot%\Cursors\WindowsRectifiedDark' }
            $cName = if ($CursorScheme -eq 'Light') { 'Windows Rectified' } else { 'Windows Rectified Dark' }
            Set-ItemProperty -Path $curKey -Name '(default)' -Value $cName -Force
            Set-ItemProperty -Path $curKey -Name 'Scheme Source' -Value 1 -Type DWord -Force
            $curMap = @{
                Arrow='arrow.cur'; Help='helpsel.cur'; AppStarting='working.ani'; Wait='busy.ani';
                Crosshair='cross.cur'; IBeam='ibeam.cur'; NWPen='pen.cur'; No='unavail.cur';
                SizeNS='ns.cur'; SizeWE='ew.cur'; SizeNWSE='nwse.cur'; SizeNESW='nesw.cur';
                SizeAll='move.cur'; UpArrow='up.cur'; Hand='link.cur'; Person='person.cur'; Pin='pin.cur'
            }
            foreach ($k in $curMap.Keys) {
                New-ItemProperty -Path $curKey -Name $k -Value "$cDir\$($curMap[$k])" -PropertyType ExpandString -Force | Out-Null
            }
        }
        try {
            if (-not ('R11CursorReload' -as [type])) {
                Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class R11CursorReload {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
}
'@
            }
            [R11CursorReload]::SystemParametersInfoW(0x0057, 0, [IntPtr]::Zero, 3) | Out-Null
        } catch {}
        Write-Output "[OK] Installed cursors (active: $CursorScheme), wallpaper, avatars, typography & MMC manifest."
    }

    # 7b. Rectify11 Neo Control Center (Control Panel Applet + Start Menu + Optional Desktop Shortcut)
    $ccExeSrc  = Join-Path $PayloadDir 'Branding\Rectify11-Neo-ControlCenter.exe'
    $ccIconSrc = Join-Path $PayloadDir 'Branding\AppIcon.ico'
    $ccExeDst  = Join-Path $NeoDataRoot 'Rectify11-Neo-ControlCenter.exe'
    $ccIconDst = Join-Path $NeoDataRoot 'AppIcon.ico'
    if (Test-Path $ccExeSrc) {
        Write-Status 'Registering Rectify11 Neo Control Center...'
        Stop-Process -Name 'Rectify11-Neo-ControlCenter' -Force -ErrorAction SilentlyContinue
        Copy-Item $ccExeSrc $ccExeDst -Force
        if (Test-Path $ccIconSrc) { Copy-Item $ccIconSrc $ccIconDst -Force }
        Unblock-File $ccExeDst -ErrorAction SilentlyContinue

        # Stage uninstall helper scripts so Control Center's Uninstall tab always works offline
        $ccScriptsDir = Join-Path $NeoDataRoot 'Scripts'
        New-Item -ItemType Directory -Path $ccScriptsDir -Force | Out-Null
        foreach ($scName in @('Uninstall-Rectify11Neo.ps1', 'Set-SystemFont.ps1')) {
            $scSrc = Join-Path $PSScriptRoot $scName
            if (Test-Path $scSrc) { Copy-Item $scSrc (Join-Path $ccScriptsDir $scName) -Force }
        }
        Write-Output '[OK] Staged uninstall scripts for Control Center.'

        # Pure-registry Control Panel -> Appearance and Personalization applet (zero system file patching)
        $ccGuid = '{8F4B9A21-3C7D-4E5A-9B12-6D1E4F8C1101}'
        $clsidKey = "HKLM:\SOFTWARE\Classes\CLSID\$ccGuid"
        New-Item -Path "$clsidKey\DefaultIcon", "$clsidKey\Shell\Open\Command" -Force | Out-Null
        Set-ItemProperty -Path $clsidKey -Name '(default)' -Value 'Rectify11 Neo Control Center' -Force
        Set-ItemProperty -Path $clsidKey -Name 'InfoTip' -Value 'Customize Rectify11 Neo themes, context menu, typography, cursors, and dark UI fixes' -Force
        Set-ItemProperty -Path $clsidKey -Name 'System.ApplicationName' -Value 'Rectify11Neo.ControlCenter' -Force
        Set-ItemProperty -Path $clsidKey -Name 'System.ControlPanel.Category' -Value '1' -Force
        $iconRef = if (Test-Path $ccIconDst) { $ccIconDst } else { "$ccExeDst,0" }
        Set-ItemProperty -Path "$clsidKey\DefaultIcon" -Name '(default)' -Value $iconRef -Force
        Set-ItemProperty -Path "$clsidKey\Shell\Open\Command" -Name '(default)' -Value "`"$ccExeDst`" --control-center" -Force

        $nsKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\ControlPanel\NameSpace\$ccGuid"
        New-Item -Path $nsKey -Force | Out-Null
        Set-ItemProperty -Path $nsKey -Name '(default)' -Value 'Rectify11 Neo Control Center' -Force

        # Official Windows Installed Apps / Programs & Features uninstall entry
        $uninstKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rectify11Neo'
        New-Item -Path $uninstKey -Force | Out-Null
        Set-ItemProperty -Path $uninstKey -Name 'DisplayName'     -Value 'Rectify11 Neo' -Force
        Set-ItemProperty -Path $uninstKey -Name 'DisplayVersion'  -Value '1.1.0' -Force
        Set-ItemProperty -Path $uninstKey -Name 'Publisher'       -Value 'Rectify11 Neo Community' -Force
        Set-ItemProperty -Path $uninstKey -Name 'DisplayIcon'     -Value $iconRef -Force
        Set-ItemProperty -Path $uninstKey -Name 'UninstallString' -Value "`"$ccExeDst`" --uninstall" -Force
        Set-ItemProperty -Path $uninstKey -Name 'URLInfoAbout'    -Value 'https://github.com/nishantkumrmishra/Rectify11-Neo' -Force
        Set-ItemProperty -Path $uninstKey -Name 'EstimatedSize'   -Value 125000 -Type DWord -Force
        Set-ItemProperty -Path $uninstKey -Name 'NoModify'        -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $uninstKey -Name 'NoRepair'        -Value 1 -Type DWord -Force
        if ($installedWindhawkByNeo) {
            Set-ItemProperty -Path $uninstKey -Name 'InstalledWindhawkByNeo' -Value 1 -Type DWord -Force
        } elseif (-not (Get-ItemProperty -Path $uninstKey -Name 'InstalledWindhawkByNeo' -ErrorAction SilentlyContinue)) {
            Set-ItemProperty -Path $uninstKey -Name 'InstalledWindhawkByNeo' -Value 0 -Type DWord -Force
        }

        # Start Menu shortcut (always created for instant Win-key search)
        $ws = New-Object -ComObject WScript.Shell
        $startLnk = 'C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Rectify11 Neo Control Center.lnk'
        $scStart = $ws.CreateShortcut($startLnk)
        $scStart.TargetPath = $ccExeDst
        $scStart.Arguments  = '--control-center'
        $scStart.WorkingDirectory = $NeoDataRoot
        $scStart.Description = 'Customize Rectify11 Neo themes, context menu, typography, cursors & fixes'
        if (Test-Path $ccIconDst) { $scStart.IconLocation = $ccIconDst }
        $scStart.Save()

        # Optional Desktop shortcut (clean "Control Center" name)
        if ($CreateDesktopShortcut) {
            $deskLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Control Center.lnk'
            $scDesk = $ws.CreateShortcut($deskLnk)
            $scDesk.TargetPath = $ccExeDst
            $scDesk.Arguments  = '--control-center'
            $scDesk.WorkingDirectory = $NeoDataRoot
            $scDesk.Description = 'Rectify11 Neo Control Center'
            if (Test-Path $ccIconDst) { $scDesk.IconLocation = $ccIconDst }
            $scDesk.Save()
            Write-Output '[OK] Created Desktop shortcut (Control Center).'
        }
        Write-Output '[OK] Registered Control Center in Control Panel (Appearance and Personalization), Installed Apps & Start Menu.'
    }

    # 7c. Rectify11 Sound Schemes (Rectified Dark + Rectified — never overwrites stock Windows sounds)
    $mediaSrc = Join-Path $PayloadDir 'Media'
    if ($InstallSounds -and (Test-Path $mediaSrc)) {
        Write-Status 'Installing Rectify11 sound schemes (Rectified Dark & Rectified)...'
        $mediaDst = 'C:\Windows\Media\Rectified'
        $dmDst    = Join-Path $mediaDst 'dm'
        New-Item -Path $mediaDst, $dmDst -ItemType Directory -Force | Out-Null
        Copy-Item "$mediaSrc\*.wav"    -Destination $mediaDst -Force -ErrorAction SilentlyContinue
        if (Test-Path "$mediaSrc\dm") {
            Copy-Item "$mediaSrc\dm\*.wav" -Destination $dmDst -Force -ErrorAction SilentlyContinue
        }

        foreach ($lbl in @('SystemExit','WindowsLogoff','WindowsLogon','WindowsUnlock')) {
            $lk = "HKCU:\AppEvents\EventLabels\$lbl"
            if (Test-Path $lk) {
                Set-ItemProperty -Path $lk -Name 'ExcludeFromCPL' -Value 0 -Type DWord -Force -ErrorAction SilentlyContinue
            }
        }

        New-Item -Path 'HKCU:\AppEvents\Schemes\Names\Recti0', 'HKCU:\AppEvents\Schemes\Names\RectiDark' -Force | Out-Null
        Set-ItemProperty -Path 'HKCU:\AppEvents\Schemes\Names\Recti0'    -Name '(default)' -Value 'Rectified' -Force
        Set-ItemProperty -Path 'HKCU:\AppEvents\Schemes\Names\RectiDark' -Name '(default)' -Value 'Rectified Dark' -Force

        $soundMap = @{
            '.Default'               = 'Windows Background.wav'
            'ChangeTheme'            = 'Windows Logon.wav'
            'CriticalBatteryAlarm'   = 'Windows Foreground.wav'
            'DeviceConnect'          = 'Windows Hardware Insert.wav'
            'DeviceDisconnect'       = 'Windows Hardware Remove.wav'
            'DeviceFail'             = 'Windows Hardware Fail.wav'
            'FaxBeep'                = 'Windows Notify Email.wav'
            'LowBatteryAlarm'        = 'Windows Background.wav'
            'MailBeep'               = 'Windows Notify Email.wav'
            'MessageNudge'           = 'Windows Message Nudge.wav'
            'Notification.Default'   = 'Windows Notify System Generic.wav'
            'Notification.IM'        = 'Windows Notify Messaging.wav'
            'Notification.Mail'      = 'Windows Notify Email.wav'
            'Notification.Proximity' = 'Windows Proximity Notification.wav'
            'Notification.Reminder'  = 'Windows Notify Calendar.wav'
            'Notification.SMS'       = 'Windows Notify Messaging.wav'
            'ProximityConnection'    = 'Windows Proximity Connection.wav'
            'SystemAsterisk'         = 'Windows Background.wav'
            'SystemExclamation'      = 'Windows Background.wav'
            'SystemExit'             = 'Windows Shutdown.wav'
            'SystemHand'             = 'Windows Foreground.wav'
            'SystemNotification'     = 'Windows Background.wav'
            'SystemStart'            = 'Windows Startup.wav'
            'WindowsLogoff'          = 'Windows Logoff Sound.wav'
            'WindowsLogon'           = 'Windows Logon.wav'
            'WindowsUAC'             = 'Windows User Account Control.wav'
            'WindowsUnlock'          = 'Windows Unlock.wav'
        }
        $activeScheme = $SoundScheme
        foreach ($ev in $soundMap.Keys) {
            $wavName  = $soundMap[$ev]
            $lightWav = Join-Path $mediaDst $wavName
            $darkCand = Join-Path $dmDst $wavName
            $darkWav  = if (Test-Path $darkCand) { $darkCand } else { $lightWav }

            $evRoot = "HKCU:\AppEvents\Schemes\Apps\.Default\$ev"
            New-Item -Path "$evRoot\Recti0", "$evRoot\RectiDark", "$evRoot\.Current" -Force | Out-Null
            Set-ItemProperty -Path "$evRoot\Recti0"    -Name '(default)' -Value $lightWav  -Force
            Set-ItemProperty -Path "$evRoot\RectiDark" -Name '(default)' -Value $darkWav   -Force
            if ($activeScheme -eq 'Default') {
                $defVal = (Get-ItemProperty -Path "$evRoot\.Default" -ErrorAction SilentlyContinue).'(default)'
                Set-ItemProperty -Path "$evRoot\.Current" -Name '(default)' -Value ([string]$defVal) -Force
            } else {
                $activeWav = if ($activeScheme -eq 'RectiDark') { $darkWav } else { $lightWav }
                Set-ItemProperty -Path "$evRoot\.Current" -Name '(default)' -Value $activeWav -Force
            }
        }
        $regScheme = if ($activeScheme -eq 'Default') { '.Default' } else { $activeScheme }
        Set-ItemProperty -Path 'HKCU:\AppEvents\Schemes' -Name '(default)' -Value $regScheme -Force
        Write-Output "[OK] Installed Rectified & Rectified Dark sound schemes (active: $regScheme)."
    }

    # 8. Switch Windows to Light/Dark Mode Immediately & Apply Theme (or Schedule Silent Post-Reboot Apply)
    if ($ApplyTheme -ne 'None') {
        $isLightTheme = ($ApplyTheme -eq 'Rectify11NeoLight')
        $wallPath = if ($isLightTheme) { 'C:\Windows\Web\Wallpaper\Rectified\img0.png' } else { 'C:\Windows\Web\Wallpaper\Rectified\img19.png' }
        Set-WindowsThemeMode (-not $isLightTheme) $wallPath

        $themeFile = switch ($ApplyTheme) {
            'Rectify11NeoDark'      { 'C:\Windows\Resources\Themes\darkrectified.theme' }
            'Rectify11NeoLight'     { 'C:\Windows\Resources\Themes\lightrectified.theme' }
            'Rectify11NeoBlack'     { 'C:\Windows\Resources\Themes\black.theme' }
            'Rectify11NeoColorized' { 'C:\Windows\Resources\Themes\darkcolorized.theme' }
            'Rectify11NeoRedux'     { 'C:\Windows\Resources\Themes\darkredux.theme' }
        }
        $ccApplyExe = Join-Path $NeoDataRoot 'Rectify11-Neo-ControlCenter.exe'
        if ($rebootNeeded) {
            Write-Status 'Scheduling silent theme activation after reboot...'
            Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'Rectify11NeoApplyTheme' -ErrorAction SilentlyContinue
            if (Test-Path $ccApplyExe) {
                $taskName  = 'Rectify11Neo-ApplyTheme'
                $action    = New-ScheduledTaskAction -Execute $ccApplyExe -Argument "--apply-pending-theme $ApplyTheme" -WorkingDirectory $NeoDataRoot
                $trigger   = New-ScheduledTaskTrigger -AtLogOn
                $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Highest
                $settings  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
                Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
                Write-Output "[OK] Scheduled silent post-reboot theme apply ($taskName) for $ApplyTheme."
            } else {
                Write-Output '[WARN] Control Center binary missing; skipped silent post-reboot theme task.'
            }
        } elseif (Test-Path $themeFile) {
            Write-Status "Applying theme ($ApplyTheme) silently..."
            $appliedNow = $false
            if (Test-Path $ccApplyExe) {
                $ap = Start-Process $ccApplyExe -ArgumentList "--apply-theme `"$themeFile`"" -Wait -PassThru -ErrorAction SilentlyContinue
                $appliedNow = ($ap -and $ap.ExitCode -eq 0)
            } else {
                Start-Process $themeFile
                Start-Sleep -Seconds 3
                Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
                Apply-SmoothDarkSysColors
                $appliedNow = $true
            }
            if ($appliedNow) {
                Write-Output "[OK] Applied $themeFile"
            } else {
                Write-Output "[WARN] Immediate theme apply could not verify custom msstyles; scheduling post-reboot activation."
                if (Test-Path $ccApplyExe) {
                    $taskName  = 'Rectify11Neo-ApplyTheme'
                    $action    = New-ScheduledTaskAction -Execute $ccApplyExe -Argument "--apply-pending-theme $ApplyTheme" -WorkingDirectory $NeoDataRoot
                    $trigger   = New-ScheduledTaskTrigger -AtLogOn
                    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Highest
                    $settings  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
                    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
                }
            }
        }
    }

    # 9. Clear Icon Cache & Restart Explorer (+ SearchHost so Windows Search never hangs on stale shell RPC)
    if (-not $NoRestartExplorer) {
        Write-Status 'Refreshing icon cache & restarting Explorer...'
        Stop-Process -Name 'SearchHost' -Force -ErrorAction SilentlyContinue
        Stop-Process -Name 'explorer' -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
        $expCache = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Explorer'
        Get-ChildItem $expCache -Filter 'iconcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        Get-ChildItem $expCache -Filter 'thumbcache*.db' -Force -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        Start-Process 'explorer.exe'
        Write-Output '[OK] Icon cache cleared and Explorer restarted.'
    }

    Write-Status 'Finishing up...'
    Write-Output '[DONE] Rectify11 Neo setup complete.'
}
finally {
    if ($TempExtract -and (Test-Path $TempExtract)) {
        Remove-Item $TempExtract -Recurse -Force -ErrorAction SilentlyContinue
    }
    Stop-Transcript | Out-Null
}
exit 0
