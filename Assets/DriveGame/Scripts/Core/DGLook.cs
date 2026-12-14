using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DriveGame
{
    /// <summary>
    /// The finishing layer of the picture: a gradient sky with a sun that follows each scene's colours, and the
    /// post-processing volume (bloom, colour grading, vignette). Lives on the main camera.
    /// </summary>
    public sealed class DGLook : MonoBehaviour
    {
        static Volume volume;
        Camera cam;
        Cubemap sky;
        Material skyMaterial;
        Color lastTop, lastHorizon;

        public static void Apply(Camera camera)
        {
            var a = DGAssets.I;
            if (a == null || camera == null) return;
            var look = camera.GetComponent<DGLook>();
            if (look == null) look = camera.gameObject.AddComponent<DGLook>();
            look.cam = camera;

            if (volume == null && a.postProfile != null)
            {
                var go = new GameObject("PostProcessing");
                DontDestroyOnLoad(go);
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = a.postProfile;
            }
            var data = camera.GetUniversalAdditionalCameraData();
            bool rich = Save.D.quality > 0;
            if (data != null)
            {
                data.renderPostProcessing = rich;
                data.renderShadows = rich;
                data.antialiasing = Save.D.quality == 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                    : rich ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            }
            camera.allowHDR = rich;
            camera.allowMSAA = Save.D.quality == 2;
            look.lastTop = Color.clear;
            look.LateUpdate();
        }

        void LateUpdate()
        {
            var a = DGAssets.I;
            if (cam == null || a == null || a.sky == null) return;
            Color top = cam.backgroundColor;
            Color horizon = RenderSettings.fog ? RenderSettings.fogColor : Color.Lerp(top, Color.white, 0.35f);
            if (top == lastTop && horizon == lastHorizon) return;
            lastTop = top; lastHorizon = horizon;
            Paint(top, horizon);
        }

        void Paint(Color top, Color horizon)
        {
            const int size = 64;
            if (sky == null) sky = new Cubemap(size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            bool night = top.grayscale < 0.2f;
            Color zenith = new Color(top.r * 0.55f, top.g * 0.68f, top.b * 0.95f, 1f);
            Color glow = night ? new Color(0.75f, 0.8f, 0.95f) : new Color(1f, 0.92f, 0.7f);
            Vector3 sunDir = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : new Vector3(-0.4f, 0.5f, 0.75f);
            // keep the sun low enough to be seen ahead of the camera
            Vector3 disc = new Vector3(-0.45f, Mathf.Clamp(sunDir.y * 0.45f, 0.14f, 0.3f), 0.85f).normalized;
            var px = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                var face = (CubemapFace)f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        Vector3 d = Direction(face, (x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                        float h = Mathf.Clamp01(d.y);
                        Color c = h < 0.18f ? Color.Lerp(horizon, top, h / 0.18f) : Color.Lerp(top, zenith, (h - 0.18f) / 0.82f);
                        float s = Mathf.Max(0f, Vector3.Dot(d, disc));
                        c = Color.Lerp(c, glow, Mathf.Pow(s, 60f) * 0.55f);
                        if (s > 0.9985f) c = glow;
                        if (night && h > 0.12f)
                        {
                            int hash = (x * 73 + y * 151 + f * 337) % 211;
                            if (hash == 0 || hash == 97) c = Color.Lerp(c, Color.white, 0.7f);
                        }
                        c.a = 1f;
                        px[y * size + x] = c;
                    }
                sky.SetPixels(px, face);
            }
            sky.Apply(false);
            if (skyMaterial == null) { skyMaterial = new Material(DGAssets.I.sky); skyMaterial.SetTexture("_Tex", sky); }
            RenderSettings.skybox = skyMaterial;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        static Vector3 Direction(CubemapFace face, float u, float v)
        {
            Vector3 d;
            switch (face)
            {
                case CubemapFace.PositiveX: d = new Vector3(1f, -v, -u); break;
                case CubemapFace.NegativeX: d = new Vector3(-1f, -v, u); break;
                case CubemapFace.PositiveY: d = new Vector3(u, 1f, v); break;
                case CubemapFace.NegativeY: d = new Vector3(u, -1f, -v); break;
                case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1f); break;
                default: d = new Vector3(-u, -v, -1f); break;
            }
            return d.normalized;
        }

        void OnDestroy()
        {
            if (sky != null) Destroy(sky);
            if (skyMaterial != null) Destroy(skyMaterial);
        }
    }
}
