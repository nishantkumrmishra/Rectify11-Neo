<#
.SYNOPSIS
    Populates the mirror-tree payload\ directory for Rectify11 Neo:
    payload\{Avatars, Branding, Cursors, Fonts, Icons, SecureUxTheme, System32, Themes, Wallpapers, WindhawkMods}
    plus tools\7zip\ and space-free Windows 11 Redux theme wrappers.
#>
$ErrorActionPreference = 'Continue'

$neoRoot   = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$payload   = Join-Path $neoRoot 'payload'
$ceRoot    = if (Test-Path 'A:\Themes\Folder\Rectify11-Community-Edition') { 'A:\Themes\Folder\Rectify11-Community-Edition' } else { 'A:\Themes\Rectify11-Community-Edition' }
$betaRoot  = if (Test-Path 'A:\Themes\Folder\Release\Rectify11') { 'A:\Themes\Folder\Release\Rectify11' } else { 'A:\Themes\Release\Rectify11' }
$r11Plus   = 'C:\Users\lenovoo\Downloads\Rectify11-Plus-main\Rectify11-Plus-main'
$scratch   = 'C:\Users\lenovoo\.gemini\antigravity-cli\brain\81d21f4d-a0df-4324-ab54-9bafa4c75179\scratch'

$dirs = @(
    "$payload\Avatars",
    "$payload\Branding",
    "$payload\Cursors",
    "$payload\Fonts\Manrope",
    "$payload\Icons",
    "$payload\MicaForEveryone",
    "$payload\Portable\Windhawk",
    "$payload\Portable\Shell",
    "$payload\SecureUxTheme",
    "$payload\System32",
    "$payload\Themes",
    "$payload\Wallpapers\Rectified",
    "$payload\WindhawkMods",
    "$neoRoot\tools\7zip",
    "$neoRoot\configs"
)
foreach ($d in $dirs) { New-Item -ItemType Directory -Path $d -Force | Out-Null }

Write-Output "=== Syncing Rectify11 Neo Mirror-Tree Payload into $payload ==="

# 1. Configs (excluding Windows 12 presets)
if (Test-Path "$ceRoot\configs") {
    Copy-Item "$ceRoot\configs\*" "$neoRoot\configs\" -Recurse -Force
    Remove-Item "$neoRoot\configs\windhawk\taskbar-win12-*.json", "$neoRoot\configs\windhawk\startmenu-win12-*.json" -Force -ErrorAction SilentlyContinue
    Write-Output '[OK] Synced configs\'
}

# 2. Mirror-tree payload folders from staged assets (excluding StartOrbs & Windows 12)
$map = @{
    'Avatars'       = 'Avatars'
    'Cursors'       = 'Cursors'
    'Fonts\Manrope' = 'Fonts\Manrope'
    'SecureUxTheme' = 'SecureUxTheme'
}
foreach ($k in $map.Keys) {
    $s = Join-Path "$ceRoot\assets" $k
    $d = Join-Path $payload $map[$k]
    if (Test-Path $s) {
        Copy-Item "$s\*" $d -Recurse -Force
        Write-Output "[OK] Synced payload\$($map[$k])"
    }
}
# Copy img19.png dark wallpaper only
if (Test-Path "$ceRoot\assets\Wallpapers\Rectified\img19.png") {
    Copy-Item "$ceRoot\assets\Wallpapers\Rectified\img19.png" "$payload\Wallpapers\Rectified\img19.png" -Force
    Write-Output '[OK] Synced payload\Wallpapers\Rectified\img19.png (only)'
}
# Copy unified dark-only Rectified themes + DarkRedux.msstyles (NO light themes, NO extra wallpapers!)
if (Test-Path "$ceRoot\assets\Themes\Rectified") {
    Copy-Item "$ceRoot\assets\Themes\Rectified" "$payload\Themes\Rectified" -Recurse -Force
    if (Test-Path "$ceRoot\assets\Themes\Windows 11 redux\Redux Dark.msstyles") {
        Copy-Item "$ceRoot\assets\Themes\Windows 11 redux\Redux Dark.msstyles" "$payload\Themes\Rectified\DarkRedux.msstyles" -Force
    }
    foreach ($tf in @('black.theme', 'darkcolorized.theme', 'darkpartial.theme', 'darkrectified.theme')) {
        if (Test-Path "$ceRoot\assets\Themes\$tf") { Copy-Item "$ceRoot\assets\Themes\$tf" "$payload\Themes\$tf" -Force }
    }
    Copy-Item "$payload\Themes\darkrectified.theme" "$payload\Themes\darkredux.theme" -Force
    $themeDefs = @{
        'darkrectified.theme' = @{ Name = 'Rectify11 Neo Dark';           Path = '%ResourceDir%\Themes\Rectified\Dark.msstyles' }
        'black.theme'         = @{ Name = 'Rectify11 Neo Black';          Path = '%ResourceDir%\Themes\Rectified\Black.msstyles' }
        'darkcolorized.theme' = @{ Name = 'Rectify11 Neo Dark Colorized'; Path = '%ResourceDir%\Themes\Rectified\DarkColorized.msstyles' }
        'darkpartial.theme'   = @{ Name = 'Rectify11 Neo Partial Dark';   Path = '%ResourceDir%\Themes\Rectified\Aero.msstyles' }
        'darkredux.theme'     = @{ Name = 'Rectify11 Neo Redux';          Path = '%ResourceDir%\Themes\Rectified\DarkRedux.msstyles' }
    }
    foreach ($file in $themeDefs.Keys) {
        $fp = Join-Path "$payload\Themes" $file
        if (Test-Path $fp) {
            $txt = Get-Content $fp -Raw
            $txt = $txt -replace '(?m)^DisplayName=.*$', ('DisplayName=' + $themeDefs[$file].Name)
            $txt = $txt -replace '(?m)^Wallpaper=.*$', 'Wallpaper=%windir%\Web\Wallpaper\Rectified\img19.png'
            $txt = $txt -replace '(?m)^Path=.*$', ('Path=' + $themeDefs[$file].Path)
            $txt = $txt -replace '(?m)^SchemeName=.*$', 'SchemeName=@mmres.dll,-800'
            Set-Content -Path $fp -Value $txt -Encoding ASCII
        }
    }
    Write-Output '[OK] Synced unified dark-only payload\Themes (all using img19.png)'
}

# 3. Icons (pre-patched WindhawkR11) + System32 + BackIcons.ttf cleanly separated like Rectify11 Beta!
$whSrc = "$ceRoot\assets\WindhawkR11"
if (Test-Path $whSrc) {
    Copy-Item "$whSrc\theme.ini"          "$payload\Icons\" -Force
    Copy-Item "$whSrc\Windhawk Resources" "$payload\Icons\Windhawk Resources" -Recurse -Force
    $nec = "$whSrc\Necessary Resources"
    if (Test-Path $nec) {
        Get-ChildItem $nec -Filter '*.dll' | Copy-Item -Destination "$payload\System32\" -Force
        if (Test-Path "$nec\BackIcons.ttf") { Copy-Item "$nec\BackIcons.ttf" "$payload\Fonts\" -Force }
    }
    Write-Output '[OK] Separated payload\Icons, payload\System32 DLLs & payload\Fonts\BackIcons.ttf'
}
if (Test-Path "$neoRoot\configs\registry\mmc.exe.manifest") {
    Copy-Item "$neoRoot\configs\registry\mmc.exe.manifest" "$payload\System32\mmc.exe.manifest" -Force
}

# 4. Fluent Glass Prism Branding (logo.png & AppIcon.ico)
foreach ($f in @('logo.png', 'AppIcon.ico')) {
    $src = Join-Path $scratch $f
    if (Test-Path $src) { Copy-Item $src "$payload\Branding\$f" -Force; Write-Output "[OK] Copied branding: $f" }
}

# 5. MIT Companion Windhawk Mods (credit: moobd3 / Rectify11-Plus)
if (Test-Path "$r11Plus\src\WindhawkMods") {
    Get-ChildItem "$r11Plus\src\WindhawkMods" -Filter '*.wh.cpp' | Copy-Item -Destination "$payload\WindhawkMods\" -Force
    Write-Output '[OK] Synced MIT companion mods into payload\WindhawkMods\'
}

# 6. Bundled 7-Zip extractor (for Pack-Release.ps1 & Payload.7z release builds)
foreach ($f in @('7z.exe', '7z.dll')) {
    if (Test-Path "$betaRoot\$f") { Copy-Item "$betaRoot\$f" "$neoRoot\tools\7zip\$f" -Force }
}
if (Test-Path "$neoRoot\tools\7zip\7z.exe") { Write-Output '[OK] Bundled tools\7zip\7z.exe & 7z.dll' }

Get-ChildItem $neoRoot -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
Write-Output '[DONE] Rectify11 Neo mirror-tree payload\ synced cleanly!'
