using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DriveGame.EditorTools
{
    /// <summary>Common scene plumbing for the builders: new scene, lighting, sun, camera, UI canvas, saving.</summary>
    public static class SceneKit
    {
        public const string SceneDir = DGSetup.Root + "/Scenes";

        public static string ScenePath(string name) { return SceneDir + "/" + name + ".unity"; }

        public static bool CanReplaceOpenScenes(out string why)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isDirty && !s.path.StartsWith(DGSetup.Root))
                {
                    why = "scene '" + s.name + "' has unsaved changes - save it first";
                    return false;
                }
            }
            why = null;
            return true;
        }

        public static Scene NewScene()
        {
            Directory.CreateDirectory(Path.Combine(DGSetup.ProjectDir, SceneDir));
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        public static void Save(Scene scene, string name)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath(name));
        }

        public static void Lighting(Color sky, Color equator, Color ground, Color fogColor, float fogStart, float fogEnd)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = fogEnd > 0f;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.3f;
            RenderSettings.sun = null;
            Lightmapping.lightingSettings = LightingAsset();
        }

        /// <summary>Shared lighting settings with all baking switched off (everything is real-time and unbaked).</summary>
        static LightingSettings LightingAsset()
        {
            string path = AssetGen.SettingsDir + "/TurboTrio_Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls == null)
            {
                Directory.CreateDirectory(Path.Combine(DGSetup.ProjectDir, AssetGen.SettingsDir));
                ls = new LightingSettings { name = "TurboTrio_Lighting" };
                AssetDatabase.CreateAsset(ls, path);
            }
            ls.bakedGI = false;
            ls.realtimeGI = false;
            EditorUtility.SetDirty(ls);
            return ls;
        }

        public static Light Sun(Vector3 euler, Color color, float intensity)
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.62f;
            l.shadowBias = 0.6f;
            l.shadowNormalBias = 0.5f;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            RenderSettings.sun = l;
            return l;
        }

        public static Camera MainCamera(Color background, float far, float fov)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = far;
            cam.fieldOfView = fov;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.requiresColorOption = CameraOverrideOption.Off;
            return cam;
        }

        public static Canvas UI(DGAssets a)
        {
            UIKit.A = a;
            var c = UIKit.MakeCanvas(null, "UI", 10);
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            return c;
        }

        public static void Static(GameObject go, bool recursive = true)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            if (!recursive) return;
            foreach (Transform t in go.transform) Static(t.gameObject, true);
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, bool isStatic = true)
        {
            var go = AssetGen.NewGO(name, parent);
            AssetGen.AddMesh(go, mesh, mat);
            if (isStatic) Static(go, false);
            return go;
        }

        public static BoxCollider Collider(string name, Transform parent, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var go = AssetGen.NewGO(name, parent);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return bc;
        }

        // ------------------------------------------------------------------ scenery helpers shared by the 3D scenes
        public static void Tree(MeshBuilder mb, Vector3 p, float scale, int variant)
        {
            mb.Cylinder(p + new Vector3(0, 0.6f * scale, 0), Vector3.up, 0.16f * scale, 0.12f * scale, 1.2f * scale, 6, Pal.Trunk, Pal.Trunk, false);
            if (variant % 3 == 0)
            {
                mb.Cylinder(p + new Vector3(0, 1.9f * scale, 0), Vector3.up, 1.3f * scale, 0f, 1.9f * scale, 7, Pal.LeafDark, Pal.LeafDark, true);
                mb.Cylinder(p + new Vector3(0, 2.9f * scale, 0), Vector3.up, 1.0f * scale, 0f, 1.6f * scale, 7, Pal.Leaf, Pal.Leaf, true);
            }
            else if (variant % 3 == 1)
            {
                mb.Sphere(p + new Vector3(0, 2.3f * scale, 0), 1.2f * scale, 7, 5, Pal.Leaf);
                mb.Sphere(p + new Vector3(0.5f * scale, 2.9f * scale, 0.2f * scale), 0.8f * scale, 6, 4, Pal.LeafDark);
            }
            else
            {
                mb.Sphere(p + new Vector3(0, 2.1f * scale, 0), 1.0f * scale, 6, 4, Pal.LeafDark);
                mb.Sphere(p + new Vector3(-0.35f * scale, 2.6f * scale, -0.2f * scale), 0.75f * scale, 6, 4, Pal.Leaf);
            }
        }

        /// <summary>Block building with rows of windows on all four sides.</summary>
        public static void Building(MeshBuilder mb, Vector3 basePos, float w, float d, float h, int color, System.Random rng, float yaw = 0f)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            mb.SetTransform(basePos, rot);
            mb.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), color);
            mb.Box(new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.3f, 0.3f, d + 0.3f), Pal.Roof);
            if (rng.NextDouble() < 0.5) mb.Box(new Vector3(w * 0.2f, h + 0.9f, -d * 0.1f), new Vector3(1.6f, 1.2f, 1.6f), Pal.Concrete);
            int floors = Mathf.Max(1, Mathf.FloorToInt((h - 1.5f) / 3.2f));
            for (int side = 0; side < 4; side++)
            {
                float len = side % 2 == 0 ? w : d;
                float off = side % 2 == 0 ? d * 0.5f : w * 0.5f;
                int cols = Mathf.Max(1, Mathf.FloorToInt((len - 1f) / 2.6f));
                float step = len / cols;
                for (int f = 0; f < floors; f++)
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -len * 0.5f + step * (c + 0.5f);
                        float y = 2.2f + f * 3.2f;
                        int wc = rng.NextDouble() < 0.6 ? Pal.BldWindow : Pal.BldWindowDark;
                        float ww = step * 0.55f;
                        switch (side)
                        {
                            case 0: mb.Panel(new Vector3(u, y, off + 0.03f), Vector3.right, Vector3.up, Vector3.forward, ww, 1.5f, wc); break;
                            case 1: mb.Panel(new Vector3(off + 0.03f, y, u), Vector3.forward, Vector3.up, Vector3.right, ww, 1.5f, wc); break;
                            case 2: mb.Panel(new Vector3(u, y, -off - 0.03f), Vector3.right, Vector3.up, Vector3.back, ww, 1.5f, wc); break;
                            default: mb.Panel(new Vector3(-off - 0.03f, y, u), Vector3.forward, Vector3.up, Vector3.left, ww, 1.5f, wc); break;
                        }
                    }
            }
            mb.ResetTransform();
        }

        public static void LampPost(MeshBuilder mb, Vector3 p, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            mb.SetTransform(p, rot);
            mb.Cylinder(new Vector3(0, 2.6f, 0), Vector3.up, 0.09f, 0.07f, 5.2f, 6, Pal.Steel, Pal.Steel, false);
            mb.Box(new Vector3(0, 5.15f, 0.6f), new Vector3(0.12f, 0.1f, 1.3f), Pal.Steel);
            mb.Box(new Vector3(0, 5.05f, 1.2f), new Vector3(0.36f, 0.12f, 0.55f), Pal.Lamp);
            mb.ResetTransform();
        }
    }
}
