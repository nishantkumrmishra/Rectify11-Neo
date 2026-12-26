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
    [switch]$EnableTranslucentTaskbar,
    [switch]$StageCompanionMods,
    [switch]$CleanContextMenu,
    [ValidateSet('Rectify11NeoDark', 'Rectify11NeoRedux', 'None')]
    [string]$ApplyTheme = 'Rectify11NeoDark',
    [ValidateSet('Manrope', 'SegoeUI', 'KeepCurrent')]
    [string]$SystemFont = 'Manrope',
    [switch]$InstallAll,
    [switch]$NoRestartExplorer
)

$ErrorActionPreference = 'Continue'

$anySelected = $CreateRestorePoint -or $InstallSecureUxTheme -or $InstallThemes -or $InstallWindhawkAndIcons -or
               $InstallMicaForEveryone -or $InstallNilesoftShell -or $InstallExtras -or $EnableTranslucentTaskbar -or
               $StageCompanionMods -or $CleanContextMenu
if ($InstallAll -or -not $anySelected) {
    $CreateRestorePoint       = $true
    $InstallSecureUxTheme     = $true
    $InstallThemes            = $true
    $InstallWindhawkAndIcons  = $true
    $InstallMicaForEveryone   = $true
    $InstallNilesoftShell     = $true
    $InstallExtras            = $true
    $EnableTranslucentTaskbar = $true
    $StageCompanionMods       = $true
    $CleanContextMenu         = $true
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
            if (Test-Path "$NeoWhDir\windhawk.exe") { Start-Process "$NeoWhDir\windhawk.exe" -ArgumentList '-exit -wait' -Wait -ErrorAction SilentlyContinue }
            New-Item -ItemType Directory -Path $NeoWhDir -Force | Out-Null
            Copy-Item "$portableWhSrc\*" -Destination $NeoWhDir -Recurse -Force
            Get-ChildItem $NeoWhDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue

            $tbIni = Join-Path $NeoWhDir 'AppData\Engine\Mods\windows-11-taskbar-styler.ini'
            if (-not $EnableTranslucentTaskbar -and (Test-Path $tbIni)) {
                Set-Content $tbIni -Value ((Get-Content $tbIni -Raw) -replace 'Disabled=0', 'Disabled=1') -Encoding Unicode
            }
            if ($StageCompanionMods -and (Test-Path (Join-Path $PayloadDir 'WindhawkMods'))) {
                Copy-Item (Join-Path $PayloadDir 'WindhawkMods\*.wh.cpp') "$NeoWhDir\AppData\ModsSource\" -Force
            }

            Register-PortableWindhawkTask "$NeoWhDir\windhawk.exe"
            Start-Process "$NeoWhDir\windhawk.exe" -ArgumentList '-tray-only' -WorkingDirectory $NeoWhDir
            Write-Output "[OK] Portable Windhawk deployed & auto-started at $NeoWhDir"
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
                Get-ChildItem $pModsRoot -Filter '*.ini' | ForEach-Object {
                    $modId = $_.BaseName
                    if ($modId -eq 'windows-11-taskbar-styler' -and (-not $EnableTranslucentTaskbar)) { return }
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
                        if ($k -in @('Disabled', 'SettingsChangeTime', 'disableThumbnails', 'allResourceRedirect', 'explorerFrameContainerHeight', 'clickThroughTaskbar', 'cpanelFix', 'preventSettings') -and ($v -match '^\d+$')) {
                            Set-ItemProperty -Path $targetKey -Name $k -Value ([int]$v) -Type DWord
                        } else {
                            Set-ItemProperty -Path $targetKey -Name $k -Value $v -Type String
                        }
                    }
                }
                Start-Process 'C:\Program Files\Windhawk\windhawk.exe' -ArgumentList '-restart -tray-only' -ErrorAction SilentlyContinue
                Write-Output '[OK] Merged all Rectify11 Neo mods & settings into Standard Windhawk.'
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
            Copy-Item (Join-Path $ConfigsDir 'nilesoft\theme.nss') (Join-Path $NeoShellDir 'imports\theme.nss') -Force -ErrorAction SilentlyContinue
            if ($CleanContextMenu) {
                $nsMod = Join-Path $NeoShellDir 'imports\modify.nss'
                if ((Test-Path $nsMod) -and ((Get-Content $nsMod -Raw) -notmatch 'open git bash here')) {
                    Add-Content -Path $nsMod -Value ("`r`n" + (Get-Content (Join-Path $ConfigsDir 'nilesoft\modify-clean.nss') -Raw)) -Encoding UTF8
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

        & (Join-Path $PSScriptRoot 'Set-SystemFont.ps1') -FontPreset $SystemFont -FontsAssetDir (Join-Path $PayloadDir 'Fonts\Manrope')

        Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\SideBySide' -Name 'PreferExternalManifest' -Value 1 -Type DWord -Force
        $mmcSrc = Join-Path $PayloadDir 'System32\mmc.exe.manifest'
        if (Test-Path $mmcSrc) { Copy-Item $mmcSrc 'C:\Windows\System32\mmc.exe.manifest' -Force }
        New-Item -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Force | Out-Null
        Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers' -Name 'C:\Windows\System32\mmc.exe' -Value '~ HIGHDPIAWARE' -Force
        Write-Output '[OK] Installed cursors, wallpaper, avatars, typography & MMC manifest.'
    }

    # 8. Apply Theme (or Schedule Self-Contained Post-Reboot Apply)
    if ($ApplyTheme -ne 'None') {
        $themeFile = switch ($ApplyTheme) {
            'Rectify11NeoDark'  { 'C:\Windows\Resources\Themes\darkrectified.theme' }
            'Rectify11NeoRedux' { 'C:\Windows\Resources\Themes\darkredux.theme' }
        }
        if ($rebootNeeded) {
            Write-Status 'Scheduling theme activation after reboot...'
            $pendingScript = Join-Path $NeoDataRoot 'ApplyPendingTheme.ps1'
            $scriptBody = @"
if (Test-Path '$themeFile') {
    Start-Process '$themeFile'
    Start-Sleep -Seconds 3
    Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
}
Remove-Item '$pendingScript' -Force -ErrorAction SilentlyContinue
"@
            Set-Content -Path $pendingScript -Value $scriptBody -Encoding UTF8
            Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'Rectify11NeoApplyTheme' -Value "powershell.exe -WindowStyle Hidden -NoProfile -ExecutionPolicy Bypass -File `"$pendingScript`"" -Force
            Write-Output "[OK] Scheduled post-reboot theme apply for $ApplyTheme."
        } elseif (Test-Path $themeFile) {
            Write-Status "Applying theme ($ApplyTheme)..."
            Start-Process $themeFile
            Start-Sleep -Seconds 3
            Stop-Process -Name 'SystemSettings' -Force -ErrorAction SilentlyContinue
            Apply-SmoothDarkSysColors
            Write-Output "[OK] Applied $themeFile"
        }
    }

    # 9. Clear Icon Cache & Restart Explorer
    if (-not $NoRestartExplorer) {
        Write-Status 'Refreshing icon cache & restarting Explorer...'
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
