# Contributing to Rectify11 Neo

Thanks for wanting to help improve **Rectify11 Neo**! Anyone can contribute safely — you do **not** need direct write access to the repository.

## Branch Flow (`dev` → `beta` → `main`)

| Branch | Purpose | Target your PR here when... |
| --- | --- | --- |
| **`dev`** | Experimental & unstable work (`v1.2.0-dev.x`) | Adding new features, Windhawk 2.0 tests, or experimental fixes *(default for most PRs)* |
| **`beta`** | Community testing & release candidates (`v1.1.0-beta.x`) | Sending targeted fixes for the active beta |
| **`main`** | Proven stable releases (`v1.0.0`, future `v1.1.0`) | Docs/hotfixes approved for stable *(protected)* |

## How to Contribute (Fork → Pull Request)

1. **Fork** this repository to your GitHub account.
2. **Create a branch** for your change (e.g., `fix/control-panel-icons` or `feat/accent-selection`).
3. **Keep changes focused and on-topic:**
   - Do **not** delete existing project files or commit unrelated files/personal configs.
   - Do **not** commit large binary packs (`payload/Icons/`, `payload/Portable/`, `payload/Windhawk/`, `release/`, `*.exe`, `*.7z`) — those stay in `.gitignore` and are distributed via GitHub Releases (`Rectify11-Neo-Build-Resources.7z`).
4. **Test safely before opening a PR:**
   - Use `Rectify11-Neo-UI.exe` (or `.\build\Rectify11-Neo-Stub.exe --preview`) to test UI changes without modifying Windows.
   - For installer/uninstaller engine changes, test inside a **VM** or with a **System Restore Point**.
   - Download `Rectify11-Neo-Build-Resources.7z` from [Releases](https://github.com/nishantkumrmishra/Rectify11-Neo/releases) and extract it into the repo root if you need to run `Build-Neo.ps1` / `Pack-Release.ps1`.
5. **Open a Pull Request** targeting `main`.
   - Automated CI (`verify`) checks PowerShell syntax and compiles the C# WPF UI.
   - All PRs require maintainer review (`@nishantkumrmishra`) before merging.

## Important Technical Rules

- **`payload/Icons/theme.ini`:** Always save as **UTF-8 without BOM** (a UTF-8 BOM breaks Win32 `GetPrivateProfileSectionW` in `icon-resource-redirect`).
- **Windhawk `.ini` files:** Always save as **UTF-16 LE** (`-Encoding Unicode` in PowerShell 5.1).
- **Never call `windhawk.exe -exit` mid-session** on Windows 11 Build 26300+ (causes `0xC0000005` live-unload crashes). Defer locked folder/Windhawk uninstall cleanup to `Rectify11Neo-Cleanup` at pre-logon.
- **No destructive `System32` patching:** Keep core OS files untouched and rely on in-memory hooks (`SecureUxTheme 4.0`, `Windhawk`).

## Other Ways to Help (No Coding Required)

- **Test new builds** (`v1.1.0-beta.1` / `v1.2.0-dev.1`) on Windows 11 24H2, 25H2, 26300, or Insider builds and open a [Bug Report](../../issues/new/choose) with your `%TEMP%\Rectify11-Neo-*.log` logs.
- **Contribute `[SymbolCache]` offsets** for other Windows 11 builds (`26100`, `26200`, `26340+`).
- **Improve documentation & screenshots** in `docs/`.
- Check [ROADMAP_IMPLEMENTATION.md](ROADMAP_IMPLEMENTATION.md) for open features and fixes.

## Code Safety & Branch Protection

Direct pushes, force pushes, and deletions on `main` are blocked via GitHub branch protection. Every change lands via a reviewed Pull Request.

See [CONTRIBUTORS.md](CONTRIBUTORS.md) for the list of people helping build and test Rectify11 Neo!
