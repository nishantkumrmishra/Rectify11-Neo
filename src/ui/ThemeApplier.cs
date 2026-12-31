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

            string expectedMsstyles = ReadExpectedMsstylesName(themeFile);
            bool isDarkTheme = IsThemeFileDark(themeFile);

            // Ensure Windows Light/Dark mode matches the theme being applied
            SetWindowsDarkMode(isDarkTheme);

            // 1. Primary path: Native silent in-process COM IThemeManager.ApplyTheme (zero SystemSettings popup!)
            int lastHr = -1;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (attempt > 0) Thread.Sleep(1500);
                lastHr = InvokeComApplyThemeSta(themeFile);
                if (lastHr == 0 && IsExpectedThemeActive(expectedMsstyles))
                {
                    ApplyWin32Colors(darkRectifiedColors);
                    SetWindowsDarkMode(isDarkTheme);
                    detail = "Applied silently via IThemeManager (attempt " + (attempt + 1) + ").";
                    return true;
                }
            }

            // 2. Fallback path: ShellExecute with active polling (never blindly kills SystemSettings early)
            try
            {
                bool settingsWasRunning = Process.GetProcessesByName("SystemSettings").Length > 0;
                Process.Start(new ProcessStartInfo { FileName = themeFile, UseShellExecute = true });

                int waited = 0;
                bool matched = false;
                while (waited < 15000)
                {
                    Thread.Sleep(350);
                    waited += 350;
                    if (IsExpectedThemeActive(expectedMsstyles))
                    {
                        matched = true;
                        Thread.Sleep(500);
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
                SetWindowsDarkMode(isDarkTheme);
                detail = matched
                    ? string.Format("Applied via ShellExecute fallback (COM hr=0x{0:X8}).", lastHr)
                    : string.Format("Fallback completed without verifying msstyles (COM hr=0x{0:X8}).", lastHr);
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

        private static string ReadExpectedMsstylesName(string themeFile)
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
                        string val = line.Substring(5).Trim();
                        string name = Path.GetFileName(val);
                        if (!string.IsNullOrEmpty(name)) return name;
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
