using UnityEditor;
using UnityEngine;

namespace DriveGame.EditorTools
{
    /// <summary>Builds DG_Menu: a small night-time showroom with the player's car on a turntable, plus the menu UI.</summary>
    public static class MenuBuilder
    {
        public static string Build(DGAssets a)
        {
            var scene = SceneKit.NewScene();
            var bg = new Color(0.16f, 0.22f, 0.34f);
            SceneKit.Lighting(new Color(0.7f, 0.76f, 0.92f), new Color(0.5f, 0.52f, 0.62f), new Color(0.26f, 0.26f, 0.3f), bg, 25f, 95f);
            SceneKit.Sun(new Vector3(36f, 28f, 0f), new Color(1f, 0.94f, 0.85f), 1.2f);
            var cam = SceneKit.MainCamera(bg, 140f, 42f);
            cam.transform.position = new Vector3(-1.0f, 2.0f, -8.6f);
            cam.transform.LookAt(new Vector3(-2.4f, -0.9f, 0f));

            var env = AssetGen.NewGO("Showroom", null);
            var mb = new MeshBuilder();
            mb.Ground(Vector3.zero, new Vector2(200f, 200f), Pal.AsphaltDark);
            for (int i = -6; i <= 6; i++)
            {
                mb.Stripe(new Vector3(i * 4f, 0, -40f), new Vector3(i * 4f, 0, 40f), 0.06f, 0.01f, Pal.Asphalt);
                mb.Stripe(new Vector3(-40f, 0, i * 4f), new Vector3(40f, 0, i * 4f), 0.06f, 0.01f, Pal.Asphalt);
            }
            // ring lights around the turntable
            for (int i = 0; i < 24; i++)
            {
                float ang = i / 24f * Mathf.PI * 2f;
                mb.Box(new Vector3(Mathf.Cos(ang) * 4.15f, 0.07f, Mathf.Sin(ang) * 4.15f), new Vector3(0.22f, 0.06f, 0.22f), i % 2 == 0 ? Pal.Lamp : Pal.Indicator);
            }
            // tyre stack and cones as props
            for (int k = 0; k < 4; k++) mb.Cylinder(new Vector3(5.6f, 0.15f + k * 0.3f, 2.4f), Vector3.up, 0.55f, 0.55f, 0.28f, 12, Pal.Tire, Pal.Rubber);
            for (int k = 0; k < 3; k++) mb.Cylinder(new Vector3(6.6f, 0.15f + k * 0.3f, 3.6f), Vector3.up, 0.55f, 0.55f, 0.28f, 12, Pal.Tire, Pal.Rubber);
            var rng = new System.Random(5);
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI * 0.15f + i * 0.33f, r = 22f + (float)rng.NextDouble() * 10f;
                SceneKit.Building(mb, new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r + 8f), 9f + (float)rng.NextDouble() * 6f, 9f, 10f + (float)rng.NextDouble() * 22f,
                    Pal.BuildingFirst + rng.Next(Pal.BuildingCount), rng, -ang * Mathf.Rad2Deg + 90f);
            }
            SceneKit.MeshObject("Floor", env.transform, AssetGen.SaveMesh(mb, "Menu_Showroom"), AssetGen.PaletteNight);
            SceneKit.Static(env, true);

            // a few cones (static copies of the cone mesh)
            var coneMesh = a.cone.GetComponent<MeshFilter>().sharedMesh;
            foreach (var p in new[] { new Vector3(-4.8f, 0, 2.2f), new Vector3(-5.4f, 0, 0.9f), new Vector3(4.6f, 0, -1.5f) })
            {
                var c = AssetGen.NewGO("Cone", env.transform);
                c.transform.position = p;
                AssetGen.AddMesh(c, coneMesh, AssetGen.Palette);
            }

            // turntable + car
            var turn = AssetGen.NewGO("Turntable", null);
            var tmb = new MeshBuilder();
            tmb.Cylinder(new Vector3(0, 0.06f, 0), Vector3.up, 3.8f, 3.8f, 0.12f, 40, Pal.Steel, Pal.MetalDark);
            tmb.Cylinder(new Vector3(0, 0.125f, 0), Vector3.up, 3.2f, 3.2f, 0.02f, 40, Pal.Steel, Pal.Concrete);
            AssetGen.AddMesh(AssetGen.NewGO("Disc", turn.transform), AssetGen.SaveMesh(tmb, "Menu_Turntable"), AssetGen.Palette);
            var car = AssetGen.NewGO("ShowroomCar", turn.transform);
            car.transform.localPosition = new Vector3(0, 0.13f, 0);
            Transform body; Transform[] spin, steer; GameObject brake, rev, beams;
            AssetGen.DynamicCarVisual(car, CarStyle.Coupe, GameData.Paints[0], true, out body, out spin, out steer, out brake, out rev, out beams);
            var vis = car.AddComponent<CarVisuals>();
            vis.body = body; vis.spinWheels = spin; vis.steerPivots = steer; vis.wheelRadius = AssetGen.Dims(CarStyle.Coupe).wheelR;
            turn.transform.rotation = Quaternion.Euler(0, 35f, 0);

            var canvas = SceneKit.UI(a);
            var host = new GameObject("MainMenu");
            var mm = MenuUI.Build(canvas.transform, a, host);
            mm.turntable = turn.transform;
            mm.showroomCar = vis;

            SceneKit.Save(scene, GameFlow.MenuScene);
            return "menu scene ok";
        }
    }
}
