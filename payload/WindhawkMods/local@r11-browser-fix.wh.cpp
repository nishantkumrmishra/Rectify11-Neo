// ==WindhawkMod==
// @id              r11-browser-fix
// @name            Rectify11 Browser Form Field Fix
// @description     Fixes dark (#202020) web form inputs with unreadable black text across Edge, Chrome, Firefox & ALL Chromium/Gecko/WebView2/Electron browsers — auto-refreshes open tabs live while keeping browser Dark Mode & dark Open/Save dialogs intact
// @version         1.1.0
// @author          Rectify11 Plus+ (moobd3)
// @include         *
// @exclude         dwm.exe
// @exclude         explorer.exe
// @exclude         windhawk.exe
// @exclude         windhawk-ui.exe
// @exclude         svchost.exe
// @exclude         SearchIndexer.exe
// @exclude         SearchHost.exe
// @exclude         SearchProtocolHost.exe
// @exclude         RuntimeBroker.exe
// @exclude         dllhost.exe
// @exclude         conhost.exe
// @exclude         csrss.exe
// @exclude         winlogon.exe
// @exclude         LogonUI.exe
// @exclude         ShellExperienceHost.exe
// @exclude         StartMenuExperienceHost.exe
// @exclude         SystemSettings.exe
// @exclude         ApplicationFrameHost.exe
// @exclude         Taskmgr.exe
// @exclude         EasyAntiCheat.exe
// @exclude         EasyAntiCheat_EOS.exe
// @exclude         BEService.exe
// @exclude         vgc.exe
// @exclude         vgtray.exe
// @exclude         VALORANT-Win64-Shipping.exe
// @exclude         cs2.exe
// @compilerOptions -luser32 -luxtheme
// ==/WindhawkMod==

// ==WindhawkModReadme==
/*
# Rectify11 Browser Form Field Fix (v1.1.0)

Fixes a classic dark custom visual-style bug across **Microsoft Edge and ALL web browsers**
(Chrome, Firefox, Brave, Opera, Opera GX, Vivaldi, Zen, Floorp, Arc, Comet, Yandex, DuckDuckGo,
Waterfox, LibreWolf, Thorium, Supermium, Maxthon, Tor, WebView2, Electron & CEF embedded browsers)
where `<input>`, `<textarea>`, `<select>`, and form fields using CSS system colors (`Field`, `Window`,
`Canvas`, `ButtonFace`) render as a dark **`#202020`** box with unreadable **`#000000`** black text
on light webpages.

### What's New in v1.1.0
- **Works Automatically Across ALL Browsers & Web Engines:** Detects Chromium, Edge, Firefox/Gecko,
  WebView2, Electron, CEF, WebKit, and QtWebEngine automatically (even custom browser forks or
  embedded webviews) while leaving native Win32 apps completely unhooked (zero overhead).
- **Instant Live Refresh (No Restart Needed):** Posts `WM_SYSCOLORCHANGE` asynchronously to open
  browser windows upon load so already-running browsers — including **Microsoft Edge with Startup
  Boost** — refresh their cached CSS system colors immediately.
- **Preserves Dark Mode & Dark Open/Save Dialogs:** Browser dark toolbars, `prefers-color-scheme: dark`,
  Windows High Contrast Mode, and Windows `Open / Save / Print` dialogs (`C:\Windows\*`) stay 100% intact.
*/
// ==/WindhawkModReadme==

// ==WindhawkModSettings==
/*
- enabled: true
  $name: Enable browser form field fix
  $description: Restore stock Windows 11 CSS system colors (Field, Window, Canvas, ButtonFace) across Edge and all web browsers so light-page form inputs stay readable while browser Dark Mode remains active
- preserveFileDialogs: true
  $name: Keep Open/Save file dialogs dark
  $description: Only apply stock colors to browser rendering engine modules so Windows Open/Save/Print dialogs hosted inside the browser stay in Rectify11 Dark Mode
*/
// ==/WindhawkModSettings==

#define NOMINMAX
#include <windows.h>
#include <uxtheme.h>

static volatile LONG g_enabled = 1;
static volatile LONG g_preserveFileDialogs = 1;
static bool g_hooksInstalled = false;

static wchar_t g_winDir[MAX_PATH] = {};
static size_t  g_winDirLen = 0;

struct ModuleCacheEntry {
    HMODULE hMod;
    bool    isWindowsDll;
};

static const int kCacheSize = 64;
static ModuleCacheEntry g_modCache[kCacheSize] = {};
static int g_modCacheCount = 0;
static SRWLOCK g_modCacheLock = SRWLOCK_INIT;

static volatile ULONGLONG g_lastEnvCheckTick = 0;
static volatile LONG g_shouldOverrideEnv = 0;

using GetSysColor_t = DWORD (WINAPI*)(int nIndex);
using GetThemeSysColor_t = COLORREF (WINAPI*)(HTHEME hTheme, int iColorId);

static GetSysColor_t GetSysColor_Orig = nullptr;
static GetThemeSysColor_t GetThemeSysColor_Orig = nullptr;

static int CalcLum(COLORREF c) {
    return ((int)GetRValue(c) * 299 + (int)GetGValue(c) * 587 + (int)GetBValue(c) * 114) / 1000;
}

static bool FileExistsInDir(const wchar_t* dir, const wchar_t* fileName) {
    wchar_t full[MAX_PATH] = {};
    size_t dlen = wcslen(dir);
    size_t flen = wcslen(fileName);
    if (dlen + 1 + flen >= MAX_PATH) return false;
    memcpy(full, dir, dlen * sizeof(wchar_t));
    full[dlen] = L'\\';
    memcpy(full + dlen + 1, fileName, (flen + 1) * sizeof(wchar_t));
    DWORD attr = GetFileAttributesW(full);
    return (attr != INVALID_FILE_ATTRIBUTES && (attr & FILE_ATTRIBUTE_DIRECTORY) == 0);
}

static bool IsKnownBrowserExe(const wchar_t* exeName) {
    static const wchar_t* const kBrowsers[] = {
        L"msedge.exe", L"msedge_proxy.exe", L"msedgewebview2.exe",
        L"chrome.exe", L"chromium.exe", L"ungoogled-chromium.exe",
        L"firefox.exe", L"zen.exe", L"floorp.exe", L"waterfox.exe",
        L"librewolf.exe", L"palemoon.exe", L"basilisk.exe", L"tor.exe",
        L"mullvad.exe", L"mercury.exe", L"seamonkey.exe",
        L"thunderbird.exe", L"betterbird.exe",
        L"brave.exe", L"opera.exe", L"vivaldi.exe", L"thorium.exe",
        L"arc.exe", L"comet.exe", L"dia.exe", L"helium.exe",
        L"browser.exe", L"maxthon.exe", L"slimjet.exe", L"iron.exe",
        L"midori.exe", L"falkon.exe", L"duckduckgo.exe", L"sidekick.exe",
        L"wavebox.exe", L"supermium.exe", L"antigravity.exe",
        L"webviewhost.exe"
    };
    for (size_t i = 0; i < sizeof(kBrowsers) / sizeof(kBrowsers[0]); i++) {
        if (_wcsicmp(exeName, kBrowsers[i]) == 0) return true;
    }
    return false;
}

static bool IsWebEngineProcess() {
    wchar_t exePath[MAX_PATH] = {};
    DWORD len = GetModuleFileNameW(nullptr, exePath, MAX_PATH);
    if (len == 0 || len >= MAX_PATH) return false;

    const wchar_t* lastSlash = wcsrchr(exePath, L'\\');
    const wchar_t* exeName = lastSlash ? (lastSlash + 1) : exePath;

    // 1. Fast match on known browsers (Edge, Chrome, Firefox, Brave, Opera, Vivaldi, Zen, Arc, Antigravity, etc.)
    if (IsKnownBrowserExe(exeName)) return true;

    // 2. Loaded web engine DLLs (catches any Chromium / Edge / Gecko / CEF / WebKit / QtWebEngine fork)
    static const wchar_t* const kEngineDlls[] = {
        L"msedge.dll", L"msedge_elf.dll",
        L"chrome.dll", L"chrome_elf.dll",
        L"brave.dll", L"opera_browser.dll", L"vivaldi.dll",
        L"xul.dll", L"libcef.dll",
        L"WebKit2.dll", L"WebKit.dll",
        L"Qt6WebEngineCore.dll", L"Qt5WebEngineCore.dll"
    };
    for (size_t i = 0; i < sizeof(kEngineDlls) / sizeof(kEngineDlls[0]); i++) {
        if (GetModuleHandleW(kEngineDlls[i]) != nullptr) return true;
    }

    // 3. Skip Windows system binaries in C:\Windows\ for marker-file scan
    if (g_winDirLen > 0 && _wcsnicmp(exePath, g_winDir, g_winDirLen) == 0) {
        return false;
    }

    // 4. Web engine runtime marker files right next to the EXE (catches Electron / CEF / Chromium / Gecko apps)
    if (lastSlash) {
        wchar_t dir[MAX_PATH] = {};
        size_t dlen = (size_t)(lastSlash - exePath);
        if (dlen > 0 && dlen < MAX_PATH) {
            memcpy(dir, exePath, dlen * sizeof(wchar_t));
            dir[dlen] = L'\0';
            static const wchar_t* const kMarkers[] = {
                L"icudtl.dat", L"v8_context_snapshot.bin",
                L"xul.dll", L"chrome_elf.dll", L"msedge_elf.dll",
                L"libcef.dll", L"WebKit2.dll",
                L"Qt6WebEngineCore.dll", L"Qt5WebEngineCore.dll"
            };
            for (size_t i = 0; i < sizeof(kMarkers) / sizeof(kMarkers[0]); i++) {
                if (FileExistsInDir(dir, kMarkers[i])) return true;
            }
        }
    }

    return false;
}

static BOOL CALLBACK NotifySysColorChangeProc(HWND hwnd, LPARAM lParam) {
    DWORD targetPid = (DWORD)lParam;
    DWORD pid = 0;
    GetWindowThreadProcessId(hwnd, &pid);
    if (pid == targetPid) {
        PostMessageW(hwnd, WM_SYSCOLORCHANGE, 0, 0);
    }
    return TRUE;
}

static void BroadcastLocalSysColorRefresh() {
    if (!g_hooksInstalled) return;
    EnumWindows(NotifySysColorChangeProc, (LPARAM)GetCurrentProcessId());
}

static void LoadSettings() {
    InterlockedExchange(&g_enabled, Wh_GetIntSetting(L"enabled") ? 1 : 0);
    InterlockedExchange(&g_preserveFileDialogs, Wh_GetIntSetting(L"preserveFileDialogs") ? 1 : 0);
}

static bool IsCallerWindowsSystemDll(void* retAddr) {
    if (!retAddr || g_winDirLen == 0) return false;

    HMODULE hMod = nullptr;
    if (!GetModuleHandleExW(
            GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
            (LPCWSTR)retAddr, &hMod) || !hMod) {
        return false;
    }

    AcquireSRWLockShared(&g_modCacheLock);
    int count = g_modCacheCount;
    for (int i = 0; i < count; i++) {
        if (g_modCache[i].hMod == hMod) {
            bool res = g_modCache[i].isWindowsDll;
            ReleaseSRWLockShared(&g_modCacheLock);
            return res;
        }
    }
    ReleaseSRWLockShared(&g_modCacheLock);

    wchar_t modPath[MAX_PATH] = {};
    DWORD len = GetModuleFileNameW(hMod, modPath, MAX_PATH);
    bool isWinDll = false;
    if (len >= g_winDirLen) {
        isWinDll = (_wcsnicmp(modPath, g_winDir, g_winDirLen) == 0);
    }

    AcquireSRWLockExclusive(&g_modCacheLock);
    bool found = false;
    for (int i = 0; i < g_modCacheCount; i++) {
        if (g_modCache[i].hMod == hMod) {
            found = true;
            break;
        }
    }
    if (!found && g_modCacheCount < kCacheSize) {
        g_modCache[g_modCacheCount].hMod = hMod;
        g_modCache[g_modCacheCount].isWindowsDll = isWinDll;
        g_modCacheCount++;
    }
    ReleaseSRWLockExclusive(&g_modCacheLock);

    return isWinDll;
}

static bool ShouldOverrideForCurrentTheme() {
    if (!g_enabled || !GetSysColor_Orig) return false;

    ULONGLONG now = GetTickCount64();
    ULONGLONG last = g_lastEnvCheckTick;
    if (last != 0 && (now - last) < 1000) {
        return g_shouldOverrideEnv != 0;
    }

    bool should = false;
    HIGHCONTRASTW hc = {};
    hc.cbSize = sizeof(hc);
    bool highContrast = false;
    if (SystemParametersInfoW(SPI_GETHIGHCONTRAST, sizeof(hc), &hc, 0)) {
        highContrast = ((hc.dwFlags & HCF_HIGHCONTRASTON) != 0);
    }

    if (!highContrast) {
        COLORREF origWin = GetSysColor_Orig(COLOR_WINDOW);
        // Only intervene when a dark visual style (e.g. Rectify11 Dark.msstyles)
        // has darkened COLOR_WINDOW away from stock Windows 11's #FFFFFF.
        if (CalcLum(origWin) < 100) {
            should = true;
        }
    }

    InterlockedExchange(&g_shouldOverrideEnv, should ? 1 : 0);
    g_lastEnvCheckTick = now;
    return should;
}

// Stock Windows 11 (Aero.msstyles) system color palette for CSS System Colors.
// On stock Windows 11 Dark Mode, AppsUseLightTheme=0 drives dark UI/CSS prefers-color-scheme,
// while GetSysColor still reports these classic light system colors.
static bool TryMapStockWin11SysColor(int nIndex, COLORREF* outColor) {
    switch (nIndex) {
        case COLOR_SCROLLBAR:     *outColor = RGB(200, 200, 200); return true;
        case COLOR_MENU:          *outColor = RGB(240, 240, 240); return true;
        case COLOR_WINDOW:        *outColor = RGB(255, 255, 255); return true;
        case COLOR_WINDOWFRAME:   *outColor = RGB(100, 100, 100); return true;
        case COLOR_MENUTEXT:      *outColor = RGB(0, 0, 0);       return true;
        case COLOR_WINDOWTEXT:    *outColor = RGB(0, 0, 0);       return true;
        case COLOR_APPWORKSPACE:  *outColor = RGB(171, 171, 171); return true;
        case COLOR_BTNFACE:       *outColor = RGB(240, 240, 240); return true;
        case COLOR_BTNSHADOW:     *outColor = RGB(160, 160, 160); return true;
        case COLOR_GRAYTEXT:      *outColor = RGB(109, 109, 109); return true;
        case COLOR_BTNTEXT:       *outColor = RGB(0, 0, 0);       return true;
        case COLOR_BTNHIGHLIGHT:  *outColor = RGB(255, 255, 255); return true;
        case COLOR_3DDKSHADOW:    *outColor = RGB(105, 105, 105); return true;
        case COLOR_3DLIGHT:       *outColor = RGB(227, 227, 227); return true;
        case COLOR_INFOTEXT:      *outColor = RGB(0, 0, 0);       return true;
        case COLOR_INFOBK:        *outColor = RGB(255, 255, 225); return true;
        case COLOR_HOTLIGHT:      *outColor = RGB(0, 102, 204);   return true;
        case COLOR_MENUBAR:       *outColor = RGB(240, 240, 240); return true;
        default:                  return false;
    }
}

static DWORD WINAPI GetSysColor_Hook(int nIndex) {
    COLORREF mapped = 0;
    if (TryMapStockWin11SysColor(nIndex, &mapped) && ShouldOverrideForCurrentTheme()) {
        if (!g_preserveFileDialogs || !IsCallerWindowsSystemDll(__builtin_return_address(0))) {
            return mapped;
        }
    }
    return GetSysColor_Orig(nIndex);
}

static COLORREF WINAPI GetThemeSysColor_Hook(HTHEME hTheme, int iColorId) {
    COLORREF mapped = 0;
    if (TryMapStockWin11SysColor(iColorId, &mapped) && ShouldOverrideForCurrentTheme()) {
        if (!g_preserveFileDialogs || !IsCallerWindowsSystemDll(__builtin_return_address(0))) {
            return mapped;
        }
    }
    return GetThemeSysColor_Orig(hTheme, iColorId);
}

BOOL Wh_ModInit() {
    UINT len = GetWindowsDirectoryW(g_winDir, MAX_PATH - 2);
    if (len > 0 && len < MAX_PATH - 2) {
        if (g_winDir[len - 1] != L'\\') {
            g_winDir[len] = L'\\';
            g_winDir[len + 1] = L'\0';
            len++;
        }
        g_winDirLen = (size_t)len;
    }

    // Only install hooks inside web browsers & embedded Chromium/Gecko/WebView2/Electron engines!
    // Native Win32 apps remain 100% untouched with zero hooks and zero overhead.
    if (!IsWebEngineProcess()) {
        return TRUE;
    }

    LoadSettings();

    HMODULE u32 = GetModuleHandleW(L"user32.dll");
    HMODULE ux  = GetModuleHandleW(L"uxtheme.dll");
    if (!ux) ux = LoadLibraryExW(L"uxtheme.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);

    if (u32) {
        if (auto p = GetProcAddress(u32, "GetSysColor")) {
            Wh_SetFunctionHook((void*)p, (void*)GetSysColor_Hook, (void**)&GetSysColor_Orig);
        }
    }
    if (ux) {
        if (auto p = GetProcAddress(ux, "GetThemeSysColor")) {
            Wh_SetFunctionHook((void*)p, (void*)GetThemeSysColor_Hook, (void**)&GetThemeSysColor_Orig);
        }
    }

    g_hooksInstalled = true;
    Wh_Log(L"Rectify11 Browser Form Field Fix v1.1.0 initialized.");
    return TRUE;
}

void Wh_ModAfterInit() {
    // Immediately refresh cached system colors in already-open browsers (including Edge with Startup Boost!)
    BroadcastLocalSysColorRefresh();
}

void Wh_ModSettingsChanged() {
    LoadSettings();
    g_lastEnvCheckTick = 0;
    BroadcastLocalSysColorRefresh();
}

void Wh_ModUninit() {
    InterlockedExchange(&g_enabled, 0);
    g_lastEnvCheckTick = 0;
    BroadcastLocalSysColorRefresh();
}
