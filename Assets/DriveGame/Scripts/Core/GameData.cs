using UnityEngine;

namespace DriveGame
{
    public sealed class CityMission
    {
        public string title, goal;
        public float distance;          // metres to finish (0 = no distance goal)
        public float startTime;         // seconds on the clock at the start
        public float checkpointEvery;   // metres between checkpoints (0 = none)
        public float checkpointBonus;   // seconds added per checkpoint
        public int nearMisses;          // near misses needed (0 = none)
        public int coins;               // coins needed (0 = none)
        public int maxHits = -1;        // allowed collisions with traffic (-1 = only damage counts)
        public bool night;
        public float traffic = 1f;      // traffic density multiplier
        public float coinRate = 1f;     // coin spawn multiplier
        public int reward;
        public bool endless;
    }

    public sealed class HillStage
    {
        public string name, blurb;
        public int price;
        public float gravityScale = 1f, friction = 1f;
        public int top, side, deep, far1, far2, decor;
        public Color sky, fog;
        public float hill = 1f, bumps = 1f, trend = 0.02f, seed;
        public bool craters, stars;
    }

    public sealed class HillVehicleDef
    {
        public string name, blurb;
        public int price, paint;
        public float wheelRadius, wheelBase, chassisMass, wheelMass, torque, maxWheelSpeed, suspFreq, suspDamping, airTorque, fuelUse;
        public bool awd;
    }

    /// <summary>All static game content: levels, missions, stages, vehicles and prices.</summary>
    public static class GameData
    {
        public const string Title = "Turbo Trio";
        public const string Subtitle = "Parking  •  City Traffic  •  Hill Climb";

        // ------------------------------------------------------------------ parking
        public const int ParkingLevels = 12;
        public static readonly string[] ParkingTitles =
        {
            "First Steps", "Turn In", "Reverse In", "Parallel", "Cone Alley", "Garage",
            "Angled Row", "Tight Parallel", "Dead End", "Maze", "Rush Hour Lot", "Master Class"
        };

        // ------------------------------------------------------------------ city
        public static readonly CityMission[] Missions =
        {
            new CityMission { title = "Morning Commute", goal = "Drive 1.2 km before the clock runs out", distance = 1200, startTime = 75, traffic = 0.8f, reward = 200 },
            new CityMission { title = "Overtake Master", goal = "Get 8 near misses (pass cars closely at speed)", nearMisses = 8, startTime = 110, traffic = 1.25f, reward = 300 },
            new CityMission { title = "Careful Driver", goal = "Drive 1.5 km - only 1 collision allowed", distance = 1500, startTime = 105, maxHits = 1, traffic = 1.0f, reward = 300 },
            new CityMission { title = "Speed Run", goal = "Drive 2.5 km in under 2 minutes", distance = 2500, startTime = 120, traffic = 1.0f, reward = 400 },
            new CityMission { title = "Coin Rush", goal = "Collect 40 coins", coins = 40, startTime = 95, traffic = 0.9f, coinRate = 2.2f, reward = 350 },
            new CityMission { title = "Night Shift", goal = "Drive 2 km through the city at night", distance = 2000, startTime = 110, night = true, traffic = 1.0f, reward = 450 },
            new CityMission { title = "Endless Cruise", goal = "Go as far as you can. Checkpoints add time", endless = true, startTime = 60, checkpointEvery = 700, checkpointBonus = 35, traffic = 1.0f, reward = 0 },
        };

        // ------------------------------------------------------------------ hill climb
        public static readonly HillStage[] Stages =
        {
            new HillStage { name = "Countryside", blurb = "Rolling green hills", price = 0, top = Pal.Grass, side = Pal.Dirt, deep = Pal.DirtDark, far1 = Pal.GrassDark, far2 = Pal.Mountain, decor = Pal.Leaf,
                sky = new Color(0.56f, 0.78f, 0.93f), fog = new Color(0.70f, 0.85f, 0.95f), hill = 1f, bumps = 1f, trend = 0.015f, seed = 11.3f },
            new HillStage { name = "Desert", blurb = "Long dunes, loose sand", price = 1500, friction = 0.85f, top = Pal.DuneLight, side = Pal.Sand, deep = Pal.SandDark, far1 = Pal.SandDark, far2 = Pal.Rock, decor = Pal.Cactus,
                sky = new Color(0.98f, 0.82f, 0.58f), fog = new Color(0.99f, 0.88f, 0.70f), hill = 1.25f, bumps = 0.6f, trend = 0.01f, seed = 47.1f },
            new HillStage { name = "Arctic", blurb = "Icy slopes - very slippery", price = 3000, friction = 0.42f, top = Pal.Snow, side = Pal.Ice, deep = Pal.IceDark, far1 = Pal.Ice, far2 = Pal.MountainFar, decor = Pal.Pine,
                sky = new Color(0.78f, 0.88f, 0.96f), fog = new Color(0.86f, 0.92f, 0.98f), hill = 1.1f, bumps = 0.9f, trend = 0.02f, seed = 93.7f },
            new HillStage { name = "Moon", blurb = "Low gravity, big jumps", price = 6000, gravityScale = 0.36f, friction = 0.9f, top = Pal.MoonRock, side = Pal.MoonDark, deep = Pal.Crater, far1 = Pal.MoonDark, far2 = Pal.Crater, decor = Pal.Rock,
                sky = new Color(0.04f, 0.05f, 0.12f), fog = new Color(0.06f, 0.07f, 0.15f), hill = 1.5f, bumps = 1.2f, trend = 0.01f, seed = 5.9f, craters = true, stars = true },
        };

        public static readonly HillVehicleDef[] Vehicles =
        {
            new HillVehicleDef { name = "Jeep", blurb = "Balanced all-rounder", price = 0, paint = Pal.CarRed, wheelRadius = 0.42f, wheelBase = 2.3f, chassisMass = 6f, wheelMass = 1f,
                torque = 48f, maxWheelSpeed = 2300f, suspFreq = 4.6f, suspDamping = 0.62f, airTorque = 18f, fuelUse = 1.55f, awd = false },
            new HillVehicleDef { name = "Monster Truck", blurb = "Huge wheels, climbs anything", price = 2500, paint = Pal.CarGreen, wheelRadius = 0.72f, wheelBase = 2.7f, chassisMass = 8f, wheelMass = 1.4f,
                torque = 95f, maxWheelSpeed = 1500f, suspFreq = 3.3f, suspDamping = 0.55f, airTorque = 26f, fuelUse = 1.9f, awd = true },
            new HillVehicleDef { name = "Rally Buggy", blurb = "Light and very fast", price = 4500, paint = Pal.CarBlue, wheelRadius = 0.38f, wheelBase = 2.2f, chassisMass = 4.4f, wheelMass = 0.8f,
                torque = 42f, maxWheelSpeed = 3300f, suspFreq = 5.4f, suspDamping = 0.68f, airTorque = 14f, fuelUse = 1.4f, awd = true },
        };

        public static readonly string[] UpgradeNames = { "Engine", "Suspension", "Tires", "Fuel Tank" };
        public const int MaxUpgrade = 5;
        static readonly int[] UpgradeCosts = { 200, 450, 900, 1600, 2800 };
        public static int UpgradeCost(int currentLevel) { return currentLevel >= 0 && currentLevel < UpgradeCosts.Length ? UpgradeCosts[currentLevel] : -1; }

        // ------------------------------------------------------------------ paint for the 3D car
        public static readonly int[] Paints = { Pal.CarRed, Pal.CarBlue, Pal.CarYellow, Pal.CarGreen, Pal.CarOrange, Pal.CarPurple, Pal.CarBlack, Pal.CarWhite };
        public static readonly string[] PaintNames = { "Red", "Blue", "Yellow", "Green", "Orange", "Purple", "Black", "White" };
        public static readonly int[] PaintPrices = { 0, 150, 150, 200, 200, 300, 300, 300 };
    }
}
