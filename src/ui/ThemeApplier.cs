using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Rectify11Neo
{
    internal static class ThemeApplier
    {
        [ComImport]
        [Guid("0646EBBE-C1B7-4045-8FD0-FFD65D3FC792")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IThemeManager
        {
            [PreserveSig]
            int get_CurrentTheme(out IntPtr theme);

            [PreserveSig]
            int ApplyTheme([MarshalAs(UnmanagedType.BStr)] string bstrThemePath);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint msg, UIntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        private static readonly Guid ClsidThemeManager = new Guid("C04B329E-5823-4415-9C93-BA44688947B0");
        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        public static void WaitForDesktopShell(int maxWaitMs = 20000)
        {
            int waited = 0;
            while (waited < maxWaitMs)
            {
                if (FindWindow("Shell_TrayWnd", null) != IntPtr.Zero)
                {
                    Thread.Sleep(1200);
                    return;
                }
                Thread.Sleep(300);
                waited += 300;
            }
        }

        public static void SetWindowsDarkMode(bool dark)
        {
            try
            {
                int val = dark ? 0 : 1;
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        k.SetValue("AppsUseLightTheme", val, RegistryValueKind.DWord);
                        k.SetValue("SystemUsesLightTheme", val, RegistryValueKind.DWord);
                    }
                }
                BroadcastSettingChange("ImmersiveColorSet");
            }
            catch { }
        }

        public static void ApplyWin32Colors(bool darkRectified)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Colors", true))
                {
                    if (k == null) return;
                    if (darkRectified)
                    {
                        k.SetValue("Window", "32 32 32");
                        k.SetValue("ButtonFace", "32 32 32");
                        k.SetValue("Menu", "38 38 38");
                        k.SetValue("WindowText", "240 240 240");
                        k.SetValue("ButtonText", "255 255 255");
                        k.SetValue("MenuText", "240 240 240");
                    }
                    else
                    {
                        k.SetValue("Window", "255 255 255");
                        k.SetValue("ButtonFace", "240 240 240");
                        k.SetValue("Menu", "240 240 240");
                        k.SetValue("WindowText", "0 0 0");
                        k.SetValue("ButtonText", "0 0 0");
                        k.SetValue("MenuText", "0 0 0");
                    }
                }
            }
            catch { }
        }

        public static bool ApplyThemeSilently(string themeFile, bool darkRectifiedColors, out string detail)
        {
            detail = "";
            if (string.IsNullOrEmpty(themeFile) || !File.Exists(themeFile))
            {
                detail = "Theme file not found: " + themeFile;
                return false;
            }

            string expectedMsstylesPath = ReadExpectedMsstylesPath(themeFile);
            string expectedMsstyles = string.IsNullOrEmpty(expectedMsstylesPath) ? "" : Path.GetFileName(expectedMsstylesPath);
            bool isDarkTheme = IsThemeFileDark(themeFile);
            bool requiresCustomStyle = !string.IsNullOrEmpty(expectedMsstyles) &&
                                       !expectedMsstyles.Equals("Aero.msstyles", StringComparison.OrdinalIgnoreCase);

            // Fail fast if the visual style (.msstyles) referenced by the .theme file is missing on disk
            if (!string.IsNullOrEmpty(expectedMsstylesPath) && !File.Exists(expectedMsstylesPath))
            {
                detail = string.Format("Theme style file missing ({0}) — re-run Rectify11 Neo Setup to restore it.", expectedMsstyles);
                return false;
            }

            // Fail fast with an actionable diagnostic if SecureUxTheme 4.0 is missing for a custom visual style
            if (requiresCustomStyle && !File.Exists(@"C:\Windows\System32\SecureUxTheme4.dll"))
            {
                bool hasOldV3 = File.Exists(@"C:\Windows\System32\SecureUxTheme.dll");
                detail = hasOldV3
                    ? "Legacy SecureUxTheme v3 blocked v4.0 — re-run Setup to auto-clean & install SecureUxTheme 4.0."
                    : "SecureUxTheme 4.0 is not installed — re-run Rectify11 Neo Setup and reboot once.";
                return false;
            }

            // Ensure Windows Light/Dark mode matches the theme BEFORE applying (never broadcast right after,
            // or Windows can overwrite the freshly applied .theme with Custom.theme + Aero.msstyles).
            SetWindowsDarkMode(isDarkTheme);

            // 1. Primary path: Native silent in-process COM IThemeManager.ApplyTheme (zero SystemSettings popup!)
            // On a fresh boot, COM can briefly return 0x80004005 while the Themes service finishes starting,
            // so retry calmly up to 4 times and wait up to 3.5s after hr=0 for DllName to commit.
            int lastHr = -1;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (attempt > 0) Thread.Sleep(2500);
                lastHr = InvokeComApplyThemeSta(themeFile);
                if (lastHr == 0)
                {
                    int waitedMs = 0;
                    while (waitedMs <= 3500)
                    {
                        if (IsExpectedThemeActive(expectedMsstyles))
                        {
                            ApplyWin32Colors(darkRectifiedColors);
                            detail = "Applied silently via IThemeManager (attempt " + (attempt + 1) + ").";
                            return true;
                        }
                        Thread.Sleep(350);
                        waitedMs += 350;
                    }
                }
            }

            // 2. Fallback path: ShellExecute with active polling and a safe commit settle window
            try
            {
                bool settingsWasRunning = Process.GetProcessesByName("SystemSettings").Length > 0;
                Process.Start(new ProcessStartInfo { FileName = themeFile, UseShellExecute = true });

                int waited = 0;
                bool matched = false;
                while (waited < 15000)
                {
                    Thread.Sleep(400);
                    waited += 400;
                    if (IsExpectedThemeActive(expectedMsstyles))
                    {
                        matched = true;
                        // Give SystemSettings time to finish committing CurrentTheme so killing it early cannot revert to Custom.theme
                        Thread.Sleep(2500);
                        break;
                    }
                }

                if (!settingsWasRunning)
                {
                    foreach (var p in Process.GetProcessesByName("SystemSettings"))
                    {
                        try { p.Kill(); } catch { }
                    }
                }

                ApplyWin32Colors(darkRectifiedColors);
                if (matched)
                {
                    Thread.Sleep(600);
                    matched = IsExpectedThemeActive(expectedMsstyles);
                }
                detail = matched
                    ? string.Format("Applied via ShellExecute fallback (COM hr=0x{0:X8}).", lastHr)
                    : (requiresCustomStyle
                        ? "Custom theme blocked by Windows — reboot once to activate SecureUxTheme 4.0."
                        : string.Format("Fallback completed without verifying msstyles (COM hr=0x{0:X8}).", lastHr));
                return matched;
            }
            catch (Exception ex)
            {
                detail = "Theme apply failed: " + ex.Message;
                return false;
            }
        }

        private static int InvokeComApplyThemeSta(string themeFile)
        {
            int hr = unchecked((int)0x80004005);
            var t = new Thread(() =>
            {
                object obj = null;
                try
                {
                    Type comType = Type.GetTypeFromCLSID(ClsidThemeManager);
                    if (comType == null) return;
                    obj = Activator.CreateInstance(comType);
                    var mgr = obj as IThemeManager;
                    if (mgr != null)
                    {
                        hr = mgr.ApplyTheme(themeFile);
                    }
                }
                catch (COMException cex)
                {
                    hr = cex.ErrorCode;
                }
                catch
                {
                    hr = unchecked((int)0x80004005);
                }
                finally
                {
                    if (obj != null)
                    {
                        try { Marshal.ReleaseComObject(obj); } catch { }
                    }
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
            t.Join(15000);
            return hr;
        }

        private static bool IsThemeFileDark(string themeFile)
        {
            try
            {
                foreach (string raw in File.ReadLines(themeFile))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("AppMode=", StringComparison.OrdinalIgnoreCase) ||
                        line.StartsWith("SystemMode=", StringComparison.OrdinalIgnoreCase))
                    {
                        if (line.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0)
                            return false;
                    }
                }
            }
            catch { }
            return true;
        }

        private static string ReadExpectedMsstylesPath(string themeFile)
        {
            try
            {
                bool inVisualStyles = false;
                foreach (string raw in File.ReadLines(themeFile))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("["))
                    {
                        inVisualStyles = line.Equals("[VisualStyles]", StringComparison.OrdinalIgnoreCase);
                        continue;
                    }
                    if (inVisualStyles && line.StartsWith("Path=", StringComparison.OrdinalIgnoreCase))
                    {
                        string val = line.Substring(5).Trim().Trim('"');
                        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                        if (string.IsNullOrEmpty(winDir)) winDir = @"C:\Windows";
                        val = val.Replace("%ResourceDir%", Path.Combine(winDir, "Resources"));
                        val = val.Replace("%resourceDir%", Path.Combine(winDir, "Resources"));
                        val = val.Replace("%SystemRoot%", winDir);
                        val = val.Replace("%windir%", winDir);
                        val = Environment.ExpandEnvironmentVariables(val);
                        return val;
                    }
                }
            }
            catch { }
            return "";
        }

        private static bool IsExpectedThemeActive(string expectedMsstyles)
        {
            if (string.IsNullOrEmpty(expectedMsstyles)) return true;
            string current = Diagnostics.Scan().ActiveTheme ?? "";
            return current.Equals(expectedMsstyles, StringComparison.OrdinalIgnoreCase);
        }

        private static void BroadcastSettingChange(string area)
        {
            try
            {
                UIntPtr res;
                SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, UIntPtr.Zero, area, SMTO_ABORTIFHUNG, 2000, out res);
            }
            catch { }
        }
    }
}
