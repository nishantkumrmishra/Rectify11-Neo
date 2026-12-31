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
    [switch]$EnableDarkTitlebars,
    [switch]$EnableTranslucentTaskbar,
    [switch]$StageCompanionMods,
    [switch]$CleanContextMenu,
    [switch]$CreateDesktopShortcut,
    [ValidateSet('Rectify11NeoDark', 'Rectify11NeoRedux', 'None')]
    [string]$ApplyTheme = 'Rectify11NeoDark',
    [ValidateSet('Manrope', 'Inter', 'SegoeUI', 'KeepCurrent')]
    [string]$SystemFont = 'Manrope',
    [switch]$InstallAll,
    [switch]$NoRestartExplorer
)

$ErrorActionPreference = 'Continue'

$anySelected = $CreateRestorePoint -or $InstallSecureUxTheme -or $InstallThemes -or $InstallWindhawkAndIcons -or
               $InstallMicaForEveryone -or $InstallNilesoftShell -or $InstallExtras -or $EnableDarkTitlebars -or
               $EnableTranslucentTaskbar -or $StageCompanionMods -or $CleanContextMenu -or $CreateDesktopShortcut
if ($InstallAll -or -not $anySelected) {
    $CreateRestorePoint       = $true
    $InstallSecureUxTheme     = $true
    $InstallThemes            = $true
    $InstallWindhawkAndIcons  = $true
    $InstallMicaForEveryone   = $true
    $InstallNilesoftShell     = $true
    $InstallExtras            = $true
    $EnableDarkTitlebars      = $true
    $EnableTranslucentTaskbar = $true
    $StageCompanionMods       = $true
    $CleanContextMenu         = $true
    $CreateDesktopShortcut    = $true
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

function Enable-WindowsDarkMode([string]$wallpaperPath) {
    $pKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    New-Item -Path $pKey -Force | Out-Null
    Set-ItemProperty -Path $pKey -Name 'AppsUseLightTheme'    -Value 0 -Type DWord -Force
    Set-ItemProperty -Path $pKey -Name 'SystemUsesLightTheme' -Value 0 -Type DWord -Force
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
    Write-Output '[OK] Switched Windows to Dark Mode (AppsUseLightTheme=0, SystemUsesLightTheme=0).'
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

    # Clear any pending post-uninstall cleanup task so a fresh install is never wiped on next boot
    Unregister-ScheduledTask -TaskName 'Rectify11Neo-Cleanup' -Confirm:$false -ErrorAction SilentlyContinue
    Remove-Item 'C:\Windows\Temp\Rectify11Neo-Cleanup.cmd' -Force -ErrorAction SilentlyContinue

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

    # 2. SecureUxTheme 4.0
    if ($InstallSecureUxTheme) {
        Write-Status 'Installing SecureUxTheme 4.0...'
        $suxMsi = Join-Path $PayloadDir 'SecureUxTheme\SecureUxTheme_x64.msi'
        if (Test-Path 'C:\Windows\System32\SecureUxTheme4.dll') {
            Write-Output '[OK] SecureUxTheme 4.0 is already installed.'
        } elseif (Test-Path $suxMsi) {
            $p = Start-Process 'msiexec.exe' -ArgumentList "/i `"$suxMsi`" /qn /norestart" -Wait -PassThru
            if ($p.ExitCode -eq 0 -or $p.ExitCode -eq 3010) { $rebootNeeded = $true; Write-Output '[OK] SecureUxTheme 4.0 installed.' }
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
            Get-ChildItem $NeoIconsDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
            Write-Output "[OK] Deployed pre-patched icons to $NeoIconsDir"
        }

        $portableWhSrc  = Join-Path $PayloadDir 'Portable\Windhawk'
        $hasStdWindhawk = Test-Path 'C:\Program Files\Windhawk\windhawk.exe'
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
            if (-not $EnableTranslucentTaskbar -and (Test-Path $tbIni)) {
                Set-Content $tbIni -Value ((Get-Content $tbIni -Raw) -replace 'Disabled=0', 'Disabled=1') -Encoding Unicode
            }
            $dtIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\local@r11-dark-titlebar.ini'
            if (-not $EnableDarkTitlebars -and (Test-Path $dtIni)) {
                Set-Content $dtIni -Value ((Get-Content $dtIni -Raw) -replace 'Disabled=0', 'Disabled=1') -Encoding Unicode
            }
            $companionModIds = @('local@r11-mica-textfix', 'local@r11-browser-fix', 'local@r11-listfix')
            if ($StageCompanionMods) {
                if (Test-Path (Join-Path $PayloadDir 'WindhawkMods')) {
                    Copy-Item (Join-Path $PayloadDir 'WindhawkMods\*.wh.cpp') "$NeoWhDir\AppData\ModsSource\" -Force
                }
            } else {
                foreach ($cid in $companionModIds) {
                    $cIni = Join-Path $NeoWhDir "AppData\Engine\Mods\$cid.ini"
                    if (Test-Path $cIni) {
                        Set-Content $cIni -Value ((Get-Content $cIni -Raw) -replace 'Disabled=0', 'Disabled=1') -Encoding Unicode
                    }
                }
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
                    if ($modId -eq 'local@r11-dark-titlebar' -and (-not $EnableDarkTitlebars)) { return }
                    if (($modId -in $companionModIds) -and (-not $StageCompanionMods)) { return }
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
            Start-Process "$NeoShellDir\shell.exe" -ArgumentList '-r -s' -Wait
            Write-Output "[OK] Portable Nilesoft Shell registered at $NeoShellDir"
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
        Write-Output '[OK] Installed cursors, wallpaper, avatars, typography & MMC manifest.'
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
        Write-Output '[OK] Registered Control Center in Control Panel (Appearance and Personalization) & Start Menu.'
    }

    # 8. Switch Windows to Dark Mode Immediately & Apply Theme (or Schedule Silent Post-Reboot Apply)
    if ($ApplyTheme -ne 'None') {
        # Always switch Windows itself into Dark Mode before restarting Explorer so the desktop
        # is never stuck half-light / half-dark before the required reboot!
        Enable-WindowsDarkMode 'C:\Windows\Web\Wallpaper\Rectified\img19.png'

        $themeFile = switch ($ApplyTheme) {
            'Rectify11NeoDark'  { 'C:\Windows\Resources\Themes\darkrectified.theme' }
            'Rectify11NeoRedux' { 'C:\Windows\Resources\Themes\darkredux.theme' }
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
            if (Test-Path $ccApplyExe) {
                Start-Process $ccApplyExe -ArgumentList "--apply-theme `"$themeFile`"" -Wait -ErrorAction SilentlyContinue
            } else {
                Start-Process $themeFile
                Start-Sleep -Seconds 3
                Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
                Apply-SmoothDarkSysColors
            }
            Write-Output "[OK] Applied $themeFile"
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
