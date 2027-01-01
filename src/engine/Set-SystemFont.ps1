<#
.SYNOPSIS
    Installs and applies a clean System UI Font (Manrope, Inter, or stock Segoe UI) with ClearType enabled.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Manrope', 'Inter', 'SegoeUI', 'SegoeUIVariable', 'Bahnschrift', 'KeepCurrent')]
    [string]$FontPreset,
    [string]$FontsAssetDir
)

$ErrorActionPreference = 'Stop'

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) { throw 'Administrator privileges are required.' }

function New-LogFontBytes([string]$FaceName, [int]$Height = -12, [int]$Weight = 400, [byte]$CharSet = 1, [byte]$Quality = 5) {
    $lf = New-Object byte[] 92
    [Array]::Copy([BitConverter]::GetBytes([int]$Height), 0, $lf, 0, 4)
    [Array]::Copy([BitConverter]::GetBytes([int]$Weight), 0, $lf, 16, 4)
    $lf[23] = $CharSet
    $lf[26] = $Quality
    $nameBytes = [System.Text.Encoding]::Unicode.GetBytes($FaceName)
    [Array]::Copy($nameBytes, 0, $lf, 28, [Math]::Min($nameBytes.Length, 62))
    return $lf
}

function Install-FontFolder([string]$dir, [hashtable]$regMap, [string]$filter) {
    if (-not (Test-Path $dir)) { return }
    Get-ChildItem $dir -Filter $filter -ErrorAction SilentlyContinue | ForEach-Object {
        $dest = Join-Path 'C:\Windows\Fonts' $_.Name
        if (-not (Test-Path $dest)) { Copy-Item $_.FullName -Destination $dest -Force }
        $regName = if ($regMap.ContainsKey($_.Name)) { $regMap[$_.Name] } else { "$($_.BaseName) (TrueType)" }
        New-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts' -Name $regName -Value $_.Name -PropertyType String -Force | Out-Null
    }
}

# Resolve payload\Fonts root so both Manrope and Inter are always staged offline for Control Center switching
$fontsRoot = $null
if ($FontsAssetDir) {
    if ((Split-Path -Leaf $FontsAssetDir) -eq 'Manrope' -or (Split-Path -Leaf $FontsAssetDir) -eq 'Inter') {
        $fontsRoot = Split-Path -Parent $FontsAssetDir
    } else {
        $fontsRoot = $FontsAssetDir
    }
} else {
    $fontsRoot = Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'payload\Fonts'
}

if ($FontPreset -ne 'SegoeUI' -and $fontsRoot -and (Test-Path $fontsRoot)) {
    Install-FontFolder (Join-Path $fontsRoot 'Manrope') @{
        'Manrope-ExtraLight.ttf' = 'Manrope ExtraLight (TrueType)'
        'Manrope-Light.ttf'      = 'Manrope Light (TrueType)'
        'Manrope-Regular.ttf'    = 'Manrope Regular (TrueType)'
        'Manrope-Medium.ttf'     = 'Manrope Medium (TrueType)'
        'Manrope-SemiBold.ttf'   = 'Manrope SemiBold (TrueType)'
        'Manrope-Bold.ttf'       = 'Manrope Bold (TrueType)'
        'Manrope-ExtraBold.ttf'  = 'Manrope ExtraBold (TrueType)'
    } 'Manrope-*.ttf'

    Install-FontFolder (Join-Path $fontsRoot 'Inter') @{
        'Inter-Light.ttf'    = 'Inter Light (TrueType)'
        'Inter-Regular.ttf'  = 'Inter Regular (TrueType)'
        'Inter-Medium.ttf'   = 'Inter Medium (TrueType)'
        'Inter-SemiBold.ttf' = 'Inter SemiBold (TrueType)'
        'Inter-Bold.ttf'     = 'Inter Bold (TrueType)'
    } 'Inter-*.ttf'
}

if ($FontPreset -eq 'KeepCurrent') { Write-Output '[SKIP] Staged bundled fonts; keeping current system UI font.'; return }

$wmPath = 'HKCU:\Control Panel\Desktop\WindowMetrics'
$fsPath = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes'
$fontMetrics = @('CaptionFont', 'IconFont', 'MenuFont', 'MessageFont', 'SmCaptionFont', 'StatusFont')

if ($FontPreset -eq 'Manrope') {
    $lfBytes = New-LogFontBytes -FaceName 'Manrope' -Height -13 -Weight 400 -CharSet 1 -Quality 5
    foreach ($fn in $fontMetrics) { Set-ItemProperty -Path $wmPath -Name $fn -Value $lfBytes -Type Binary }
    Set-ItemProperty -Path $wmPath -Name 'MenuHeight' -Value '-285' -Force
    Set-ItemProperty -Path $wmPath -Name 'MenuWidth'  -Value '-285' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg'   -Value 'Manrope' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg 2' -Value 'Manrope' -Force
    Write-Output '[OK] Applied Manrope (height=-13, ClearType) to WindowMetrics & legacy Win32 dialogs.'
}
elseif ($FontPreset -eq 'Inter') {
    $lfBytes = New-LogFontBytes -FaceName 'Inter' -Height -13 -Weight 400 -CharSet 1 -Quality 5
    foreach ($fn in $fontMetrics) { Set-ItemProperty -Path $wmPath -Name $fn -Value $lfBytes -Type Binary }
    Set-ItemProperty -Path $wmPath -Name 'MenuHeight' -Value '-285' -Force
    Set-ItemProperty -Path $wmPath -Name 'MenuWidth'  -Value '-285' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg'   -Value 'Inter' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg 2' -Value 'Inter' -Force
    Write-Output '[OK] Applied Inter (height=-13, ClearType) to WindowMetrics & legacy Win32 dialogs.'
}
elseif ($FontPreset -eq 'SegoeUI') {
    $lfBytes = New-LogFontBytes -FaceName 'Segoe UI' -Height -12 -Weight 400 -CharSet 1 -Quality 5
    foreach ($fn in $fontMetrics) { Set-ItemProperty -Path $wmPath -Name $fn -Value $lfBytes -Type Binary }
    Set-ItemProperty -Path $wmPath -Name 'MenuHeight' -Value '-285' -Force
    Set-ItemProperty -Path $wmPath -Name 'MenuWidth'  -Value '-285' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg'   -Value 'Segoe UI' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg 2' -Value 'Segoe UI' -Force
    Write-Output '[OK] Applied Segoe UI (height=-12, ClearType).'
}
elseif ($FontPreset -eq 'SegoeUIVariable') {
    $lfBytes = New-LogFontBytes -FaceName 'Segoe UI Variable Text' -Height -12 -Weight 400 -CharSet 1 -Quality 5
    foreach ($fn in $fontMetrics) { Set-ItemProperty -Path $wmPath -Name $fn -Value $lfBytes -Type Binary }
    Set-ItemProperty -Path $wmPath -Name 'MenuHeight' -Value '-285' -Force
    Set-ItemProperty -Path $wmPath -Name 'MenuWidth'  -Value '-285' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg'   -Value 'Segoe UI Variable Text' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg 2' -Value 'Segoe UI Variable Text' -Force
    Write-Output '[OK] Applied Segoe UI Variable Text (height=-12, ClearType).'
}
elseif ($FontPreset -eq 'Bahnschrift') {
    $lfBytes = New-LogFontBytes -FaceName 'Bahnschrift' -Height -12 -Weight 400 -CharSet 1 -Quality 5
    foreach ($fn in $fontMetrics) { Set-ItemProperty -Path $wmPath -Name $fn -Value $lfBytes -Type Binary }
    Set-ItemProperty -Path $wmPath -Name 'MenuHeight' -Value '-285' -Force
    Set-ItemProperty -Path $wmPath -Name 'MenuWidth'  -Value '-285' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg'   -Value 'Bahnschrift' -Force
    Set-ItemProperty -Path $fsPath -Name 'MS Shell Dlg 2' -Value 'Bahnschrift' -Force
    Write-Output '[OK] Applied Bahnschrift (height=-12, ClearType).'
}
