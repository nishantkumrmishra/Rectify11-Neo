// ==WindhawkMod==
// @id              r11-listfix
// @name            Rectify11 Legacy Dark List Selection Fix
// @description     Automatically darkens bright white or pale-blue selected list rows in legacy Win32 and WinForms apps when Windows Dark Mode is active
// @version         1.1.1
// @author          Rectify11 Plus+
// @include         *
// @exclude         dwm.exe
// @exclude         explorer.exe
// @exclude         windhawk.exe
// @exclude         windhawk-ui.exe
// @exclude         svchost.exe
// @exclude         SearchIndexer.exe
// @exclude         RuntimeBroker.exe
// @exclude         dllhost.exe
// @exclude         conhost.exe
// @exclude         ApplicationFrameHost.exe
// @exclude         SystemSettings.exe
// @exclude         Taskmgr.exe
// @exclude         WindowsTerminal.exe
// @exclude         chrome.exe
// @exclude         msedge.exe
// @exclude         firefox.exe
// @exclude         brave.exe
// @exclude         opera.exe
// @exclude         vivaldi.exe
// @exclude         code.exe
// @exclude         devenv.exe
// @exclude         WINWORD.EXE
// @exclude         EXCEL.EXE
// @exclude         POWERPNT.EXE
// @exclude         OUTLOOK.EXE
// @exclude         mspaint.exe
// @exclude         notepad.exe
// @exclude         EasyAntiCheat.exe
// @exclude         EasyAntiCheat_EOS.exe
// @exclude         BEService.exe
// @exclude         vgc.exe
// @exclude         vgtray.exe
// @exclude         VALORANT-Win64-Shipping.exe
// @exclude         cs2.exe
// @compilerOptions -lgdi32 -luser32
// ==/WindhawkMod==

// ==WindhawkModReadme==
/*
# Rectify11 Legacy Dark List Selection Fix (v1.1.1)

A general, app-agnostic fix for **legacy Win32 and WinForms applications** that
render unreadable bright pale-blue or near-white selected list rows while running
under Windows Dark Mode.

## Improvements in v1.1.1
- **Lazy GDI+ Hooking:** No longer forces `gdiplus.dll` into processes that never
  load it — hooks GDI+ immediately if already loaded or lazily the moment an app
  loads `gdiplus.dll`.
- **Safe Anti-Cheat & Service Exclusions:** Skips Windows background services,
  browsers, Office, and common anti-cheat engines automatically.
*/
// ==/WindhawkModReadme==

// ==WindhawkModSettings==
/*
- mode: auto
  $name: Activation mode
  $description: Automatically apply in dark legacy Win32/WinForms apps, force always, or disable
  $options:
  - auto: Auto-detect dark legacy apps (recommended)
  - always: Always active in Dark Mode
  - off: Disabled

- selectionColor: "#264F78"
  $name: Dark selection background color
  $description: Replacement hex color (#RRGGBB) for bright pale-blue / ice-white selected list rows (default #264F78)

- fixPaleBlueHighlights: true
  $name: Auto-darken pale ice-blue selection tints
  $description: Convert common light-blue selection highlights (#E2EDF9, #CCE8FF, #D9E8F7, #E5F3FF, #F0F7FF, etc.) while leaving pure white (#FFFFFF) backgrounds untouched

- fixGdiPlusFills: true
  $name: Fix GDI+ solid fills (legacy WinForms list controls)
  $description: Lazily hook GdipCreateSolidFill / GdipSetSolidFillColor only when an app loads gdiplus.dll

- extraColors:
  - ""
  $name: Extra exact hex colors to darken
  $description: Optional additional #RRGGBB colors to map to the dark selection background (e.g. #E0ECFA)
*/
// ==/WindhawkModSettings==

#define NOMINMAX
#include <windows.h>
#include <stdlib.h>

typedef UINT32 ARGB;
typedef int GpStatus;
struct GpSolidFill;

struct ListFixSettings {
    int mode;
    COLORREF targetColorRef;
    ARGB targetArgbRgb;
    bool fixPaleBlue;
    bool fixGdiPlus;
    COLORREF extraColors[32];
    int extraColorCount;
};

static ListFixSettings g_settings = {
    0,
    RGB(0x26, 0x4F, 0x78),
    0x00264F78,
    true,
    true,
    {},
    0
};

static SRWLOCK g_settingsLock = SRWLOCK_INIT;
static volatile LONG g_seenDarkSurface = 0;
static volatile LONG g_gdiPlusHooked = 0;

static bool ParseHexColor(const wchar_t* s, BYTE& r, BYTE& g, BYTE& b) {
    if (!s || !*s) return false;
    while (*s == L' ' || *s == L'\t') s++;
    if (*s == L'#') s++;
    wchar_t hex[7] = {};
    int n = 0;
    while (s[n] && n < 6) { hex[n] = s[n]; n++; }
    if (n != 6) return false;
    wchar_t* end = nullptr;
    unsigned long v = wcstoul(hex, &end, 16);
    if (!end || end != hex + 6) return false;
    r = (BYTE)((v >> 16) & 0xFF);
    g = (BYTE)((v >> 8) & 0xFF);
    b = (BYTE)(v & 0xFF);
    return true;
}

static void LoadSettings() {
    ListFixSettings next;
    next.mode = 0;
    next.targetColorRef = RGB(0x26, 0x4F, 0x78);
    next.targetArgbRgb = 0x00264F78;
    next.fixPaleBlue = Wh_GetIntSetting(L"fixPaleBlueHighlights") != 0;
    next.fixGdiPlus = Wh_GetIntSetting(L"fixGdiPlusFills") != 0;
    next.extraColorCount = 0;

    PCWSTR modeStr = Wh_GetStringSetting(L"mode");
    if (modeStr) {
        if (_wcsicmp(modeStr, L"always") == 0) next.mode = 1;
        else if (_wcsicmp(modeStr, L"off") == 0) next.mode = 2;
        else next.mode = 0;
        Wh_FreeStringSetting(modeStr);
    }

    PCWSTR colStr = Wh_GetStringSetting(L"selectionColor");
    if (colStr) {
        BYTE r, g, b;
        if (ParseHexColor(colStr, r, g, b)) {
            next.targetColorRef = RGB(r, g, b);
            next.targetArgbRgb = ((ARGB)r << 16) | ((ARGB)g << 8) | (ARGB)b;
        }
        Wh_FreeStringSetting(colStr);
    }

    for (int i = 0; i < 32; i++) {
        PCWSTR extra = Wh_GetStringSetting(L"extraColors[%d]", i);
        if (!extra) break;
        BYTE r, g, b;
        if (ParseHexColor(extra, r, g, b) && next.extraColorCount < 32) {
            next.extraColors[next.extraColorCount++] = RGB(r, g, b);
        }
        Wh_FreeStringSetting(extra);
    }

    AcquireSRWLockExclusive(&g_settingsLock);
    g_settings = next;
    ReleaseSRWLockExclusive(&g_settingsLock);
}

static bool IsWindowsAppsDarkMode() {
    static bool cached = true;
    static ULONGLONG lastTick = 0;
    ULONGLONG now = GetTickCount64();
    if (now - lastTick < 500) return cached;
    lastTick = now;

    HKEY hKey = nullptr;
    if (RegOpenKeyExW(HKEY_CURRENT_USER,
                      L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
                      0, KEY_READ, &hKey) == ERROR_SUCCESS) {
        DWORD val = 0;
        DWORD sz = sizeof(val);
        if (RegQueryValueExW(hKey, L"AppsUseLightTheme", nullptr, nullptr,
                             reinterpret_cast<LPBYTE>(&val), &sz) == ERROR_SUCCESS) {
            cached = (val == 0);
        }
        RegCloseKey(hKey);
    }
    return cached;
}

static void CheckInitialSystemDarkSurface() {
    COLORREF winBg = GetSysColor(COLOR_WINDOW);
    int r = GetRValue(winBg), g = GetGValue(winBg), b = GetBValue(winBg);
    int lum = (r * 3 + g * 6 + b) / 10;
    if (lum <= 72) InterlockedExchange(&g_seenDarkSurface, 1);
}

static inline void ObserveBackgroundColor(BYTE r, BYTE g, BYTE b) {
    if (g_seenDarkSurface) return;
    int maxC = r > g ? (r > b ? r : b) : (g > b ? g : b);
    int minC = r < g ? (r < b ? r : b) : (g < b ? g : b);
    if (maxC >= 0x08 && maxC <= 0x3E && (maxC - minC) <= 14) {
        InterlockedExchange(&g_seenDarkSurface, 1);
    }
}

static bool ShouldRemapRgb(BYTE r, BYTE g, BYTE b, bool isGdiPlus, COLORREF* outColorRef, ARGB* outArgbRgb) {
    ObserveBackgroundColor(r, g, b);
    if (r == 0xFF && g == 0xFF && b == 0xFF) return false;
    if (!IsWindowsAppsDarkMode()) return false;

    AcquireSRWLockShared(&g_settingsLock);
    int mode = g_settings.mode;
    if (mode == 2 || (isGdiPlus && !g_settings.fixGdiPlus)) {
        ReleaseSRWLockShared(&g_settingsLock);
        return false;
    }
    if (mode == 0 && !g_seenDarkSurface) {
        ReleaseSRWLockShared(&g_settingsLock);
        return false;
    }

    COLORREF targetCr = g_settings.targetColorRef;
    ARGB targetRgb = g_settings.targetArgbRgb;
    COLORREF inCr = RGB(r, g, b);

    for (int i = 0; i < g_settings.extraColorCount; i++) {
        if (g_settings.extraColors[i] == inCr) {
            ReleaseSRWLockShared(&g_settingsLock);
            *outColorRef = targetCr;
            *outArgbRgb = targetRgb;
            return true;
        }
    }

    bool fixPale = g_settings.fixPaleBlue;
    ReleaseSRWLockShared(&g_settingsLock);

    if ((r == 0xE2 && g == 0xED && b == 0xF9) ||
        (r == 0xE5 && g == 0xF3 && b == 0xFF) ||
        (r == 0xCC && g == 0xE8 && b == 0xFF) ||
        (r == 0xCD && g == 0xE8 && b == 0xFF) ||
        (r == 0xD9 && g == 0xE8 && b == 0xF7) ||
        (r == 0xD9 && g == 0xEC && b == 0xFF) ||
        (r == 0xD0 && g == 0xE4 && b == 0xF7) ||
        (r == 0xE8 && g == 0xF1 && b == 0xFC) ||
        (r == 0xEB && g == 0xF3 && b == 0xFC) ||
        (r == 0xEB && g == 0xF4 && b == 0xFE) ||
        (r == 0xED && g == 0xF5 && b == 0xFD) ||
        (r == 0xF0 && g == 0xF7 && b == 0xFF) ||
        (r == 0xF3 && g == 0xF9 && b == 0xFF)) {
        *outColorRef = targetCr;
        *outArgbRgb = targetRgb;
        return true;
    }

    if (fixPale) {
        int diffBR = (int)b - (int)r;
        int diffGR = (int)g - (int)r;
        if (r >= 0xC4 && g >= 0xD8 && b >= 0xEC &&
            b >= g && g >= r && diffBR >= 8 && diffBR <= 58 && diffGR <= 34) {
            *outColorRef = targetCr;
            *outArgbRgb = targetRgb;
            return true;
        }
    }
    return false;
}

using CreateSolidBrush_t = HBRUSH(WINAPI*)(COLORREF color);
using SetBkColor_t = COLORREF(WINAPI*)(HDC hdc, COLORREF color);
using SetDCBrushColor_t = COLORREF(WINAPI*)(HDC hdc, COLORREF color);

static CreateSolidBrush_t CreateSolidBrush_Original = nullptr;
static SetBkColor_t SetBkColor_Original = nullptr;
static SetDCBrushColor_t SetDCBrushColor_Original = nullptr;

static HBRUSH WINAPI CreateSolidBrush_Hook(COLORREF color) {
    COLORREF outCr; ARGB outRgb;
    if ((color & 0xFF000000u) == 0 &&
        ShouldRemapRgb(GetRValue(color), GetGValue(color), GetBValue(color), false, &outCr, &outRgb)) {
        return CreateSolidBrush_Original(outCr);
    }
    return CreateSolidBrush_Original(color);
}

static COLORREF WINAPI SetBkColor_Hook(HDC hdc, COLORREF color) {
    COLORREF outCr; ARGB outRgb;
    if ((color & 0xFF000000u) == 0 &&
        ShouldRemapRgb(GetRValue(color), GetGValue(color), GetBValue(color), false, &outCr, &outRgb)) {
        return SetBkColor_Original(hdc, outCr);
    }
    return SetBkColor_Original(hdc, color);
}

static COLORREF WINAPI SetDCBrushColor_Hook(HDC hdc, COLORREF color) {
    COLORREF outCr; ARGB outRgb;
    if ((color & 0xFF000000u) == 0 &&
        ShouldRemapRgb(GetRValue(color), GetGValue(color), GetBValue(color), false, &outCr, &outRgb)) {
        return SetDCBrushColor_Original(hdc, outCr);
    }
    return SetDCBrushColor_Original(hdc, color);
}

using GdipCreateSolidFill_t = GpStatus(WINAPI*)(ARGB color, GpSolidFill** brush);
using GdipSetSolidFillColor_t = GpStatus(WINAPI*)(GpSolidFill* brush, ARGB color);

static GdipCreateSolidFill_t GdipCreateSolidFill_Original = nullptr;
static GdipSetSolidFillColor_t GdipSetSolidFillColor_Original = nullptr;

static GpStatus WINAPI GdipCreateSolidFill_Hook(ARGB color, GpSolidFill** brush) {
    BYTE a = (BYTE)((color >> 24) & 0xFF);
    BYTE r = (BYTE)((color >> 16) & 0xFF);
    BYTE g = (BYTE)((color >> 8) & 0xFF);
    BYTE b = (BYTE)(color & 0xFF);
    COLORREF outCr; ARGB outRgb;
    if (a >= 0xC0 && ShouldRemapRgb(r, g, b, true, &outCr, &outRgb)) {
        return GdipCreateSolidFill_Original(((ARGB)a << 24) | outRgb, brush);
    }
    return GdipCreateSolidFill_Original(color, brush);
}

static GpStatus WINAPI GdipSetSolidFillColor_Hook(GpSolidFill* brush, ARGB color) {
    BYTE a = (BYTE)((color >> 24) & 0xFF);
    BYTE r = (BYTE)((color >> 16) & 0xFF);
    BYTE g = (BYTE)((color >> 8) & 0xFF);
    BYTE b = (BYTE)(color & 0xFF);
    COLORREF outCr; ARGB outRgb;
    if (a >= 0xC0 && ShouldRemapRgb(r, g, b, true, &outCr, &outRgb)) {
        return GdipSetSolidFillColor_Original(brush, ((ARGB)a << 24) | outRgb);
    }
    return GdipSetSolidFillColor_Original(brush, color);
}

static void TryHookGdiPlus(HMODULE gdiplus, bool applyNow) {
    if (!gdiplus) return;
    if (InterlockedCompareExchange(&g_gdiPlusHooked, 1, 0) != 0) return;
    bool hookedAny = false;
    if (auto p = GetProcAddress(gdiplus, "GdipCreateSolidFill")) {
        if (Wh_SetFunctionHook((void*)p, (void*)GdipCreateSolidFill_Hook, (void**)&GdipCreateSolidFill_Original))
            hookedAny = true;
    }
    if (auto p = GetProcAddress(gdiplus, "GdipSetSolidFillColor")) {
        if (Wh_SetFunctionHook((void*)p, (void*)GdipSetSolidFillColor_Hook, (void**)&GdipSetSolidFillColor_Original))
            hookedAny = true;
    }
    if (applyNow && hookedAny) {
        Wh_ApplyHookOperations();
    }
}

using LoadLibraryExW_t = HMODULE(WINAPI*)(LPCWSTR, HANDLE, DWORD);
static LoadLibraryExW_t LoadLibraryExW_Original = nullptr;

static HMODULE WINAPI LoadLibraryExW_Hook(LPCWSTR lpLibFileName, HANDLE hFile, DWORD dwFlags) {
    HMODULE h = LoadLibraryExW_Original(lpLibFileName, hFile, dwFlags);
    if (h && !g_gdiPlusHooked && lpLibFileName) {
        const wchar_t* base = lpLibFileName;
        for (const wchar_t* p = lpLibFileName; *p; p++) {
            if (*p == L'\\' || *p == L'/') base = p + 1;
        }
        if (_wcsicmp(base, L"gdiplus.dll") == 0) {
            TryHookGdiPlus(h, true);
        }
    }
    return h;
}

BOOL Wh_ModInit() {
    LoadSettings();
    CheckInitialSystemDarkSurface();

    HMODULE gdi32 = GetModuleHandleW(L"gdi32.dll");
    if (gdi32) {
        if (auto p = GetProcAddress(gdi32, "CreateSolidBrush"))
            Wh_SetFunctionHook((void*)p, (void*)CreateSolidBrush_Hook, (void**)&CreateSolidBrush_Original);
        if (auto p = GetProcAddress(gdi32, "SetBkColor"))
            Wh_SetFunctionHook((void*)p, (void*)SetBkColor_Hook, (void**)&SetBkColor_Original);
        if (auto p = GetProcAddress(gdi32, "SetDCBrushColor"))
            Wh_SetFunctionHook((void*)p, (void*)SetDCBrushColor_Hook, (void**)&SetDCBrushColor_Original);
    }

    // Never force LoadLibraryW("gdiplus.dll") — hook immediately if already present, else lazily!
    HMODULE gdiplus = GetModuleHandleW(L"gdiplus.dll");
    if (gdiplus) {
        TryHookGdiPlus(gdiplus, false);
    } else {
        HMODULE kb = GetModuleHandleW(L"kernelbase.dll");
        if (!kb) kb = GetModuleHandleW(L"kernel32.dll");
        if (kb) {
            if (auto p = GetProcAddress(kb, "LoadLibraryExW"))
                Wh_SetFunctionHook((void*)p, (void*)LoadLibraryExW_Hook, (void**)&LoadLibraryExW_Original);
        }
    }

    Wh_Log(L"Rectify11 Legacy Dark List Selection Fix v1.1.1 initialized (lazy GDI+ hook).");
    return TRUE;
}

void Wh_ModSettingsChanged() { LoadSettings(); }
void Wh_ModUninit() {}
