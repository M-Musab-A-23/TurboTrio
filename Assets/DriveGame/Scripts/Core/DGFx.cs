using UnityEngine;

namespace DriveGame
{
    /// <summary>Small particle effects (smoke, sparks, dust, glitter), one pooled system per look.</summary>
    public static class DGFx
    {
        static ParticleSystem smoke, sparks, glitter;
        static Texture2D dot;

        static ParticleSystem Make(string name, float gravity, bool grow, int max)
        {
            var a = DGAssets.I;
            if (a == null || a.particle == null) return null;
            if (dot == null)
            {
                const int n = 32;
                dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 1.8f)));
                    }
                dot.Apply();
            }
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, grow ? 0.5f : 1f, 1f, grow ? 2.2f : 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = new Material(a.particle);
            m.SetTexture("_BaseMap", dot);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float spread, Color color, float size, float life, int count)
        {
            if (ps == null) return;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = pos + Random.insideUnitSphere * size * 0.4f;
                p.velocity = vel + Random.insideUnitSphere * spread;
                p.startColor = color;
                p.startSize = size * Random.Range(0.7f, 1.3f);
                p.startLifetime = life * Random.Range(0.7f, 1.3f);
                ps.Emit(p, 1);
            }
        }

        public static void Smoke(Vector3 pos, Vector3 vel, Color color, float size = 0.6f, int count = 1)
        {
            if (smoke == null) smoke = Make("FxSmoke", -0.03f, true, 300);
            Emit(smoke, pos, vel, 0.5f, color, size, 0.8f, count);
        }

        public static void Sparks(Vector3 pos, int count = 18)
        {
            if (sparks == null) sparks = Make("FxSparks", 1.2f, false, 200);
            Emit(sparks, pos, Vector3.up * 2.5f, 4.5f, new Color(1f, 0.72f, 0.2f), 0.14f, 0.55f, count);
        }

        public static void Glitter(Vector3 pos, Color color, int count = 14)
        {
            if (glitter == null) glitter = Make("FxGlitter", 0.5f, false, 250);
            Emit(glitter, pos, Vector3.up * 1.6f, 2.8f, color, 0.2f, 0.7f, count);
        }
    }
}
