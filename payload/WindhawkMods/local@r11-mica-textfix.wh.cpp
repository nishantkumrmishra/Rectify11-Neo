// ==WindhawkMod==
// @id              r11-mica-textfix
// @name            Rectify11 Dialog, Menu & Installer Fix
// @description     Toggleable Dark Mode fixes: dark Mica dialog text, white setup wizards (MSI/NSIS/Inno/InstallShield including checkboxes), blurry 3D-embossed disabled labels, clean modern Win11 Win32 menus, Windows 11 26H2 Explorer NavPane Mica fix, and dark Shut Down / Winver Windows 11 branding banner
// @version         1.5.0
// @author          Rectify11 Plus+ (moobd3)
// @include         *
// @exclude         dwm.exe
// @exclude         windhawk.exe
// @exclude         windhawk-ui.exe
// @exclude         svchost.exe
// @exclude         SearchIndexer.exe
// @exclude         RuntimeBroker.exe
// @exclude         dllhost.exe
// @exclude         conhost.exe
// @exclude         chrome.exe
// @exclude         msedge.exe
// @exclude         firefox.exe
// @exclude         brave.exe
// @exclude         opera.exe
// @exclude         vivaldi.exe
// @exclude         code.exe
// @exclude         devenv.exe
// @exclude         Photoshop.exe
// @exclude         Illustrator.exe
// @exclude         InDesign.exe
// @exclude         AfterFX.exe
// @exclude         Adobe Premiere Pro.exe
// @exclude         Adobe Audition.exe
// @exclude         Adobe Media Encoder.exe
// @exclude         Lightroom.exe
// @exclude         Acrobat.exe
// @exclude         EasyAntiCheat.exe
// @exclude         EasyAntiCheat_EOS.exe
// @exclude         BEService.exe
// @exclude         vgc.exe
// @exclude         vgtray.exe
// @exclude         VALORANT-Win64-Shipping.exe
// @exclude         cs2.exe
// @compilerOptions -lgdi32 -luser32 -luxtheme
// ==/WindhawkMod==

// ==WindhawkModReadme==
/*
# Rectify11 Dialog, Menu & Installer Fix (v1.4.0)

Five **independently toggleable** Dark Mode clarity & polish fixes for native Windows 11 Win32 apps, dialogs, and File Explorer:

1. **Dark Mica `MessageBox` / `#32770` Dialog Text (`fixDarkDialogs`):** Fixes pure black (`#000000`) body text
   on dark translucent dialogs into crisp **`#F0F0F0`**, while never whitening black text on white surfaces.
2. **White Setup Wizards & Installers (`fixMsiInstallers`):** Automatically detects unreadable light text painted
   over white setup wizard backgrounds (MSI, NSIS, Inno Setup, InstallShield, WiX) and switches it to crisp **`#181818`**.
3. **Crisp Flat Disabled Labels (`fixDisabledEmboss`):** Replaces Windows 95's blurry 2-pass `DrawStateW` (`DSS_DISABLED`)
   3D emboss on disabled Win32 `Static` labels (e.g., NSIS `Nullsoft Install System` footers) with single-pass ClearType **`#8E8E8E`**.
4. **Modern Clean Win32 Menus (`cleanWin32Menus`):** Modernizes classic Win32 `#32768` dropdown menus system-wide
   (Regedit, Control Panel, MMC, WinRAR, 7-Zip, classic apps) by removing the outdated Vista vertical gutter line,
   slimming the chunky 3px double border to a crisp 1px Win11 border, and extending horizontal separator lines cleanly edge-to-edge
   (automatically skips `explorer.exe` so Explorer Translucent Menus never conflicts).
5. **Explorer Navigation Pane Mica Fix (`fixExplorerNavPaneMica`):** Fixes the Windows 11 26H2 `comctl32.dll` bug where
   `SysTreeView32` calls `BufferedPaintSetAlpha(..., 255)` over transparent `0x00000000` Mica background fills, turning
   File Explorer's left Navigation Pane solid pitch-black (`#000000`) instead of seamless translucent Mica/Acrylic.
*/
// ==/WindhawkModReadme==

// ==WindhawkModSettings==
/*
- enabled: true
  $name: Master toggle (enable all selected fixes)
  $description: Turn all Rectify11 Plus+ dialog, installer & menu fixes on or off
- fixDarkDialogs: true
  $name: Fix dark Mica dialog text
  $description: Replace unreadable black (#000000) body text inside dark MessageBox / #32770 dialogs
- fixMsiInstallers: true
  $name: Fix white setup wizards & installers (MSI, NSIS, Inno, InstallShield)
  $description: Automatically darken unreadable light text painted over white setup wizard backgrounds
- fixDisabledEmboss: true
  $name: Fix blurry 3D-embossed disabled labels
  $description: Replace Win95 2-pass DrawStateW disabled emboss with crisp flat ClearType gray in Dark Mode
- cleanWin32Menus: true
  $name: Modern clean Win32 dropdown menus
  $description: Remove the Vista vertical gutter line, slim the 3px double border to 1px, and span horizontal separators cleanly edge-to-edge on Win32 popup menus
- fixExplorerNavPaneMica: true
  $name: Fix File Explorer Navigation Pane pitch-black under Mica
  $description: Fixes Windows 11 26H2 comctl32 BufferedPaintSetAlpha turning File Explorer's left Navigation Pane solid #000000 black instead of translucent Mica/Acrylic
- fixBrandingBanner: true
  $name: Fix white box behind Windows 11 banner (Shut Down / Winver)
  $description: Re-mattes Windows 11 branding bitmaps loaded from winbrand.dll onto the dark dialog background with clean anti-aliasing so Shut Down Windows (Alt+F4) and About Windows (winver) have no white rectangle
- textColor: "#F0F0F0"
  $name: Dark dialog body text color
  $description: Replacement hex color (#RRGGBB) for unreadable black text inside dark dialogs
- msiLightBgTextColor: "#181818"
  $name: White wizard / installer text color
  $description: Replacement hex color (#RRGGBB) for unreadable light text painted over white setup wizard pages
- disabledTextColor: "#8E8E8E"
  $name: Flat disabled label color (Dark Mode)
  $description: Crisp flat ClearType color (#RRGGBB) for disabled Win32 Static labels
*/
// ==/WindhawkModSettings==

#define NOMINMAX
#include <windows.h>
#include <uxtheme.h>
#include <stdlib.h>

static COLORREF g_textColor = RGB(0xF0, 0xF0, 0xF0);
static COLORREF g_lightBgDarkText = RGB(0x18, 0x18, 0x18);
static COLORREF g_disabledTextColor = RGB(0x8E, 0x8E, 0x8E);
static volatile LONG g_enabled = 1;
static volatile LONG g_fixDarkDialogs = 1;
static volatile LONG g_fixWhiteBg = 1;
static volatile LONG g_fixDisabledEmboss = 1;
static volatile LONG g_cleanWin32Menus = 1;
static volatile LONG g_fixExplorerNavPaneMica = 1;
static volatile LONG g_fixBrandingBanner = 1;
static bool g_isExplorerProcess = false;

static bool ParseHexColor(const wchar_t* s, COLORREF* out) {
    if (!s || !*s) return false;
    if (*s == L'#') s++;
    wchar_t hex[7] = {};
    int n = 0;
    while (s[n] && n < 6) { hex[n] = s[n]; n++; }
    if (n != 6) return false;
    wchar_t* end = nullptr;
    unsigned long v = wcstoul(hex, &end, 16);
    if (!end || end != hex + 6) return false;
    *out = RGB((BYTE)((v >> 16) & 0xFF), (BYTE)((v >> 8) & 0xFF), (BYTE)(v & 0xFF));
    return true;
}

static void LoadSettings() {
    InterlockedExchange(&g_enabled, Wh_GetIntSetting(L"enabled") != 0 ? 1 : 0);
    InterlockedExchange(&g_fixDarkDialogs, Wh_GetIntSetting(L"fixDarkDialogs") != 0 ? 1 : 0);
    InterlockedExchange(&g_fixWhiteBg, Wh_GetIntSetting(L"fixMsiInstallers") != 0 ? 1 : 0);
    InterlockedExchange(&g_fixDisabledEmboss, Wh_GetIntSetting(L"fixDisabledEmboss") != 0 ? 1 : 0);
    InterlockedExchange(&g_cleanWin32Menus, Wh_GetIntSetting(L"cleanWin32Menus") != 0 ? 1 : 0);
    InterlockedExchange(&g_fixExplorerNavPaneMica, Wh_GetIntSetting(L"fixExplorerNavPaneMica") != 0 ? 1 : 0);
    InterlockedExchange(&g_fixBrandingBanner, Wh_GetIntSetting(L"fixBrandingBanner") != 0 ? 1 : 0);

    PCWSTR s = Wh_GetStringSetting(L"textColor");
    if (s) {
        COLORREF c;
        if (ParseHexColor(s, &c)) g_textColor = c;
        Wh_FreeStringSetting(s);
    }
    PCWSTR m = Wh_GetStringSetting(L"msiLightBgTextColor");
    if (m) {
        COLORREF c;
        if (ParseHexColor(m, &c)) g_lightBgDarkText = c;
        Wh_FreeStringSetting(m);
    }
    PCWSTR d = Wh_GetStringSetting(L"disabledTextColor");
    if (d) {
        COLORREF c;
        if (ParseHexColor(d, &c)) g_disabledTextColor = c;
        Wh_FreeStringSetting(d);
    }
}

static inline int CalcLum(COLORREF c) {
    return (GetRValue(c) * 3 + GetGValue(c) * 6 + GetBValue(c)) / 10;
}

static inline int CalcSat(COLORREF c) {
    int r = GetRValue(c), g = GetGValue(c), b = GetBValue(c);
    int mx = r > g ? (r > b ? r : b) : (g > b ? g : b);
    int mn = r < g ? (r < b ? r : b) : (g < b ? g : b);
    return mx - mn;
}

static bool IsWindowsDarkMode() {
    static bool cached = true;
    static ULONGLONG lastTick = 0;
    ULONGLONG now = GetTickCount64();
    if (now - lastTick < 500) return cached;
    lastTick = now;

    HKEY hKey = nullptr;
    if (RegOpenKeyExW(HKEY_CURRENT_USER,
                      L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
                      0, KEY_READ, &hKey) == ERROR_SUCCESS) {
        DWORD val = 0, sz = sizeof(val);
        if (RegQueryValueExW(hKey, L"AppsUseLightTheme", nullptr, nullptr, (LPBYTE)&val, &sz) == ERROR_SUCCESS) {
            cached = (val == 0);
        }
        RegCloseKey(hKey);
    }
    return cached;
}

static bool IsDarkSystemSurface() {
    static bool cached = true;
    static ULONGLONG lastTick = 0;
    ULONGLONG now = GetTickCount64();
    if (now - lastTick < 500) return cached;
    lastTick = now;

    int lumBf = CalcLum(GetSysColor(COLOR_BTNFACE));
    int lumWn = CalcLum(GetSysColor(COLOR_WINDOW));
    cached = (lumBf < 72 || lumWn < 72);
    return cached;
}

static bool SampleIsNeutralLight(HDC hdc, int px, int py) {
    if (GetBkMode(hdc) == OPAQUE) {
        COLORREF bk = GetBkColor(hdc);
        if (bk != CLR_INVALID && (bk & 0xFF000000u) == 0) {
            if (CalcLum(bk) >= 205 && CalcSat(bk) <= 30) return true;
        }
    }
    COLORREF p1 = GetPixel(hdc, px, py);
    if (p1 == CLR_INVALID || (p1 & 0xFF000000u) != 0) {
        p1 = GetPixel(hdc, px + 4, py + 4);
    }
    if (p1 == CLR_INVALID || (p1 & 0xFF000000u) != 0) return false;
    if (CalcLum(p1) < 208 || CalcSat(p1) > 28) return false;

    COLORREF p2 = GetPixel(hdc, px + 3, py + 2);
    if (p2 != CLR_INVALID && (p2 & 0xFF000000u) == 0) {
        return (CalcLum(p2) >= 200 && CalcSat(p2) <= 32);
    }
    return true;
}

static bool SampleIsDarkOrUnknown(HDC hdc, int px, int py) {
    if (GetBkMode(hdc) == OPAQUE) {
        COLORREF bk = GetBkColor(hdc);
        if (bk != CLR_INVALID && (bk & 0xFF000000u) == 0) {
            if (CalcLum(bk) >= 180) return false;
        }
    }
    COLORREF p1 = GetPixel(hdc, px, py);
    if (p1 == CLR_INVALID || (p1 & 0xFF000000u) != 0) return true;
    return (CalcLum(p1) < 130);
}

static bool IsSupportedStaticClass(const wchar_t* cls) {
    return _wcsicmp(cls, L"Static") == 0 ||
           _wcsicmp(cls, L"TNewStaticText") == 0;
}

static bool IsCheckOrRadioButton(HWND hwnd, const wchar_t* cls) {
    if (_wcsicmp(cls, L"TNewCheckBox") == 0 ||
        _wcsicmp(cls, L"TNewRadioButton") == 0) {
        return true;
    }
    if (_wcsicmp(cls, L"Button") == 0) {
        LONG_PTR btype = GetWindowLongPtrW(hwnd, GWL_STYLE) & BS_TYPEMASK;
        return (btype == BS_CHECKBOX || btype == BS_AUTOCHECKBOX ||
                btype == BS_RADIOBUTTON || btype == BS_AUTORADIOBUTTON ||
                btype == BS_3STATE || btype == BS_AUTO3STATE);
    }
    return false;
}

static bool IsTextStaticHwnd(HWND hwnd) {
    if (!hwnd) return false;
    wchar_t cls[32] = {};
    if (!GetClassNameW(hwnd, cls, 32)) return false;
    if (!IsSupportedStaticClass(cls)) return false;
    LONG_PTR st = GetWindowLongPtrW(hwnd, GWL_STYLE) & SS_TYPEMASK;
    return (st == SS_LEFT || st == SS_CENTER || st == SS_RIGHT ||
            st == SS_SIMPLE || st == SS_LEFTNOWORDWRAP);
}

static bool ShouldFlattenDrawState(HDC hdc, int x, int y, UINT uFlags) {
    if (!g_enabled || !g_fixDisabledEmboss || !hdc) return false;
    if ((uFlags & DSS_DISABLED) == 0) return false;
    UINT dtype = uFlags & 0x000F;
    if (dtype != DST_TEXT && dtype != DST_PREFIXTEXT && dtype != DST_COMPLEX) return false;
    if (!IsWindowsDarkMode() || !IsDarkSystemSurface()) return false;

    if (dtype == DST_COMPLEX) {
        HWND hwnd = WindowFromDC(hdc);
        if (!IsTextStaticHwnd(hwnd)) return false;
    }

    int px = x < 0 ? 0 : x;
    int py = y < 0 ? 0 : y;
    return SampleIsDarkOrUnknown(hdc, px, py);
}

static void MaybeFixDialogTextColor(HDC hdc, LPCRECT lprc, int xFallback, int yFallback, bool isExtTextOut) {
    if (!g_enabled || !hdc) return;

    COLORREF cur = GetTextColor(hdc);
    if ((cur & 0xFF000000u) != 0) return;

    int curLum = CalcLum(cur);
    bool isLightText = (curLum >= 145);
    bool isDarkText = (GetRValue(cur) <= 48 && GetGValue(cur) <= 48 && GetBValue(cur) <= 48);

    if (!isLightText && !isDarkText) return;
    if (isLightText && !g_fixWhiteBg) return;
    if (isDarkText && !g_fixDarkDialogs) return;
    if (isExtTextOut && !isLightText) return;

    if (!IsWindowsDarkMode() || !IsDarkSystemSurface()) return;
    if (GetObjectType(hdc) != OBJ_DC) return;

    HWND hwnd = WindowFromDC(hdc);
    if (!hwnd) return;

    wchar_t cls[32] = {};
    if (!GetClassNameW(hwnd, cls, 32)) return;
    bool isStatic = IsSupportedStaticClass(cls);
    bool isCheckRadio = (!isStatic && isLightText && g_fixWhiteBg) ? IsCheckOrRadioButton(hwnd, cls) : false;
    if (!isStatic && !isCheckRadio) return;

    int px = lprc ? lprc->left : xFallback;
    int py = lprc ? lprc->top : yFallback;
    if (px < 0) px = 0;
    if (py < 0) py = 0;

    // Case 1 (Universal): Light/white Static or CheckBox/RadioButton text drawn over a neutral white/off-white background!
    if (isLightText && g_fixWhiteBg) {
        if (SampleIsNeutralLight(hdc, px, py)) {
            SetTextColor(hdc, g_lightBgDarkText);
            return;
        }
    }

    // Case 2: Dark Mica #32770 / MessageBox — black text painted over a dark surface!
    if (isStatic && isDarkText && g_fixDarkDialogs) {
        HWND parent = GetParent(hwnd);
        if (!parent) return;
        wchar_t pcls[40] = {};
        if (!GetClassNameW(parent, pcls, 40)) return;
        if (_wcsicmp(pcls, L"#32770") == 0 && SampleIsDarkOrUnknown(hdc, px, py)) {
            SetTextColor(hdc, g_textColor);
        }
    }
}

// Modern Clean Win32 Menus: removes Vista vertical gutter, slims double 3px border to 1px, extends horizontal separators edge-to-edge!
static bool TryDrawCleanWin32MenuPart(HTHEME hTheme, HDC hdc, int iPartId, LPCRECT pRect) {
    if (!g_enabled || !g_cleanWin32Menus || g_isExplorerProcess || !hdc || !pRect) return false;
    if (iPartId != 10 && iPartId != 13 && iPartId != 15) return false;
    if (!IsWindowsDarkMode() || !IsDarkSystemSurface()) return false;

    HWND hwnd = WindowFromDC(hdc);
    if (!hwnd) return false;
    wchar_t cls[16] = {};
    if (!GetClassNameW(hwnd, cls, 16)) return false;
    if (wcscmp(cls, L"#32768") != 0) return false;

    // 1. MENU_POPUPGUTTER (13): Skip drawing the vertical Vista #303030 divider bar completely!
    if (iPartId == 13) {
        return true;
    }

    // 2. MENU_POPUPBORDERS (10): Replace 3px double border (#3C3C3C + #303030) with seamless fill + crisp 1px Win11 border!
    if (iPartId == 10) {
        COLORREF bgCol = RGB(0x20, 0x20, 0x20);
        COLORREF themeBg = 0;
        if (hTheme && SUCCEEDED(GetThemeColor(hTheme, 9 /*MENU_POPUPBACKGROUND*/, 0, 3802 /*TMT_FILLCOLOR*/, &themeBg))) {
            if (CalcLum(themeBg) < 72) bgCol = themeBg;
        }
        int saved = SaveDC(hdc);
        if (pRect->right - pRect->left > 6 && pRect->bottom - pRect->top > 6) {
            ExcludeClipRect(hdc, pRect->left + 3, pRect->top + 3, pRect->right - 3, pRect->bottom - 3);
        }
        HBRUSH hBg = CreateSolidBrush(bgCol);
        FillRect(hdc, pRect, hBg);
        DeleteObject(hBg);

        HBRUSH hBd = CreateSolidBrush(RGB(0x3C, 0x3C, 0x3C));
        FrameRect(hdc, pRect, hBd);
        DeleteObject(hBd);
        RestoreDC(hdc, saved);
        return true;
    }

    // 3. MENU_POPUPSEPARATOR (15): Span a crisp 1px #383838 horizontal separator cleanly edge-to-edge (with 8px modern Win11 side inset)!
    if (iPartId == 15) {
        RECT rcClient = {};
        if (!GetClientRect(hwnd, &rcClient) || rcClient.right - rcClient.left <= 20) return false;
        int midY = (pRect->top + pRect->bottom) / 2;
        RECT rcLine = { rcClient.left + 8, midY, rcClient.right - 8, midY + 1 };
        int saved = SaveDC(hdc);
        SelectClipRgn(hdc, nullptr);
        IntersectClipRect(hdc, rcClient.left, rcClient.top, rcClient.right, rcClient.bottom);
        HBRUSH hSep = CreateSolidBrush(RGB(0x38, 0x38, 0x38));
        FillRect(hdc, &rcLine, hSep);
        DeleteObject(hSep);
        RestoreDC(hdc, saved);
        return true;
    }

    return false;
}

using DrawTextW_t = int(WINAPI*)(HDC, LPCWSTR, int, LPRECT, UINT);
using DrawTextA_t = int(WINAPI*)(HDC, LPCSTR, int, LPRECT, UINT);
using DrawTextExW_t = int(WINAPI*)(HDC, LPWSTR, int, LPRECT, UINT, LPDRAWTEXTPARAMS);
using DrawTextExA_t = int(WINAPI*)(HDC, LPSTR, int, LPRECT, UINT, LPDRAWTEXTPARAMS);
using ExtTextOutW_t = BOOL(WINAPI*)(HDC, int, int, UINT, LPCRECT, LPCWSTR, UINT, const INT*);
using ExtTextOutA_t = BOOL(WINAPI*)(HDC, int, int, UINT, LPCRECT, LPCSTR, UINT, const INT*);
using TextOutW_t = BOOL(WINAPI*)(HDC, int, int, LPCWSTR, int);
using TextOutA_t = BOOL(WINAPI*)(HDC, int, int, LPCSTR, int);
using DrawStateW_t = BOOL(WINAPI*)(HDC, HBRUSH, DRAWSTATEPROC, LPARAM, WPARAM, int, int, int, int, UINT);
using DrawStateA_t = BOOL(WINAPI*)(HDC, HBRUSH, DRAWSTATEPROC, LPARAM, WPARAM, int, int, int, int, UINT);
using DrawThemeBackground_t = HRESULT(WINAPI*)(HTHEME, HDC, int, int, LPCRECT, LPCRECT);
using DrawThemeBackgroundEx_t = HRESULT(WINAPI*)(HTHEME, HDC, int, int, LPCRECT, const DTBGOPTS*);
using DrawThemeText_t = HRESULT(WINAPI*)(HTHEME, HDC, int, int, LPCWSTR, int, DWORD, DWORD, LPCRECT);
using DrawThemeTextEx_t = HRESULT(WINAPI*)(HTHEME, HDC, int, int, LPCWSTR, int, DWORD, LPRECT, const DTTOPTS*);

static DrawTextW_t DrawTextW_Orig = nullptr;
static DrawTextA_t DrawTextA_Orig = nullptr;
static DrawTextExW_t DrawTextExW_Orig = nullptr;
static DrawTextExA_t DrawTextExA_Orig = nullptr;
static ExtTextOutW_t ExtTextOutW_Orig = nullptr;
static ExtTextOutA_t ExtTextOutA_Orig = nullptr;
static TextOutW_t TextOutW_Orig = nullptr;
static TextOutA_t TextOutA_Orig = nullptr;
static DrawStateW_t DrawStateW_Orig = nullptr;
static DrawStateA_t DrawStateA_Orig = nullptr;
static DrawThemeBackground_t DrawThemeBackground_Orig = nullptr;
static DrawThemeBackgroundEx_t DrawThemeBackgroundEx_Orig = nullptr;
static DrawThemeText_t DrawThemeText_Orig = nullptr;
static DrawThemeTextEx_t DrawThemeTextEx_Orig = nullptr;

static int WINAPI DrawTextW_Hook(HDC hdc, LPCWSTR text, int cch, LPRECT lprc, UINT format) {
    MaybeFixDialogTextColor(hdc, lprc, 0, 0, false);
    return DrawTextW_Orig(hdc, text, cch, lprc, format);
}

static int WINAPI DrawTextA_Hook(HDC hdc, LPCSTR text, int cch, LPRECT lprc, UINT format) {
    MaybeFixDialogTextColor(hdc, lprc, 0, 0, false);
    return DrawTextA_Orig(hdc, text, cch, lprc, format);
}

static int WINAPI DrawTextExW_Hook(HDC hdc, LPWSTR text, int cch, LPRECT lprc, UINT format, LPDRAWTEXTPARAMS params) {
    MaybeFixDialogTextColor(hdc, lprc, 0, 0, false);
    return DrawTextExW_Orig(hdc, text, cch, lprc, format, params);
}

static int WINAPI DrawTextExA_Hook(HDC hdc, LPSTR text, int cch, LPRECT lprc, UINT format, LPDRAWTEXTPARAMS params) {
    MaybeFixDialogTextColor(hdc, lprc, 0, 0, false);
    return DrawTextExA_Orig(hdc, text, cch, lprc, format, params);
}

static BOOL WINAPI ExtTextOutW_Hook(HDC hdc, int x, int y, UINT opts, LPCRECT lprc, LPCWSTR str, UINT c, const INT* dx) {
    if (c > 0 && str) {
        MaybeFixDialogTextColor(hdc, lprc, x, y, true);
    }
    return ExtTextOutW_Orig(hdc, x, y, opts, lprc, str, c, dx);
}

static BOOL WINAPI ExtTextOutA_Hook(HDC hdc, int x, int y, UINT opts, LPCRECT lprc, LPCSTR str, UINT c, const INT* dx) {
    if (c > 0 && str) {
        MaybeFixDialogTextColor(hdc, lprc, x, y, true);
    }
    return ExtTextOutA_Orig(hdc, x, y, opts, lprc, str, c, dx);
}

static BOOL WINAPI TextOutW_Hook(HDC hdc, int x, int y, LPCWSTR str, int c) {
    if (c > 0 && str) {
        MaybeFixDialogTextColor(hdc, nullptr, x, y, true);
    }
    return TextOutW_Orig(hdc, x, y, str, c);
}

static BOOL WINAPI TextOutA_Hook(HDC hdc, int x, int y, LPCSTR str, int c) {
    if (c > 0 && str) {
        MaybeFixDialogTextColor(hdc, nullptr, x, y, true);
    }
    return TextOutA_Orig(hdc, x, y, str, c);
}

static bool ShouldDarkenThemedWizardText(HTHEME hTheme, HDC hdc, int iPartId, int iStateId, LPCRECT pRect, const DTTOPTS* pOptions) {
    if (!g_enabled || !g_fixWhiteBg || !hdc || !pRect) return false;
    if (!IsWindowsDarkMode() || !IsDarkSystemSurface()) return false;

    // Check if the target control is a checkbox/radio button (BP_RADIOBUTTON=2, BP_CHECKBOX=3)
    // or a Static/CheckBox/RadioButton HWND (handles both direct OBJ_DC and ComCtl32 OBJ_MEMDC buffered paint!)
    bool eligible = (iPartId == 2 || iPartId == 3);
    if (!eligible) {
        HWND hwnd = WindowFromDC(hdc);
        if (hwnd) {
            wchar_t cls[32] = {};
            if (GetClassNameW(hwnd, cls, 32)) {
                eligible = IsSupportedStaticClass(cls) || IsCheckOrRadioButton(hwnd, cls);
            }
        }
    }
    if (!eligible) return false;

    COLORREF col = CLR_INVALID;
    if (pOptions && (pOptions->dwFlags & DTT_TEXTCOLOR)) {
        col = pOptions->crText;
    } else if (hTheme && SUCCEEDED(GetThemeColor(hTheme, iPartId, iStateId, 3803 /*TMT_TEXTCOLOR*/, &col))) {
        // resolved from theme
    } else {
        col = GetTextColor(hdc);
    }
    if (col == CLR_INVALID || (col & 0xFF000000u) != 0) return false;
    if (CalcLum(col) < 145) return false;

    int px = pRect->left < 0 ? 0 : pRect->left;
    int py = pRect->top < 0 ? 0 : pRect->top;
    return SampleIsNeutralLight(hdc, px, py);
}

static HRESULT WINAPI DrawThemeText_Hook(HTHEME hTheme, HDC hdc, int iPartId, int iStateId,
                                         LPCWSTR pszText, int cchText, DWORD dwTextFlags, DWORD dwTextFlags2, LPCRECT pRect) {
    if (DrawThemeTextEx_Orig && ShouldDarkenThemedWizardText(hTheme, hdc, iPartId, iStateId, pRect, nullptr)) {
        DTTOPTS opts = {};
        opts.dwSize = sizeof(opts);
        opts.dwFlags = DTT_TEXTCOLOR;
        opts.crText = g_lightBgDarkText;
        RECT rc = *pRect;
        return DrawThemeTextEx_Orig(hTheme, hdc, iPartId, iStateId, pszText, cchText, dwTextFlags, &rc, &opts);
    }
    return DrawThemeText_Orig(hTheme, hdc, iPartId, iStateId, pszText, cchText, dwTextFlags, dwTextFlags2, pRect);
}

static HRESULT WINAPI DrawThemeTextEx_Hook(HTHEME hTheme, HDC hdc, int iPartId, int iStateId,
                                           LPCWSTR pszText, int cchText, DWORD dwTextFlags, LPRECT pRect, const DTTOPTS* pOptions) {
    if (ShouldDarkenThemedWizardText(hTheme, hdc, iPartId, iStateId, pRect, pOptions)) {
        DTTOPTS opts = {};
        if (pOptions && pOptions->dwSize >= sizeof(DTTOPTS)) {
            opts = *pOptions;
        } else {
            opts.dwSize = sizeof(opts);
        }
        opts.dwFlags |= DTT_TEXTCOLOR;
        opts.crText = g_lightBgDarkText;
        return DrawThemeTextEx_Orig(hTheme, hdc, iPartId, iStateId, pszText, cchText, dwTextFlags, pRect, &opts);
    }
    return DrawThemeTextEx_Orig(hTheme, hdc, iPartId, iStateId, pszText, cchText, dwTextFlags, pRect, pOptions);
}

static BOOL WINAPI DrawStateW_Hook(HDC hdc, HBRUSH hbrFore, DRAWSTATEPROC qfnCallBack,
                                   LPARAM lData, WPARAM wData, int x, int y, int cx, int cy, UINT uFlags) {
    if (ShouldFlattenDrawState(hdc, x, y, uFlags)) {
        COLORREF oldColor = SetTextColor(hdc, g_disabledTextColor);
        int oldBk = SetBkMode(hdc, TRANSPARENT);
        UINT cleanFlags = (uFlags & ~(DSS_DISABLED | DSS_UNION | DSS_MONO)) | DSS_NORMAL;
        BOOL ret = DrawStateW_Orig(hdc, nullptr, qfnCallBack, lData, wData, x, y, cx, cy, cleanFlags);
        SetBkMode(hdc, oldBk);
        SetTextColor(hdc, oldColor);
        return ret;
    }
    return DrawStateW_Orig(hdc, hbrFore, qfnCallBack, lData, wData, x, y, cx, cy, uFlags);
}

static BOOL WINAPI DrawStateA_Hook(HDC hdc, HBRUSH hbrFore, DRAWSTATEPROC qfnCallBack,
                                   LPARAM lData, WPARAM wData, int x, int y, int cx, int cy, UINT uFlags) {
    if (ShouldFlattenDrawState(hdc, x, y, uFlags)) {
        COLORREF oldColor = SetTextColor(hdc, g_disabledTextColor);
        int oldBk = SetBkMode(hdc, TRANSPARENT);
        UINT cleanFlags = (uFlags & ~(DSS_DISABLED | DSS_UNION | DSS_MONO)) | DSS_NORMAL;
        BOOL ret = DrawStateA_Orig(hdc, nullptr, qfnCallBack, lData, wData, x, y, cx, cy, cleanFlags);
        SetBkMode(hdc, oldBk);
        SetTextColor(hdc, oldColor);
        return ret;
    }
    return DrawStateA_Orig(hdc, hbrFore, qfnCallBack, lData, wData, x, y, cx, cy, uFlags);
}

static HRESULT WINAPI DrawThemeBackground_Hook(HTHEME hTheme, HDC hdc, int iPartId, int iStateId, LPCRECT pRect, LPCRECT pClipRect) {
    if (TryDrawCleanWin32MenuPart(hTheme, hdc, iPartId, pRect)) {
        return S_OK;
    }
    return DrawThemeBackground_Orig(hTheme, hdc, iPartId, iStateId, pRect, pClipRect);
}

static HRESULT WINAPI DrawThemeBackgroundEx_Hook(HTHEME hTheme, HDC hdc, int iPartId, int iStateId, LPCRECT pRect, const DTBGOPTS* pOptions) {
    if (TryDrawCleanWin32MenuPart(hTheme, hdc, iPartId, pRect)) {
        return S_OK;
    }
    return DrawThemeBackgroundEx_Orig(hTheme, hdc, iPartId, iStateId, pRect, pOptions);
}

// =========================================================================
// Fix #5: File Explorer Navigation Pane Mica Fix (Windows 11 26H2 comctl32)
// =========================================================================
// On Windows 11 26H2, comctl32!TV_Paint calls BufferedPaintSetAlpha(hpb, ..., 255)
// on SysTreeView32 after Explorer Styler / Translucent Windows converts the background
// brush to transparent BLACK_BRUSH (0x00000000), turning every background pixel into
// opaque 0xFF000000 (#000000 solid black) instead of letting Mica shine through.

struct NavTrackedBp {
    HPAINTBUFFER hpb;
    RECT rc;
    bool dirty;
};

static thread_local NavTrackedBp g_navBpStack[8] = {};
static thread_local int g_navBpCount = 0;

using DwmGetWindowAttribute_fn = HRESULT (WINAPI*)(HWND, DWORD, PVOID, DWORD);
using BeginBufferedPaint_fn = HPAINTBUFFER (WINAPI*)(HDC, const RECT*, BP_BUFFERFORMAT, BP_PAINTPARAMS*, HDC*);
using BufferedPaintSetAlpha_fn = HRESULT (WINAPI*)(HPAINTBUFFER, const RECT*, BYTE);
using EndBufferedPaint_fn = HRESULT (WINAPI*)(HPAINTBUFFER, BOOL);

static DwmGetWindowAttribute_fn g_pDwmGetWindowAttribute = nullptr;
static BeginBufferedPaint_fn BeginBufferedPaint_Orig = nullptr;
static BufferedPaintSetAlpha_fn BufferedPaintSetAlpha_Orig = nullptr;
static EndBufferedPaint_fn EndBufferedPaint_Orig = nullptr;

static bool IsTranslucentExplorerTreeView(HDC hdcTarget) {
    if (!g_enabled || !g_fixExplorerNavPaneMica || !hdcTarget) return false;
    HWND hwnd = WindowFromDC(hdcTarget);
    if (!hwnd) return false;

    wchar_t cls[48] = {};
    if (!GetClassNameW(hwnd, cls, 48)) return false;
    if (_wcsicmp(cls, L"SysTreeView32") != 0 &&
        _wcsicmp(cls, L"NamespaceTreeControl") != 0 &&
        _wcsicmp(cls, L"ProperTreeHost") != 0) {
        return false;
    }

    HWND root = GetAncestor(hwnd, GA_ROOT);
    if (!root) return false;
    wchar_t rcls[48] = {};
    if (!GetClassNameW(root, rcls, 48) || _wcsicmp(rcls, L"CabinetWClass") != 0) {
        return false;
    }

    if (GetPropW(root, L"windhawk_background_effect-windows-11-file-explorer-styler") != nullptr) {
        return true;
    }
    if (g_pDwmGetWindowAttribute) {
        int bd = 0;
        if (SUCCEEDED(g_pDwmGetWindowAttribute(root, 38 /* DWMWA_SYSTEMBACKDROP_TYPE */, &bd, sizeof(bd)))) {
            if (bd == 2 || bd == 3 || bd == 4) return true;
        }
    }
    return false;
}

static void ClearOpaqueBlackNavPixels(HPAINTBUFFER hpb, const RECT& bufRc, const RECT* subRc) {
    RGBQUAD* pixels = nullptr;
    int rowWidth = 0;
    if (FAILED(GetBufferedPaintBits(hpb, &pixels, &rowWidth)) || !pixels || rowWidth <= 0) return;

    int totalW = bufRc.right - bufRc.left;
    int totalH = bufRc.bottom - bufRc.top;
    if (totalW <= 0 || totalH <= 0) return;
    if (totalW > rowWidth) totalW = rowWidth;

    int x0 = 0, y0 = 0, x1 = totalW, y1 = totalH;
    if (subRc) {
        int sx0 = subRc->left - bufRc.left;
        int sy0 = subRc->top - bufRc.top;
        int sx1 = subRc->right - bufRc.left;
        int sy1 = subRc->bottom - bufRc.top;
        if (sx0 > x0) x0 = sx0;
        if (sy0 > y0) y0 = sy0;
        if (sx1 < x1) x1 = sx1;
        if (sy1 < y1) y1 = sy1;
    }
    if (x0 >= x1 || y0 >= y1) return;

    for (int y = y0; y < y1; y++) {
        DWORD* row = (DWORD*)(pixels + y * rowWidth);
        for (int x = x0; x < x1; x++) {
            if (row[x] == 0xFF000000u) {
                row[x] = 0x00000000u;
            }
        }
    }
}

static HPAINTBUFFER WINAPI BeginBufferedPaint_Hook(HDC hdcTarget, const RECT* prcTarget, BP_BUFFERFORMAT dwFormat, BP_PAINTPARAMS* pPaintParams, HDC* phdc) {
    bool isNav = (prcTarget != nullptr) && IsTranslucentExplorerTreeView(hdcTarget);
    HPAINTBUFFER hpb = BeginBufferedPaint_Orig(hdcTarget, prcTarget, dwFormat, pPaintParams, phdc);
    if (isNav && hpb && g_navBpCount < 8) {
        g_navBpStack[g_navBpCount].hpb = hpb;
        g_navBpStack[g_navBpCount].rc = *prcTarget;
        g_navBpStack[g_navBpCount].dirty = false;
        g_navBpCount++;
    }
    return hpb;
}

static HRESULT WINAPI BufferedPaintSetAlpha_Hook(HPAINTBUFFER hpb, const RECT* prc, BYTE alpha) {
    HRESULT hr = BufferedPaintSetAlpha_Orig(hpb, prc, alpha);
    if (SUCCEEDED(hr) && alpha == 255 && g_navBpCount > 0) {
        for (int i = g_navBpCount - 1; i >= 0; i--) {
            if (g_navBpStack[i].hpb == hpb) {
                ClearOpaqueBlackNavPixels(hpb, g_navBpStack[i].rc, prc);
                g_navBpStack[i].dirty = true;
                break;
            }
        }
    }
    return hr;
}

static HRESULT WINAPI EndBufferedPaint_Hook(HPAINTBUFFER hpb, BOOL fUpdateTarget) {
    if (g_navBpCount > 0) {
        for (int i = g_navBpCount - 1; i >= 0; i--) {
            if (g_navBpStack[i].hpb == hpb) {
                if (fUpdateTarget && g_navBpStack[i].dirty) {
                    ClearOpaqueBlackNavPixels(hpb, g_navBpStack[i].rc, nullptr);
                }
                for (int j = i; j < g_navBpCount - 1; j++) g_navBpStack[j] = g_navBpStack[j + 1];
                g_navBpCount--;
                break;
            }
        }
    }
    return EndBufferedPaint_Orig(hpb, fUpdateTarget);
}

static BOOL CALLBACK RedrawExplorerWindowsProc(HWND hwnd, LPARAM lParam) {
    DWORD pid = 0;
    GetWindowThreadProcessId(hwnd, &pid);
    if (pid == (DWORD)lParam) {
        wchar_t cls[48] = {};
        if (GetClassNameW(hwnd, cls, 48) && _wcsicmp(cls, L"CabinetWClass") == 0) {
            RedrawWindow(hwnd, nullptr, nullptr, RDW_INVALIDATE | RDW_ALLCHILDREN);
        }
    }
    return TRUE;
}

// =========================================================================
// Fix #6: Dark Branding Banner Fix (Shut Down Windows / About Windows)
// =========================================================================
// Windows 11 basebrd.dll stores its Windows 11 banner PNGs pre-matted onto
// light-gray RGB(240,240,240) with alpha=0 on transparent pixels. Because
// shutdownux.dll and shell32!ShellAboutW render the HBITMAP via BitBlt
// (ignoring alpha), a jarring #F0F0F0 rectangle appears on dark dialogs.
// Re-matting from (oldR,oldG,oldB) onto COLOR_BTNFACE (#202020) preserves
// exact anti-aliasing with zero white halo!

static volatile LONG g_winbrandHooked = 0;

using BrandingLoadImage_t = HANDLE(WINAPI*)(PCWSTR, UINT, UINT, int, int, UINT);
using BrandingLoadBitmap_t = HBITMAP(WINAPI*)(PCWSTR, UINT);
using LoadLibraryExW_t = HMODULE(WINAPI*)(LPCWSTR, HANDLE, DWORD);

static BrandingLoadImage_t BrandingLoadImage_Orig = nullptr;
static BrandingLoadBitmap_t BrandingLoadBitmap_Orig = nullptr;
static LoadLibraryExW_t LoadLibraryExW_Orig = nullptr;

static inline BYTE ClampByte(int v) {
    return (v < 0) ? 0 : ((v > 255) ? 255 : (BYTE)v);
}

static void RematteLightBrandingBitmap(HBITMAP hbmp) {
    if (!g_enabled || !g_fixBrandingBanner || !hbmp) return;
    if (!IsWindowsDarkMode() || !IsDarkSystemSurface()) return;

    DIBSECTION ds = {};
    if (GetObjectW(hbmp, sizeof(ds), &ds) == 0) return;
    int w = ds.dsBm.bmWidth;
    int h = ds.dsBm.bmHeight;
    if (h < 0) h = -h;
    if (ds.dsBm.bmBitsPixel != 32 || w < 100 || h < 20 || w > 4096 || h > 2048) return;

    COLORREF bg = GetSysColor(COLOR_BTNFACE);
    int bgR = GetRValue(bg), bgG = GetGValue(bg), bgB = GetBValue(bg);
    if (CalcLum(bg) >= 96) return;

    BYTE* pixels = (BYTE*)ds.dsBm.bmBits;
    BYTE* ownedBuf = nullptr;
    BITMAPINFOHEADER bmi = {};
    HDC hdcScreen = nullptr;

    if (!pixels) {
        size_t bytes = (size_t)w * (size_t)h * 4;
        ownedBuf = (BYTE*)HeapAlloc(GetProcessHeap(), 0, bytes);
        if (!ownedBuf) return;
        bmi.biSize = sizeof(bmi);
        bmi.biWidth = w;
        bmi.biHeight = -h;
        bmi.biPlanes = 1;
        bmi.biBitCount = 32;
        bmi.biCompression = BI_RGB;
        hdcScreen = GetDC(nullptr);
        if (!hdcScreen || GetDIBits(hdcScreen, hbmp, 0, (UINT)h, ownedBuf, (BITMAPINFO*)&bmi, DIB_RGB_COLORS) == 0) {
            if (hdcScreen) ReleaseDC(nullptr, hdcScreen);
            HeapFree(GetProcessHeap(), 0, ownedBuf);
            return;
        }
        pixels = ownedBuf;
    }

    int stride = ownedBuf ? (w * 4) : ds.dsBm.bmWidthBytes;
    if (stride < w * 4) {
        if (hdcScreen) ReleaseDC(nullptr, hdcScreen);
        if (ownedBuf) HeapFree(GetProcessHeap(), 0, ownedBuf);
        return;
    }

    // Check corner pixel (0,0) for alpha==0 light-matted background (e.g. #F0F0F0 or #FFFFFF)
    BYTE oldB = pixels[0], oldG = pixels[1], oldR = pixels[2], oldA = pixels[3];
    if (oldA == 0 && oldR >= 200 && oldG >= 200 && oldB >= 200 && CalcSat(RGB(oldR, oldG, oldB)) <= 24) {
        int dB = bgB - (int)oldB;
        int dG = bgG - (int)oldG;
        int dR = bgR - (int)oldR;
        for (int y = 0; y < h; y++) {
            BYTE* row = pixels + (size_t)y * (size_t)stride;
            for (int x = 0; x < w; x++) {
                BYTE* p = row + (size_t)x * 4;
                int a = p[3];
                if (a < 255) {
                    int invA = 255 - a;
                    p[0] = ClampByte((int)p[0] + (dB * invA) / 255);
                    p[1] = ClampByte((int)p[1] + (dG * invA) / 255);
                    p[2] = ClampByte((int)p[2] + (dR * invA) / 255);
                }
            }
        }
        if (ownedBuf && hdcScreen) {
            SetDIBits(hdcScreen, hbmp, 0, (UINT)h, ownedBuf, (BITMAPINFO*)&bmi, DIB_RGB_COLORS);
        }
    }

    if (hdcScreen) ReleaseDC(nullptr, hdcScreen);
    if (ownedBuf) HeapFree(GetProcessHeap(), 0, ownedBuf);
}

static HANDLE WINAPI BrandingLoadImage_Hook(PCWSTR pszModule, UINT uID, UINT uType, int cx, int cy, UINT fuLoad) {
    HANDLE h = BrandingLoadImage_Orig(pszModule, uID, uType, cx, cy, fuLoad);
    if (h && uType == IMAGE_BITMAP) {
        RematteLightBrandingBitmap((HBITMAP)h);
    }
    return h;
}

static HBITMAP WINAPI BrandingLoadBitmap_Hook(PCWSTR pszModule, UINT uID) {
    HBITMAP h = BrandingLoadBitmap_Orig(pszModule, uID);
    if (h) {
        RematteLightBrandingBitmap(h);
    }
    return h;
}

static void TryHookWinbrand(HMODULE hWinbrand, bool applyNow) {
    if (!hWinbrand) return;
    if (InterlockedCompareExchange(&g_winbrandHooked, 1, 0) != 0) return;
    bool hooked = false;
    if (auto p = GetProcAddress(hWinbrand, "BrandingLoadImage")) {
        if (Wh_SetFunctionHook((void*)p, (void*)BrandingLoadImage_Hook, (void**)&BrandingLoadImage_Orig)) hooked = true;
    }
    if (auto p = GetProcAddress(hWinbrand, "BrandingLoadBitmap")) {
        if (Wh_SetFunctionHook((void*)p, (void*)BrandingLoadBitmap_Hook, (void**)&BrandingLoadBitmap_Orig)) hooked = true;
    }
    if (applyNow && hooked) {
        Wh_ApplyHookOperations();
    }
}

static HMODULE WINAPI LoadLibraryExW_Hook(LPCWSTR lpLibFileName, HANDLE hFile, DWORD dwFlags) {
    HMODULE h = LoadLibraryExW_Orig(lpLibFileName, hFile, dwFlags);
    if (h && !g_winbrandHooked) {
        if (HMODULE wb = GetModuleHandleW(L"winbrand.dll")) {
            TryHookWinbrand(wb, true);
        }
    }
    return h;
}

BOOL Wh_ModInit() {
    wchar_t modPath[MAX_PATH] = {};
    if (GetModuleFileNameW(nullptr, modPath, MAX_PATH)) {
        const wchar_t* base = wcsrchr(modPath, L'\\');
        base = base ? (base + 1) : modPath;
        g_isExplorerProcess = (_wcsicmp(base, L"explorer.exe") == 0);
    }

    LoadSettings();
    HMODULE u32 = GetModuleHandleW(L"user32.dll");
    HMODULE gdi = GetModuleHandleW(L"gdi32.dll");
    HMODULE ux  = GetModuleHandleW(L"uxtheme.dll");
    if (!ux) ux = LoadLibraryExW(L"uxtheme.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);

    if (u32) {
        if (auto p = GetProcAddress(u32, "DrawTextW")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawTextW_Hook, (void**)&DrawTextW_Orig);
        }
        if (auto p = GetProcAddress(u32, "DrawTextA")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawTextA_Hook, (void**)&DrawTextA_Orig);
        }
        if (auto p = GetProcAddress(u32, "DrawTextExW")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawTextExW_Hook, (void**)&DrawTextExW_Orig);
        }
        if (auto p = GetProcAddress(u32, "DrawTextExA")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawTextExA_Hook, (void**)&DrawTextExA_Orig);
        }
        if (auto p = GetProcAddress(u32, "DrawStateW")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawStateW_Hook, (void**)&DrawStateW_Orig);
        }
        if (auto p = GetProcAddress(u32, "DrawStateA")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawStateA_Hook, (void**)&DrawStateA_Orig);
        }
    }
    if (gdi) {
        if (auto p = GetProcAddress(gdi, "ExtTextOutW")) {
            Wh_SetFunctionHook((void*)p, (void*)ExtTextOutW_Hook, (void**)&ExtTextOutW_Orig);
        }
        if (auto p = GetProcAddress(gdi, "ExtTextOutA")) {
            Wh_SetFunctionHook((void*)p, (void*)ExtTextOutA_Hook, (void**)&ExtTextOutA_Orig);
        }
        if (auto p = GetProcAddress(gdi, "TextOutW")) {
            Wh_SetFunctionHook((void*)p, (void*)TextOutW_Hook, (void**)&TextOutW_Orig);
        }
        if (auto p = GetProcAddress(gdi, "TextOutA")) {
            Wh_SetFunctionHook((void*)p, (void*)TextOutA_Hook, (void**)&TextOutA_Orig);
        }
    }
    if (ux) {
        if (auto p = GetProcAddress(ux, "DrawThemeBackground")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawThemeBackground_Hook, (void**)&DrawThemeBackground_Orig);
        }
        if (auto p = GetProcAddress(ux, "DrawThemeBackgroundEx")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawThemeBackgroundEx_Hook, (void**)&DrawThemeBackgroundEx_Orig);
        }
        if (auto p = GetProcAddress(ux, "DrawThemeText")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawThemeText_Hook, (void**)&DrawThemeText_Orig);
        }
        if (auto p = GetProcAddress(ux, "DrawThemeTextEx")) {
            Wh_SetFunctionHook((void*)p, (void*)DrawThemeTextEx_Hook, (void**)&DrawThemeTextEx_Orig);
        }
        if (g_isExplorerProcess) {
            HMODULE dwm = GetModuleHandleW(L"dwmapi.dll");
            if (!dwm) dwm = LoadLibraryExW(L"dwmapi.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
            if (dwm) {
                g_pDwmGetWindowAttribute = (DwmGetWindowAttribute_fn)GetProcAddress(dwm, "DwmGetWindowAttribute");
            }
            if (auto p = GetProcAddress(ux, "BeginBufferedPaint")) {
                Wh_SetFunctionHook((void*)p, (void*)BeginBufferedPaint_Hook, (void**)&BeginBufferedPaint_Orig);
            }
            if (auto p = GetProcAddress(ux, "BufferedPaintSetAlpha")) {
                Wh_SetFunctionHook((void*)p, (void*)BufferedPaintSetAlpha_Hook, (void**)&BufferedPaintSetAlpha_Orig);
            }
            if (auto p = GetProcAddress(ux, "EndBufferedPaint")) {
                Wh_SetFunctionHook((void*)p, (void*)EndBufferedPaint_Hook, (void**)&EndBufferedPaint_Orig);
            }
        }
    }

    // Hook winbrand.dll immediately if already loaded (or preload in explorer.exe so shutdownux.dll
    // static/COM loading can never bypass the hook), else lazily on any LoadLibraryExW
    HMODULE wb = GetModuleHandleW(L"winbrand.dll");
    if (!wb && g_isExplorerProcess) {
        wb = LoadLibraryExW(L"winbrand.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    }
    if (wb) {
        TryHookWinbrand(wb, false);
    } else {
        HMODULE kb = GetModuleHandleW(L"kernelbase.dll");
        if (!kb) kb = GetModuleHandleW(L"kernel32.dll");
        if (kb) {
            if (auto p = GetProcAddress(kb, "LoadLibraryExW")) {
                Wh_SetFunctionHook((void*)p, (void*)LoadLibraryExW_Hook, (void**)&LoadLibraryExW_Orig);
            }
        }
    }

    Wh_Log(L"Rectify11 Dialog, Menu, Installer, NavPane Mica & Branding Fix v1.5.0 initialized.");
    return TRUE;
}

void Wh_ModAfterInit() {
    if (g_isExplorerProcess) {
        EnumWindows(RedrawExplorerWindowsProc, (LPARAM)GetCurrentProcessId());
    }
}

void Wh_ModSettingsChanged() {
    LoadSettings();
    if (g_isExplorerProcess) {
        EnumWindows(RedrawExplorerWindowsProc, (LPARAM)GetCurrentProcessId());
    }
}

void Wh_ModUninit() {
}
