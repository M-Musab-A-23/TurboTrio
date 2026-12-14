using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DriveGame.EditorTools
{
    /// <summary>
    /// Builds a stand-alone Windows game (Builds/TurboTrio-Windows/TurboTrio.exe) plus a ready-to-share zip.
    /// Only the four Turbo Trio scenes are included; your Build Settings scene list is not changed, and the game's
    /// player settings (name, window, icon) are applied only during the build and restored afterwards.
    /// </summary>
    public static class DGBuild
    {
        static string BuildsDir { get { return Path.Combine(DGSetup.ProjectDir, "Build"); } }
        public static string WindowsDir { get { return Path.Combine(BuildsDir, "Windows"); } }
        public static string WindowsExe { get { return Path.Combine(WindowsDir, "TurboTrio.exe"); } }
        public static string WindowsZip { get { return Path.Combine(BuildsDir, "TurboTrio-Windows.zip"); } }

        /// <summary>Command-line entry (Build-Windows.cmd): regenerate everything, then build the game.</summary>
        public static void Batch()
        {
            string setup = DGSetup.SetupAll();
            Debug.Log("[TurboTrio] setup: " + setup);
            string result = setup.StartsWith("OK") ? BuildWindows() : "FAILED: setup";
            Debug.Log("[TurboTrio] build: " + result);
            EditorApplication.Exit(result.StartsWith("OK") ? 0 : 1);
        }
        const string IconPath = ArtGen.TexDir + "/AppIcon.png";

        static string[] Scenes()
        {
            var list = new List<string>();
            foreach (var s in GameFlow.AllScenes) list.Add(SceneKit.ScenePath(s));
            return list.ToArray();
        }

        [MenuItem("Drive Game/Build Windows Game (.exe + .zip)", false, 40)]
        static void MenuBuildWindows()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string result = BuildWindows();
            bool ok = result.StartsWith("OK");
            if (EditorUtility.DisplayDialog("Turbo Trio", result, ok ? "Show in Explorer" : "Close", ok ? "Close" : "") && ok)
                EditorUtility.RevealInFinder(WindowsExe);
        }

        [MenuItem("Drive Game/Show Builds Folder", false, 41)]
        static void MenuShowBuilds()
        {
            Directory.CreateDirectory(BuildsDir);
            EditorUtility.RevealInFinder(BuildsDir);
        }

        sealed class PlayerSettingsScope : IDisposable
        {
            readonly string productName;
            readonly FullScreenMode fullScreenMode;
            readonly int width, height;
            readonly bool resizable, nativeResolution, runInBackground, splash, autoApis;
            readonly Texture2D[] icons;
            readonly GraphicsDeviceType[] apis;

            public PlayerSettingsScope()
            {
                productName = PlayerSettings.productName;
                fullScreenMode = PlayerSettings.fullScreenMode;
                width = PlayerSettings.defaultScreenWidth;
                height = PlayerSettings.defaultScreenHeight;
                resizable = PlayerSettings.resizableWindow;
                nativeResolution = PlayerSettings.defaultIsNativeResolution;
                runInBackground = PlayerSettings.runInBackground;
                splash = PlayerSettings.SplashScreen.show;
                icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
                autoApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64);
                apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);

                PlayerSettings.productName = GameData.Title;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultIsNativeResolution = false;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = false;
                PlayerSettings.SplashScreen.show = false;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                // DirectX 11 runs on every Windows PC and uses less memory than DX12 for a small game
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            }

            public void Dispose()
            {
                PlayerSettings.productName = productName;
                PlayerSettings.fullScreenMode = fullScreenMode;
                PlayerSettings.defaultIsNativeResolution = nativeResolution;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.runInBackground = runInBackground;
                PlayerSettings.SplashScreen.show = splash;
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, icons, IconKind.Any);
                if (apis != null && apis.Length > 0) PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, autoApis);
                AssetDatabase.SaveAssets();
            }
        }

        public static string BuildWindows()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                return "FAILED: Windows Build Support is not installed for this Unity version.";
            foreach (var s in Scenes())
                if (!File.Exists(Path.Combine(DGSetup.ProjectDir, s))) return "FAILED: missing " + s + " - run Drive Game > Rebuild Everything first.";
            CloseRunningGame();
            try
            {
                if (Directory.Exists(WindowsDir)) Directory.Delete(WindowsDir, true);
                Directory.CreateDirectory(WindowsDir);
            }
            catch (Exception e) { return "FAILED: couldn't clear " + WindowsDir + " - " + e.Message; }

            var options = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = WindowsExe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report;
            using (new PlayerSettingsScope()) report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                return "FAILED: " + summary.result + " (" + summary.totalErrors + " errors) - see the Console for details.";
            long folderBytes = FolderSize(WindowsDir);
            long zipBytes = ZipFolder(WindowsDir, WindowsZip, "TurboTrio");
            return string.Format("OK: built in {0:F0} s.\n{1}  ({2:F1} MB)\n{3}  ({4:F1} MB zip, ready to share)",
                summary.totalTime.TotalSeconds, WindowsExe, folderBytes / 1048576.0, WindowsZip, zipBytes / 1048576.0);
        }

        public static string LaunchWindowsBuild()
        {
            if (!File.Exists(WindowsExe)) return "no build at " + WindowsExe;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(WindowsExe) { WorkingDirectory = WindowsDir, UseShellExecute = true });
            return "launched " + WindowsExe;
        }

        /// <summary>Runs the built game's self-benchmark (-tt-bench); results land in tt_bench.txt next to the exe.</summary>
        public static string LaunchBench()
        {
            if (!File.Exists(WindowsExe)) return "no build at " + WindowsExe;
            string report = Path.Combine(WindowsDir, "tt_bench.txt");
            if (File.Exists(report)) File.Delete(report);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(WindowsExe, "-tt-bench") { WorkingDirectory = WindowsDir, UseShellExecute = true });
            return "benchmark started";
        }

        /// <summary>Returns the benchmark report and moves its files out of the game folder (to Builds/Benchmark).</summary>
        public static string BenchReport()
        {
            string report = Path.Combine(WindowsDir, "tt_bench.txt");
            if (!File.Exists(report)) return "no report yet";
            string text = File.ReadAllText(report);
            string outDir = Path.Combine(BuildsDir, "Benchmark");
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(WindowsDir, "tt_bench*"))
            {
                string dst = Path.Combine(outDir, Path.GetFileName(f));
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(f, dst);
            }
            return text;
        }

        /// <summary>Copies the built game's Player.log (from AppData\LocalLow) to Builds/Benchmark and returns its last lines.</summary>
        public static string PlayerLog(string lines)
        {
            int n = 40;
            int.TryParse(lines, out n);
            string profile = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
            string dir = Path.Combine(profile, "AppData", "LocalLow", PlayerSettings.companyName, GameData.Title);
            string log = Path.Combine(dir, "Player.log");
            if (!File.Exists(log)) return "no log at " + log;
            string outDir = Path.Combine(BuildsDir, "Benchmark");
            Directory.CreateDirectory(outDir);
            string text;
            using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sr = new StreamReader(fs)) text = sr.ReadToEnd();
            File.WriteAllText(Path.Combine(outDir, "Player.log"), text);
            string prev = Path.Combine(dir, "Player-prev.log");
            if (File.Exists(prev)) File.Copy(prev, Path.Combine(outDir, "Player-prev.log"), true);
            var all = text.Split('\n');
            int start = Math.Max(0, all.Length - Math.Max(1, n));
            return log + " (" + all.Length + " lines):\n" + string.Join("\n", all, start, all.Length - start);
        }

        public static string CloseRunningGame()
        {
            int n = 0;
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("TurboTrio"))
            {
                try { p.Kill(); p.WaitForExit(5000); n++; } catch (Exception e) { return "couldn't close pid " + p.Id + ": " + e.Message; }
            }
            return "closed " + n;
        }

        public static string RunningGameInfo()
        {
            var sb = new StringBuilder();
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("TurboTrio"))
            {
                try
                {
                    p.Refresh();
                    sb.AppendFormat("pid {0}: working set {1:F0} MB, private {2:F0} MB, cpu {3:F1} s, title '{4}'; ", p.Id,
                        p.WorkingSet64 / 1048576.0, p.PrivateMemorySize64 / 1048576.0, p.TotalProcessorTime.TotalSeconds, p.MainWindowTitle);
                }
                catch (Exception e) { sb.Append("pid " + p.Id + ": " + e.Message + "; "); }
            }
            return sb.Length > 0 ? sb.ToString() : "TurboTrio is not running";
        }

        static long FolderSize(string dir)
        {
            long total = 0;
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) total += new FileInfo(f).Length;
            return total;
        }

        // ------------------------------------------------------------------ zip (small self-contained writer, deflate compressed)
        static readonly uint[] CrcTable = BuildCrcTable();

        static uint[] BuildCrcTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[n] = c;
            }
            return t;
        }

        static uint Crc32(byte[] data)
        {
            uint c = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++) c = CrcTable[(c ^ data[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFFu;
        }

        /// <summary>Zips a folder (skipping Unity's "DoNotShip" debug folders). Returns the zip size in bytes.</summary>
        public static long ZipFolder(string dir, string zipPath, string rootInZip)
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            var central = new MemoryStream();
            var cw = new BinaryWriter(central);
            int count = 0;
            DateTime now = DateTime.Now;
            ushort dosTime = (ushort)((now.Hour << 11) | (now.Minute << 5) | (now.Second / 2));
            ushort dosDate = (ushort)(((now.Year - 1980) << 9) | (now.Month << 5) | now.Day);
            using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                var files = new List<string>(Directory.GetFiles(dir, "*", SearchOption.AllDirectories));
                files.Sort(StringComparer.Ordinal);
                foreach (var file in files)
                {
                    string rel = file.Substring(dir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    if (rel.Contains("DoNotShip")) continue;
                    if (!string.IsNullOrEmpty(rootInZip)) rel = rootInZip + "/" + rel;
                    byte[] name = Encoding.UTF8.GetBytes(rel);
                    byte[] raw = File.ReadAllBytes(file);
                    uint crc = Crc32(raw);
                    byte[] packed;
                    using (var ms = new MemoryStream())
                    {
                        using (var ds = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) ds.Write(raw, 0, raw.Length);
                        packed = ms.ToArray();
                    }
                    bool store = packed.Length >= raw.Length;
                    byte[] data = store ? raw : packed;
                    ushort method = (ushort)(store ? 0 : 8);
                    uint offset = (uint)fs.Position;
                    w.Write(0x04034b50u); w.Write((ushort)20); w.Write((ushort)0x0800); w.Write(method);
                    w.Write(dosTime); w.Write(dosDate); w.Write(crc); w.Write((uint)data.Length); w.Write((uint)raw.Length);
                    w.Write((ushort)name.Length); w.Write((ushort)0); w.Write(name); w.Write(data);
                    cw.Write(0x02014b50u); cw.Write((ushort)20); cw.Write((ushort)20); cw.Write((ushort)0x0800); cw.Write(method);
                    cw.Write(dosTime); cw.Write(dosDate); cw.Write(crc); cw.Write((uint)data.Length); cw.Write((uint)raw.Length);
                    cw.Write((ushort)name.Length); cw.Write((ushort)0); cw.Write((ushort)0); cw.Write((ushort)0); cw.Write((ushort)0);
                    cw.Write(0u); cw.Write(offset); cw.Write(name);
                    count++;
                }
                cw.Flush();
                uint cdOffset = (uint)fs.Position;
                byte[] cd = central.ToArray();
                w.Write(cd);
                w.Write(0x06054b50u); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)count); w.Write((ushort)count);
                w.Write((uint)cd.Length); w.Write(cdOffset); w.Write((ushort)0);
            }
            return new FileInfo(zipPath).Length;
        }
    }
}
