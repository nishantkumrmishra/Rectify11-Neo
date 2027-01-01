using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace Rectify11Neo
{
    public sealed class SystemStatus
    {
        public int OsBuild { get; set; }
        public string DisplayVersion { get; set; }
        public bool IsWindows11 { get; set; }
        public bool HasUltraUxConflict { get; set; }
        public bool HasLegacyRectify11 { get; set; }
        public string LegacyRectify11Summary { get; set; }
        public bool IsSecureUxInstalled { get; set; }
        public string ActiveTheme { get; set; }
        public string ActiveFont { get; set; }
    }

    public static class Diagnostics
    {
        public static SystemStatus Scan()
        {
            var s = new SystemStatus();
            s.OsBuild = GetRealWindowsBuild();
            s.DisplayVersion = GetDisplayVersion();
            s.IsWindows11 = s.OsBuild >= 22000;
            s.HasUltraUxConflict = IsUninstallAppPresent("UltraUXThemePatcher");
            s.LegacyRectify11Summary = DetectLegacyRectify11();
            s.HasLegacyRectify11 = !string.IsNullOrEmpty(s.LegacyRectify11Summary);
            s.IsSecureUxInstalled = File.Exists(@"C:\Windows\System32\SecureUxTheme4.dll");
            s.ActiveTheme = GetActiveMsstylesName();
            s.ActiveFont = ReadWindowMetricsFont();
            return s;
        }

        private static string DetectLegacyRectify11()
        {
            var found = new List<string>();
            if (Directory.Exists(@"C:\Windows\Rectify11"))
                found.Add(@"C:\Windows\Rectify11");
            if (File.Exists(@"C:\Windows\System32\SecureUxTheme.dll"))
                found.Add("legacy SecureUxTheme v3");
            if (File.Exists(@"C:\Windows\segoe_r11.ttf"))
                found.Add("segoe_r11.ttf");
            try
            {
                using (var rk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"))
                {
                    string asdf = rk != null ? Convert.ToString(rk.GetValue("ASDF")) : "";
                    if (!string.IsNullOrEmpty(asdf) && asdf.IndexOf("AccentColorizer", StringComparison.OrdinalIgnoreCase) >= 0)
                        found.Add("AccentColorizer (Run\\ASDF)");
                }
            }
            catch { }
            try
            {
                using (var wk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Windhawk\Engine\Mods\icon-resource-redirect\Settings"))
                {
                    string tf = wk != null ? Convert.ToString(wk.GetValue("themeFolder")) : "";
                    if (!string.IsNullOrEmpty(tf) && tf.IndexOf("Rectify11", StringComparison.OrdinalIgnoreCase) >= 0)
                        found.Add("official R11 Windhawk config");
                }
            }
            catch { }
            return found.Count > 0 ? string.Join(", ", found) : "";
        }

        /// <summary>
        /// Reads the true OS build directly from HKLM CurrentVersion so .NET 4.8 never misreports Build 9200.
        /// </summary>
        public static int GetRealWindowsBuild()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string val = Convert.ToString(k.GetValue("CurrentBuildNumber"));
                        int b;
                        if (int.TryParse(val, out b) && b > 0) return b;
                    }
                }
            }
            catch { }
            return Environment.OSVersion.Version.Build;
        }

        private static string GetDisplayVersion()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string dv = Convert.ToString(k.GetValue("DisplayVersion"));
                        if (!string.IsNullOrEmpty(dv)) return dv;
                    }
                }
            }
            catch { }
            return "";
        }

        private static string GetActiveMsstylesName()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\ThemeManager"))
                {
                    string p = k != null ? Convert.ToString(k.GetValue("DllName")) : "";
                    return string.IsNullOrEmpty(p) ? "Aero.msstyles" : Path.GetFileName(p);
                }
            }
            catch { return "Aero.msstyles"; }
        }

        private static bool IsUninstallAppPresent(string keyword)
        {
            string[] roots = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            foreach (string root in roots)
            {
                try
                {
                    using (var rk = Registry.LocalMachine.OpenSubKey(root))
                    {
                        if (rk == null) continue;
                        foreach (string sub in rk.GetSubKeyNames())
                        {
                            using (var sk = rk.OpenSubKey(sub))
                            {
                                string name = sk != null ? Convert.ToString(sk.GetValue("DisplayName")) : "";
                                if (name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                            }
                        }
                    }
                }
                catch { }
            }
            return false;
        }

        private static string ReadWindowMetricsFont()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics"))
                {
                    byte[] raw = k != null ? k.GetValue("StatusFont") as byte[] : null;
                    if (raw != null && raw.Length >= 92)
                    {
                        string face = Encoding.Unicode.GetString(raw, 28, 64).TrimEnd('\0');
                        if (!string.IsNullOrEmpty(face)) return face;
                    }
                }
            }
            catch { }
            return "Segoe UI";
        }
    }
}
