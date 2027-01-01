<#
.SYNOPSIS
    Surgically strips incompatible legacy File Explorer UIFILEs from WindhawkR11 DLLs
    while preserving Control Panel Dark Mode UIFILEs (#17, #18, #23, #24) and all icons/bitmaps.
#>
param([Parameter(Mandatory = $true)][string]$WindhawkR11Dir)
$ErrorActionPreference = 'Stop'

$code = @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class NeoUiFilePatcher {
    delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, IntPtr lParam);
    delegate bool EnumResLangProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, ushort wIDLanguage, IntPtr lParam);
    [DllImport("kernel32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string lpFileName, IntPtr hFile, uint dwFlags);
    [DllImport("kernel32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern bool EnumResourceNamesW(IntPtr hModule, string lpszType, EnumResNameProc lpEnumFunc, IntPtr lParam);
    [DllImport("kernel32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern bool EnumResourceLanguagesW(IntPtr hModule, string lpszType, IntPtr lpName, EnumResLangProc lpEnumFunc, IntPtr lParam);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool FreeLibrary(IntPtr hModule);
    [DllImport("kernel32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern IntPtr BeginUpdateResourceW(string pFileName, bool bDeleteExistingResources);
    [DllImport("kernel32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern bool UpdateResourceW(IntPtr hUpdate, string lpType, IntPtr lpName, ushort wLanguage, IntPtr lpData, uint cb);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool EndUpdateResourceW(IntPtr hUpdate, bool fDiscard);

    public static int StripExcept(string dllPath, ushort[] keepIds) {
        var keep = new HashSet<ushort>(keepIds ?? new ushort[0]);
        var entries = new List<Tuple<bool, ushort, string, ushort>>();
        IntPtr hMod = LoadLibraryExW(dllPath, IntPtr.Zero, 0x00000002);
        if (hMod == IntPtr.Zero) throw new Exception("LoadLibraryEx failed: " + Marshal.GetLastWin32Error());
        var names = new List<Tuple<bool, ushort, string>>();
        EnumResourceNamesW(hMod, "UIFILE", (m, t, n, p) => {
            if (((long)n >> 16) == 0) { ushort id = (ushort)n.ToInt64(); if (!keep.Contains(id)) names.Add(Tuple.Create(true, id, (string)null)); }
            else names.Add(Tuple.Create(false, (ushort)0, Marshal.PtrToStringUni(n)));
            return true;
        }, IntPtr.Zero);
        foreach (var item in names) {
            IntPtr ptr = item.Item1 ? (IntPtr)item.Item2 : Marshal.StringToHGlobalUni(item.Item3);
            EnumResourceLanguagesW(hMod, "UIFILE", ptr, (m, t, n, lang, p) => { entries.Add(Tuple.Create(item.Item1, item.Item2, item.Item3, lang)); return true; }, IntPtr.Zero);
            if (!item.Item1) Marshal.FreeHGlobal(ptr);
        }
        FreeLibrary(hMod);
        if (entries.Count == 0) return 0;
        IntPtr hUpd = BeginUpdateResourceW(dllPath, false);
        int removed = 0;
        foreach (var e in entries) {
            IntPtr ptr = e.Item1 ? (IntPtr)e.Item2 : Marshal.StringToHGlobalUni(e.Item3);
            if (UpdateResourceW(hUpd, "UIFILE", ptr, e.Item4, IntPtr.Zero, 0)) removed++;
            if (!e.Item1) Marshal.FreeHGlobal(ptr);
        }
        EndUpdateResourceW(hUpd, false);
        return removed;
    }
}
'@
if (-not ('NeoUiFilePatcher' -as [type])) { Add-Type -TypeDefinition $code }

$resDir = Join-Path $WindhawkR11Dir 'Windhawk Resources'
if (Test-Path (Join-Path $resDir 'shell32.dll')) {
    $dst = Join-Path $resDir 'shell32_cp_fixed.dll'
    Copy-Item (Join-Path $resDir 'shell32.dll') $dst -Force
    $r = [NeoUiFilePatcher]::StripExcept($dst, [uint16[]]@(17, 18, 23, 24))
    Write-Output "[OK] shell32_cp_fixed.dll: stripped $r File Explorer UIFILEs (kept Control Panel dark #17,#18,#23,#24)."
}
if (Test-Path (Join-Path $resDir 'explorerframe.dll')) {
    $dst = Join-Path $resDir 'explorerframe_icons_only.dll'
    Copy-Item (Join-Path $resDir 'explorerframe.dll') $dst -Force
    $r = [NeoUiFilePatcher]::StripExcept($dst, [uint16[]]@())
    Write-Output "[OK] explorerframe_icons_only.dll: stripped $r File Explorer UIFILEs."
}
$iniPath = Join-Path $WindhawkR11Dir 'theme.ini'
if (Test-Path $iniPath) {
    $ini = Get-Content $iniPath -Raw
    $ini = $ini -replace '(?i)=.\\Windhawk Resources\\shell32[^\r\n]*\.dll', '=.\Windhawk Resources\shell32_cp_fixed.dll'
    $ini = $ini -replace '(?i)=.\\Windhawk Resources\\explorerframe[^\r\n]*\.dll', '=.\Windhawk Resources\explorerframe_icons_only.dll'
    [System.IO.File]::WriteAllText($iniPath, $ini, (New-Object System.Text.UTF8Encoding($false)))
    Write-Output "[OK] Updated $iniPath (UTF-8 without BOM)"
}
