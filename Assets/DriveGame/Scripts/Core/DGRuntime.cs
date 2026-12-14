using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>
    /// Persistent helper that lives across scene loads: performance settings, audio, the fade between scenes,
    /// the FPS counter and global hot keys (M = mute, F3 = FPS, F11 = fullscreen).
    /// Every game scene calls <see cref="Ensure"/> in Awake, so any scene can be played on its own in the editor.
    /// </summary>
    public sealed class DGRuntime : MonoBehaviour
    {
        static DGRuntime inst;
        public static DGRuntime I { get { Ensure(); return inst; } }

        public static float Fps { get; private set; }
        public static bool Loading { get; private set; }

        Image fade;
        Canvas fadeCanvas;
        float fpsAccum; int fpsFrames; float fpsTimer;
        GUIStyle fpsStyle;
        UniversalRenderPipelineAsset runtimePipeline;

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("Turbo Trio Runtime");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<DGRuntime>();
            inst.Init();
        }

        void Init()
        {
            bool bench = DGBench.Requested;
            if (bench) Save.Key = "TurboTrio.Bench";   // the benchmark never touches the player's save
            Save.Load();
            if (bench) { Save.D.sound = false; Save.D.quality = 1; }   // ...stays silent and measures the default preset
            DGAudio.Init(gameObject);
            DGAudio.ApplyMute();
            ApplyQuality();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            BuildFader();
            if (bench) DGBench.Begin();
        }

        // ------------------------------------------------------------------ performance
        /// <summary>Frame cap and (in builds) the stripped-down URP profile. The editor's project settings are never touched.</summary>
        public void ApplyQuality()
        {
            int q = Save.D.quality;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = q == 0 ? 30 : 60;
#if !UNITY_EDITOR
            var assets = DGAssets.I;
            if (runtimePipeline == null && assets != null) runtimePipeline = assets.leanPipeline as UniversalRenderPipelineAsset;
            if (runtimePipeline != null)
            {
                runtimePipeline.renderScale = q == 0 ? 0.7f : 1f;
                runtimePipeline.msaaSampleCount = q == 2 ? 4 : 1;
                runtimePipeline.shadowDistance = q == 0 ? 0f : q == 1 ? 55f : 80f;
                runtimePipeline.supportsHDR = q > 0;
                if (QualitySettings.renderPipeline != runtimePipeline) QualitySettings.renderPipeline = runtimePipeline;
            }
#endif
        }

        /// <summary>Camera quality: sky, shadows, post-processing and anti-aliasing for the chosen graphics level.</summary>
        public static void SetupCamera(Camera cam)
        {
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.requiresDepthOption = CameraOverrideOption.Off;
                data.requiresColorOption = CameraOverrideOption.Off;
            }
            DGLook.Apply(cam);
        }

        // ------------------------------------------------------------------ scene loading with a quick fade
        void BuildFader()
        {
            var cgo = new GameObject("Fade", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            fadeCanvas = cgo.AddComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 999;
            var igo = new GameObject("Black", typeof(RectTransform));
            igo.transform.SetParent(cgo.transform, false);
            var rt = (RectTransform)igo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            fade = igo.AddComponent<Image>();
            fade.color = new Color(0.04f, 0.05f, 0.08f, 0f);
            fade.raycastTarget = false;
            fadeCanvas.enabled = false;
        }

        // ------------------------------------------------------------------ short notice (mute, etc.)
        Text notice;
        float noticeUntil;

        public void Notice(string text)
        {
            if (notice == null)
            {
                var c = UIKit.MakeCanvas(transform, "Notice", 900);
                var bg = UIKit.Panel(c.transform, "Back", UIKit.Card, UIKit.BC, new Vector2(0, 120), new Vector2(520, 76));
                notice = UIKit.Txt(bg.transform, "Text", "", 36, Color.white, TextAnchor.MiddleCenter);
                UIKit.Fill(notice.rectTransform);
            }
            notice.text = text;
            notice.transform.parent.gameObject.SetActive(true);
            noticeUntil = Time.unscaledTime + 1.6f;
        }

        /// <summary>"Large text" scales the whole interface up.</summary>
        public static void ApplyUIScale()
        {
            var size = Save.D.largeUI ? new Vector2(1680, 945) : new Vector2(1920, 1080);
            foreach (var s in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                s.referenceResolution = size;
        }

        // ------------------------------------------------------------------ music and ambience
        AudioSource musicSource, ambientSource;

        void Soundtrack()
        {
            if (musicSource == null)
            {
                DGAudio.Init(gameObject);
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = DGAudio.Music; musicSource.loop = true; musicSource.volume = 0f; musicSource.ignoreListenerPause = true;
                musicSource.Play();
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.clip = DGAudio.Ambient; ambientSource.loop = true; ambientSource.volume = 0f;
                ambientSource.Play();
            }
            bool driving = GameMode.Current != null;
            float music = Save.D.noMusic ? 0f : driving ? (GameMode.Current.Paused ? 0.2f : 0.13f) : 0.3f;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, music, Time.unscaledDeltaTime * 0.3f);
            ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, driving ? 0.16f : 0f, Time.unscaledDeltaTime * 0.3f);
        }

        public void LoadScene(string sceneName)
        {
            if (Loading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            Loading = true;
            fadeCanvas.enabled = true;
            fade.raycastTarget = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                fade.color = new Color(0.04f, 0.05f, 0.08f, t);
                yield return null;
            }
            fade.color = new Color(0.04f, 0.05f, 0.08f, 1f);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            DGInput.ClearTouch();
            AsyncOperation op = null;
#if UNITY_EDITOR
            string path = "Assets/DriveGame/Scenes/" + sceneName + ".unity";
            if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            if (op == null) op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            ApplyUIScale();
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.3f)
            {
                fade.color = new Color(0.04f, 0.05f, 0.08f, t);
                yield return null;
            }
            fade.color = new Color(0.04f, 0.05f, 0.08f, 0f);
            fade.raycastTarget = false;
            fadeCanvas.enabled = false;
            Loading = false;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            fpsAccum += dt; fpsFrames++; fpsTimer += dt;
            if (fpsTimer >= 0.5f)
            {
                Fps = fpsFrames / Mathf.Max(0.0001f, fpsAccum);
                fpsAccum = 0f; fpsFrames = 0; fpsTimer = 0f;
            }
            if (notice != null && Time.unscaledTime > noticeUntil) notice.transform.parent.gameObject.SetActive(false);
            UIFocus.Tick();
            Soundtrack();
            if (DGInput.MutePressed && !UIDialog.Capturing)
            {
                Save.D.sound = !Save.D.sound;
                Save.Flush();
                DGAudio.ApplyMute();
                Notice(Save.D.sound ? "Sound on" : "Sound off  (M)");
                if (GameMode.Current != null && GameMode.Current.hud != null) GameMode.Current.hud.RefreshSoundIcon();
            }
            if (DGInput.FpsPressed) { Save.D.showFps = !Save.D.showFps; Save.Flush(); }
#if !UNITY_EDITOR
            if (DGInput.FullscreenPressed) Screen.fullScreen = !Screen.fullScreen;
#endif
        }

        void OnGUI()
        {
            if (!Save.D.showFps) return;
            if (fpsStyle == null)
            {
                fpsStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 45), fontStyle = FontStyle.Bold };
                fpsStyle.normal.textColor = new Color(0.6f, 1f, 0.6f);
            }
            GUI.Label(new Rect(8, Screen.height - fpsStyle.fontSize * 2f, 300, fpsStyle.fontSize * 1.6f), Mathf.RoundToInt(Fps) + " FPS", fpsStyle);
        }
    }

    /// <summary>Scene names and what the menu chose for the next scene.</summary>
    public static class GameFlow
    {
        public const string MenuScene = "DG_Menu", ParkingScene = "DG_Parking", CityScene = "DG_City", HillScene = "DG_HillClimb";
        public static readonly string[] AllScenes = { MenuScene, ParkingScene, CityScene, HillScene };

        public static int ParkingLevel;
        public static int CityMission;
        public static string MenuPanel = "";   // which menu page to reopen when returning

        public static void Load(string scene) { DGRuntime.I.LoadScene(scene); }
        public static void ToMenu(string panel) { MenuPanel = panel; Load(MenuScene); }
    }
}
