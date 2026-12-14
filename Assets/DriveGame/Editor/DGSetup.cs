using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DriveGame.EditorTools
{
    /// <summary>
    /// "Drive Game" menu. "Rebuild Everything" regenerates all art, prefabs and the four scenes from code, so the
    /// whole game can be recreated at any time. The entry points return a status string so they can also be run by tools.
    /// </summary>
    public static class DGSetup
    {
        public const string Root = "Assets/DriveGame";
        public const string RegistryPath = Root + "/Resources/DGAssets.asset";
        public static string ProjectDir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }

        // ------------------------------------------------------------------ menu
        [MenuItem("Drive Game/Play (Main Menu)", false, 0)]
        static void MenuPlay()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(Path.Combine(ProjectDir, SceneKit.ScenePath(GameFlow.MenuScene))))
            {
                if (!EditorUtility.DisplayDialog("Turbo Trio", "The game scenes have not been generated yet. Generate them now? (takes a minute)", "Generate", "Cancel")) return;
                Debug.Log("[TurboTrio] " + SetupAll());
            }
            PlayScene(GameFlow.MenuScene);
        }

        [MenuItem("Drive Game/Open Scene/Main Menu", false, 10)] static void OpenMenu() { OpenSceneInteractive(GameFlow.MenuScene); }
        [MenuItem("Drive Game/Open Scene/Parking", false, 11)] static void OpenParking() { OpenSceneInteractive(GameFlow.ParkingScene); }
        [MenuItem("Drive Game/Open Scene/City Traffic", false, 12)] static void OpenCity() { OpenSceneInteractive(GameFlow.CityScene); }
        [MenuItem("Drive Game/Open Scene/Hill Climb", false, 13)] static void OpenHill() { OpenSceneInteractive(GameFlow.HillScene); }

        static void OpenSceneInteractive(string name)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string r = OpenScene(name);
            if (r.StartsWith("missing")) EditorUtility.DisplayDialog("Turbo Trio", "Scene not generated yet - use Drive Game > Rebuild Everything.", "OK");
        }

        [MenuItem("Drive Game/Rebuild Everything (art, prefabs, scenes)", false, 30)]
        static void MenuRebuild()
        {
            if (!EditorUtility.DisplayDialog("Turbo Trio", "Regenerate all Turbo Trio art, prefabs and scenes from code?\n\nAny manual edits to the DG_ scenes will be replaced.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string r = SetupAll();
            EditorUtility.DisplayDialog("Turbo Trio", r, "OK");
        }

        [MenuItem("Drive Game/Reset Save Data", false, 60)]
        static void MenuReset()
        {
            if (!EditorUtility.DisplayDialog("Turbo Trio", "Delete coins, unlocks and settings saved by the game?", "Reset", "Cancel")) return;
            Save.ResetAll();
        }

        // ------------------------------------------------------------------ automation-safe entry points
        public static string SetupAll()
        {
            string why;
            if (!SceneKit.CanReplaceOpenScenes(out why)) return "NOT DONE: " + why;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var log = new StringBuilder();
            try
            {
                if (EditorApplication.isPlaying) return "NOT DONE: leave play mode first";
                log.Append(ArtGen.GenerateAll()).Append("; ");
                var a = BuildAssets(log);
                log.Append(ParkingBuilder.Build(a)).Append("; ");
                BuildOtherScenes(a, log);
                AssetDatabase.SaveAssets();
                OpenScene(FirstScene());
                log.Append("done in ").Append((sw.ElapsedMilliseconds / 1000f).ToString("F1")).Append(" s");
                return "OK: " + log;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return "FAILED after " + log + " -> " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace;
            }
        }

        static string FirstScene()
        {
            return File.Exists(Path.Combine(ProjectDir, SceneKit.ScenePath(GameFlow.MenuScene))) ? GameFlow.MenuScene : GameFlow.ParkingScene;
        }

        /// <summary>Materials, pipeline, prefabs and the registry (no scenes).</summary>
        public static DGAssets BuildAssets(StringBuilder log)
        {
            AssetGen.ClearCache();
            log.Append(AssetGen.MakeMaterials()).Append("; ");
            var lean = AssetGen.MakeLeanPipeline();
            var a = Registry();
            a.palette = AssetGen.Palette; a.paletteNight = AssetGen.PaletteNight; a.unlit = AssetGen.Unlit;
            a.shadow = AssetGen.Shadow; a.marker = AssetGen.Marker; a.leanPipeline = lean;
            a.carGloss = AssetGen.CarGloss; a.particle = AssetGen.Particle; a.sky = AssetGen.Sky;
            a.postProfile = PostProfile();
            UsePipeline(lean);
            a.round = ArtGen.LoadSprite("UI_Round"); a.roundOutline = ArtGen.LoadSprite("UI_RoundOutline");
            a.circle = ArtGen.LoadSprite("UI_Circle"); a.ring = ArtGen.LoadSprite("UI_Ring");
            a.star = ArtGen.LoadSprite("Icon_Star"); a.coin = ArtGen.LoadSprite("Icon_Coin");
            a.pause = ArtGen.LoadSprite("Icon_Pause"); a.play = ArtGen.LoadSprite("Icon_Play");
            a.retry = ArtGen.LoadSprite("Icon_Retry"); a.home = ArtGen.LoadSprite("Icon_Home");
            a.next = ArtGen.LoadSprite("Icon_Next"); a.back = ArtGen.LoadSprite("Icon_Back");
            a.cameraIcon = ArtGen.LoadSprite("Icon_Camera"); a.wheel = ArtGen.LoadSprite("Wheel");
            a.gasPedal = ArtGen.LoadSprite("Pedal_Gas"); a.brakePedal = ArtGen.LoadSprite("Pedal_Brake");
            a.lockIcon = ArtGen.LoadSprite("Icon_Lock"); a.fuel = ArtGen.LoadSprite("Icon_Fuel");
            a.sound = ArtGen.LoadSprite("Icon_Sound"); a.soundOff = ArtGen.LoadSprite("Icon_SoundOff");
            a.settings = ArtGen.LoadSprite("Icon_Settings"); a.check = ArtGen.LoadSprite("Icon_Check");
            a.car = ArtGen.LoadSprite("Icon_Car"); a.trophy = ArtGen.LoadSprite("Icon_Trophy");
            a.arrow = ArtGen.LoadSprite("Icon_Arrow"); a.wrench = ArtGen.LoadSprite("Icon_Wrench");
            a.flag = ArtGen.LoadSprite("Icon_Flag"); a.horn = ArtGen.LoadSprite("Icon_Horn");
            a.playerCar = AssetGen.MakePlayerCar();
            a.playerBodies = AssetGen.PlayerBodies();
            a.cone = AssetGen.MakeCone();
            BuildMorePrefabs(a, log);
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            if (a.round == null) log.Append("WARNING sprites missing; ");
            log.Append("prefabs ok; ");
            return a;
        }

        /// <summary>Makes the game's pipeline the project's pipeline, so the editor and the build look the same.</summary>
        static void UsePipeline(RenderPipelineAsset pipeline)
        {
            if (pipeline == null) return;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        /// <summary>Bloom, colour grading and a soft vignette.</summary>
        static VolumeProfile PostProfile()
        {
            const string path = Root + "/Settings/TurboTrio_Post.asset";
            Directory.CreateDirectory(Path.Combine(ProjectDir, Root + "/Settings"));
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1.05f); bloom.intensity.Override(0.65f); bloom.scatter.Override(0.62f);
            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.18f); color.contrast.Override(10f); color.saturation.Override(14f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.24f); vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        public static DGAssets Registry()
        {
            var a = AssetDatabase.LoadAssetAtPath<DGAssets>(RegistryPath);
            if (a == null)
            {
                Directory.CreateDirectory(Path.Combine(ProjectDir, Root + "/Resources"));
                a = ScriptableObject.CreateInstance<DGAssets>();
                AssetDatabase.CreateAsset(a, RegistryPath);
            }
            return a;
        }

        // hooks filled in by the other mode builders
        static void BuildMorePrefabs(DGAssets a, StringBuilder log) { ExtraBuilders.Prefabs(a, log); }
        static void BuildOtherScenes(DGAssets a, StringBuilder log) { ExtraBuilders.Scenes(a, log); }

        /// <summary>Rebuilds a single scene (assets must exist). name = parking | city | hill | menu.</summary>
        public static string BuildScene(string name)
        {
            string why;
            if (!SceneKit.CanReplaceOpenScenes(out why)) return "NOT DONE: " + why;
            try
            {
                AssetGen.LoadMaterials();
                AssetGen.ClearCache();
                var a = Registry();
                string r;
                switch (name.Trim().ToLowerInvariant())
                {
                    case "parking": r = ParkingBuilder.Build(a); break;
                    default: r = ExtraBuilders.Scene(a, name.Trim().ToLowerInvariant()); break;
                }
                AssetDatabase.SaveAssets();
                return r;
            }
            catch (Exception e) { Debug.LogException(e); return "FAILED: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace; }
        }

        /// <summary>Rebuilds art + prefabs + registry only.</summary>
        public static string BuildAssetsOnly()
        {
            try
            {
                var log = new StringBuilder();
                log.Append(ArtGen.GenerateAll()).Append("; ");
                BuildAssets(log);
                return "OK: " + log;
            }
            catch (Exception e) { Debug.LogException(e); return "FAILED: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace; }
        }

        public static string OpenScene(string name)
        {
            string path = SceneKit.ScenePath(name);
            if (!File.Exists(Path.Combine(ProjectDir, path))) return "missing " + path;
            string why;
            if (SceneManager.GetActiveScene().path != path && !SceneKit.CanReplaceOpenScenes(out why)) return "NOT OPENED: " + why;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return "opened " + path;
        }

        public static string PlayScene(string name)
        {
            string r = OpenScene(name);
            if (r.StartsWith("missing") || r.StartsWith("NOT")) return r;
            EditorApplication.isPlaying = true;
            return r + ", playing";
        }
    }
}
