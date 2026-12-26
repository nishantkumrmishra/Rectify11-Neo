// ==WindhawkMod==
// @id              r11-dark-titlebar
// @name            Rectify11 Neo Dark Titlebars (Elevated & Dialog Fix)
// @description     Automatically applies native Windows 11 Dark titlebars to elevated Admin dialogs, uninstallers (e.g. WinRAR), MMC, Regedit, and classic Win32 popups that non-elevated MicaForEveryone cannot reach due to UIPI.
// @version         1.0.1
// @author          Rectify11 Neo
// @include         *
// @exclude         dwm.exe
// @exclude         csrss.exe
// @exclude         winlogon.exe
// @exclude         LogonUI.exe
// @exclude         svchost.exe
// @exclude         SearchHost.exe
// @exclude         SearchIndexer.exe
// @exclude         StartMenuExperienceHost.exe
// @exclude         ShellExperienceHost.exe
// @exclude         RuntimeBroker.exe
// @exclude         windhawk.exe
// @exclude         windhawk-ui.exe
// @exclude         Rectify11-Neo.exe
// @exclude         Rectify11-Neo-Setup.exe
// @exclude         Rectify11-Neo-UI.exe
// @exclude         Rectify11-Neo-Stub.exe
// @compilerOptions -ldwmapi -luser32 -ladvapi32
// ==/WindhawkMod==

#include <windows.h>
#include <dwmapi.h>

#ifndef DWMWA_USE_IMMERSIVE_DARK_MODE
#define DWMWA_USE_IMMERSIVE_DARK_MODE 20
#endif

static bool IsWindowsDarkMode() {
    static bool cached = true;
    static ULONGLONG lastTick = 0;
    ULONGLONG now = GetTickCount64();
    if (now - lastTick < 1000) return cached;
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

static bool IsEligibleTopLevelWindow(HWND hwnd) {
    if (!hwnd || !IsWindow(hwnd)) return false;
    LONG_PTR style = GetWindowLongPtrW(hwnd, GWL_STYLE);
    if (style & WS_CHILD) return false;
    if (!(style & WS_CAPTION)) return false;
    return true;
}

static void ApplyDarkTitlebar(HWND hwnd) {
    if (!hwnd) return;
    if (GetPropW(hwnd, L"R11Neo_DarkDone") != nullptr) return;
    if (GetPropW(hwnd, L"R11Neo_ExplicitLight") != nullptr) return;
    if (!IsWindowsDarkMode()) return;
    if (!IsEligibleTopLevelWindow(hwnd)) return;

    SetPropW(hwnd, L"R11Neo_DarkDone", (HANDLE)1);
    BOOL dark = TRUE;
    if (FAILED(DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(dark)))) {
        DwmSetWindowAttribute(hwnd, 19, &dark, sizeof(dark));
    }
}

using CreateWindowExW_t = decltype(&CreateWindowExW);
static CreateWindowExW_t CreateWindowExW_Original = nullptr;

using CreateWindowExA_t = decltype(&CreateWindowExA);
static CreateWindowExA_t CreateWindowExA_Original = nullptr;

using ShowWindow_t = decltype(&ShowWindow);
static ShowWindow_t ShowWindow_Original = nullptr;

using SetWindowPos_t = decltype(&SetWindowPos);
static SetWindowPos_t SetWindowPos_Original = nullptr;

using DwmSetWindowAttribute_t = decltype(&DwmSetWindowAttribute);
static DwmSetWindowAttribute_t DwmSetWindowAttribute_Original = nullptr;

static HWND WINAPI CreateWindowExW_Hook(
    DWORD dwExStyle, LPCWSTR lpClassName, LPCWSTR lpWindowName, DWORD dwStyle,
    int X, int Y, int nWidth, int nHeight, HWND hWndParent, HMENU hMenu,
    HINSTANCE hInstance, LPVOID lpParam) {
    HWND hwnd = CreateWindowExW_Original(
        dwExStyle, lpClassName, lpWindowName, dwStyle,
        X, Y, nWidth, nHeight, hWndParent, hMenu, hInstance, lpParam);
    if (hwnd) ApplyDarkTitlebar(hwnd);
    return hwnd;
}

static HWND WINAPI CreateWindowExA_Hook(
    DWORD dwExStyle, LPCSTR lpClassName, LPCSTR lpWindowName, DWORD dwStyle,
    int X, int Y, int nWidth, int nHeight, HWND hWndParent, HMENU hMenu,
    HINSTANCE hInstance, LPVOID lpParam) {
    HWND hwnd = CreateWindowExA_Original(
        dwExStyle, lpClassName, lpWindowName, dwStyle,
        X, Y, nWidth, nHeight, hWndParent, hMenu, hInstance, lpParam);
    if (hwnd) ApplyDarkTitlebar(hwnd);
    return hwnd;
}

static BOOL WINAPI ShowWindow_Hook(HWND hWnd, int nCmdShow) {
    if (nCmdShow != SW_HIDE) ApplyDarkTitlebar(hWnd);
    return ShowWindow_Original(hWnd, nCmdShow);
}

static BOOL WINAPI SetWindowPos_Hook(
    HWND hWnd, HWND hWndInsertAfter, int X, int Y, int cx, int cy, UINT uFlags) {
    if (uFlags & SWP_SHOWWINDOW) ApplyDarkTitlebar(hWnd);
    return SetWindowPos_Original(hWnd, hWndInsertAfter, X, Y, cx, cy, uFlags);
}

static HRESULT WINAPI DwmSetWindowAttribute_Hook(
    HWND hwnd, DWORD dwAttribute, LPCVOID pvAttribute, DWORD cbAttribute) {
    if ((dwAttribute == DWMWA_USE_IMMERSIVE_DARK_MODE || dwAttribute == 19) &&
        pvAttribute && cbAttribute >= sizeof(BOOL)) {
        BOOL val = *(const BOOL*)pvAttribute;
        if (!val) {
            SetPropW(hwnd, L"R11Neo_ExplicitLight", (HANDLE)1);
        } else {
            RemovePropW(hwnd, L"R11Neo_ExplicitLight");
        }
    }
    return DwmSetWindowAttribute_Original(hwnd, dwAttribute, pvAttribute, cbAttribute);
}

static BOOL CALLBACK EnumExistingWindowsProc(HWND hwnd, LPARAM lParam) {
    DWORD pid = 0;
    GetWindowThreadProcessId(hwnd, &pid);
    if (pid == (DWORD)lParam && IsWindowVisible(hwnd)) {
        ApplyDarkTitlebar(hwnd);
    }
    return TRUE;
}

BOOL Wh_ModInit() {
    Wh_SetFunctionHook((void*)CreateWindowExW, (void*)CreateWindowExW_Hook, (void**)&CreateWindowExW_Original);
    Wh_SetFunctionHook((void*)CreateWindowExA, (void*)CreateWindowExA_Hook, (void**)&CreateWindowExA_Original);
    Wh_SetFunctionHook((void*)ShowWindow, (void*)ShowWindow_Hook, (void**)&ShowWindow_Original);
    Wh_SetFunctionHook((void*)SetWindowPos, (void*)SetWindowPos_Hook, (void**)&SetWindowPos_Original);
    Wh_SetFunctionHook((void*)DwmSetWindowAttribute, (void*)DwmSetWindowAttribute_Hook, (void**)&DwmSetWindowAttribute_Original);

    EnumWindows(EnumExistingWindowsProc, (LPARAM)GetCurrentProcessId());
    return TRUE;
}

void Wh_ModUninit() {
}
