# Rectify11 Neo

**Rectify11 Neo** is a clean, modular, non-destructive, **100% offline Windows 11 UI refinement suite** engineered specifically for modern Windows 11 builds (**24H2**, **25H2**, **26H2 / Build 26300+**).

Unlike legacy on-disk binary patchers, **Rectify11 Neo** keeps core Windows OS files 100% untouched, packages its entire offline runtime into a **single standalone `Rectify11-Neo-Setup.exe`**, and ships with a clean, minimalist Light Mode 5-step setup wizard.

---

## Download

Grab the standalone offline installer from the **[Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/latest)** page:

- **`Rectify11-Neo-Setup.exe`** (~113 MB) — 100% offline, zero downloads or sibling folders required. Double-click to install or uninstall.

---

## Highlights

- **Clean Light Mode 5-Step Setup Wizard (`src/ui/`):**
  - Minimalist `620 × 528` native Windows 11 Light Mode UI styled with **Manrope** typography, 5-segment progress bar, crisp `Aa` font picker, individual toggle switches for all 11 components, visual review screen, animated circular progress ring, and zero external NuGet/SDK dependencies (compiles with built-in `.NET Framework 4.8 csc.exe`).
- **Unified Dark-Only Visual Styles:**
  - Clean `Rectified\` theme pack with **`Rectify11 Neo Dark`** (`darkrectified.theme`) as default, paired with `img19.png` dark wallpaper and smooth `#202020` Win32 system colors.
- **24H2 / 25H2 / 26H2 (Build 26300+) Fixes Built In:**
  - **Patched Icons + Dark Control Panel:** Surgically strips the 43 legacy 22H2 File Explorer `UIFILE`s (including `StatusBarModule` `#34`) from `shell32.dll` & `explorerframe.dll` while preserving Control Panel Dark Mode (`#17`, `#18`, `#23`, `#24`).
  - **Elevated Dark Titlebars (`local@r11-dark-titlebar`):** Custom 64-bit + 32-bit Windhawk mod that automatically darkens white titlebars on elevated Administrator dialogs, uninstallers (e.g. WinRAR), Regedit, and MMC popups that non-elevated MicaForEveryone cannot reach due to UIPI.
  - **Conflict Safety:** Blocks stacking `SecureUxTheme` over `UltraUXThemePatcher` and cleans up legacy `AccentColorizer v1.2` startup entries.
- **100% Portable, Offline-First Runtime (`C:\ProgramData\Rectify11Neo\`):**
  - **Portable Windhawk:** Precompiled and auto-enabled mods (`icon-resource-redirect`, `local@r11-dark-titlebar`, `windows-11-file-explorer-styler` with `MicaBar`, `windows-11-taskbar-styler` with seamless `TranslucentTaskbar`, and `uxtheme-hook`) — zero manual setup. Cleanly merges if Standard Windhawk is already installed.
  - **Portable Nilesoft Shell:** Pre-configured Acrylic (`effect=3`) context menu with optional cleanup rules (hides Visual Studio & Git clutter).
  - **Offline MicaForEveryone 2.0:** Bundled `.msixbundle` + `WindowsAppRuntime` MSIX for dark Win32 titlebars and Mica backdrops with zero internet needed.
  - **Typography & Extras:** Optional **Manrope** system font (`ClearType`, height `-13`) or stock **Segoe UI**, Rectify11 cursors, avatars, and `mmc.exe.manifest` High-DPI fix.
- **Thorough 1-Click Uninstaller:**
  - Stops Portable Windhawk & removes its scheduled logon task, unregisters Portable Nilesoft Shell, removes `C:\ProgramData\Rectify11Neo\`, helper DLLs, custom themes/cursors/wallpapers, icon caches, and restores stock Windows 11 Aero dark theme, `Control Panel\Colors`, and `Segoe UI` typography.

---

## Repository Layout

```text
Rectify11-Neo/
├── Build-All.bat                    # Full sync, compile & standalone EXE pipeline
├── Install.bat                      # Headless CLI launcher
├── README.md
├── CREDITS.md                       # Full upstream attribution
├── LICENSE
├── .gitignore
├── src/
│   ├── ui/                          # Minimalist Light Mode WPF Setup Wizard (.NET 4.8)
│   │   ├── App.manifest             # Admin elevation + Windows 10/11 OS compatibility GUID
│   │   ├── AppTheme.cs              # Light Mode Fluent XAML styles & toggle switches
│   │   ├── Diagnostics.cs           # Direct registry OS build & conflict detection
│   │   ├── MainWindow.cs            # 5-step Wizard + Progress Ring + Complete screen
│   │   ├── PayloadExtractor.cs      # Single-file PE EOF overlay self-extractor
│   │   └── Program.cs               # Single-instance Mutex, UI Preview mode, crash logging
│   └── engine/                      # Auditable PowerShell automation modules
│       ├── Install-Rectify11Neo.ps1
│       ├── Uninstall-Rectify11Neo.ps1
│       ├── Set-SystemFont.ps1
│       ├── Strip-BrokenUiFiles.ps1
│       ├── Sync-Assets.ps1
│       ├── Export-FromLivePC.ps1
│       ├── Build-Neo.ps1            # Compiles stub + safe dry-run UI preview exe
│       └── Pack-Release.ps1         # Compresses Payload.7z & stitches Rectify11-Neo-Setup.exe
├── configs/                         # MicaForEveryone, Nilesoft Shell, Windhawk & Registry configs
└── payload/
    ├── Avatars/                     # Account avatars
    ├── Branding/                    # Fluent Glass Prism logo.png & AppIcon.ico
    ├── Fonts/                       # Manrope (7 weights) + BackIcons.ttf
    └── WindhawkMods/                # local@r11-dark-titlebar.wh.cpp + MIT companion mods
```

*(Heavy third-party binaries such as patched icon DLLs, Portable Windhawk, Portable Nilesoft Shell, SecureUxTheme, and MicaForEveryone MSIX packages are excluded from git history and distributed directly inside the standalone `Rectify11-Neo-Setup.exe` on GitHub Releases.)*

---

## Building From Source

1. Populate the local `payload\` tree and export precompiled Windhawk / Shell binaries:
   ```powershell
   .\src\engine\Sync-Assets.ps1
   .\src\engine\Export-FromLivePC.ps1
   ```
2. Compile the Light Mode WPF Setup Wizard (and safe `Rectify11-Neo-UI.exe` preview):
   ```powershell
   .\src\engine\Build-Neo.ps1
   ```
3. Pack the single-file offline standalone installer (`release\Rectify11-Neo-Setup.exe`):
   ```powershell
   .\src\engine\Pack-Release.ps1
   ```

See [CREDITS.md](CREDITS.md) for full attribution of all upstream open-source projects, themes, fonts, and Windhawk mods.
