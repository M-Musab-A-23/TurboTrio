using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Gear numbers: -1 reverse, 0 neutral, 1..5 forward. In automatic mode the driver picks R / N / D and the box
    /// shifts 1-5 by itself; in manual mode every gear is selected by hand.
    /// </summary>
    public static class Gearbox
    {
        public const int Count = 5;
        /// <summary>Top speed of each forward gear as a fraction of the car's top speed.</summary>
        public static readonly float[] Speed = { 0.26f, 0.46f, 0.64f, 0.82f, 1f };
        /// <summary>Pull of each forward gear relative to the car's base acceleration (manual).</summary>
        public static readonly float[] Pull = { 1.35f, 1.15f, 1f, 0.86f, 0.74f };

        public static bool Manual { get { return Save.D.manualGears; } }

        /// <summary>Automatic gear for a speed fraction, with hysteresis so it does not hunt.</summary>
        public static int Auto(int current, float speed01)
        {
            int g = Mathf.Clamp(current, 1, Count);
            while (g < Count && speed01 > Speed[g - 1] * 0.92f) g++;
            while (g > 1 && speed01 < Speed[g - 2] * 0.72f) g--;
            return g;
        }

        /// <summary>The gear one step up or down from the current one in the selector order.</summary>
        public static int Step(int gear, int dir)
        {
            if (Manual) return Mathf.Clamp(gear + dir, -1, Count);
            int pos = gear > 0 ? 1 : gear;                     // R, N, D
            return Mathf.Clamp(pos + dir, -1, 1);
        }

        public static string Name(int gear)
        {
            return gear < 0 ? "R" : gear == 0 ? "N" : Manual ? gear.ToString() : "D";
        }
    }
}
