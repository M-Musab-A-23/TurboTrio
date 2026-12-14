using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DriveGame.EditorTools
{
    /// <summary>Builds the Hill Climb mode: the three 2D-physics vehicles, fuel can, and the DG_HillClimb scene.</summary>
    public static class HillBuilder
    {
        // ------------------------------------------------------------------ vehicles
        struct Look
        {
            public float wheelY, wheelWidth, bodyLift;
            public bool bigTyres, buggy;
        }

        static Look LookFor(int i)
        {
            switch (i)
            {
                case 1: return new Look { wheelY = -0.95f, wheelWidth = 0.62f, bodyLift = 0.35f, bigTyres = true };
                case 2: return new Look { wheelY = -0.42f, wheelWidth = 0.34f, bodyLift = 0f, buggy = true };
                default: return new Look { wheelY = -0.5f, wheelWidth = 0.38f, bodyLift = 0f };
            }
        }

        static Vector2[] Inset(Vector2[] poly, float d)
        {
            var c = Vector2.zero;
            foreach (var p in poly) c += p;
            c /= poly.Length;
            var o = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++) o[i] = Vector2.MoveTowards(poly[i], c, d);
            return o;
        }

        static void Driver(MeshBuilder mb, Vector3 seat)
        {
            // torso, arms, head with helmet and visor
            mb.Box(seat + new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.62f, 0.42f), Pal.Shirt);
            mb.Box(seat + new Vector3(0.32f, 0.38f, 0.18f), new Vector3(0.55f, 0.13f, 0.13f), Pal.Shirt);
            mb.Box(seat + new Vector3(0.32f, 0.38f, -0.18f), new Vector3(0.55f, 0.13f, 0.13f), Pal.Shirt);
            mb.Sphere(seat + new Vector3(0.02f, 0.86f, 0), 0.25f, 8, 6, Pal.Skin);
            mb.Sphere(seat + new Vector3(-0.02f, 0.93f, 0), 0.27f, 8, 4, Pal.Helmet);
            mb.Box(seat + new Vector3(0.2f, 0.88f, 0), new Vector3(0.12f, 0.12f, 0.36f), Pal.Glass);
            mb.Box(seat + new Vector3(0, -0.02f, 0), new Vector3(0.6f, 0.12f, 0.5f), Pal.Dark);
        }

        static GameObject MakeVehicle(int index, HillVehicleDef def)
        {
            var look = LookFor(index);
            float r = def.wheelRadius, hb = def.wheelBase * 0.5f;
            var root = new GameObject("Vehicle_" + def.name.Replace(" ", ""));
            var hv = root.AddComponent<HillVehicle>();
            hv.vehicleIndex = index;

            // chassis
            var chassisGo = AssetGen.NewGO("Chassis", root.transform);
            var crb = chassisGo.AddComponent<Rigidbody2D>();
            crb.mass = def.chassisMass;
            crb.interpolation = RigidbodyInterpolation2D.Interpolate;
            crb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            float lift = look.bodyLift;
            var poly = chassisGo.AddComponent<PolygonCollider2D>();
            if (look.buggy)
                poly.points = new[] { new Vector2(-hb - 0.45f, -0.15f), new Vector2(hb + 0.55f, -0.15f), new Vector2(hb + 0.6f, 0.15f), new Vector2(-hb - 0.4f, 0.3f) };
            else
                poly.points = new[] { new Vector2(-hb - 0.5f, -0.28f + lift), new Vector2(hb + 0.55f, -0.28f + lift), new Vector2(hb + 0.62f, 0.16f + lift), new Vector2(hb - 0.1f, 0.38f + lift), new Vector2(-hb - 0.45f, 0.36f + lift) };
            crb.centerOfMass = new Vector2(0.05f, -0.25f + lift * 0.5f);

            // body mesh
            var mb = new MeshBuilder();
            int paint = def.paint;
            if (look.buggy)
            {
                var tub = new[] { new Vector2(-hb - 0.38f, -0.15f), new Vector2(hb + 0.45f, -0.15f), new Vector2(hb + 0.62f, -0.04f), new Vector2(hb + 0.55f, 0.13f), new Vector2(hb + 0.1f, 0.2f), new Vector2(-hb - 0.3f, 0.3f), new Vector2(-hb - 0.45f, 0.14f) };
                mb.Prism(tub, -0.52f, 0.52f, paint, paint);
                mb.Prism(Inset(tub, 0.05f), -0.6f, 0.6f, paint, paint);
                // tube frame
                foreach (float z in new[] { -0.55f, 0.55f })
                {
                    mb.Box(new Vector3(-0.55f, 0.75f, z), new Vector3(0.08f, 0.95f, 0.08f), Pal.Dark);
                    mb.Box(new Vector3(0.25f, 0.82f, z), new Vector3(0.08f, 0.08f, 0.08f), Pal.Dark);
                    mb.SetTransform(new Vector3(0.0f, 1.0f, z), Quaternion.Euler(0, 0, -28f));
                    mb.Box(Vector3.zero, new Vector3(1.25f, 0.08f, 0.08f), Pal.Dark);
                    mb.ResetTransform();
                    mb.SetTransform(new Vector3(0.75f, 0.45f, z), Quaternion.Euler(0, 0, 40f));
                    mb.Box(Vector3.zero, new Vector3(0.9f, 0.08f, 0.08f), Pal.Dark);
                    mb.ResetTransform();
                }
                mb.Box(new Vector3(-0.55f, 1.22f, 0), new Vector3(0.08f, 0.08f, 1.18f), Pal.Dark);
                mb.Box(new Vector3(-hb - 0.35f, 0.5f, 0), new Vector3(0.12f, 0.6f, 1.0f), Pal.Dark);
                mb.Box(new Vector3(-hb - 0.45f, 0.82f, 0), new Vector3(0.5f, 0.06f, 1.3f), paint);
                mb.Box(new Vector3(hb + 0.58f, 0.05f, 0), new Vector3(0.12f, 0.12f, 1.2f), Pal.Steel);
                Driver(mb, new Vector3(-0.35f, 0.18f, 0));
            }
            else
            {
                var shell = new[] { new Vector2(-hb - 0.42f, -0.28f + lift), new Vector2(hb + 0.46f, -0.28f + lift), new Vector2(hb + 0.6f, -0.16f + lift), new Vector2(hb + 0.63f, 0.14f + lift),
                                    new Vector2(hb + 0.52f, 0.34f + lift), new Vector2(hb + 0.2f, 0.45f + lift), new Vector2(hb - 0.3f, 0.5f + lift), new Vector2(hb - 0.42f, 0.38f + lift),
                                    new Vector2(-hb - 0.36f, 0.37f + lift), new Vector2(-hb - 0.5f, 0.26f + lift), new Vector2(-hb - 0.53f, -0.14f + lift) };
                mb.Prism(shell, -0.72f, 0.72f, paint, paint);
                mb.Prism(Inset(shell, 0.06f), -0.8f, 0.8f, paint, paint);                                                     // stepped sides read as rounded
                mb.Box(new Vector3(hb + 0.62f, 0.0f + lift, 0), new Vector3(0.1f, 0.3f, 1.2f), Pal.Dark);                     // grille
                mb.Box(new Vector3(hb + 0.66f, 0.12f + lift, 0.55f), new Vector3(0.06f, 0.14f, 0.24f), Pal.Headlight);
                mb.Box(new Vector3(hb + 0.66f, 0.12f + lift, -0.55f), new Vector3(0.06f, 0.14f, 0.24f), Pal.Headlight);
                mb.Box(new Vector3(-hb - 0.52f, 0.1f + lift, 0.55f), new Vector3(0.06f, 0.16f, 0.2f), Pal.Taillight);
                mb.Box(new Vector3(-hb - 0.52f, 0.1f + lift, -0.55f), new Vector3(0.06f, 0.16f, 0.2f), Pal.Taillight);
                mb.Box(new Vector3(hb + 0.7f, -0.25f + lift, 0), new Vector3(0.14f, 0.16f, 1.75f), Pal.Steel);               // bumpers
                mb.Box(new Vector3(-hb - 0.55f, -0.22f + lift, 0), new Vector3(0.14f, 0.16f, 1.75f), Pal.Steel);
                // windscreen frame + roll bar
                mb.SetTransform(new Vector3(0.42f, 0.78f + lift, 0), Quaternion.Euler(0, 0, -20f));
                mb.Box(Vector3.zero, new Vector3(0.08f, 0.75f, 1.6f), Pal.Glass);
                mb.ResetTransform();
                foreach (float z in new[] { -0.78f, 0.78f })
                {
                    mb.Box(new Vector3(-0.85f, 0.85f + lift, z), new Vector3(0.1f, 1.0f, 0.1f), Pal.Dark);
                }
                mb.Box(new Vector3(-0.85f, 1.35f + lift, 0), new Vector3(0.1f, 0.1f, 1.66f), Pal.Dark);
                // wheel arches
                foreach (float x in new[] { -hb, hb })
                    for (int k = 0; k < 7; k++)
                    {
                        float ang = (30f + k * 20f) * Mathf.Deg2Rad, rad = r + (look.bigTyres ? 0.14f : 0.12f);
                        mb.SetTransform(new Vector3(x + Mathf.Cos(ang) * rad, look.wheelY + Mathf.Sin(ang) * rad, 0f), Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f));
                        mb.Box(Vector3.zero, new Vector3(rad * 0.37f, 0.09f, 1.92f), Pal.Dark);
                        mb.ResetTransform();
                    }
                if (look.bigTyres)
                {
                    // suspension struts
                    foreach (float x in new[] { -hb, hb })
                        foreach (float z in new[] { -0.6f, 0.6f })
                            mb.Box(new Vector3(x, (look.wheelY + lift) * 0.5f - 0.1f, z), new Vector3(0.12f, Mathf.Abs(look.wheelY - lift) + 0.2f, 0.12f), Pal.Steel);
                }
                Driver(mb, new Vector3(-0.3f, 0.32f + lift, 0));
            }
            var body = AssetGen.NewGO("Body", chassisGo.transform);
            AssetGen.AddMesh(body, AssetGen.SaveMesh(mb, "HillBody_" + index), AssetGen.CarGloss);

            // head sensor
            var headGo = AssetGen.NewGO("Head", chassisGo.transform);
            headGo.transform.localPosition = look.buggy ? new Vector3(-0.33f, 1.07f, 0) : new Vector3(-0.28f, 1.2f + lift, 0);
            var hc = headGo.AddComponent<CircleCollider2D>();
            hc.radius = 0.3f;
            hc.isTrigger = true;
            var sensor = headGo.AddComponent<HeadSensor>();

            // wheels
            var wmb = new MeshBuilder();
            float ww = look.wheelWidth;
            CarMesh.Wheel(wmb, r, ww);   // built along X; the child object is turned to face the camera
            int treads = look.bigTyres ? 16 : 12;
            for (int i = 0; i < treads; i++)
            {
                wmb.SetTransform(Vector3.zero, Quaternion.Euler(i * 360f / treads, 0f, 0f));
                wmb.Box(new Vector3(0f, r - 0.01f, 0f), new Vector3(ww * (look.bigTyres ? 0.98f : 0.7f), look.bigTyres ? 0.08f : 0.035f, r * 0.17f), Pal.Tire);
                wmb.ResetTransform();
            }
            var wheelMesh = AssetGen.SaveMesh(wmb, "HillWheel_" + index);

            Rigidbody2D[] wrb = new Rigidbody2D[2];
            CircleCollider2D[] wcol = new CircleCollider2D[2];
            for (int k = 0; k < 2; k++)
            {
                var w = AssetGen.NewGO(k == 0 ? "WheelRear" : "WheelFront", root.transform);
                w.transform.localPosition = new Vector3(k == 0 ? -hb : hb, look.wheelY, 0);
                var rb = w.AddComponent<Rigidbody2D>();
                rb.mass = def.wheelMass;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var cc = w.AddComponent<CircleCollider2D>();
                cc.radius = r;
                var vis = AssetGen.NewGO("Tyre", w.transform);
                AssetGen.AddMesh(vis, wheelMesh, AssetGen.CarGloss);
                vis.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                // wheels stick out past the body on both sides
                wrb[k] = rb; wcol[k] = cc;

                var j = chassisGo.AddComponent<WheelJoint2D>();
                j.connectedBody = rb;
                j.autoConfigureConnectedAnchor = false;
                j.anchor = new Vector2(k == 0 ? -hb : hb, look.wheelY);
                j.connectedAnchor = Vector2.zero;
                j.enableCollision = false;
                var s = j.suspension;
                s.frequency = def.suspFreq; s.dampingRatio = def.suspDamping; s.angle = 90f;
                j.suspension = s;
                j.useMotor = false;
                if (k == 0) hv.rearJoint = j; else hv.frontJoint = j;
            }

            hv.chassis = crb;
            hv.rearWheel = wrb[0]; hv.frontWheel = wrb[1];
            hv.rearCollider = wcol[0]; hv.frontCollider = wcol[1];
            hv.bodyCollider = poly;
            hv.head = sensor;
            string path = AssetGen.PrefabDir + "/" + root.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject MakeFuelCan()
        {
            var root = new GameObject("FuelCan");
            var vis = AssetGen.NewGO("Visual", root.transform);
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 0, 0), new Vector3(0.62f, 0.8f, 0.3f), Pal.FuelRed);
            mb.Box(new Vector3(-0.08f, 0.47f, 0), new Vector3(0.32f, 0.12f, 0.12f), Pal.Dark);
            mb.Box(new Vector3(0.22f, 0.5f, 0), new Vector3(0.12f, 0.22f, 0.12f), Pal.Steel);
            mb.Box(new Vector3(0, 0, -0.16f), new Vector3(0.36f, 0.08f, 0.02f), Pal.White);
            mb.Box(new Vector3(0, 0, -0.16f), new Vector3(0.08f, 0.36f, 0.02f), Pal.White);
            AssetGen.AddMesh(vis, AssetGen.SaveMesh(mb, "FuelCan"), AssetGen.Palette);
            var bob = vis.AddComponent<Bob>();
            bob.amplitude = 0.15f; bob.speed = 2.5f; bob.spin = 90f;
            string path = AssetGen.PrefabDir + "/FuelCan.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static void Prefabs(DGAssets a, System.Text.StringBuilder log)
        {
            var list = new List<GameObject>();
            for (int i = 0; i < GameData.Vehicles.Length; i++) list.Add(MakeVehicle(i, GameData.Vehicles[i]));
            a.hillVehicles = list.ToArray();
            a.fuelCan = MakeFuelCan();
            a.coinHill = a.coin3D;
            log.Append("hill vehicles ").Append(list.Count).Append("; ");
        }

        // ------------------------------------------------------------------ scene
        public static string Build(DGAssets a)
        {
            var scene = SceneKit.NewScene();
            var st = GameData.Stages[0];
            SceneKit.Lighting(new Color(0.82f, 0.88f, 0.98f), new Color(0.66f, 0.7f, 0.74f), new Color(0.4f, 0.38f, 0.34f), st.fog, 45f, 150f);
            var sun = SceneKit.Sun(new Vector3(32f, 18f, 0f), new Color(1f, 0.96f, 0.9f), 1.1f);
            var cam = SceneKit.MainCamera(st.sky, 260f, 50f);
            cam.transform.position = new Vector3(6f, 2f, -13f);
            cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);

            // terrain chunks
            var terrRoot = AssetGen.NewGO("Terrain", null);
            var chunkList = new List<MeshFilter>();
            for (int i = 0; i < 7; i++)
            {
                var go = AssetGen.NewGO("Chunk " + i, terrRoot.transform);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = AssetGen.Palette;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                go.AddComponent<EdgeCollider2D>();
                go.AddComponent<HillGround>();
                chunkList.Add(mf);
            }
            var terrain = terrRoot.AddComponent<HillTerrain>();
            terrain.chunks = chunkList.ToArray();

            // vehicles (all three in the scene; the game enables the one picked in the garage)
            var vehRoot = AssetGen.NewGO("Vehicles", null);
            var vehicles = new List<HillVehicle>();
            for (int i = 0; i < a.hillVehicles.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(a.hillVehicles[i], vehRoot.transform);
                go.transform.position = new Vector3(4f, GameData.Vehicles[i].wheelRadius + 0.9f, 0f);
                go.SetActive(i == 0);
                vehicles.Add(go.GetComponent<HillVehicle>());
            }
            terrain.target = vehicles[0].chassis.transform;

            // edit-time preview of the first hills (the game regenerates them at start)
            terrain.Begin(st, 11.3f);
            for (int i = 0; i < chunkList.Count; i++)
            {
                var m = chunkList[i].sharedMesh;
                if (m == null) continue;
                var copy = Object.Instantiate(m);
                chunkList[i].sharedMesh = AssetGen.SaveMesh(copy, "HillPreview_" + i);
                chunkList[i].GetComponent<EdgeCollider2D>().sharedMaterial = null;
            }

            // pickups
            var pickRoot = AssetGen.NewGO("Pickups", null);
            var coins = new List<Transform>();
            for (int i = 0; i < 70; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(a.coinHill, pickRoot.transform);
                go.transform.position = new Vector3(20f + i * 1.6f, 2f, 0f);
                var sh = go.transform.Find("Shadow");
                if (sh != null) sh.gameObject.SetActive(false);
                go.SetActive(false);
                coins.Add(go.transform);
            }
            var cans = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(a.fuelCan, pickRoot.transform);
                go.transform.position = new Vector3(30f + i * 5f, 2f, 0f);
                go.SetActive(false);
                cans.Add(go.transform);
            }

            // sky dressing
            var sky = AssetGen.NewGO("Sky", null);
            sky.transform.position = new Vector3(0, 0, 0);
            var clouds = AssetGen.NewGO("Clouds", sky.transform);
            var cmb = new MeshBuilder();
            var rng = new System.Random(77);
            for (int i = 0; i < 14; i++)
            {
                Vector3 c = new Vector3(-120f + i * 22f + (float)rng.NextDouble() * 10f, 16f + (float)rng.NextDouble() * 14f, 60f + (float)rng.NextDouble() * 40f);
                for (int k = 0; k < 4; k++)
                    cmb.Sphere(c + new Vector3(k * 2.2f - 3.3f, (k % 2) * 1.0f, 0), 2.2f + (float)rng.NextDouble() * 1.4f, 7, 4, Pal.Cloud);
            }
            AssetGen.AddMesh(clouds, AssetGen.SaveMesh(cmb, "HillClouds"), AssetGen.Unlit);
            var stars = AssetGen.NewGO("Stars", sky.transform);
            var smb = new MeshBuilder();
            for (int i = 0; i < 260; i++)
            {
                Vector3 p = new Vector3(-200f + (float)rng.NextDouble() * 400f, -20f + (float)rng.NextDouble() * 140f, 160f);
                float s = 0.2f + (float)rng.NextDouble() * 0.45f;
                smb.Quad(p + new Vector3(-s, -s, 0), p + new Vector3(s, -s, 0), p + new Vector3(s, s, 0), p + new Vector3(-s, s, 0), Vector3.back, Pal.PureWhite);
            }
            smb.Sphere(new Vector3(60f, 70f, 150f), 9f, 12, 8, Pal.Snow);
            AssetGen.AddMesh(stars, AssetGen.SaveMesh(smb, "HillStars"), AssetGen.Unlit);
            stars.SetActive(false);

            var hillCam = cam.gameObject.AddComponent<HillCamera>();
            hillCam.target = vehicles[0].chassis;
            hillCam.background = sky.transform;
            hillCam.nearDistance = 10f; hillCam.farDistance = 17f; hillCam.height = 1.5f; hillCam.lookAhead = 4f;

            var canvas = SceneKit.UI(a);
            var touch = TouchControls.Build(canvas.transform, a, false, false, false, false);
            var hud = HUD.Build(canvas.transform, a, HudParts.Speed | HudParts.Distance | HudParts.Bar | HudParts.Objective, "FUEL", a.fuel);
            touch.transform.SetAsFirstSibling();
            // in Hill Climb the brake pedal sits on the left, the gas pedal on the right (like the classic games)
            var brt = (RectTransform)touch.brake.transform;
            UIKit.Set(brt, UIKit.BL, new Vector2(60, 50), new Vector2(240, 210));

            var gameGo = new GameObject("HillGame");
            var game = gameGo.AddComponent<HillGame>();
            game.terrain = terrain;
            game.cam = hillCam;
            game.vehicles = vehicles.ToArray();
            game.coins = coins.ToArray();
            game.fuelCans = cans.ToArray();
            game.sun = sun;
            game.clouds = clouds;
            game.stars = stars;
            game.hud = hud;
            game.touch = touch;
            game.mainCamera = cam;

            SceneKit.Save(scene, GameFlow.HillScene);
            return "hill scene: " + vehicles.Count + " vehicles";
        }
    }
}
