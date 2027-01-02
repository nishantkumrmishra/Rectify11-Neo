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
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="CONTRIBUTING.md">Contribute</a> ·
  <a href="CREDITS.md">Credits</a>
</p>

<p align="center">
  <img src="docs/assets/images/showcase-control-panel.png" alt="Dark Control Panel" width="49%" />
  <img src="docs/assets/images/showcase-explorer.png" alt="Dark File Explorer with MicaBar and Manrope" width="49%" />
</p>

## About this project

**Rectify11 Neo** is an **unofficial, community-driven build** based on **Rectify11 v4.2 Beta** resources, rebuilt as an improved, non-destructive offline variant for Windows 11 24H2, 25H2, and Build 26300+. It is not an official Rectify11 release and is not meant to replace official Rectify11 v4/v4.5 development — it focuses on fixing real 24H2/26300+ issues today while keeping everything cleanly reversible.

The installer UI, PowerShell automation scripts, and helper fixes were built with **AI assistance** and then tested, debugged, and verified directly on Windows 11 Build 26300. Every line of C#, PowerShell, and Windhawk mod code is open in this repository for anyone to inspect or rebuild from scratch. All original themes, icons, cursors, and third-party tools belong to their respective authors and are credited in [CREDITS.md](CREDITS.md).

## Download & Setup

Choose either the **Stable** release or the latest **Beta** preview (both are single-file, 100% offline installers):

| Channel | Version | Download | Highlights |
| --- | --- | --- | --- |
| **Stable** | [`v1.0.0`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/tag/v1.0.0) | **[`Rectify11-Neo-Setup.exe`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.0.0/Rectify11-Neo-Setup.exe)** (`113 MB`) | Proven stable release |
| **Beta** | [`v1.1.0-beta.1`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/tag/v1.1.0-beta.1) | **[`Rectify11-Neo-Setup.exe`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.1.0-beta.1/Rectify11-Neo-Setup.exe)** (`122 MB`) | Updated v4.2-based build: Control Center, full Setup options, auto-cleanup, BOM-free icons, embedded fonts & pre-cached 26300 symbols |
| **Dev (Unstable)** | [`v1.2.0-dev.1`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/tag/v1.2.0-dev.1) | **[`Rectify11-Neo-Setup.exe`](https://github.com/nishantkumrmishra/Rectify11-Neo/releases/download/v1.2.0-dev.1/Rectify11-Neo-Setup.exe)** (`140 MB`) | **Most unstable — testing / VMs only.** Adds non-portable **Windhawk `2.0.0-beta.1`** installer (UI + tray icon + `Ctrl+Win+W`) with Portable `1.7.3` fallback |

> [!IMPORTANT]
> **First restart after installing (Beta):** Always click **Start → Power → Restart** (not *Shut down*, since Fast Startup skips loading `SecureUxTheme4.dll`). On that very first boot, **wait up to 2–5 minutes max** while Windows finishes applying the theme and initializing Windhawk (you may see brief screen flickers or Windows' blue "Please wait" screen once or twice — normal restarts won't repeat this). Afterwards, switch themes anytime from **Rectify11 Neo Control Center** or **Settings → Personalization → Themes**.

- Single-file offline installer — no internet or external folders required.
- Non-destructive — core Windows system files stay untouched.
- Includes a 1-click **Uninstall** option inside both Setup and Control Center to restore stock Windows 11.

<p align="center">
  <img src="docs/assets/images/setup-welcome.png" alt="Setup Step 1: Welcome" width="48%" />
  &nbsp;
  <img src="docs/assets/images/setup-review.png" alt="Setup Step 5: Review" width="48%" />
</p>

## What it includes

- **Themes & wallpaper** · Full visual style picker in both Setup and Control Center (**Neo Dark**, **Neo Light**, **Neo Black OLED**, **Dark Colorized**, or **Keep current**) with `img19.png` / `img0.png` Bloom wallpapers via `SecureUxTheme 4.0`.
- **Icons & Control Panel** · Patched Explorer icons and Dark Control Panel via Portable `Windhawk` (broken 24H2+ Explorer UIFILEs stripped, plus Control Panel "Organize" overlap and Help `?` glyph fixed).
- **Titlebars & materials** · `MicaForEveryone 2.0` (bundled offline) plus custom Windhawk mods (`local@r11-dark-titlebar`, `local@r11-mica-textfix`, `local@r11-browser-fix`, `local@r11-listfix`) to darken elevated dialogs, white setup wizards, Shut Down / `winver` branding banners, browser form fields, and legacy list selections.
- **Context menu & taskbar** · Portable `Nilesoft Shell` Acrylic menu with selectable **Size** (`Thin`, `Medium`, `Wide`) and **Layout** (`Balanced`, `Ultra-Minimal`, `Power User`, `Classic`) directly in Setup & Control Center, plus seamless `TranslucentTaskbar`.
- **Typography, sounds & extras** · Bundled **Manrope** and **Inter** plus built-in **Segoe UI**, **Segoe UI Variable**, and **Bahnschrift**; Rectified Dark & Light sound schemes, cursors, account avatars, and `mmc.exe` High-DPI manifest.
- **Control Center & Self-Healing Installer** · Native Light/Dark **Rectify11 Neo Control Center** (registered in Control Panel, Start Menu & optional Desktop shortcut), plus automatic pre-install cleanup of leftover official Rectify11 v3/v4 files, legacy `SecureUxTheme v3` (`SecureUxTheme.dll`), and unsafe Windhawk `svchost.exe` hooks.

## Beta Known Issues (`v1.1.0-beta.1`)

- **First-boot setup delay (2–5 min max) & flicker:** After the first **Restart** following installation, Windows may briefly show a blue **"Please wait"** screen or flicker once or twice while applying your custom theme (`Rectify11Neo-ApplyTheme`). Give it up to 2–5 minutes once; normal restarts afterwards are fast.
- **Must use Restart (not Shut down):** With Fast Startup enabled, *Shut down* resumes a hibernated kernel and won't load `SecureUxTheme4.dll`. Always use **Start → Power → Restart**.
- **Headless Portable Windhawk:** To keep the offline installer compact (~122 MB instead of ~450 MB), Windhawk's UI and compiler are intentionally not bundled. Its tray icon and `Mod tasks in progress` popup are kept hidden — use **Rectify11 Neo Control Center** (or **Settings → Personalization → Themes**) to switch themes and options.
- **Insider / newer builds (e.g., `26340+`):** Pre-cached offline symbol offsets are bundled for Build `26300.10251`. On other Windows 11 builds, Windhawk safely ignores them and downloads matching symbols on first online boot.

## Roadmap

Planned improvements tracked in [ROADMAP_IMPLEMENTATION.md](ROADMAP_IMPLEMENTATION.md) and [ROADMAP_IDEAS.txt](ROADMAP_IDEAS.txt):

- **Optional Accent-Colored Rounded Explorer Selection** · Opt-in toggle in Setup & Control Center for rounded accent-colored selected borders and soft white/grey unfocused borders in File Explorer.
- **Icon Pack & Sound Mod Refreshes** · Fix 16 `theme.ini` path/typo entries, upgrade 5 richer icon/bitmap DLLs (`printui`, `netplwiz`, `newdev`, `iscsicpl`, `aclui`), and update `logon-logoff-shutdown-sounds` to `v1.0.3`.
- **Hybrid Step-6 Progress Backdrop** · Keep Steps 1–5 compact, and fade in a calm, dismissible frosted backdrop only during Step 6 installation/uninstallation to hide Explorer restart flicker without blocking UAC prompts.
- **Smart Re-Run & Backup/Restore** · Quick "Open Control Center" / "Repair" options when already installed, an in-app `Credits` modal, and optional pre-install snapshot restoration on Uninstall.

## Security & VirusTotal

| Check | Result |
|---|---|
| **VirusTotal Scan (`v1.0.0`)** | **[66 / 68 clean](https://www.virustotal.com/gui/file/f9f6b71af5d69920ded910ce16e37bbb596af01fb0b7fb8cd551f495680f3d88)** |
| **Major Vendors** | Undetected on Microsoft Defender, Bitdefender, Kaspersky, ESET-NOD32, Malwarebytes, CrowdStrike Falcon, SentinelOne, Sophos & Google |
| **False Positives (2)** | `Bkav Pro`, `SecureAge` *(generic static ML heuristics)* |
| **SHA-256 (v1.0.0 Stable)** | `a97d87a910961aed8f6163723a4a61702b9c77419220c192c9a8dcc2e5769b7c` |
| **SHA-256 (v1.1.0-beta.1)** | `bb26d64f9d7c075368dfbfff96431e2da1067ec74f8523ee5a762e4d9defc85b` |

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

## Contributing

Anyone can help safely via **Fork → Pull Request** (no direct write access needed — `main` is protected and checked by CI). See [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines and [CONTRIBUTORS.md](CONTRIBUTORS.md) for the people building and testing Rectify11 Neo.

## Credits

Built on top of open-source work from the Rectify11 community, Windhawk, SecureUxTheme, MicaForEveryone, Nilesoft Shell, and Manrope. See [CREDITS.md](CREDITS.md) for full attribution.
