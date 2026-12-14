using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DriveGame.EditorTools
{
    /// <summary>Builds the City Traffic mode: traffic / coin / gate prefabs, road chunk meshes and DG_City.</summary>
    public static class CityBuilder
    {
        public const float ChunkLength = 50f;

        struct TrafficDef { public CarStyle style; public int paint; public float min, max; public string name; }

        static readonly TrafficDef[] Defs =
        {
            new TrafficDef { style = CarStyle.Sedan, paint = Pal.CarRed, min = 10, max = 17, name = "Sedan_Red" },
            new TrafficDef { style = CarStyle.Sedan, paint = Pal.CarBlue, min = 10, max = 17, name = "Sedan_Blue" },
            new TrafficDef { style = CarStyle.Sedan, paint = Pal.CarWhite, min = 10, max = 16, name = "Sedan_White" },
            new TrafficDef { style = CarStyle.Sedan, paint = Pal.CarSilver, min = 10, max = 17, name = "Sedan_Silver" },
            new TrafficDef { style = CarStyle.Sedan, paint = Pal.CarBlack, min = 11, max = 18, name = "Sedan_Black" },
            new TrafficDef { style = CarStyle.Hatch, paint = Pal.CarYellow, min = 9, max = 15, name = "Hatch_Yellow" },
            new TrafficDef { style = CarStyle.Hatch, paint = Pal.CarGreen, min = 9, max = 15, name = "Hatch_Green" },
            new TrafficDef { style = CarStyle.Hatch, paint = Pal.CarCyan, min = 9, max = 15, name = "Hatch_Cyan" },
            new TrafficDef { style = CarStyle.SUV, paint = Pal.CarSilver, min = 10, max = 16, name = "SUV_Silver" },
            new TrafficDef { style = CarStyle.SUV, paint = Pal.CarBlue, min = 10, max = 16, name = "SUV_Blue" },
            new TrafficDef { style = CarStyle.Taxi, paint = Pal.Taxi, min = 10, max = 16, name = "Taxi" },
            new TrafficDef { style = CarStyle.Police, paint = Pal.Police, min = 12, max = 18, name = "Police" },
            new TrafficDef { style = CarStyle.Van, paint = Pal.CarWhite, min = 9, max = 14, name = "Van_White" },
            new TrafficDef { style = CarStyle.Van, paint = Pal.CarOrange, min = 9, max = 14, name = "Van_Orange" },
            new TrafficDef { style = CarStyle.Truck, paint = Pal.CarRed, min = 8, max = 12, name = "Truck" },
            new TrafficDef { style = CarStyle.Bus, paint = Pal.Bus, min = 7, max = 11, name = "Bus" },
        };

        // pool composition: indices into Defs
        static readonly int[] PoolMix = { 0, 1, 2, 3, 4, 0, 1, 5, 6, 7, 5, 8, 9, 10, 10, 11, 12, 13, 12, 14, 14, 15, 15, 2 };

        // ------------------------------------------------------------------ prefabs
        public static void Prefabs(DGAssets a, System.Text.StringBuilder log)
        {
            var list = new List<GameObject>();
            foreach (var d in Defs) list.Add(MakeTraffic(d));
            a.trafficCars = list.ToArray();
            a.coin3D = MakeCoin();
            a.checkpointGate = MakeGate("CheckpointGate", Pal.Navy);
            log.Append("traffic prefabs ").Append(list.Count).Append("; ");
        }

        static GameObject MakeTraffic(TrafficDef def)
        {
            var root = new GameObject("Traffic_" + def.name);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            AssetGen.AddCarCollider(root, def.style);
            Transform body; Transform[] spin, steer; GameObject brake, rev, beams;
            AssetGen.DynamicCarVisual(root, def.style, def.paint, false, out body, out spin, out steer, out brake, out rev, out beams);
            Object.DestroyImmediate(rev);
            var d = AssetGen.Dims(def.style);
            float y = def.style == CarStyle.Bus || def.style == CarStyle.Truck || def.style == CarStyle.Van ? 0.95f : 0.62f;
            GameObject[] ind = new GameObject[2];
            for (int s = 0; s < 2; s++)
            {
                int side = s == 0 ? -1 : 1;
                var mb = new MeshBuilder();
                mb.Box(new Vector3(side * (d.width * 0.5f - 0.08f), y, d.length * 0.5f + 0.02f), new Vector3(0.16f, 0.1f, 0.05f), Pal.Indicator);
                mb.Box(new Vector3(side * (d.width * 0.5f - 0.08f), y + 0.12f, -d.length * 0.5f - 0.04f), new Vector3(0.16f, 0.1f, 0.05f), Pal.Indicator);
                mb.Box(new Vector3(side * (d.width * 0.5f + 0.01f), y, d.length * 0.5f - 0.5f), new Vector3(0.04f, 0.08f, 0.16f), Pal.Indicator);
                var go = AssetGen.NewGO(s == 0 ? "IndicatorLeft" : "IndicatorRight", body);
                AssetGen.AddMesh(go, AssetGen.SaveMesh(mb, "Indicator_" + def.style + "_" + s), AssetGen.Unlit);
                go.SetActive(false);
                ind[s] = go;
            }
            var tc = root.AddComponent<TrafficCar>();
            tc.length = d.length; tc.width = d.width; tc.wheelRadius = d.wheelR;
            tc.minSpeed = def.min; tc.maxSpeed = def.max;
            tc.wheels = spin;
            tc.brakeLights = brake; tc.indicatorLeft = ind[0]; tc.indicatorRight = ind[1]; tc.headlightBeams = beams;
            string path = AssetGen.PrefabDir + "/Traffic_" + def.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject MakeCoin()
        {
            var root = new GameObject("Coin");
            var vis = AssetGen.NewGO("Visual", root.transform);
            var mb = new MeshBuilder();
            mb.Cylinder(Vector3.zero, Vector3.forward, 0.5f, 0.5f, 0.12f, 14, Pal.GoldDark, Pal.Gold);
            mb.Cylinder(Vector3.zero, Vector3.forward, 0.3f, 0.3f, 0.16f, 10, Pal.Gold, Pal.GoldDark);
            AssetGen.AddMesh(vis, AssetGen.SaveMesh(mb, "Coin3D"), AssetGen.Palette);
            var bob = vis.AddComponent<Bob>();
            bob.amplitude = 0.12f; bob.speed = 3f; bob.spin = 160f;
            AssetGen.AddShadow(root.transform, 0.9f, 0.9f, -0.97f);
            string path = AssetGen.PrefabDir + "/Coin.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject MakeGate(string name, int checkColor)
        {
            var root = new GameObject(name);
            var mb = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                mb.Box(new Vector3(side * 8.6f, 3.2f, 0), new Vector3(0.5f, 6.4f, 0.5f), Pal.Steel);
                mb.Box(new Vector3(side * 8.6f, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), Pal.Concrete);
            }
            int cols = 28;
            float w = 17.2f / cols;
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < cols; c++)
                    mb.Box(new Vector3(-8.6f + w * (c + 0.5f), 5.5f + r * w, 0), new Vector3(w, w, 0.14f), (r + c) % 2 == 0 ? checkColor : Pal.White);
            var vis = AssetGen.NewGO("Arch", root.transform);
            AssetGen.AddMesh(vis, AssetGen.SaveMesh(mb, name), AssetGen.Palette);
            string path = AssetGen.PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ road meshes
        static void LaneLines(MeshBuilder mb, float z0, float z1)
        {
            const float y = 0.012f;
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Stripe(new Vector3(s * 0.14f, 0, z0), new Vector3(s * 0.14f, 0, z1), 0.1f, y, Pal.LineYellow);
                mb.Stripe(new Vector3(s * 6.75f, 0, z0), new Vector3(s * 6.75f, 0, z1), 0.14f, y, Pal.LineWhite);
                for (float z = -25f; z < 25f; z += 10f)
                {
                    float a = Mathf.Max(z, z0), b = Mathf.Min(z + 4f, z1);
                    if (b > a) mb.Stripe(new Vector3(s * 3.5f, 0, a), new Vector3(s * 3.5f, 0, b), 0.13f, y, Pal.LineWhite);
                }
            }
        }

        static void Sidewalk(MeshBuilder mb, int side, float z0, float z1)
        {
            float len = z1 - z0, zc = (z0 + z1) * 0.5f;
            mb.Box(new Vector3(side * 9.1f, 0.09f, zc), new Vector3(3.8f, 0.18f, len), Pal.Sidewalk);
            mb.Box(new Vector3(side * 7.1f, 0.1f, zc), new Vector3(0.2f, 0.2f, len), Pal.Concrete);
        }

        static Mesh StreetMesh()
        {
            var mb = new MeshBuilder();
            mb.Ground(new Vector3(0, 0, 0), new Vector2(14f, ChunkLength), Pal.Asphalt);
            LaneLines(mb, -25f, 25f);
            for (int side = -1; side <= 1; side += 2)
            {
                Sidewalk(mb, side, -25f, 25f);
                mb.Ground(new Vector3(side * 36f, -0.01f, 0), new Vector2(50f, ChunkLength), Pal.Concrete);
                SceneKit.LampPost(mb, new Vector3(side * 7.9f, 0.18f, -12.5f), side > 0 ? -90f : 90f);
                SceneKit.LampPost(mb, new Vector3(side * 7.9f, 0.18f, 12.5f), side > 0 ? -90f : 90f);
                SceneKit.Tree(mb, new Vector3(side * 10.2f, 0.18f, 0f), 0.85f, side > 0 ? 1 : 2);
                mb.Box(new Vector3(side * 10.2f, 0.25f, 0f), new Vector3(1.4f, 0.14f, 1.4f), Pal.Dirt);
            }
            return AssetGen.SaveMesh(mb, "City_Street");
        }

        static Mesh CrossingMesh()
        {
            var mb = new MeshBuilder();
            mb.Ground(new Vector3(0, 0, 0), new Vector2(14f, ChunkLength), Pal.Asphalt);
            mb.Ground(new Vector3(-33.5f, 0, 0), new Vector2(53f, 14f), Pal.Asphalt);
            mb.Ground(new Vector3(33.5f, 0, 0), new Vector2(53f, 14f), Pal.Asphalt);
            LaneLines(mb, -25f, -11f);
            LaneLines(mb, 11f, 25f);
            // zebra crossings
            for (int s = -1; s <= 1; s += 2)
                for (float x = -6.5f; x < 6.6f; x += 1.0f)
                    mb.Stripe(new Vector3(x, 0, s * 8.0f), new Vector3(x, 0, s * 10.6f), 0.5f, 0.012f, Pal.LineWhite);
            // cross street lines
            for (int side = -1; side <= 1; side += 2)
                for (float x = 12f; x < 58f; x += 10f)
                    mb.Stripe(new Vector3(side * x, 0, 0), new Vector3(side * (x + 4f), 0, 0), 0.13f, 0.012f, Pal.LineWhite);
            for (int side = -1; side <= 1; side += 2)
            {
                Sidewalk(mb, side, -25f, -7f);
                Sidewalk(mb, side, 7f, 25f);
                // cross street sidewalks
                for (int zs = -1; zs <= 1; zs += 2)
                {
                    mb.Box(new Vector3(side * 35f, 0.09f, zs * 9f), new Vector3(48f, 0.18f, 4f), Pal.Sidewalk);
                    mb.Ground(new Vector3(side * 36f, -0.01f, zs * 18f), new Vector2(50f, 14f), Pal.Concrete);
                }
                // "road closed" barriers across the side street
                for (int k = 0; k < 4; k++)
                {
                    float z = -5.25f + k * 3.5f;
                    mb.Box(new Vector3(side * 9.2f, 0.45f, z), new Vector3(0.3f, 0.9f, 2.8f), Pal.BarrierWhite);
                    mb.Box(new Vector3(side * 9.2f, 0.75f, z), new Vector3(0.32f, 0.25f, 2.82f), Pal.BarrierRed);
                }
                // traffic light (always green - just decoration)
                Vector3 p = new Vector3(side * 7.9f, 0.18f, side * -8.6f);
                mb.Cylinder(p + new Vector3(0, 2.2f, 0), Vector3.up, 0.09f, 0.09f, 4.4f, 6, Pal.Dark, Pal.Dark, false);
                mb.Box(p + new Vector3(0, 4.6f, 0), new Vector3(0.45f, 1.3f, 0.45f), Pal.Dark);
                mb.Box(p + new Vector3(0, 5.0f, side * -0.24f), new Vector3(0.26f, 0.26f, 0.04f), Pal.MetalDark);
                mb.Box(p + new Vector3(0, 4.6f, side * -0.24f), new Vector3(0.26f, 0.26f, 0.04f), Pal.MetalDark);
                mb.Box(p + new Vector3(0, 4.2f, side * -0.24f), new Vector3(0.26f, 0.26f, 0.04f), Pal.MarkGreen);
                SceneKit.LampPost(mb, new Vector3(side * 7.9f, 0.18f, side * 18f), side > 0 ? -90f : 90f);
            }
            return AssetGen.SaveMesh(mb, "City_Crossing");
        }

        /// <summary>Right-hand roadside block (x from ~12 outwards). The left side uses the same mesh rotated 180°.</summary>
        static Mesh SideBlock(int variant, bool gap, System.Random rng)
        {
            var mb = new MeshBuilder();
            bool park = !gap && variant >= 6;
            if (park)
            {
                mb.Ground(new Vector3(30f, 0.02f, 0), new Vector2(38f, ChunkLength), Pal.Grass);
                for (int i = 0; i < 18; i++)
                    mb.Box(new Vector3(11.5f, 0.35f, -24f + i * 2.8f), new Vector3(0.12f, 0.7f, 0.12f), Pal.Wood);
                mb.Box(new Vector3(11.5f, 0.55f, 0), new Vector3(0.08f, 0.08f, ChunkLength), Pal.Wood);
                for (int i = 0; i < 9; i++)
                    SceneKit.Tree(mb, new Vector3(15f + (float)rng.NextDouble() * 26f, 0.02f, -22f + (float)rng.NextDouble() * 44f), 1.0f + (float)rng.NextDouble() * 0.8f, rng.Next(3));
                mb.Box(new Vector3(13.5f, 0.45f, 6f), new Vector3(0.6f, 0.12f, 2.2f), Pal.Wood);
                mb.Box(new Vector3(13.5f, 0.2f, 6f), new Vector3(0.5f, 0.4f, 0.12f), Pal.MetalDark);
                mb.Ground(new Vector3(16f, 0.03f, -8f), new Vector2(4f, 30f), Pal.Sand);
                return AssetGen.SaveMesh(mb, "City_Park_" + variant);
            }
            float z = -25f;
            bool downtown = variant % 3 == 0;
            while (z < 24f)
            {
                float w = 9f + (float)rng.NextDouble() * 8f;
                if (z + w > 25f) w = 25f - z;
                if (w < 4f) break;
                if (gap && z < 9f && z + w > -9f)
                {
                    if (z < -9f && -9f - z >= 5f) w = -9f - z;
                    else { z = 9f; continue; }
                }
                float depth = 10f + (float)rng.NextDouble() * 8f;
                float x0 = 12.2f + (float)rng.NextDouble() * 1.5f;
                float h = downtown ? 14f + (float)rng.NextDouble() * 30f : 7f + (float)rng.NextDouble() * 18f;
                int col = Pal.BuildingFirst + rng.Next(Pal.BuildingCount);
                SceneKit.Building(mb, new Vector3(x0 + depth * 0.5f, 0, z + w * 0.5f), depth, w - 0.6f, h, col, rng);
                // shop awning + door facing the road
                int aw = new[] { Pal.CarRed, Pal.CarBlue, Pal.CarGreen, Pal.CarOrange, Pal.CarCyan }[rng.Next(5)];
                mb.Box(new Vector3(x0 - 0.5f, 3.1f, z + w * 0.5f), new Vector3(1.0f, 0.14f, (w - 0.6f) * 0.7f), aw);
                mb.Box(new Vector3(x0 - 0.04f, 1.2f, z + w * 0.5f), new Vector3(0.08f, 2.4f, 1.4f), Pal.Door);
                z += w;
            }
            return AssetGen.SaveMesh(mb, (gap ? "City_BlockGap_" : "City_Block_") + variant);
        }

        static RoadChunk MakeChunk(Transform parent, string name, RoadChunk.Kind kind, Mesh road, Mesh side)
        {
            var go = AssetGen.NewGO(name, parent);
            var rc = go.AddComponent<RoadChunk>();
            rc.kind = kind;
            var r = AssetGen.NewGO("Road", go.transform);
            AssetGen.AddMesh(r, road, AssetGen.Palette);
            var right = AssetGen.NewGO("RightSide", go.transform);
            AssetGen.AddMesh(right, side, AssetGen.Palette);
            var left = AssetGen.NewGO("LeftSide", go.transform);
            left.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            AssetGen.AddMesh(left, side, AssetGen.Palette);
            rc.rightSide = right.GetComponent<MeshFilter>();
            rc.leftSide = left.GetComponent<MeshFilter>();
            for (int s = -1; s <= 1; s += 2)
            {
                var k = AssetGen.NewGO(s < 0 ? "KerbL" : "KerbR", go.transform);
                k.transform.localPosition = new Vector3(s * 7.7f, 1f, 0);
                var bc = k.AddComponent<BoxCollider>();
                bc.size = new Vector3(1f, 2f, ChunkLength + 0.2f);
            }
            return rc;
        }

        // ------------------------------------------------------------------ scene
        public static string Build(DGAssets a)
        {
            var scene = SceneKit.NewScene();
            var sky = new Color(0.58f, 0.76f, 0.92f);
            SceneKit.Lighting(new Color(0.8f, 0.86f, 0.98f), new Color(0.64f, 0.66f, 0.7f), new Color(0.35f, 0.35f, 0.34f), new Color(0.74f, 0.83f, 0.93f), 90f, 280f);
            var sun = SceneKit.Sun(new Vector3(42f, -28f, 0f), new Color(1f, 0.95f, 0.86f), 1.15f);
            var cam = SceneKit.MainCamera(sky, 320f, 60f);

            // road pool
            var rng = new System.Random(2024);
            var street = StreetMesh();
            var crossing = CrossingMesh();
            var blocks = new List<Mesh>();
            for (int i = 0; i < 8; i++) blocks.Add(SideBlock(i, false, rng));
            var gapBlocks = new List<Mesh>();
            for (int i = 0; i < 3; i++) gapBlocks.Add(SideBlock(i, true, rng));
            var roadRoot = AssetGen.NewGO("Road", null);
            var streets = new List<RoadChunk>();
            for (int i = 0; i < 9; i++)
            {
                var c = MakeChunk(roadRoot.transform, "Street " + i, RoadChunk.Kind.Street, street, blocks[i % blocks.Count]);
                c.transform.position = new Vector3(0, 0, -25f + i * ChunkLength);
                streets.Add(c);
            }
            var crossings = new List<RoadChunk>();
            for (int i = 0; i < 2; i++)
            {
                var c = MakeChunk(roadRoot.transform, "Crossing " + i, RoadChunk.Kind.Crossing, crossing, gapBlocks[i % gapBlocks.Count]);
                c.transform.position = new Vector3(0, 0, 500f + i * ChunkLength);
                c.gameObject.SetActive(false);
                crossings.Add(c);
            }
            var streamer = roadRoot.AddComponent<RoadStreamer>();
            streamer.streets = streets.ToArray();
            streamer.crossings = crossings.ToArray();
            streamer.sideBlocks = blocks.ToArray();
            streamer.crossingBlocks = gapBlocks.ToArray();
            streamer.chunkLength = ChunkLength;

            // player
            var carGo = (GameObject)PrefabUtility.InstantiatePrefab(a.playerCar);
            carGo.transform.position = new Vector3(1.75f, 0, 0);
            var car = carGo.GetComponent<CarController>();
            car.maxForwardSpeed = 36f; car.maxReverseSpeed = 7f; car.acceleration = 6.5f; car.reverseAcceleration = 4f;
            car.brakeDeceleration = 16f; car.coastDeceleration = 1.0f; car.drag = 0.0004f;
            car.maxSteerAngle = 34f; car.highSpeedSteerAngle = 5f; car.steerRate = 2.4f; car.steerReturnRate = 3.6f;
            car.lateralGrip = 24f; car.yawResponse = 10f;
            streamer.player = carGo.transform;

            var follow = cam.gameObject.AddComponent<FollowCamera3D>();
            follow.target = carGo.transform; follow.car = car; follow.allowTop = false;
            follow.distance = 6.4f; follow.height = 2.5f; follow.lookAhead = 4f; follow.lookHeight = 1.0f;
            follow.farDistance = 10.5f; follow.farHeight = 4.6f;
            follow.fov = 60f; follow.fovAtSpeed = 69f; follow.fovSpeed = 36f;
            cam.transform.position = new Vector3(1.75f, 2.5f, -6.4f);
            cam.transform.LookAt(new Vector3(1.75f, 1f, 4f));

            // traffic pool
            var trafficRoot = AssetGen.NewGO("Traffic", null);
            var pool = new List<TrafficCar>();
            for (int i = 0; i < PoolMix.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(a.trafficCars[PoolMix[i]], trafficRoot.transform);
                go.transform.position = new Vector3(i % 2 == 0 ? 1.75f : -1.75f, 0, 30f + i * 14f);
                if (i % 2 == 1) go.transform.rotation = Quaternion.Euler(0, 180f, 0);
                pool.Add(go.GetComponent<TrafficCar>());
            }
            var traffic = trafficRoot.AddComponent<TrafficSystem>();
            traffic.player = car;
            traffic.pool = pool.ToArray();

            // coins & gates
            var coinRoot = AssetGen.NewGO("Coins", null);
            var coins = new List<Transform>();
            for (int i = 0; i < 40; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(a.coin3D, coinRoot.transform);
                go.transform.position = new Vector3(5.25f, 1f, 40f + i * 4f);
                go.SetActive(i < 5);
                coins.Add(go.transform);
            }
            var gate = (GameObject)PrefabUtility.InstantiatePrefab(a.checkpointGate);
            gate.name = "Checkpoint Gate";
            gate.transform.position = new Vector3(0, 0, 700f);
            var finish = (GameObject)PrefabUtility.InstantiatePrefab(MakeGate("FinishGate", Pal.Black));
            finish.name = "Finish Gate";
            finish.transform.position = new Vector3(0, 0, 1200f);

            var canvas = SceneKit.UI(a);
            var touch = TouchControls.Build(canvas.transform, a, true, true, true, true);
            var hud = HUD.Build(canvas.transform, a, HudParts.Timer | HudParts.Speed | HudParts.Distance | HudParts.Bar | HudParts.Objective, "CAR", a.wrench);
            touch.transform.SetAsFirstSibling();

            var gameGo = new GameObject("CityGame");
            var game = gameGo.AddComponent<CityGame>();
            game.car = car;
            game.carInput = carGo.GetComponent<CarPlayerInput>();
            game.carVisuals = carGo.GetComponent<CarVisuals>();
            game.follow = follow;
            game.road = streamer;
            game.traffic = traffic;
            game.coins = coins.ToArray();
            game.checkpointGate = gate.transform;
            game.finishGate = finish.transform;
            game.sun = sun;
            game.hud = hud;
            game.touch = touch;
            game.mainCamera = cam;

            SceneKit.Save(scene, GameFlow.CityScene);
            return "city scene: " + pool.Count + " traffic cars";
        }
    }
}
