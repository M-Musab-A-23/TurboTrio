using System;
using UnityEngine;

namespace DriveGame
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins = 300;
        public int[] parkStars = new int[GameData.ParkingLevels];
        public float[] parkBest = new float[GameData.ParkingLevels];
        public int[] cityStars = new int[GameData.Missions.Length];
        public float cityBestDistance;
        public float[] hillBest = new float[GameData.Stages.Length];
        public bool[] hillStages = new bool[GameData.Stages.Length];
        public bool[] hillCars = new bool[GameData.Vehicles.Length];
        public int hillCar;
        public int hillStage;
        public int[] hillUpgrades = new int[GameData.Vehicles.Length * 4];
        public int paint;
        public bool[] paints = new bool[GameData.Paints.Length];
        public bool sound = true;
        public bool touch = true;
        public int quality = 1;          // 0 low (30 fps, lower resolution), 1 balanced, 2 high
        public bool mph;
        public int cam3D;
        public bool showFps;
        public float volume = 1f;
        public bool noShake;
        public bool largeUI;
        public bool manualGears;
        public bool noMusic;
        public int[] keys = new int[0];  // custom keyboard bindings (empty = defaults)
    }

    /// <summary>Progress, coins and settings, stored as JSON in PlayerPrefs.</summary>
    public static class Save
    {
        public static string Key = "TurboTrio.Save.v1";
        /// <summary>When true nothing is written any more (the benchmark sets it before deleting its own save slot).</summary>
        public static bool Locked;
        static SaveData data;

        public static SaveData D { get { if (data == null) Load(); return data; } }

        public static event Action Changed;

        public static void Load()
        {
            data = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("[TurboTrio] save data unreadable, starting fresh: " + e.Message); }
            }
            if (data == null) data = new SaveData();
            Fix(data);
        }

        static void Fix(SaveData d)
        {
            d.parkStars = Fit(d.parkStars, GameData.ParkingLevels);
            d.parkBest = Fit(d.parkBest, GameData.ParkingLevels);
            d.cityStars = Fit(d.cityStars, GameData.Missions.Length);
            d.hillBest = Fit(d.hillBest, GameData.Stages.Length);
            d.hillStages = Fit(d.hillStages, GameData.Stages.Length);
            d.hillCars = Fit(d.hillCars, GameData.Vehicles.Length);
            d.hillUpgrades = Fit(d.hillUpgrades, GameData.Vehicles.Length * 4);
            d.paints = Fit(d.paints, GameData.Paints.Length);
            d.hillStages[0] = true;
            d.hillCars[0] = true;
            d.paints[0] = true;
            d.hillCar = Mathf.Clamp(d.hillCar, 0, GameData.Vehicles.Length - 1);
            if (!d.hillCars[d.hillCar]) d.hillCar = 0;
            d.hillStage = Mathf.Clamp(d.hillStage, 0, GameData.Stages.Length - 1);
            if (!d.hillStages[d.hillStage]) d.hillStage = 0;
            d.paint = Mathf.Clamp(d.paint, 0, GameData.Paints.Length - 1);
            if (!d.paints[d.paint]) d.paint = 0;
            d.quality = Mathf.Clamp(d.quality, 0, 2);
            d.coins = Mathf.Max(0, d.coins);
            d.volume = d.volume <= 0f ? 1f : Mathf.Clamp(d.volume, 0.25f, 1f);
            if (d.keys == null) d.keys = new int[0];
        }

        static T[] Fit<T>(T[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var r = new T[n];
            if (a != null) Array.Copy(a, r, Mathf.Min(a.Length, n));
            return r;
        }

        public static void Flush()
        {
            if (data == null) return;
            if (!Locked)
            {
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
            }
            if (Changed != null) Changed();
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            D.coins += amount;
            Flush();
        }

        public static bool Spend(int amount)
        {
            if (amount < 0 || D.coins < amount) return false;
            D.coins -= amount;
            Flush();
            return true;
        }

        public static int Upgrade(int vehicle, int type) { return D.hillUpgrades[vehicle * 4 + type]; }

        public static bool ParkingUnlocked(int level)
        {
            if (level <= 0) return true;
            return D.parkStars[level - 1] > 0;
        }

        public static bool MissionUnlocked(int mission)
        {
            if (mission <= 0) return true;
            if (GameData.Missions[mission].endless) return true;
            return D.cityStars[mission - 1] > 0;
        }

        public static int TotalParkingStars()
        {
            int s = 0;
            foreach (var x in D.parkStars) s += x;
            return s;
        }

        public static void ResetAll()
        {
            var o = D;   // settings survive a progress reset
            data = new SaveData { sound = o.sound, touch = o.touch, quality = o.quality, mph = o.mph, volume = o.volume,
                                  noShake = o.noShake, largeUI = o.largeUI, manualGears = o.manualGears, noMusic = o.noMusic, showFps = o.showFps, keys = o.keys };
            Fix(data);
            Flush();
        }
    }
}
