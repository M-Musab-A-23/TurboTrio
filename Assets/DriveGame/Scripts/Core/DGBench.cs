using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DriveGame
{
    /// <summary>
    /// Built-in performance check for the stand-alone game: start TurboTrio.exe with "-tt-bench" and it plays each
    /// mode by itself for a few seconds (using its own save slot), writes tt_bench.txt next to the .exe and quits.
    /// Normal players never see this.
    /// </summary>
    public sealed class DGBench : MonoBehaviour
    {
        public static bool Requested
        {
            get
            {
                foreach (var a in Environment.GetCommandLineArgs()) if (a == "-tt-bench") return true;
                return false;
            }
        }

        static int errorCount;
        static readonly StringBuilder errors = new StringBuilder();

        public static void Begin()
        {
            Application.runInBackground = true;   // keep measuring even if the window isn't focused
            Application.logMessageReceived += OnLog;
            var go = new GameObject("Bench");
            DontDestroyOnLoad(go);
            go.AddComponent<DGBench>();
        }

        readonly StringBuilder report = new StringBuilder();
        Process proc;
        string dir;

        IEnumerator Start()
        {
            proc = Process.GetCurrentProcess();
            dir = Path.GetDirectoryName(Application.dataPath) ?? ".";
            report.AppendLine("Turbo Trio benchmark  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            report.AppendLine("GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ", " + SystemInfo.graphicsMemorySize + " MB)");
            report.AppendLine("CPU: " + SystemInfo.processorType + " x" + SystemInfo.processorCount + "   RAM: " + SystemInfo.systemMemorySize + " MB");
            report.AppendLine("Screen: " + Screen.width + "x" + Screen.height + "   quality: " + Save.D.quality + "   pipeline: " + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "default"));
            report.AppendLine();

            yield return Wait(3f);
            yield return Measure("Menu", 4f);
            yield return Shot("menu");

            GameFlow.CityMission = 6;
            yield return LoadAndWait(GameFlow.CityScene, 4.5f);
            DGDebug.Cmd("autopilot 1");
            yield return Measure("City (endless, traffic)", 12f);
            yield return Shot("city");

            yield return Hill(0, 0, 2f);
            DGInput.Inject(1f, 0f, 0f, 30f);
            yield return Measure("Hill Climb (Countryside)", 10f);
            yield return Shot("hill");

            // gas held down the whole time: traction + wheelie control should keep every car on its wheels
            yield return HillRun("moon", 3, 1, 8);
            yield return HillRun("arctic", 2, 2, 6);
            yield return HillRun("desert", 1, 0, 4);

            GameFlow.ParkingLevel = 10;
            yield return LoadAndWait(GameFlow.ParkingScene, 2.5f);
            DGInput.Inject(0.6f, 0f, 0.3f, 30f);
            yield return Measure("Parking (level 11)", 6f);
            yield return Shot("parking");

            // head-room: the same scene with the frame cap removed
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            yield return Wait(1f);
            yield return Measure("Parking, uncapped FPS", 4f);
            GameFlow.CityMission = 6;
            yield return LoadAndWait(GameFlow.CityScene, 4.5f);
            DGDebug.Cmd("autopilot 1");
            yield return Measure("City, uncapped FPS", 8f);

            // the "Low" preset from Settings (30 FPS cap, 70% render scale) for weak machines
            Save.D.quality = 0;
            DGRuntime.I.ApplyQuality();
            yield return Wait(1f);
            yield return Measure("City, Low preset", 8f);

            report.AppendLine();
            report.AppendLine("Errors / exceptions logged during the run: " + errorCount);
            report.Append(errors);
            try { File.WriteAllText(Path.Combine(dir, "tt_bench.txt"), report.ToString()); } catch (Exception e) { UnityEngine.Debug.LogWarning(e.Message); }
            Save.Locked = true;   // scenes flush the save when they unload; keep the bench slot deleted
            PlayerPrefs.DeleteKey(Save.Key);
            PlayerPrefs.Save();
            yield return Wait(0.5f);
            Application.Quit();
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errorCount++;
            if (errorCount <= 5) errors.AppendLine("    " + type + ": " + message + (string.IsNullOrEmpty(stack) ? "" : "\n      " + stack.Replace("\n", "\n      ").TrimEnd()));
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        struct MemCounters
        {
            public uint cb, pageFaults;
            public UIntPtr peakWorkingSet, workingSet, quotaPeakPaged, quotaPaged, quotaPeakNonPaged, quotaNonPaged, pagefile, peakPagefile;
        }
        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr process, out MemCounters counters, uint size);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
#endif

        /// <summary>Memory the game is actually using (Windows working set), in MB.</summary>
        static double RamMB()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                MemCounters c;
                if (GetProcessMemoryInfo(GetCurrentProcess(), out c, (uint)Marshal.SizeOf(typeof(MemCounters))))
                    return c.workingSet.ToUInt64() / 1048576.0;
            }
            catch (Exception) { }
#endif
            return UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576.0;
        }

        IEnumerator HillRun(string name, int stage, int vehicle, int seconds)
        {
            yield return Hill(stage, vehicle, 2f);
            DGInput.Inject(1f, 0f, 0f, 30f);
            for (int i = 1; i <= seconds; i++)
            {
                yield return Wait(1f);
                if (i % 2 == 0 || name == "moon") report.AppendLine("    " + name + " t=" + i + "s  " + DGDebug.Status());
            }
            yield return Shot(name);
        }

        IEnumerator Hill(int stage, int vehicle, float settle)
        {
            Save.D.hillStages[stage] = true; Save.D.hillCars[vehicle] = true;
            Save.D.hillStage = stage; Save.D.hillCar = vehicle;
            yield return LoadAndWait(GameFlow.HillScene, settle);
        }

        IEnumerator Shot(string name)
        {
            try { ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tt_bench_" + name + ".png")); } catch (Exception e) { UnityEngine.Debug.LogWarning(e.Message); }
            yield return Wait(0.4f);
        }

        static IEnumerator Wait(float s)
        {
            float t = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < t) yield return null;
        }

        IEnumerator LoadAndWait(string scene, float settle)
        {
            GameFlow.Load(scene);
            yield return Wait(0.5f);
            while (DGRuntime.Loading || SceneManager.GetActiveScene().name != scene) yield return null;
            yield return Wait(settle);
        }

        IEnumerator Measure(string label, float seconds)
        {
            proc.Refresh();
            TimeSpan cpu0 = proc.TotalProcessorTime;
            float t0 = Time.realtimeSinceStartup, worst = 0f;
            int frames = 0;
            while (Time.realtimeSinceStartup - t0 < seconds)
            {
                yield return null;
                frames++;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            float wall = Time.realtimeSinceStartup - t0;
            proc.Refresh();
            double cpuSec = (proc.TotalProcessorTime - cpu0).TotalSeconds;
            double cpuPct = cpuSec / wall * 100.0 / Math.Max(1, SystemInfo.processorCount);
            report.AppendFormat("{0,-26} avg {1,5:F1} FPS   worst frame {2,5:F1} ms   CPU {3,4:F1}% of machine ({4:F0}% of one core)   RAM {5:F0} MB\n",
                label, frames / wall, worst * 1000f, cpuPct, cpuSec / wall * 100.0, RamMB());
            report.AppendLine("    " + DGDebug.Status());
        }
    }
}
