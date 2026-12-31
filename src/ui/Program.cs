using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Rectify11 Neo")]
[assembly: System.Reflection.AssemblyDescription("Modular, Non-Destructive Windows 11 UI Refinement Suite (24H2 / 25H2 / 26300+ Safe)")]
[assembly: System.Reflection.AssemblyProduct("Rectify11 Neo")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace Rectify11Neo
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            // Silent post-reboot theme application mode (scheduled once after first-time SecureUxTheme install)
            if (args != null && args.Length >= 2 &&
                args[0].Equals("--apply-pending-theme", StringComparison.OrdinalIgnoreCase))
            {
                ApplyPendingThemeSilently(args[1]);
                return;
            }

            // Immediate silent theme application mode (used by Install/Uninstall scripts)
            if (args != null && args.Length >= 2 &&
                args[0].Equals("--apply-theme", StringComparison.OrdinalIgnoreCase))
            {
                bool isStock = args.Length >= 3 && args[2].Equals("--stock", StringComparison.OrdinalIgnoreCase);
                string detail;
                ThemeApplier.ApplyThemeSilently(args[1], !isStock, out detail);
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\Rectify11Neo_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Rectify11 Neo is already running. Please switch to the open window.",
                        "Rectify11 Neo",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                AppDomain.CurrentDomain.UnhandledException += (s, ev) => WriteCrashLog(ev.ExceptionObject as Exception);

                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                app.DispatcherUnhandledException += (s, ev) =>
                {
                    string log = WriteCrashLog(ev.Exception);
                    ev.Handled = true;
                    MessageBox.Show(
                        "An unexpected error occurred:\n\n" + ev.Exception.Message + "\n\nCrash log saved to:\n" + log,
                        "Rectify11 Neo — Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                };

                bool previewOnly = false;
                bool controlCenterMode = false;
                string exeName = Path.GetFileName(PayloadExtractor.GetSelfExePath()) ?? "";
                if (exeName.IndexOf("-UI", StringComparison.OrdinalIgnoreCase) >= 0) previewOnly = true;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (a.Equals("--preview", StringComparison.OrdinalIgnoreCase)) previewOnly = true;
                        if (a.Equals("--control-center", StringComparison.OrdinalIgnoreCase)) controlCenterMode = true;
                    }
                }

                if (controlCenterMode)
                    app.Run(new ControlCenterWindow());
                else
                    app.Run(new MainWindow(previewOnly));
            }
        }

        private static void ApplyPendingThemeSilently(string themeKey)
        {
            string logPath = Path.Combine(Path.GetTempPath(), "Rectify11-Neo-PostReboot.log");
            try
            {
                // Wait until the user's Explorer taskbar (Shell_TrayWnd) is actually ready
                ThemeApplier.WaitForDesktopShell(25000);

                string themeFile = themeKey == "Rectify11NeoRedux"
                    ? @"C:\Windows\Resources\Themes\darkredux.theme"
                    : @"C:\Windows\Resources\Themes\darkrectified.theme";

                string detail;
                bool ok = ThemeApplier.ApplyThemeSilently(themeFile, true, out detail);
                try
                {
                    File.AppendAllText(logPath, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] key={1} ok={2} {3}{4}",
                        DateTime.Now, themeKey, ok, detail, Environment.NewLine));
                }
                catch { }
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(logPath, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] ERROR: {1}{2}",
                        DateTime.Now, ex.Message, Environment.NewLine));
                }
                catch { }
            }
            finally
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = "/Delete /TN \"Rectify11Neo-ApplyTheme\" /F",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    var del = Process.Start(psi);
                    if (del != null) del.WaitForExit(3000);
                }
                catch { }
            }
        }

        private static string WriteCrashLog(Exception ex)
        {
            string path = Path.Combine(Path.GetTempPath(), "Rectify11Neo_Crash.log");
            try
            {
                File.AppendAllText(path, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}{2}",
                    DateTime.Now, ex != null ? ex.ToString() : "Unknown", Environment.NewLine));
            }
            catch { }
            return path;
        }
    }
}
