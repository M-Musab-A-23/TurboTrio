using System;
using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Simple, cheap traffic for the city road: cars keep their lane, follow the car ahead (and stop for the
    /// player), change lanes when stuck and are recycled from behind the player to far ahead.
    /// Also detects near misses (passing a car closely at speed).
    /// </summary>
    public sealed class TrafficSystem : MonoBehaviour
    {
        public CarController player;
        public TrafficCar[] pool;
        public float[] sameLanes = { 1.75f, 5.25f };
        public float[] oncomingLanes = { -1.75f, -5.25f };
        public float density = 1f;
        public float spawnMin = 120f, spawnMax = 330f, despawnBehind = 45f;

        public event Action<TrafficCar, bool> NearMiss;   // (car, oncoming)

        readonly List<TrafficCar> active = new List<TrafficCar>();
        System.Random rng = new System.Random(1);
        bool initialised;

        public int ActiveCount { get { return active.Count; } }
        public IList<TrafficCar> Active { get { return active; } }

        int Target { get { return Mathf.Clamp(Mathf.RoundToInt(15f * density), 0, pool.Length); } }

        public void Begin(float playerZ, float densityMul, int seed)
        {
            density = densityMul;
            rng = new System.Random(seed);
            foreach (var c in pool) c.Park();
            active.Clear();
            int n = Target;
            for (int i = 0; i < n; i++) Spawn(playerZ + 35f + (spawnMax - 35f) * (i + 0.5f) / n, playerZ);
            initialised = true;
        }

        TrafficCar Free()
        {
            int start = rng.Next(pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                var c = pool[(start + i) % pool.Length];
                if (!c.inUse) return c;
            }
            return null;
        }

        bool LaneFree(float x, float z, float ahead, float behindDist, TrafficCar except)
        {
            foreach (var o in active)
            {
                if (o == except) continue;
                if (Mathf.Abs(o.x - x) > 2.4f && Mathf.Abs(o.targetX - x) > 2.4f) continue;
                float dz = o.z - z;
                if (dz > -behindDist - o.length && dz < ahead + o.length) return false;
            }
            return true;
        }

        void Spawn(float z, float playerZ)
        {
            var c = Free();
            if (c == null) return;
            bool oncoming = rng.NextDouble() < 0.45;
            float[] lanes = oncoming ? oncomingLanes : sameLanes;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float x = lanes[rng.Next(lanes.Length)];
                float zz = z + attempt * 9f;
                if (Mathf.Abs(x - player.transform.position.x) < 2.5f && Mathf.Abs(zz - playerZ) < 25f) continue;
                if (!LaneFree(x, zz, 14f, 14f, null)) continue;
                float cruise = Mathf.Lerp(c.minSpeed, c.maxSpeed, (float)rng.NextDouble());
                if (Mathf.Abs(x) > 4f) cruise *= 0.88f;      // outer lanes are a bit slower
                c.Place(x, zz, oncoming ? -1 : 1, cruise);
                active.Add(c);
                return;
            }
        }

        void FixedUpdate()
        {
            if (!initialised || player == null) return;
            float dt = Time.fixedDeltaTime;
            Vector3 pp = player.transform.position;
            float pz = pp.z, px = pp.x;
            float pSpeed = player.ForwardSpeed;

            // recycle
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                if (c.z < pz - despawnBehind || c.z > pz + spawnMax + 80f) { c.Park(); active.RemoveAt(i); }
            }
            int guard = 0;
            while (active.Count < Target && guard++ < 3) Spawn(pz + spawnMin + (float)rng.NextDouble() * (spawnMax - spawnMin), pz);

            for (int i = 0; i < active.Count; i++)
            {
                var c = active[i];
                // leader in my lane
                float best = float.MaxValue, leaderSpeed = c.cruise;
                for (int k = 0; k < active.Count; k++)
                {
                    var o = active[k];
                    if (o == c) continue;
                    if (Mathf.Abs(o.x - c.x) > 2.2f && Mathf.Abs(o.x - c.targetX) > 2.2f) continue;
                    float gap = (o.z - c.z) * c.dir - (o.length + c.length) * 0.5f;
                    if (gap < -1f || gap >= best) continue;
                    best = gap;
                    leaderSpeed = o.speed * o.dir * c.dir;
                }
                // the player counts as a leader too
                if (Mathf.Abs(px - c.x) < 2.3f || Mathf.Abs(px - c.targetX) < 2.3f)
                {
                    float gap = (pz - c.z) * c.dir - (4.2f + c.length) * 0.5f;
                    if (gap > -1f && gap < best) { best = gap; leaderSpeed = pSpeed * c.dir; }
                }
                float safe = 5f + c.speed * 1.1f;
                float desired = c.cruise;
                if (best < safe) desired = Mathf.Clamp(leaderSpeed + (best - safe) * 0.9f, 0f, c.cruise);
                if (best < 2.5f) desired = 0f;
                if (c.stun > 0f) { c.stun -= dt; desired = Mathf.Min(desired, 1.5f); }
                float accel = desired < c.speed ? 9f : 2.6f;
                c.speed = Mathf.MoveTowards(c.speed, desired, accel * dt);
                c.SetBrake(desired < c.speed - 0.3f || (c.speed < 0.5f && best < safe));

                // lane changes (same-direction traffic only, when stuck behind something slow)
                c.laneChangeCooldown -= dt;
                bool blocked = best < safe * 1.4f && leaderSpeed < c.cruise * 0.75f;
                c.blockedTime = blocked ? c.blockedTime + dt : 0f;
                if (c.dir > 0 && c.blockedTime > 1.5f && c.laneChangeCooldown <= 0f && Mathf.Abs(c.x - c.targetX) < 0.05f)
                {
                    float other = Mathf.Abs(c.x - sameLanes[0]) < 0.5f ? sameLanes[1] : sameLanes[0];
                    bool playerThere = Mathf.Abs(px - other) < 2.4f && Mathf.Abs(pz - c.z) < 14f;
                    if (!playerThere && LaneFree(other, c.z, 16f, 12f, c))
                    {
                        c.targetX = other;
                        c.laneChangeCooldown = 6f;
                    }
                    else c.laneChangeCooldown = 1f;
                }
                c.x = Mathf.MoveTowards(c.x, c.targetX, 1.7f * dt);
                c.z += c.speed * c.dir * dt;
                c.Move(dt);

                // near miss: the player passed this car closely while going fast
                float rel = c.z - pz;
                if (!c.nearMissDone && !c.wasHit && c.lastRelZ > 0f && rel <= 0f)
                {
                    float lateral = Mathf.Abs(c.x - px) - (c.width + 1.82f) * 0.5f;
                    if (lateral < 1.1f && lateral > -0.3f && Mathf.Abs(pSpeed) > 13f)
                    {
                        c.nearMissDone = true;
                        if (NearMiss != null) NearMiss(c, c.dir < 0);
                    }
                }
                c.lastRelZ = rel;
            }
        }

        public void SetHeadlights(bool on)
        {
            foreach (var c in pool) if (c.headlightBeams != null) c.headlightBeams.SetActive(on);
        }
    }
}
