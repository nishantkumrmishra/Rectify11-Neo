# Changelog

All notable releases of **Rectify11 Neo** are documented here.
See [Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases) for downloads and SHA-256 checksums.

## Branch Channels
- **`main`** — Stable, proven releases (`v1.0.0`, future `v1.1.0`)
- **`beta`** — Community testing / release candidates (`v1.1.0-beta.x`)
- **`dev`** — Experimental / unstable builds (`v1.2.0-dev.x`)

---

## [v1.2.0-dev.1] — 2027-01-02 *(Dev Pre-release — Unstable)*
- Added **Standard non-portable Windhawk `2.0.0-beta.1`** installer option (default) alongside **Portable Offline `1.7.3`** fallback on Setup Step 4.
- Added full Standard + Portable Windhawk support in **Rectify11 Neo Control Center** (`Open Windhawk`, tray icon toggle, mod toggles).
- Imported pre-cached Build `26300.10251` `[SymbolCache]` entries into Standard Windhawk registry (`HKLM:\SOFTWARE\Windhawk\Engine\ModsWritable\*`).
- Tracked `InstalledWindhawkByNeo=1` so 1-click Uninstall removes Standard Windhawk **only if Rectify11 Neo installed it**.

## [v1.1.0-beta.1] — 2027-01-01 *(Beta Pre-release — Refreshed)*
- **Control Panel White Bar & Stock Icons Fix:** Stripped UTF-8 BOM from `payload/Icons/theme.ini` and patched `shell32_cp_fixed.dll` UIFILE `#23`/`#24` (`background="20575"` → `themeable(gtc(ControlPanel,1,0,3802), window)`).
- **Post-Reboot Theme Timing Fix:** `ThemeApplier.cs` now applies Dark/Light mode *before* `IThemeManager.ApplyTheme`, retries up to 4 times (`2500ms` backoff), and waits `2500ms` before closing `SystemSettings.exe` in fallback.
- **Offline Windhawk Symbol Cache (Build `26300.10251`):** Pre-cached exact `[SymbolCache]` entries for `uxtheme-hook` (`uxtheme.dll`, `uxinit.dll`, `themeui.dll`) and `windows-11-file-explorer-styler` (`Windows.UI.FileExplorer.dll`).
- **Headless Windhawk UX Fix:** Suppressed `Mod tasks in progress` dialog (`ModTasksDialogDelay=3600000`, `DontAutoShowToolkit=1`), forced `HideTrayIcon=1` when `UI\*.exe` is absent, and disabled broken tray toggle in headless mode.
- **Embedded Fonts & Uninstall Blank Buttons Fix:** Embedded Manrope and Inter as WPF `pack://` resources inside `Rectify11-Neo-Stub.exe`.
- **Self-Healing Legacy Cleanup:** Auto-removes leftover official Rectify11 v4.2 Beta files (`C:\Windows\Rectify11`, `Run\ASDF` `AccentColorizer`, `segoe_r11.ttf`) and legacy `SecureUxTheme v3` (`System32\SecureUxTheme.dll` + stale IFEO entries).
- **Expanded Setup Wizard:** Added full Control Center options directly inside Setup (5 themes, 6 fonts, Context Menu size/layout/material/tint, Explorer MicaBar, Cursors, Sounds, companion fixes).
- **Rectify11 Neo Control Center:** Native Light/Dark WPF app registered in Control Panel, Start Menu, and optional Desktop shortcut, with crash-proof 1-click Uninstall (`Rectify11Neo-Cleanup` pre-logon task).
- **Companion Dark UI Fixes (`local@r11-mica-textfix` v1.5.0):** Fixed light-on-white setup wizards (Steam, NSIS, Inno, MSI) and dark branding banners (`Alt+F4` / `winver`).

## [v1.0.0] — Stable
- Initial standalone offline release for Windows 11 24H2, 25H2, and Build 26300+.
- Unified dark theme pack, patched icons, Portable Windhawk `1.7.3`, Portable Nilesoft Shell, offline MicaForEveryone 2.0, SecureUxTheme 4.0, Manrope typography, `local@r11-dark-titlebar`, and 1-click Uninstall.
- VirusTotal: `66/68` clean (`SHA-256: a97d87a910961aed8f6163723a4a61702b9c77419220c192c9a8dcc2e5769b7c`).
