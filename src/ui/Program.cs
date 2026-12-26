using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;

[assembly: System.Reflection.AssemblyTitle("Rectify11 Neo")]
[assembly: System.Reflection.AssemblyDescription("Modular, Non-Destructive Windows 11 UI Refinement Suite (24H2 / 25H2 / 26300+ Safe)")]
[assembly: System.Reflection.AssemblyProduct("Rectify11 Neo")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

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
                string exeName = Path.GetFileName(PayloadExtractor.GetSelfExePath()) ?? "";
                if (exeName.IndexOf("-UI", StringComparison.OrdinalIgnoreCase) >= 0) previewOnly = true;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (a.Equals("--preview", StringComparison.OrdinalIgnoreCase)) previewOnly = true;
                    }
                }

                app.Run(new MainWindow(previewOnly));
            }
        }

        private static void ApplyPendingThemeSilently(string themeKey)
        {
            try
            {
                string themeFile = themeKey == "Rectify11NeoRedux"
                    ? @"C:\Windows\Resources\Themes\darkredux.theme"
                    : @"C:\Windows\Resources\Themes\darkrectified.theme";
                if (File.Exists(themeFile))
                {
                    Process.Start(new ProcessStartInfo { FileName = themeFile, UseShellExecute = true });
                    Thread.Sleep(3500);
                    foreach (var p in Process.GetProcessesByName("SystemSettings"))
                    {
                        try { p.Kill(); } catch { }
                    }
                }
            }
            catch { }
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
