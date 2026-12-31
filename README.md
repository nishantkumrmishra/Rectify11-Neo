<p align="center">
  <img src="payload/Branding/logo.png" alt="Rectify11 Neo Icon" width="76" />
</p>

<h1 align="center">Rectify11 Neo</h1>

<p align="center">An unofficial, community-driven offline dark UI setup for Windows 11 24H2, 25H2, and Build 26300+.</p>
<p align="center">
  <a href="https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.0.0/Rectify11-Neo-Setup.exe"><strong>Download Stable (v1.0.0)</strong></a> ·
  <a href="https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.1.0-beta.1/Rectify11-Neo-Setup.exe"><strong>Download Beta (v1.1.0-beta.1)</strong></a> ·
  <a href="https://nishantkumrmishra.github.io/Rectify11-Neo/">Website &amp; Docs</a> ·
  <a href="https://github.com/nishantkumrmishra/Rectify11-Neo/releases">Releases</a> ·
  <a href="CREDITS.md">Credits</a>
</p>

<p align="center">
  <img src="docs/assets/images/showcase-control-panel.png" alt="Dark Control Panel" width="49%" />
  <img src="docs/assets/images/showcase-explorer.png" alt="Dark File Explorer with MicaBar and Manrope" width="49%" />
</p>

## About this project

**Rectify11 Neo** is an **unofficial, community-driven build** — it is not an official Rectify11 release and is not meant to replace the upcoming Rectify11 v4/v4.5. Because older Rectify11 v3.x releases run into visual glitches on Windows 11 24H2, 25H2, and Build 26300+ while v4 is still in development, this project packages existing Rectify11 resources and community tools into a clean, non-destructive setup that works reliably today.

The installer UI, PowerShell automation scripts, and helper fixes were built with **AI assistance** and then tested, debugged, and verified directly on Windows 11 Build 26300. Every line of C#, PowerShell, and Windhawk mod code is open in this repository for anyone to inspect or rebuild from scratch. All original themes, icons, cursors, and third-party tools belong to their respective authors and are credited in [CREDITS.md](CREDITS.md).

## Download & Setup

Choose either the **Stable** release or the latest **Beta** preview (both are single-file, 100% offline installers):

| Channel | Version | Download | Highlights |
| --- | --- | --- | --- |
| **Stable** | [`v1.0.0`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/tag/v1.0.0) | **[`Rectify11-Neo-Setup.exe`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.0.0/Rectify11-Neo-Setup.exe)** (`113 MB`) | Proven stable release |
| **Beta** | [`v1.1.0-beta.1`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/tag/v1.1.0-beta.1) | **[`Rectify11-Neo-Setup.exe`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.1.0-beta.1/Rectify11-Neo-Setup.exe)** (`116 MB`) | New Control Center, bundled Inter font, silent theme activation & improved 1-click Uninstall |

- Single-file offline installer — no internet or external folders required.
- Non-destructive — core Windows system files stay untouched.
- Includes a 1-click **Uninstall** option inside both Setup and Control Center to restore stock Windows 11.

<p align="center">
  <img src="docs/assets/images/setup-welcome.png" alt="Setup Step 1: Welcome" width="48%" />
  &nbsp;
  <img src="docs/assets/images/setup-review.png" alt="Setup Step 5: Review" width="48%" />
</p>

## What it includes

- **Themes & wallpaper** · Dark visual styles (`Rectify11 Neo Dark` default) and `img19.png` wallpaper via `SecureUxTheme 4.0`.
- **Icons & Control Panel** · Patched Explorer icons and Dark Control Panel via Portable `Windhawk` (broken 24H2+ Explorer UIFILEs stripped).
- **Titlebars & materials** · `MicaForEveryone 2.0` (bundled offline) plus a custom Windhawk mod (`local@r11-dark-titlebar`) to darken elevated dialogs and uninstallers.
- **Context menu & taskbar** · Portable `Nilesoft Shell` Acrylic menu and seamless `TranslucentTaskbar`.
- **Typography & extras** · `Manrope` system font (or stock `Segoe UI`), cursors, account avatars, and `mmc.exe` High-DPI manifest.

## Security & VirusTotal

| Check | Result |
|---|---|
| **VirusTotal Scan** | **[66 / 68 clean](https://www.virustotal.com/gui/file/f9f6b71af5d69920ded910ce16e37bbb596af01fb0b7fb8cd551f495680f3d88)** |
| **Major Vendors** | Undetected on Microsoft Defender, Bitdefender, Kaspersky, ESET-NOD32, Malwarebytes, CrowdStrike Falcon, SentinelOne, Sophos & Google |
| **False Positives (2)** | `Bkav Pro`, `SecureAge` *(generic static ML heuristics)* |
| **SHA-256 (v1.0.0 Stable)** | `a97d87a910961aed8f6163723a4a61702b9c77419220c192c9a8dcc2e5769b7c` |
| **SHA-256 (v1.1.0-beta.1)** | `f159f0eeda330b1c408bafe6040cf4be9eec7d327833e8e0ad061b25da96910d` |

> [!NOTE]
> **Why 2 generic ML vendors flag it:** `Rectify11-Neo-Setup.exe` is a free, unsigned `.NET` setup executable with a 110 MB LZMA2-compressed offline archive appended as a high-entropy PE overlay (`7.99` entropy). Aggressive static ML engines commonly flag unsigned self-extracting installers with large compressed overlays. All source code is open in `src/` — you can audit every script or compile the executable yourself below.

## Build from source

Everything needed to inspect the code or rebuild the standalone installer is provided:

1. Clone this repository.
2. Download **[`Rectify11-Neo-Build-Resources.7z`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.1.0-beta.1/Rectify11-Neo-Build-Resources.7z)** from [Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases) and extract it into the repository root.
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
- `docs/` · Static documentation website hosted on GitHub Pages.

## Credits

Built on top of open-source work from the Rectify11 community, Windhawk, SecureUxTheme, MicaForEveryone, Nilesoft Shell, and Manrope. See [CREDITS.md](CREDITS.md) for full attribution.
