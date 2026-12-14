using System;
using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// Endless procedural hills. A small pool of chunks (mesh + EdgeCollider2D) is rebuilt in front of the car,
    /// so memory stays flat however far you drive. Each chunk also carries far hills and mountains for depth.
    /// </summary>
    public sealed class HillTerrain : MonoBehaviour
    {
        public Transform target;
        public float chunkWidth = 40f, step = 0.5f, bottom = -70f;
        public float frontZ = -1.8f, backZ = 8f;
        public float startFlat = 28f;
        public MeshFilter[] chunks;

        public event Action<int, float, float> ChunkBuilt;   // (chunk index, x0, x1) the first time a chunk is generated

        HillStage stage;
        float seed;
        int[] slotIndex;
        Mesh[] meshes;
        EdgeCollider2D[] colliders;
        PhysicsMaterial2D groundMaterial;
        readonly MeshBuilder mb = new MeshBuilder();
        readonly List<Vector2> pts = new List<Vector2>(128);
        int highestBuilt = -1;

        public HillStage Stage { get { return stage; } }

        void Setup()
        {
            if (slotIndex != null) return;
            slotIndex = new int[chunks.Length];
            meshes = new Mesh[chunks.Length];
            colliders = new EdgeCollider2D[chunks.Length];
            for (int i = 0; i < chunks.Length; i++)
            {
                slotIndex[i] = int.MinValue;
                meshes[i] = new Mesh { name = "HillChunk" + i };
                meshes[i].MarkDynamic();
                chunks[i].sharedMesh = meshes[i];
                colliders[i] = chunks[i].GetComponent<EdgeCollider2D>();
            }
        }

        public void Begin(HillStage s, float seedValue)
        {
            Setup();
            stage = s;
            seed = seedValue;
            highestBuilt = -1;
            if (groundMaterial == null) groundMaterial = new PhysicsMaterial2D("Ground");
            groundMaterial.friction = Mathf.Clamp(s.friction * s.friction, 0.05f, 1.5f);
            groundMaterial.bounciness = 0f;
            for (int i = 0; i < chunks.Length; i++)
            {
                slotIndex[i] = int.MinValue;
                colliders[i].sharedMaterial = groundMaterial;
            }
            Fill(true);
        }

        void LateUpdate() { Fill(false); }

        void Fill(bool force)
        {
            if (slotIndex == null || stage == null || target == null) return;
            int first = Mathf.FloorToInt((target.position.x - 75f) / chunkWidth);
            int n = chunks.Length;
            for (int k = 0; k < n; k++)
            {
                int want = first + k;
                bool present = false;
                for (int s = 0; s < n; s++) if (slotIndex[s] == want) { present = true; break; }
                if (present) continue;
                // reuse a slot that is out of range
                for (int s = 0; s < n; s++)
                {
                    if (slotIndex[s] >= first && slotIndex[s] < first + n) continue;
                    Build(s, want);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ height function
        public float Height(float x)
        {
            if (stage == null) return 0f;
            if (x <= startFlat) return 0f;
            float t = x - startFlat;
            float diff = Mathf.Clamp01(t / 2500f);
            float big = (Mathf.PerlinNoise(t * 0.011f + seed, seed * 0.37f) - 0.5f) * 2f;
            float mid = (Mathf.PerlinNoise(t * 0.031f + seed * 1.7f, 2.3f) - 0.5f) * 2f;
            float small = (Mathf.PerlinNoise(t * 0.12f + seed * 3.1f, 5.9f) - 0.5f) * 2f;
            float h = big * (5f + 11f * diff) * stage.hill + mid * (1.4f + 2.8f * diff) * stage.hill + small * (0.2f + 0.35f * diff) * stage.bumps;
            if (stage.craters)
            {
                float c = Mathf.Sin(t * 0.045f + seed);
                h -= Mathf.Pow(Mathf.Max(0f, c), 10f) * (2.5f + 2f * diff);
            }
            h += t * stage.trend;
            float blend = Mathf.SmoothStep(0f, 1f, t / 45f);
            // start value of the noise is subtracted so the hills grow smoothly out of the flat start
            return (h - StartOffset()) * blend;
        }

        float startOffsetCache = float.NaN, startOffsetSeed = float.NaN;
        HillStage startOffsetStage;
        float StartOffset()
        {
            if (startOffsetSeed == seed && startOffsetStage == stage) return startOffsetCache;
            startOffsetSeed = seed; startOffsetStage = stage;
            float big = (Mathf.PerlinNoise(seed, seed * 0.37f) - 0.5f) * 2f;
            float mid = (Mathf.PerlinNoise(seed * 1.7f, 2.3f) - 0.5f) * 2f;
            startOffsetCache = big * 5f * stage.hill + mid * 1.4f * stage.hill;
            return startOffsetCache;
        }

        // Distant layers follow the track loosely, so sky and peaks stay in view on high and low ground.
        float FarHills(float x) { return Height(x) * 0.55f - 4.5f + 8f * Mathf.PerlinNoise(x * 0.028f + seed * 2f, 1.3f); }
        float Mountains(float x)
        {
            float n = Mathf.PerlinNoise(x * 0.021f + seed * 5f, 7.1f);
            float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.055f + seed * 3f, 3.7f) * 2f - 1f);
            return Height(x) * 0.4f - 5f + 17f * n + 8f * ridge * ridge;
        }

        static uint Hash(int a, int b)
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return h;
        }

        static float Rand(int a, int b) { return (Hash(a, b) & 0xFFFFFF) / 16777216f; }

        // ------------------------------------------------------------------ chunk
        void Build(int slot, int index)
        {
            slotIndex[slot] = index;
            float x0 = index * chunkWidth;
            var go = chunks[slot].transform;
            go.position = new Vector3(x0, 0f, 0f);
            int n = Mathf.RoundToInt(chunkWidth / step);

            pts.Clear();
            for (int i = 0; i <= n; i++) pts.Add(new Vector2(i * step, Height(x0 + i * step)));
            colliders[slot].SetPoints(pts);

            mb.Clear();
            Vector3 up = Vector3.up, back = Vector3.back;
            const float lip = 0.45f, mid = 3.5f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                mb.Quad(new Vector3(a.x, a.y, frontZ), new Vector3(b.x, b.y, frontZ), new Vector3(b.x, b.y, backZ), new Vector3(a.x, a.y, backZ), up, stage.top);
                mb.Quad(new Vector3(a.x, a.y, frontZ), new Vector3(b.x, b.y, frontZ), new Vector3(b.x, b.y - lip, frontZ), new Vector3(a.x, a.y - lip, frontZ), back, stage.top);
                mb.Quad(new Vector3(a.x, a.y - lip, frontZ), new Vector3(b.x, b.y - lip, frontZ), new Vector3(b.x, b.y - mid, frontZ), new Vector3(a.x, a.y - mid, frontZ), back, stage.side);
                mb.Quad(new Vector3(a.x, a.y - mid, frontZ), new Vector3(b.x, b.y - mid, frontZ), new Vector3(b.x, bottom, frontZ), new Vector3(a.x, bottom, frontZ), back, stage.deep);
            }
            // road surface, kerb posts and pebbles give the ground depth
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector3 lift = new Vector3(0f, 0.012f, 0f);
                mb.Quad(new Vector3(a.x, a.y, -1.25f) + lift, new Vector3(b.x, b.y, -1.25f) + lift, new Vector3(b.x, b.y, 1.25f) + lift, new Vector3(a.x, a.y, 1.25f) + lift, up, stage.side);
            }
            for (int i = 0; i < 8; i++)
            {
                float lx = i * chunkWidth / 8f + 1f;
                float y = Height(x0 + lx);
                mb.Box(new Vector3(lx, y + 0.35f, 2.1f), new Vector3(0.14f, 0.7f, 0.14f), Pal.White);
                mb.Box(new Vector3(lx, y + 0.62f, 2.1f), new Vector3(0.16f, 0.14f, 0.16f), Pal.Cone);
                mb.Sphere(new Vector3(Rand(index, i + 600) * chunkWidth, Height(x0 + Rand(index, i + 600) * chunkWidth), -1.55f + Rand(index, i + 700) * 0.2f), 0.09f + Rand(index, i + 800) * 0.09f, 5, 3, stage.deep);
            }
            // decorations behind the track
            for (int i = 0; i < 7; i++)
            {
                float lx = Rand(index, i) * chunkWidth;
                float y = Height(x0 + lx);
                float z = 1.2f + Rand(index, i + 50) * 3.2f;
                float s = 0.25f + Rand(index, i + 90) * 0.3f;
                mb.Cylinder(new Vector3(lx, y + s * 0.5f, z), Vector3.up, s, 0f, s * 1.6f, 4, stage.decor, stage.decor, false);
            }
            for (int i = 0; i < 2; i++)
            {
                float lx = (i + 0.3f + Rand(index, i + 200) * 0.4f) * chunkWidth * 0.5f;
                float y = Height(x0 + lx);
                Prop(new Vector3(lx, y - 0.05f, 3.6f + Rand(index, i + 300) * 1.2f), 0.9f + Rand(index, i + 400) * 0.6f, (int)(Rand(index, i + 500) * 3f));
            }
            // far hills and mountains (parallax comes free with the perspective camera)
            const int farN = 20;
            float fw = chunkWidth / farN;
            for (int i = 0; i < farN; i++)
            {
                float xa = i * fw, xb = (i + 1) * fw;
                float ha = FarHills(x0 + xa), hb = FarHills(x0 + xb);
                mb.Quad(new Vector3(xa, ha, 34f), new Vector3(xb, hb, 34f), new Vector3(xb, bottom, 34f), new Vector3(xa, bottom, 34f), back, stage.far1);
                float ma = Mountains(x0 + xa), mbv = Mountains(x0 + xb);
                mb.Quad(new Vector3(xa, ma, 85f), new Vector3(xb, mbv, 85f), new Vector3(xb, bottom, 85f), new Vector3(xa, bottom, 85f), back, stage.far2);
            }
            // small trees on the far hills give the distance a sense of scale
            for (int i = 0; i < 9; i++)
            {
                float lx = Rand(index, i + 900) * chunkWidth;
                float s = 0.7f + Rand(index, i + 950) * 0.8f;
                float y = FarHills(x0 + lx);
                mb.Cylinder(new Vector3(lx, y + s * 0.7f, 33.4f), Vector3.up, s * 0.6f, 0f, s * 1.9f, 5, stage.decor, stage.decor, false);
            }
            mb.Fill(meshes[slot]);

            if (index > highestBuilt)
            {
                highestBuilt = index;
                if (ChunkBuilt != null) ChunkBuilt(index, x0, x0 + chunkWidth);
            }
        }

        void Prop(Vector3 p, float s, int kind)
        {
            int d = stage.decor;
            if (d == Pal.Cactus)
            {
                mb.Box(p + new Vector3(0, 1.1f * s, 0), new Vector3(0.35f * s, 2.2f * s, 0.35f * s), d);
                mb.Box(p + new Vector3(0.35f * s, 1.2f * s, 0), new Vector3(0.4f * s, 0.25f * s, 0.25f * s), d);
                mb.Box(p + new Vector3(0.5f * s, 1.55f * s, 0), new Vector3(0.22f * s, 0.7f * s, 0.22f * s), d);
            }
            else if (d == Pal.Pine)
            {
                mb.Cylinder(p + new Vector3(0, 0.4f * s, 0), Vector3.up, 0.12f * s, 0.1f * s, 0.8f * s, 5, Pal.Trunk, Pal.Trunk, false);
                mb.Cylinder(p + new Vector3(0, 1.6f * s, 0), Vector3.up, 1.0f * s, 0f, 2.0f * s, 6, Pal.Pine, Pal.Pine, true);
                mb.Cylinder(p + new Vector3(0, 2.5f * s, 0), Vector3.up, 0.7f * s, 0f, 1.5f * s, 6, Pal.Snow, Pal.Snow, true);
            }
            else if (d == Pal.Rock)
            {
                mb.Sphere(p + new Vector3(0, 0.3f * s, 0), 0.8f * s, 5, 3, kind == 0 ? Pal.Rock : Pal.RockDark);
            }
            else
            {
                mb.Cylinder(p + new Vector3(0, 0.6f * s, 0), Vector3.up, 0.14f * s, 0.11f * s, 1.2f * s, 5, Pal.Trunk, Pal.Trunk, false);
                if (kind == 0) mb.Cylinder(p + new Vector3(0, 2.0f * s, 0), Vector3.up, 1.1f * s, 0f, 2.2f * s, 6, Pal.LeafDark, Pal.LeafDark, true);
                else mb.Sphere(p + new Vector3(0, 2.0f * s, 0), 1.0f * s, 6, 4, kind == 1 ? Pal.Leaf : Pal.LeafDark);
            }
        }
    }
}
