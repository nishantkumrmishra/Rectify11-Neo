# Rectify11 Neo — Feature Implementation Blueprint & Roadmap

This document tracks **implemented v1.1+ enhancements** and outlines the **cleanest, most reliable implementation design** for every upcoming roadmap feature.

---

## 1. Completed & Hardened Features

- **Full Setup Theme Picker (`MainWindow.cs`, `Install-Rectify11Neo.ps1`, `Program.cs`):** Supports `Neo Dark`, `Neo Light`, `Neo Black (OLED)`, `Dark Colorized`, and `Keep current`, with matched Light/Dark mode, Bloom wallpaper (`img19.png` / `img0.png`), sound scheme (`RectiDark` / `Recti0`), and silent post-reboot activation.
- **Full Setup Typography Picker (`MainWindow.cs`, `Set-SystemFont.ps1`):** Supports `Manrope` (bundled), `Inter` (bundled), `Segoe UI`, `Segoe UI Variable`, `Bahnschrift`, and `Keep current`.
- **Context Menu Size & Layout Selector (`MainWindow.cs`, `AppTheme.cs`, `Install-Rectify11Neo.ps1`):** Inline `SegmentedPill` selector under Portable Nilesoft Shell for **Menu size** (`Thin (Compact)`, `Medium`, `Wide`) and **Menu layout** (`Balanced`, `Ultra-Minimal`, `Power User`, `Classic`), writing the exact same `imports\theme.nss` and `shell.nss` schema used by Control Center.
- **Legacy Official Rectify11 v3 / v4.2 Beta Auto-Heal (`Diagnostics.cs`, `MainWindow.cs`, `Install-Rectify11Neo.ps1`, `ThemeApplier.cs`):**
  - Detects and auto-cleans `C:\Windows\Rectify11`, `C:\Windows\segoe_r11.ttf`, `HKLM\...\Run\ASDF` (`AccentColorizer`), `Uninstall\Rectify`, and legacy `System32\SecureUxTheme.dll` + stale IFEO `GlobalFlag=256` (with rename + `MOVEFILE_DELAY_UNTIL_REBOOT` fallback if locked by `winlogon.exe`).
  - Sanitizes Standard Windhawk (`icon-resource-redirect`) by clearing `IncludeCustom=svchost.exe`, clearing `themeFolder`, and forcing `allResourceRedirect=0`.
  - Fails fast in `ThemeApplier.cs` with clear diagnostics if `SecureUxTheme4.dll` is absent or pending reboot.

---

## 2. Recommended Implementation Plan for Upcoming Roadmap Features

### A. Optional Accent-Colored Rounded Explorer Selection
**Goal:** Selected items in File Explorer show a rounded accent-colored (bluish) outline; unfocused/deselected items show a soft translucent white/grey rounded outline — **opt-in** in Setup Step 4 & Control Center.

- **Best Implementation (Recommended — Custom Windhawk Mod `local@r11-accent-selection`):**
  - Instead of running a separate background `AccentColorizer.exe` process (which patches shared UxTheme bitmaps globally and historically caused white-box glitches on 24H2+), hook `uxtheme!DrawThemeBackground` / `DrawThemeBackgroundEx` exclusively inside `explorer.exe` for `ItemsView::ListView` & `DarkMode_ItemsView::ListView` (`iPartId == LVP_LISTITEM`).
  - Read the live Windows accent color via `dwmapi!DwmGetColorizationColor` (or `HKCU\SOFTWARE\Microsoft\Windows\DWM\ColorizationColor`), lighten slightly in Dark Mode for readability, and draw a crisp anti-aliased rounded border (`Gdiplus::GraphicsPath` or Direct2D) for `LISS_SELECTED` / `LISS_HOTSELECTED` and a soft white/grey border for `LISS_SELECTEDNOTFOCUS` / `LISS_HOT`.
  - **Why this wins:** Zero background process, zero UxTheme bitmap corruption risk across Windows cumulative updates, instant live toggling from Control Center (no reboot), and exact control over corner radius and border thickness.
- **Alternative (Fast Prototype):** Bundle `AccentColorizer.exe` v1.3.5.0 in `C:\ProgramData\Rectify11Neo\AccentColorizer.exe`, launch via a clean Scheduled Task (`Rectify11Neo-AccentColorizer`, never `Run\ASDF`), and default it OFF until validated across 26300+ updates.

---

### B. Automated `theme.ini` Fixes, 5 Richer Icon DLLs & Sound Mod v1.0.3
**Goal:** Apply the 16 `theme.ini` path/typo fixes, upgrade `printui.dll`, `netplwiz.dll`, `newdev.dll`, `iscsicpl.dll`, `aclui.dll`, and bump `logon-logoff-shutdown-sounds` from `v1.0.2` → `v1.0.3` (`hookonsessionchange=1`).

- **Best Implementation:**
  - Add a **build-time validator** in `src/engine/Pack-Release.ps1` that parses `payload\Icons\theme.ini` before compressing `Payload.7z`:
    1. Flags any duplicate left-hand target keys (prevents bugs like official R11's double `mmc.exe`).
    2. Flags stray quotes or missing extensions.
    3. Verifies every right-hand `.\Windhawk Resources\*.dll` file actually exists on disk.
    4. Asserts `shell32.dll` and `explorerframe.dll` always point to `shell32_cp_fixed.dll` and `explorerframe_icons_only.dll` (so unstripped legacy Explorer UIFILEs can never slip into a release).

---

### C. Hybrid Step-6 Progress Backdrop (Hide Explorer Flicker Without Locking Out Users)
**Goal:** Hide the 10–15 seconds of Explorer restart / taskbar flash during installation without taking over the screen on Steps 1–5.

- **Best Implementation (`src/ui/MainWindow.cs`):**
  - Keep `MainWindow` compact (`620×528`) for Steps 1–5.
  - On entering Step 6 (`Progress`), enumerate monitors via Win32 `EnumDisplayMonitors` (no `System.Windows.Forms` dependency needed) and create one borderless WPF backdrop `Window` per monitor:
    - `AllowsTransparency = true`, `WindowStyle = None`, `ShowInTaskbar = false`, `Topmost = false`, `Background = "#CC10141B"` (smooth fade `0 → 1` over `220ms`).
    - Set `this.Owner = primaryBackdrop` (or bring `MainWindow` above the backdrop without `Topmost`) so UAC prompts and system dialogs still appear above everything.
  - Add a small `"Hide backdrop"` link button + `Esc` key handler to dismiss anytime, and close all backdrop windows in `finally` before entering Step 7 (`Complete`).

---

### D. Smart Step 1 When Already Installed (Open Control Center / Repair / Uninstall)
**Goal:** Make re-opening `Rectify11-Neo-Setup.exe` on an already-configured PC feel intentional and effortless.

- **Best Implementation (`Diagnostics.cs` + `MainWindow.cs`):**
  - Add `public bool IsNeoInstalled` checking `File.Exists(@"C:\ProgramData\Rectify11Neo\Rectify11-Neo-ControlCenter.exe")`.
  - When `true`, Step 1 shows:
    - **Open Control Center** (launches installed `Rectify11-Neo-ControlCenter.exe --control-center` and closes Setup)
    - **Reinstall / Repair** (runs the normal Steps 2–5 install flow)
    - **Uninstall** (runs Step 6 Uninstall confirmation)

---

### E. In-App `Credits` Modal (Zero Duplication)
**Goal:** Give clean, instant attribution inside both Setup and Control Center without maintaining two separate credit lists.

- **Best Implementation (`Build-Neo.ps1` + `MainWindow.cs` + `ControlCenterWindow.cs`):**
  - Embed `CREDITS.md` directly into the stub EXE in `Build-Neo.ps1` (`/resource:CREDITS.md,CREDITS.md`).
  - Add a subtle `Credits` `LinkBtn` in Step 1's footer and Control Center's sidebar footer that opens a lightweight modal window rendering the embedded `CREDITS.md` sections cleanly.

---

### F. Save & Restore Pre-Install Setup on Uninstall
**Goal:** Let users return to *their own* pre-install wallpaper, theme, font, and Light/Dark mode on Uninstall instead of always forcing stock Windows 11 Light.

- **Best Implementation (`Install-Rectify11Neo.ps1` + `Uninstall-Rectify11Neo.ps1`):**
  - On first install (only if `C:\ProgramData\Rectify11Neo\backup-state.json` does not already exist, so Repairs never clobber the original snapshot), serialize a small JSON snapshot containing:
    - `AppsUseLightTheme`, `SystemUsesLightTheme`
    - `Wallpaper` (`HKCU\Control Panel\Desktop\WallPaper`)
    - `CurrentTheme` (`HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\CurrentTheme`)
    - `ActiveFont` (`WindowMetrics\StatusFont`)
  - On Uninstall, offer a toggle (`"Restore my pre-install setup"` vs `"Reset to stock Windows 11 Light"`), defaulting to restoring the saved snapshot when `backup-state.json` exists.
