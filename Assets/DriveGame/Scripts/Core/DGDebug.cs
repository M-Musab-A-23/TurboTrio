using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>
    /// Hooks used for automated play-testing from the editor (called by name through the command bridge).
    /// None of these are reachable from the game's UI.
    /// </summary>
    public static class DGDebug
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Status()
        {
            var mode = GameMode.Current;
            string s = "scene=" + SceneManager.GetActiveScene().name + " fps=" + DGRuntime.Fps.ToString("F0", Inv) +
                       " timeScale=" + Time.timeScale.ToString("F2", Inv) + " coins=" + Save.D.coins + " screen=" + Screen.width + "x" + Screen.height;
            if (mode != null) s += " | " + mode.DebugStatus();
            return s;
        }

        /// <summary>"gas brake steer seconds [handbrake]"</summary>
        public static string Drive(string args)
        {
            var p = args.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float g = F(p, 0), b = F(p, 1), s = F(p, 2), sec = p.Length > 3 ? F(p, 3) : 1f;
            bool hb = p.Length > 4 && p[4] == "1";
            DGInput.Inject(g, b, s, sec, hb);
            return "injecting gas=" + g + " brake=" + b + " steer=" + s + " for " + sec + "s";
        }

        static float F(string[] p, int i) { return i < p.Length ? float.Parse(p[i], Inv) : 0f; }

        public static string Cmd(string args)
        {
            var mode = GameMode.Current;
            return mode == null ? "no game mode running" : mode.DebugCommand(args.Trim());
        }

        /// <summary>Clicks the active Button whose GameObject has this name.</summary>
        public static string Press(string name)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (b.name != name || !b.isActiveAndEnabled || !b.interactable) continue;
                b.onClick.Invoke();
                return "pressed " + name;
            }
            return "no active button named " + name;
        }

        public static string Buttons()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (b.isActiveAndEnabled) sb.Append(b.name).Append(b.interactable ? "" : "(off)").Append(' ');
            return sb.ToString();
        }

        /// <summary>Saves a screenshot of the game view (path relative to the project folder).</summary>
        public static string Capture(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(path);
            return "capturing " + path;
        }

        public static string Load(string scene) { GameFlow.Load(scene.Trim()); return "loading " + scene; }
        public static string City(string mission) { GameFlow.CityMission = int.Parse(mission, Inv); GameFlow.Load(GameFlow.CityScene); return "city mission " + mission; }
        public static string Parking(string level) { GameFlow.ParkingLevel = int.Parse(level, Inv) - 1; GameFlow.Load(GameFlow.ParkingScene); return "parking level " + level; }

        /// <summary>"stage vehicle" - unlocks and selects them, then loads Hill Climb.</summary>
        public static string Hill(string args)
        {
            var p = args.Split(' ');
            int s = int.Parse(p[0], Inv), v = p.Length > 1 ? int.Parse(p[1], Inv) : Save.D.hillCar;
            Save.D.hillStages[s] = true; Save.D.hillCars[v] = true;
            Save.D.hillStage = s; Save.D.hillCar = v;
            Save.Flush();
            GameFlow.Load(GameFlow.HillScene);
            return "hill stage " + s + " vehicle " + v;
        }
        public static string SetCoins(string n) { Save.D.coins = int.Parse(n, Inv); Save.Flush(); return "coins=" + Save.D.coins; }
        public static string ResetSave() { Save.ResetAll(); return "save reset"; }
        public static string TimeScale(string v) { Time.timeScale = float.Parse(v, Inv); return "timeScale=" + Time.timeScale; }
        public static string Fps() { return DGRuntime.Fps.ToString("F1", Inv); }
    }
}
