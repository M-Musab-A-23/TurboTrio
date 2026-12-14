using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DriveGame.EditorTools
{
    /// <summary>Builds DG_Parking: the shared surroundings, 12 hand-designed parking levels, the player car, camera and UI.</summary>
    public static class ParkingBuilder
    {
        sealed class Ctx
        {
            public GameObject root;
            public MeshBuilder ground = new MeshBuilder();
            public Transform props, colliders;
            public List<Rigidbody> movables = new List<Rigidbody>();
            public ParkingLevel level;
            public int index;
        }

        static GameObject conePrefab;
        static Mesh arrowMesh;

        // ------------------------------------------------------------------ level primitives
        static Ctx Begin(Transform parent, int index, string hint, float time)
        {
            var c = new Ctx { index = index };
            c.root = AssetGen.NewGO("Level " + (index + 1).ToString("00") + " - " + GameData.ParkingTitles[index], parent);
            c.level = c.root.AddComponent<ParkingLevel>();
            c.level.title = GameData.ParkingTitles[index];
            c.level.hint = hint;
            c.level.timeLimit = time;
            c.props = AssetGen.NewGO("Props", c.root.transform).transform;
            c.colliders = AssetGen.NewGO("Boundary", c.root.transform).transform;
            return c;
        }

        static void End(Ctx c)
        {
            var g = SceneKit.MeshObject("Ground", c.root.transform, AssetGen.SaveMesh(c.ground, "ParkingLevel" + (c.index + 1) + "_Ground"), AssetGen.Palette);
            g.transform.SetAsFirstSibling();
            c.level.movables = c.movables.ToArray();
            if (c.index != 0) c.root.SetActive(false);
        }

        static void Start(Ctx c, float x, float z, float yaw)
        {
            var s = AssetGen.NewGO("Start", c.root.transform);
            s.transform.localPosition = new Vector3(x, 0, z);
            s.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            c.level.start = s.transform;
            // small painted start marks
            var rot = Quaternion.Euler(0, yaw, 0);
            Vector3 p = new Vector3(x, 0, z);
            c.ground.Stripe(p + rot * new Vector3(-1.1f, 0, -2.3f), p + rot * new Vector3(-1.1f, 0, -1.6f), 0.12f, 0.025f, Pal.LineWhite);
            c.ground.Stripe(p + rot * new Vector3(1.1f, 0, -2.3f), p + rot * new Vector3(1.1f, 0, -1.6f), 0.12f, 0.025f, Pal.LineWhite);
            c.ground.Stripe(p + rot * new Vector3(-1.16f, 0, -2.3f), p + rot * new Vector3(1.16f, 0, -2.3f), 0.12f, 0.025f, Pal.LineWhite);
        }

        /// <summary>Asphalt lot with a low kerb all round and tall invisible walls on its edges.</summary>
        static void Lot(Ctx c, float cx, float cz, float sx, float sz)
        {
            c.ground.Ground(new Vector3(cx, 0.012f, cz), new Vector2(sx, sz), Pal.Asphalt);
            float hx = sx * 0.5f, hz = sz * 0.5f;
            c.ground.Box(new Vector3(cx, 0.09f, cz + hz + 0.2f), new Vector3(sx + 0.8f, 0.18f, 0.4f), Pal.Concrete);
            c.ground.Box(new Vector3(cx, 0.09f, cz - hz - 0.2f), new Vector3(sx + 0.8f, 0.18f, 0.4f), Pal.Concrete);
            c.ground.Box(new Vector3(cx + hx + 0.2f, 0.09f, cz), new Vector3(0.4f, 0.18f, sz), Pal.Concrete);
            c.ground.Box(new Vector3(cx - hx - 0.2f, 0.09f, cz), new Vector3(0.4f, 0.18f, sz), Pal.Concrete);
            SceneKit.Collider("EdgeN", c.colliders, new Vector3(cx, 1f, cz + hz + 0.5f), new Vector3(sx + 2f, 2f, 1f));
            SceneKit.Collider("EdgeS", c.colliders, new Vector3(cx, 1f, cz - hz - 0.5f), new Vector3(sx + 2f, 2f, 1f));
            SceneKit.Collider("EdgeE", c.colliders, new Vector3(cx + hx + 0.5f, 1f, cz), new Vector3(1f, 2f, sz + 2f));
            SceneKit.Collider("EdgeW", c.colliders, new Vector3(cx - hx - 0.5f, 1f, cz), new Vector3(1f, 2f, sz + 2f));
        }

        /// <summary>North-south street between x0 and x1 with sidewalks, kerb walls and barriers at both ends.</summary>
        static void Street(Ctx c, float x0, float x1, float z0, float z1, float gapZ0 = 1, float gapZ1 = 0)
        {
            float len = z1 - z0, cz = (z0 + z1) * 0.5f;
            c.ground.Ground(new Vector3((x0 + x1) * 0.5f, 0.012f, cz), new Vector2(x1 - x0, len), Pal.Asphalt);
            // centre dashes
            for (float z = z0 + 2f; z < z1 - 2f; z += 6f)
                c.ground.Stripe(new Vector3((x0 + x1) * 0.5f, 0, z), new Vector3((x0 + x1) * 0.5f, 0, z + 3f), 0.15f, 0.02f, Pal.LineWhite);
            bool gap = gapZ1 > gapZ0;
            // west sidewalk
            c.ground.Box(new Vector3(x0 - 1.6f, 0.08f, cz), new Vector3(3.2f, 0.16f, len), Pal.Sidewalk);
            SceneKit.Collider("KerbW", c.colliders, new Vector3(x0 - 0.5f, 1f, cz), new Vector3(1f, 2f, len));
            // east sidewalk (optionally with a gap)
            if (!gap)
            {
                c.ground.Box(new Vector3(x1 + 1.6f, 0.08f, cz), new Vector3(3.2f, 0.16f, len), Pal.Sidewalk);
                SceneKit.Collider("KerbE", c.colliders, new Vector3(x1 + 0.5f, 1f, cz), new Vector3(1f, 2f, len));
            }
            else
            {
                float l1 = gapZ0 - z0, l2 = z1 - gapZ1;
                c.ground.Box(new Vector3(x1 + 1.6f, 0.08f, z0 + l1 * 0.5f), new Vector3(3.2f, 0.16f, l1), Pal.Sidewalk);
                c.ground.Box(new Vector3(x1 + 1.6f, 0.08f, gapZ1 + l2 * 0.5f), new Vector3(3.2f, 0.16f, l2), Pal.Sidewalk);
                SceneKit.Collider("KerbE1", c.colliders, new Vector3(x1 + 0.5f, 1f, z0 + l1 * 0.5f), new Vector3(1f, 2f, l1));
                SceneKit.Collider("KerbE2", c.colliders, new Vector3(x1 + 0.5f, 1f, gapZ1 + l2 * 0.5f), new Vector3(1f, 2f, l2));
            }
            // end barriers
            Wall(c, x0 - 3.2f, z1 + 0.2f, x1 + 3.2f, z1 + 0.2f, 1.0f, true);
            Wall(c, x0 - 3.2f, z0 - 0.2f, x1 + 3.2f, z0 - 0.2f, 1.0f, true);
            // trees & lamps on the sidewalks
            var rng = new System.Random(c.index * 31 + 7);
            for (float z = z0 + 4f; z < z1 - 3f; z += 9f)
            {
                SceneKit.Tree(c.ground, new Vector3(x0 - 2.2f, 0.16f, z + (float)rng.NextDouble()), 0.8f + (float)rng.NextDouble() * 0.3f, rng.Next(3));
                if (!gap || z < gapZ0 - 2f || z > gapZ1 + 2f)
                    SceneKit.Tree(c.ground, new Vector3(x1 + 2.2f, 0.16f, z + 4.5f), 0.8f + (float)rng.NextDouble() * 0.3f, rng.Next(3));
            }
        }

        /// <summary>White painted bay: two side lines and the back line (the entrance is the bay's local -Z side).</summary>
        static void Bay(Ctx c, float x, float z, float yaw, float w, float l, int color = Pal.LineWhite)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            Vector3 p = new Vector3(x, 0, z);
            float hw = w * 0.5f, hl = l * 0.5f;
            c.ground.Stripe(p + r * new Vector3(-hw, 0, -hl), p + r * new Vector3(-hw, 0, hl), 0.12f, 0.022f, color);
            c.ground.Stripe(p + r * new Vector3(hw, 0, -hl), p + r * new Vector3(hw, 0, hl), 0.12f, 0.022f, color);
            c.ground.Stripe(p + r * new Vector3(-hw - 0.06f, 0, hl), p + r * new Vector3(hw + 0.06f, 0, hl), 0.12f, 0.022f, color);
        }

        static void Parked(Ctx c, CarStyle style, int paint, float x, float z, float yaw)
        {
            AssetGen.StaticCar(c.props, style, paint, new Vector3(x, 0, z), yaw);
        }

        static void Cone(Ctx c, float x, float z)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(conePrefab, c.props);
            go.transform.localPosition = new Vector3(x, 0.0f, z);
            go.transform.localRotation = Quaternion.Euler(0, (x * 37f + z * 11f) % 360f, 0);
            c.movables.Add(go.GetComponent<Rigidbody>());
        }

        static void ConeLine(Ctx c, Vector2 a, Vector2 b, float spacing)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                Cone(c, p.x, p.y);
            }
        }

        static void ConePath(Ctx c, Vector2[] pts, float spacing)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float len = Vector2.Distance(pts[i], pts[i + 1]);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
                for (int k = 0; k < n; k++)
                {
                    Vector2 p = Vector2.Lerp(pts[i], pts[i + 1], k / (float)n);
                    Cone(c, p.x, p.y);
                }
            }
            Cone(c, pts[pts.Length - 1].x, pts[pts.Length - 1].y);
        }

        /// <summary>Concrete barrier (visible + collider) from (x0,z0) to (x1,z1).</summary>
        static void Wall(Ctx c, float x0, float z0, float x1, float z1, float height = 1.0f, bool striped = true, float thick = 0.4f)
        {
            Vector3 a = new Vector3(x0, 0, z0), b = new Vector3(x1, 0, z1);
            Vector3 d = b - a;
            float len = d.magnitude;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            var go = AssetGen.NewGO("Wall", c.props);
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, height * 0.5f, 0), new Vector3(thick, height, len + thick), Pal.Concrete);
            if (striped)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.2f));
                for (int i = 0; i < n; i++)
                {
                    float z = -len * 0.5f + (i + 0.5f) * len / n;
                    mb.Box(new Vector3(0, height - 0.14f, z), new Vector3(thick + 0.02f, 0.22f, len / n * 0.5f), i % 2 == 0 ? Pal.BarrierRed : Pal.BarrierWhite);
                }
            }
            string key = "Wall_" + Mathf.RoundToInt(len * 10) + "_" + Mathf.RoundToInt(height * 10) + (striped ? "s" : "") + "_" + Mathf.RoundToInt(thick * 100);
            AssetGen.AddMesh(go, AssetGen.SaveMesh(mb, key), AssetGen.Palette);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, Mathf.Max(1.2f, height) * 0.5f, 0);
            bc.size = new Vector3(thick, Mathf.Max(1.2f, height), len + thick);
            SceneKit.Static(go, false);
        }

        static void Planter(Ctx c, float x, float z, float sx, float sz)
        {
            var go = AssetGen.NewGO("Planter", c.props);
            go.transform.localPosition = new Vector3(x, 0, z);
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 0.3f, 0), new Vector3(sx, 0.6f, sz), Pal.Concrete);
            mb.Box(new Vector3(0, 0.75f, 0), new Vector3(sx - 0.3f, 0.35f, sz - 0.3f), Pal.Hedge);
            for (int i = 0; i < 3; i++) mb.Sphere(new Vector3((i - 1) * sx * 0.28f, 1.0f, 0), 0.35f, 6, 4, i == 1 ? Pal.Flower : Pal.Leaf);
            AssetGen.AddMesh(go, AssetGen.SaveMesh(mb, "Planter_" + Mathf.RoundToInt(sx * 10) + "_" + Mathf.RoundToInt(sz * 10)), AssetGen.Palette);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.6f, 0);
            bc.size = new Vector3(sx, 1.2f, sz);
            SceneKit.Static(go, false);
        }

        static Mesh ArrowMesh()
        {
            if (arrowMesh != null) return arrowMesh;
            var mb = new MeshBuilder();
            mb.Prism(new[] { new Vector2(0f, -0.7f), new Vector2(0.62f, 0.05f), new Vector2(-0.62f, 0.05f) }, -0.14f, 0.14f, Pal.MarkYellow, Pal.Taxi);
            mb.Prism(new[] { new Vector2(-0.24f, 0.0f), new Vector2(0.24f, 0.0f), new Vector2(0.24f, 0.75f), new Vector2(-0.24f, 0.75f) }, -0.14f, 0.14f, Pal.MarkYellow, Pal.Taxi);
            arrowMesh = AssetGen.SaveMesh(mb, "BayArrow");
            return arrowMesh;
        }

        /// <summary>The target bay: yellow outline + fill when waiting, green when the car is inside, and a floating arrow.</summary>
        static void Target(Ctx c, float x, float z, float yaw, float w, float l)
        {
            var go = AssetGen.NewGO("TargetBay", c.root.transform);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var bay = go.AddComponent<ParkingBay>();
            bay.size = new Vector2(w, l);
            for (int state = 0; state < 2; state++)
            {
                int col = state == 0 ? Pal.MarkYellow : Pal.MarkGreen;
                var lines = new MeshBuilder();
                float hw = w * 0.5f, hl = l * 0.5f;
                lines.Stripe(new Vector3(-hw, 0, -hl - 0.08f), new Vector3(-hw, 0, hl + 0.08f), 0.16f, 0.03f, col);
                lines.Stripe(new Vector3(hw, 0, -hl - 0.08f), new Vector3(hw, 0, hl + 0.08f), 0.16f, 0.03f, col);
                lines.Stripe(new Vector3(-hw, 0, hl), new Vector3(hw, 0, hl), 0.16f, 0.03f, col);
                lines.Stripe(new Vector3(-hw, 0, -hl), new Vector3(hw, 0, -hl), 0.16f, 0.03f, col);
                var vis = AssetGen.NewGO(state == 0 ? "Waiting" : "Inside", go.transform);
                var lineGo = AssetGen.NewGO("Lines", vis.transform);
                AssetGen.AddMesh(lineGo, AssetGen.SaveMesh(lines, "BayLines_" + c.index + "_" + state), AssetGen.Unlit);
                var fill = new MeshBuilder();
                fill.Ground(new Vector3(0, 0.026f, 0), new Vector2(w - 0.1f, l - 0.1f), col);
                var fillGo = AssetGen.NewGO("Fill", vis.transform);
                AssetGen.AddMesh(fillGo, AssetGen.SaveMesh(fill, "BayFill_" + c.index + "_" + state), AssetGen.Marker);
                if (state == 0) bay.idleVisual = vis; else { bay.insideVisual = vis; vis.SetActive(false); }
            }
            var arrow = AssetGen.NewGO("Arrow", go.transform);
            arrow.transform.localPosition = new Vector3(0, 2.6f, 0);
            AssetGen.AddMesh(arrow, ArrowMesh(), AssetGen.Unlit);
            var bob = arrow.AddComponent<Bob>();
            bob.amplitude = 0.3f; bob.speed = 2.4f; bob.spin = 100f;
            bay.arrow = arrow;
            c.level.bay = bay;
        }

        // ------------------------------------------------------------------ levels
        static void BuildLevels(Transform parent, List<ParkingLevel> levels)
        {
            const int Y = Pal.CarYellow, R = Pal.CarRed, B = Pal.CarBlue, G = Pal.CarGreen, O = Pal.CarOrange, P = Pal.CarPurple,
                      C = Pal.CarCyan, K = Pal.CarPink, Wh = Pal.CarWhite, Bk = Pal.CarBlack, S = Pal.CarSilver;
            Ctx c;

            // 1 - First Steps
            c = Begin(parent, 0, "Drive into the yellow bay and stop inside it.\nW / Up = gas    S / Down = brake & reverse    A / D = steer", 60);
            Lot(c, 0, 0, 26, 40);
            foreach (float x in new[] { -9f, -6f, -3f, 3f, 6f, 9f }) Bay(c, x, 11, 0, 3.0f, 5.6f);
            Parked(c, CarStyle.Sedan, B, -6, 11.2f, 0); Parked(c, CarStyle.Hatch, Y, -3, 11.3f, 0);
            Parked(c, CarStyle.SUV, S, 3, 11.1f, 0); Parked(c, CarStyle.Sedan, Wh, 9, 11.2f, 180);
            Target(c, 0, 11, 0, 3.0f, 5.6f);
            Start(c, 0, -14, 0);
            Planter(c, -8, -4, 4, 2.5f); Planter(c, 8, -4, 4, 2.5f);
            End(c); levels.Add(c.level);

            // 2 - Turn In
            c = Begin(parent, 1, "Turn right into the free bay between the cars.", 60);
            Lot(c, 0, 0, 32, 32);
            foreach (float z in new[] { -6f, -3f, 0f, 3f, 6f }) Bay(c, 10.5f, z, 90, 3.0f, 5.6f);
            Parked(c, CarStyle.Hatch, G, 10.6f, -6, 90); Parked(c, CarStyle.Sedan, R, 10.5f, -3, 90);
            Parked(c, CarStyle.Van, Wh, 10.4f, 3, 90); Parked(c, CarStyle.SUV, Bk, 10.5f, 6, 270);
            Target(c, 10.5f, 0, 90, 3.0f, 5.6f);
            Start(c, -8, -11, 0);
            Planter(c, -2, 8, 3, 3); Planter(c, -10, 8, 3, 3);
            End(c); levels.Add(c.level);

            // 3 - Reverse In
            c = Begin(parent, 2, "Reverse in like a pro: drive past the bay, then hold S to back in.", 70);
            Lot(c, 0, 0, 32, 34);
            foreach (float x in new[] { -9f, -6f, -3f, 0f, 3f, 6f, 9f }) Bay(c, x, 12, 0, 3.0f, 5.6f);
            Parked(c, CarStyle.Sedan, G, -6, 12.1f, 0); Parked(c, CarStyle.Taxi, Pal.Taxi, -3, 12.2f, 180);
            Parked(c, CarStyle.Hatch, K, 3, 12.3f, 0); Parked(c, CarStyle.SUV, B, 6, 12, 0); Parked(c, CarStyle.Sedan, S, 9, 12.1f, 180);
            Target(c, 0, 12, 0, 3.0f, 5.6f);
            Start(c, -8, 4, 90);
            Planter(c, 0, -8, 10, 2.5f);
            End(c); levels.Add(c.level);

            // 4 - Parallel
            c = Begin(parent, 3, "Parallel park in the gap next to the kerb. Reversing in is easiest!", 80);
            Street(c, -6, 6, -24, 24);
            Parked(c, CarStyle.Hatch, Y, 4.6f, -12, 0); Parked(c, CarStyle.SUV, S, 4.6f, -6.05f, 0);
            Parked(c, CarStyle.Sedan, R, 4.6f, 5.95f, 0); Parked(c, CarStyle.Van, Wh, 4.55f, 12.5f, 0); Parked(c, CarStyle.Sedan, B, 4.6f, 19, 0);
            Parked(c, CarStyle.Taxi, Pal.Taxi, -4.6f, -16, 180); Parked(c, CarStyle.Hatch, G, -4.6f, -4, 180); Parked(c, CarStyle.Sedan, Bk, -4.6f, 10, 180);
            Target(c, 4.55f, 0, 0, 2.5f, 7.0f);
            Start(c, -0.5f, -19, 0);
            End(c); levels.Add(c.level);

            // 5 - Cone Alley
            c = Begin(parent, 4, "Follow the cone path without touching the cones.", 75);
            Lot(c, 0, 0, 24, 56);
            var center = new[] { new Vector2(0, -17), new Vector2(0, -14), new Vector2(-4, -6), new Vector2(-4, 2), new Vector2(4, 10), new Vector2(4, 16), new Vector2(0, 19.5f) };
            var left = new Vector2[center.Length]; var right = new Vector2[center.Length];
            for (int i = 0; i < center.Length; i++) { left[i] = center[i] + new Vector2(-3.2f, 0); right[i] = center[i] + new Vector2(3.2f, 0); }
            ConePath(c, left, 2.1f); ConePath(c, right, 2.1f);
            Target(c, 0, 23, 0, 3.0f, 5.6f);
            Start(c, 0, -23, 0);
            End(c); levels.Add(c.level);

            // 6 - Garage
            c = Begin(parent, 5, "Drive into the garage. Mind the walls!", 70);
            Lot(c, 0, 0, 28, 36);
            Wall(c, -1.95f, 10, -1.95f, 17.4f, 2.6f, false, 0.3f);
            Wall(c, 1.95f, 10, 1.95f, 17.4f, 2.6f, false, 0.3f);
            Wall(c, -2.1f, 17.55f, 2.1f, 17.55f, 2.6f, false, 0.3f);
            {
                var beam = AssetGen.NewGO("GarageBeam", c.props);
                var mb = new MeshBuilder();
                mb.Box(new Vector3(0, 2.45f, 10f), new Vector3(4.2f, 0.3f, 0.3f), Pal.Roof);
                AssetGen.AddMesh(beam, AssetGen.SaveMesh(mb, "GarageBeam"), AssetGen.Palette);
                SceneKit.Static(beam, false);
            }
            Target(c, 0, 13.9f, 0, 3.0f, 5.6f);
            Planter(c, -6, 4, 3, 3); Planter(c, 6, 4, 3, 3);
            Parked(c, CarStyle.SUV, G, -9, 13, 0); Parked(c, CarStyle.Sedan, O, 9, 13, 0);
            Start(c, 8, -8, 270);
            End(c); levels.Add(c.level);

            // 7 - Angled Row
            c = Begin(parent, 6, "Angled parking: swing in at an angle.", 60);
            Lot(c, 0, 0, 36, 30);
            float[] ax = { -12.6f, -8.4f, -4.2f, 0f, 4.2f, 8.4f, 12.6f };
            foreach (float x in ax) Bay(c, x, 6.5f, 45, 2.9f, 5.4f);
            int[] paints = { 0, R, Wh, 0, B, Y, S };
            CarStyle[] styles = { CarStyle.Sedan, CarStyle.Sedan, CarStyle.SUV, CarStyle.Sedan, CarStyle.Hatch, CarStyle.Sedan, CarStyle.Van };
            for (int i = 0; i < ax.Length; i++)
                if (i != 0 && i != 3) Parked(c, styles[i], paints[i], ax[i], 6.5f, 45);
            Target(c, 0, 6.5f, 45, 2.9f, 5.4f);
            Start(c, -14, -6, 90);
            End(c); levels.Add(c.level);

            // 8 - Tight Parallel
            c = Begin(parent, 7, "Tight spot! Pull up next to the front car, then reverse in steering toward the kerb.", 90);
            Street(c, -6, 6, -24, 24);
            Parked(c, CarStyle.Sedan, Wh, 4.6f, -17, 0); Parked(c, CarStyle.Van, B, 4.55f, -10.5f, 0);
            Parked(c, CarStyle.Sedan, R, 4.6f, -4.3f, 0); Parked(c, CarStyle.SUV, Bk, 4.6f, 6.4f, 0);
            Parked(c, CarStyle.Hatch, G, 4.6f, 12.5f, 0); Parked(c, CarStyle.Taxi, Pal.Taxi, 4.6f, 18.5f, 0);
            Parked(c, CarStyle.SUV, S, -4.6f, -13, 180); Parked(c, CarStyle.Sedan, P, -4.6f, -2, 180);
            Parked(c, CarStyle.Hatch, Y, -4.6f, 9, 180); Parked(c, CarStyle.Sedan, C, -4.6f, 17, 180);
            Target(c, 4.55f, 1, 0, 2.35f, 5.9f);
            Start(c, -0.5f, -19, 0);
            End(c); levels.Add(c.level);

            // 9 - Dead End
            c = Begin(parent, 8, "Turn around in the narrow street (three-point turn) and park in the side bay.", 100);
            Street(c, -5, 5, -22, 18, -13.7f, -10.3f);
            c.ground.Ground(new Vector3(8.2f, 0.012f, -12f), new Vector2(6.4f, 3.4f), Pal.Asphalt);
            Wall(c, 5.0f, -13.85f, 11.2f, -13.85f, 2.2f, false, 0.3f);
            Wall(c, 5.0f, -10.15f, 11.2f, -10.15f, 2.2f, false, 0.3f);
            Wall(c, 11.35f, -14f, 11.35f, -10f, 2.2f, false, 0.3f);
            Parked(c, CarStyle.Sedan, R, -3.7f, -18.5f, 180); Parked(c, CarStyle.Hatch, B, -3.7f, -4, 180); Parked(c, CarStyle.SUV, Wh, -3.7f, 6, 180);
            Target(c, 8.0f, -12f, 90, 2.9f, 5.6f);
            Start(c, 0, 8, 0);
            End(c); levels.Add(c.level);

            // 10 - Maze
            c = Begin(parent, 9, "Find your way through the maze to the bay.", 110);
            Lot(c, 0, 0, 38, 38);
            Wall(c, -6.5f, -19, -6.5f, 8, 1.1f, true);
            Wall(c, 6.5f, -8, 6.5f, 19, 1.1f, true);
            Cone(c, -13, -2); Cone(c, -12.4f, -1.2f); Cone(c, -13.6f, -1.2f);
            Cone(c, 0, 4); Cone(c, 0.6f, 4.8f); Cone(c, -0.6f, 4.8f);
            Cone(c, 0, -10); Cone(c, -0.6f, -10.8f); Cone(c, 0.6f, -10.8f);
            Cone(c, 13, 0); Cone(c, 12.4f, -0.8f); Cone(c, 13.6f, -0.8f);
            Planter(c, -12.5f, 14, 4, 3); Planter(c, 12.5f, -14, 4, 3);
            Target(c, 13, 14, 0, 3.0f, 5.6f);
            Start(c, -13, -14, 0);
            End(c); levels.Add(c.level);

            // 11 - Rush Hour Lot
            c = Begin(parent, 10, "Busy lot! Find the free bay in the top row.", 100);
            Lot(c, 0, 0, 36, 36);
            int[] rowPaint = { R, B, Wh, S, Y, G, Bk, 0, K, C };
            CarStyle[] rowStyle = { CarStyle.Sedan, CarStyle.Hatch, CarStyle.SUV, CarStyle.Sedan, CarStyle.Van, CarStyle.Sedan, CarStyle.Taxi, CarStyle.Sedan, CarStyle.SUV, CarStyle.Hatch };
            for (int i = 0; i < 10; i++)
            {
                float x = -13.5f + i * 3f;
                Bay(c, x, 13, 0, 3.0f, 5.6f);
                if (i != 7) Parked(c, rowStyle[i], rowStyle[i] == CarStyle.Taxi ? Pal.Taxi : rowPaint[i], x, 13.1f, i % 3 == 0 ? 180 : 0);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = -10.5f + i * 3f;
                Bay(c, x, 0, 0, 3.0f, 5.6f);
                Parked(c, i % 2 == 0 ? CarStyle.Sedan : CarStyle.Hatch, Pal.CarPaintFirst + (i * 5) % 11, x, 0.1f, i % 2 == 0 ? 0 : 180);
            }
            Planter(c, 0, -3.4f, 24, 1.0f);
            for (int i = 0; i < 10; i++)
            {
                float x = -13.5f + i * 3f;
                Bay(c, x, -15, 180, 3.0f, 5.6f);
                if (i % 3 != 1) Parked(c, i % 2 == 0 ? CarStyle.SUV : CarStyle.Sedan, Pal.CarPaintFirst + (i * 7) % 11, x, -15.1f, 180);
            }
            Target(c, 7.5f, 13, 0, 3.0f, 5.6f);
            Start(c, -14, -8, 90);
            End(c); levels.Add(c.level);

            // 12 - Master Class
            c = Begin(parent, 11, "Zigzag through the cones, then squeeze in between the truck and the bus.", 110);
            Street(c, -6, 6, -30, 30);
            ConeLine(c, new Vector2(-0.2f, -18), new Vector2(5.6f, -18), 0.9f);
            ConeLine(c, new Vector2(-5.6f, -9), new Vector2(0.2f, -9), 0.9f);
            Parked(c, CarStyle.Truck, Pal.CarOrange, 4.75f, -0.55f, 0);
            Parked(c, CarStyle.Bus, Pal.Bus, 4.6f, 13.75f, 0);
            Parked(c, CarStyle.Sedan, B, -4.6f, 2, 180); Parked(c, CarStyle.SUV, R, -4.6f, 20, 180); Parked(c, CarStyle.Hatch, G, 4.6f, 24.5f, 0);
            Target(c, 4.6f, 6, 0, 2.4f, 6.0f);
            Start(c, -1, -26, 0);
            End(c); levels.Add(c.level);
        }

        // ------------------------------------------------------------------ surroundings
        static void Surroundings(Transform parent)
        {
            var env = AssetGen.NewGO("Environment", parent);
            var g = new MeshBuilder();
            g.Ground(new Vector3(0, 0, 0), new Vector2(420, 420), Pal.Grass);
            var rng = new System.Random(1234);
            // paths of darker grass
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 50f + (float)rng.NextDouble() * 120f;
                g.Ground(new Vector3(Mathf.Cos(a) * r, 0.004f, Mathf.Sin(a) * r), new Vector2(6f + (float)rng.NextDouble() * 10f, 6f + (float)rng.NextDouble() * 10f), Pal.GrassDark);
            }
            SceneKit.MeshObject("Grass", env.transform, AssetGen.SaveMesh(g, "Parking_Grass"), AssetGen.Palette);
            var floor = env.AddComponent<BoxCollider>();
            floor.center = new Vector3(0, -0.5f, 0);
            floor.size = new Vector3(420, 1, 420);

            var trees = new MeshBuilder();
            for (int i = 0; i < 90; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 46f + (float)rng.NextDouble() * 70f;
                SceneKit.Tree(trees, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), 1.1f + (float)rng.NextDouble() * 0.9f, rng.Next(3));
            }
            SceneKit.MeshObject("Trees", env.transform, AssetGen.SaveMesh(trees, "Parking_Trees"), AssetGen.Palette);

            var blds = new MeshBuilder();
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.2f, r = 95f + (float)rng.NextDouble() * 40f;
                float w = 14f + (float)rng.NextDouble() * 14f, d = 12f + (float)rng.NextDouble() * 10f, h = 10f + (float)rng.NextDouble() * 34f;
                SceneKit.Building(blds, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), w, d, h, Pal.BuildingFirst + rng.Next(Pal.BuildingCount), rng, -a * Mathf.Rad2Deg + 90f);
            }
            SceneKit.MeshObject("Buildings", env.transform, AssetGen.SaveMesh(blds, "Parking_Buildings"), AssetGen.Palette);
            SceneKit.Static(env, true);
        }

        // ------------------------------------------------------------------ scene
        public static string Build(DGAssets a)
        {
            conePrefab = a.cone;
            arrowMesh = null;
            var scene = SceneKit.NewScene();
            var sky = new Color(0.56f, 0.78f, 0.93f);
            SceneKit.Lighting(new Color(0.78f, 0.85f, 0.97f), new Color(0.62f, 0.66f, 0.70f), new Color(0.36f, 0.38f, 0.33f), new Color(0.70f, 0.84f, 0.95f), 70f, 230f);
            SceneKit.Sun(new Vector3(50f, -35f, 0f), new Color(1f, 0.96f, 0.88f), 1.15f);
            var cam = SceneKit.MainCamera(sky, 260f, 58f);

            Surroundings(null);
            var levelsRoot = AssetGen.NewGO("Levels", null);
            var levels = new List<ParkingLevel>();
            BuildLevels(levelsRoot.transform, levels);

            var carGo = (GameObject)PrefabUtility.InstantiatePrefab(a.playerCar);
            var start = levels[0].start;
            carGo.transform.SetPositionAndRotation(start.position, start.rotation);
            var car = carGo.GetComponent<CarController>();
            car.maxForwardSpeed = 9f; car.maxReverseSpeed = 4.5f;
            car.acceleration = 4.2f; car.reverseAcceleration = 3.2f; car.brakeDeceleration = 10f; car.coastDeceleration = 2.0f;
            car.maxSteerAngle = 40f; car.highSpeedSteerAngle = 30f; car.steerRate = 2.6f; car.steerReturnRate = 3.6f;
            var audio = carGo.GetComponent<CarAudio>();
            audio.gears = 2;

            var follow = cam.gameObject.AddComponent<FollowCamera3D>();
            follow.target = carGo.transform; follow.car = car;
            follow.distance = 6.8f; follow.height = 3.4f; follow.lookAhead = 1.2f; follow.lookHeight = 0.6f;
            follow.farDistance = 9.5f; follow.farHeight = 7.5f; follow.topHeight = 20f;
            follow.fov = 58f; follow.fovAtSpeed = 60f; follow.fovSpeed = 10f;
            cam.transform.position = start.position + new Vector3(0, 3.4f, -6.8f);
            cam.transform.LookAt(start.position + Vector3.up);

            var canvas = SceneKit.UI(a);
            var touch = TouchControls.Build(canvas.transform, a, true, true, true, true);
            var hud = HUD.Build(canvas.transform, a, HudParts.Timer | HudParts.Speed | HudParts.Progress | HudParts.Objective | HudParts.Hits, "", null);
            touch.transform.SetAsFirstSibling();

            var gameGo = new GameObject("ParkingGame");
            var game = gameGo.AddComponent<ParkingGame>();
            game.levels = levels.ToArray();
            game.car = car;
            game.carInput = carGo.GetComponent<CarPlayerInput>();
            game.carVisuals = carGo.GetComponent<CarVisuals>();
            game.follow = follow;
            game.hud = hud;
            game.touch = touch;
            game.mainCamera = cam;

            SceneKit.Save(scene, GameFlow.ParkingScene);
            return "parking scene: " + levels.Count + " levels";
        }
    }
}
