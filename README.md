<h1 align="center">Rectify11 Neo</h1>

<p align="center">A clean, offline, non-destructive Windows 11 dark UI setup built for Windows 11 24H2, 25H2, and Build 26300+.</p>
<p align="center"><a href="https://nishantkumrmishra.github.io/Rectify11-Neo/">Website &amp; Docs</a> · <a href="https://github.com/nishantkumrmishra/Rectify11-Neo/releases/latest">Download latest release</a> · <a href="CREDITS.md">Credits</a> · <a href="LICENSE">License</a></p>

## Download

Grab **`Rectify11-Neo-Setup.exe`** from the [Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/latest) page.

- Single-file, 100% offline installer — no extra downloads or folders needed.
- Core Windows system files stay untouched.
- Includes a full uninstaller to restore stock Windows 11.

## What it includes

- **Themes & wallpaper** · Dark visual styles (`Rectify11 Neo Dark` default) and `img19.png` wallpaper via `SecureUxTheme 4.0`.
- **Icons & Control Panel** · Patched Explorer icons and Dark Control Panel via Portable `Windhawk` (broken 24H2+ Explorer UIFILEs stripped).
- **Titlebars & materials** · `MicaForEveryone 2.0` (bundled offline) plus a custom Windhawk mod (`local@r11-dark-titlebar`) to darken elevated dialogs and uninstallers.
- **Context menu & taskbar** · Portable `Nilesoft Shell` Acrylic menu and seamless `TranslucentTaskbar`.
- **Typography & extras** · `Manrope` system font (or stock `Segoe UI`), cursors, account avatars, and `mmc.exe` High-DPI manifest.

## Build from source

Everything needed to inspect the code or rebuild the standalone installer is provided:

1. Clone this repository.
2. Download **`Rectify11-Neo-Build-Resources.7z`** from [Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/latest) and extract it into the repository root (this adds all patched icon DLLs, Portable Windhawk, Portable Nilesoft Shell, cursors, MSIX/MSI packages, and `7z`).
3. Compile the UI and pack the standalone executable:
   ```powershell
   .\src\engine\Build-Neo.ps1
   .\src\engine\Pack-Release.ps1
   ```
   The standalone installer is output to `release\Rectify11-Neo-Setup.exe`. You can also test UI changes safely without touching Windows using `Rectify11-Neo-UI.exe`.

## Structure

- `src/ui/` · Light Mode 5-step WPF setup wizard (`.NET Framework 4.8`, compiles with built-in `csc.exe`).
- `src/engine/` · PowerShell install, uninstall, font, and packaging scripts.
- `configs/` · Declarative configs for MicaForEveryone, Nilesoft Shell, Windhawk, and registry tweaks.
- `payload/` · Themes, wallpaper, fonts, avatars, branding, helper files, and Windhawk `.wh.cpp` mod sources.

## Credits

Built on top of open-source work from the Rectify11 community, Windhawk, SecureUxTheme, MicaForEveryone, Nilesoft Shell, and Manrope. See [CREDITS.md](CREDITS.md) for full attribution.
