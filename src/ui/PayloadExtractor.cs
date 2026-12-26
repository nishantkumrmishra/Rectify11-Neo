using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Rectify11Neo
{
    /// <summary>
    /// Handles single-file standalone EXE extraction (PE EOF overlay trailer "RECTIFY11_NEO_V1")
    /// as well as loose dev-folder fallback (when running next to src\ and payload\).
    /// </summary>
    public static class PayloadExtractor
    {
        public const string Magic = "RECTIFY11_NEO_V1"; // 16 ASCII bytes
        public const int TrailerSize = 64; // 16 magic + 6 * 8-byte int64 (off7z, len7z, offDll, lenDll, offArc, lenArc)

        public static string GetSelfExePath()
        {
            try { return Process.GetCurrentProcess().MainModule.FileName; }
            catch { return System.Reflection.Assembly.GetExecutingAssembly().Location; }
        }

        public static bool HasEmbeddedPayload()
        {
            long a, b, c, d, e, f;
            return TryReadTrailer(GetSelfExePath(), out a, out b, out c, out d, out e, out f);
        }

        private static bool TryReadTrailer(string exePath, out long off7z, out long len7z, out long offDll, out long lenDll, out long offArc, out long lenArc)
        {
            off7z = len7z = offDll = lenDll = offArc = lenArc = 0;
            try
            {
                using (var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length <= TrailerSize + 4096) return false;
                    fs.Seek(-TrailerSize, SeekOrigin.End);
                    byte[] tr = new byte[TrailerSize];
                    if (fs.Read(tr, 0, TrailerSize) != TrailerSize) return false;
                    if (Encoding.ASCII.GetString(tr, 0, 16) != Magic) return false;

                    off7z  = BitConverter.ToInt64(tr, 16);
                    len7z  = BitConverter.ToInt64(tr, 24);
                    offDll = BitConverter.ToInt64(tr, 32);
                    lenDll = BitConverter.ToInt64(tr, 40);
                    offArc = BitConverter.ToInt64(tr, 48);
                    lenArc = BitConverter.ToInt64(tr, 56);

                    return off7z > 0 && len7z > 0 && offDll > 0 && lenDll > 0 && offArc > 0 && lenArc > 0 &&
                           (offArc + lenArc) <= (fs.Length - TrailerSize);
                }
            }
            catch { return false; }
        }

        /// <summary>
        /// Ensures a usable workspace containing src\engine\ and payload\ is ready.
        /// In dev mode (loose files next to exe), returns the exe directory directly.
        /// In standalone single-file EXE mode, extracts the embedded Payload.7z to a temp workspace.
        /// </summary>
        public static string PrepareWorkspace(Action<string> statusCallback, out bool isTempWorkspace)
        {
            isTempWorkspace = false;
            string exePath = GetSelfExePath();
            string exeDir  = Path.GetDirectoryName(exePath) ?? "";

            // 1. Standalone single-file embedded payload takes priority
            long off7z, len7z, offDll, lenDll, offArc, lenArc;
            if (TryReadTrailer(exePath, out off7z, out len7z, out offDll, out lenDll, out offArc, out lenArc))
            {
                string workDir = Path.Combine(Path.GetTempPath(), "Rectify11Neo_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(workDir);
                isTempWorkspace = true;

                string z7Exe = Path.Combine(workDir, "7z.exe");
                string z7Dll = Path.Combine(workDir, "7z.dll");
                string arc7z = Path.Combine(workDir, "Payload.7z");

                if (statusCallback != null) statusCallback("Unpacking standalone package...");
                using (var src = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    CopyRange(src, off7z,  len7z,  z7Exe);
                    CopyRange(src, offDll, lenDll, z7Dll);
                    CopyRange(src, offArc, lenArc, arc7z);
                }

                if (statusCallback != null) statusCallback("Extracting themes, icons & portable tools...");
                var psi = new ProcessStartInfo
                {
                    FileName = z7Exe,
                    Arguments = "x \"" + arc7z + "\" \"-o" + workDir + "\" -y",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit();
                    if (p.ExitCode != 0) throw new Exception("7-Zip extraction failed (exit code " + p.ExitCode + ").");
                }
                try { File.Delete(arc7z); } catch { }
                return workDir;
            }

            // 2. External dev / folder mode fallback
            if (Directory.Exists(Path.Combine(exeDir, "src", "engine"))) return exeDir;
            var parent = Directory.GetParent(exeDir);
            if (parent != null && Directory.Exists(Path.Combine(parent.FullName, "src", "engine"))) return parent.FullName;
            return exeDir;
        }

        private static void CopyRange(FileStream src, long offset, long length, string dstPath)
        {
            src.Seek(offset, SeekOrigin.Begin);
            byte[] buf = new byte[1024 * 1024];
            long rem = length;
            using (var dst = new FileStream(dstPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                while (rem > 0)
                {
                    int n = src.Read(buf, 0, (int)Math.Min(buf.Length, rem));
                    if (n <= 0) throw new EndOfStreamException("Truncated embedded payload.");
                    dst.Write(buf, 0, n);
                    rem -= n;
                }
            }
        }
    }
}
