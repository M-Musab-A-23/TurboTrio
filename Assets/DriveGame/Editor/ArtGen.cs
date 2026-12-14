using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DriveGame.EditorTools
{
    /// <summary>
    /// Paints every texture the game needs (palette, UI icons, steering wheel, pedals, blob shadow, app icon)
    /// with a tiny anti-aliased vector rasteriser and saves them as PNG assets. No external art is needed.
    /// </summary>
    public static class ArtGen
    {
        public const string TexDir = DGSetup.Root + "/Generated/Textures";

        // ------------------------------------------------------------------ painter
        public delegate bool Shape(float x, float y);

        sealed class Painter
        {
            public readonly int W, H;
            public readonly Color[] Px;
            public Painter(int w, int h) { W = w; H = h; Px = new Color[w * h]; for (int i = 0; i < Px.Length; i++) Px[i] = new Color(1, 1, 1, 0); }

            /// <summary>Fills the shape (coordinates 0..1, y up) with colour, 4x4 supersampled.</summary>
            public void Fill(Shape s, Color c, int ss = 4)
            {
                float inv = 1f / ss;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int hit = 0;
                        for (int sy = 0; sy < ss; sy++)
                            for (int sx = 0; sx < ss; sx++)
                                if (s((x + (sx + 0.5f) * inv) / W, (y + (sy + 0.5f) * inv) / H)) hit++;
                        if (hit == 0) continue;
                        float a = c.a * hit / (float)(ss * ss);
                        int i = y * W + x;
                        Color d = Px[i];
                        float outA = a + d.a * (1f - a);
                        if (outA <= 0f) continue;
                        Color o = (c * a + d * d.a * (1f - a)) / outA;
                        o.a = outA;
                        Px[i] = o;
                    }
            }

            /// <summary>Clears (makes transparent) everything inside the shape.</summary>
            public void Cut(Shape s, int ss = 4)
            {
                float inv = 1f / ss;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int hit = 0;
                        for (int sy = 0; sy < ss; sy++)
                            for (int sx = 0; sx < ss; sx++)
                                if (s((x + (sx + 0.5f) * inv) / W, (y + (sy + 0.5f) * inv) / H)) hit++;
                        if (hit == 0) continue;
                        int i = y * W + x;
                        Color d = Px[i];
                        d.a *= 1f - hit / (float)(ss * ss);
                        Px[i] = d;
                    }
            }

            public Texture2D ToTexture()
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.SetPixels(Px);
                t.Apply();
                return t;
            }
        }

        // ------------------------------------------------------------------ shapes
        static Shape Circle(float cx, float cy, float r) { return (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r; }
        static Shape Ring(float cx, float cy, float r0, float r1)
        {
            return (x, y) => { float d = (x - cx) * (x - cx) + (y - cy) * (y - cy); return d <= r1 * r1 && d >= r0 * r0; };
        }
        static Shape Rect(float x0, float y0, float x1, float y1) { return (x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1; }
        static Shape RRect(float x0, float y0, float x1, float y1, float r)
        {
            return (x, y) =>
            {
                if (x < x0 || x > x1 || y < y0 || y > y1) return false;
                float cx = Mathf.Clamp(x, x0 + r, x1 - r), cy = Mathf.Clamp(y, y0 + r, y1 - r);
                return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
            };
        }
        static Shape Capsule(float ax, float ay, float bx, float by, float r)
        {
            return (x, y) =>
            {
                float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
                float t = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-6f, dx * dx + dy * dy));
                float qx = px - dx * t, qy = py - dy * t;
                return qx * qx + qy * qy <= r * r;
            };
        }
        static Shape Poly(params float[] xy)
        {
            int n = xy.Length / 2;
            return (x, y) =>
            {
                bool inside = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float xi = xy[i * 2], yi = xy[i * 2 + 1], xj = xy[j * 2], yj = xy[j * 2 + 1];
                    if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
                }
                return inside;
            };
        }
        static Shape Arc(float cx, float cy, float r0, float r1, float a0, float a1)
        {
            return (x, y) =>
            {
                float d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d > r1 * r1 || d < r0 * r0) return false;
                float a = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
                if (a < 0) a += 360f;
                return a0 <= a1 ? (a >= a0 && a <= a1) : (a >= a0 || a <= a1);
            };
        }
        static Shape Union(params Shape[] s) { return (x, y) => { foreach (var q in s) if (q(x, y)) return true; return false; }; }
        static Shape Minus(Shape a, Shape b) { return (x, y) => a(x, y) && !b(x, y); }
        static Shape Rotated(Shape s, float cx, float cy, float deg)
        {
            float c = Mathf.Cos(-deg * Mathf.Deg2Rad), sn = Mathf.Sin(-deg * Mathf.Deg2Rad);
            return (x, y) => { float dx = x - cx, dy = y - cy; return s(cx + dx * c - dy * sn, cy + dx * sn + dy * c); };
        }
        static Shape Star(float cx, float cy, float r0, float r1, int points, float rot = 90f)
        {
            var xy = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float r = i % 2 == 0 ? r1 : r0;
                float a = (rot + i * 180f / points) * Mathf.Deg2Rad;
                xy[i * 2] = cx + Mathf.Cos(a) * r;
                xy[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(xy);
        }

        static Color Hex(int h, float a = 1f) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a); }

        // ------------------------------------------------------------------ saving
        static string SavePng(Painter p, string name)
        {
            Directory.CreateDirectory(Path.Combine(DGSetup.ProjectDir, TexDir));
            string path = TexDir + "/" + name + ".png";
            var tex = p.ToTexture();
            File.WriteAllBytes(Path.Combine(DGSetup.ProjectDir, path), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return path;
        }

        static readonly List<KeyValuePair<string, Vector4>> pendingSprites = new List<KeyValuePair<string, Vector4>>();
        static readonly List<string> pendingTextures = new List<string>();

        static string SaveSprite(Painter p, string name, Vector4 border = default(Vector4))
        {
            string path = SavePng(p, name);
            pendingSprites.Add(new KeyValuePair<string, Vector4>(path, border));
            return path;
        }

        static void ConfigureImports()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var kv in pendingSprites)
            {
                var imp = AssetImporter.GetAtPath(kv.Key) as TextureImporter;
                if (imp == null) { Debug.LogWarning("[TurboTrio] no importer for " + kv.Key); continue; }
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = kv.Value;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.spritePixelsPerUnit = 100f;
                imp.SaveAndReimport();
            }
            foreach (var path in pendingTextures)
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool palette = path.Contains("Palette");
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = !palette;
                imp.filterMode = palette ? FilterMode.Point : FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = !palette;
                imp.sRGBTexture = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            pendingSprites.Clear();
            pendingTextures.Clear();
        }

        public static Sprite LoadSprite(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(TexDir + "/" + name + ".png"); }
        public static Texture2D LoadTexture(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ".png"); }

        // ------------------------------------------------------------------ everything
        public static string GenerateAll()
        {
            pendingSprites.Clear();
            pendingTextures.Clear();
            Directory.CreateDirectory(Path.Combine(DGSetup.ProjectDir, TexDir));

            // palettes
            for (int mode = 0; mode < 3; mode++)
            {
                var t = Pal.MakeTexture(mode);
                string name = mode == 0 ? "Palette_Day" : mode == 1 ? "Palette_Night" : "Palette_Emission";
                string path = TexDir + "/" + name + ".png";
                File.WriteAllBytes(Path.Combine(DGSetup.ProjectDir, path), t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                pendingTextures.Add(path);
            }

            // blob shadow
            {
                var p = new Painter(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 32f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.45f, 1f, d));
                        p.Px[y * 64 + x] = new Color(0, 0, 0, a);
                    }
                pendingTextures.Add(SavePng(p, "BlobShadow"));
            }

            // soft headlight pool (white, alpha fades with distance and towards the edges)
            {
                var p = new Painter(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float u = (x + 0.5f) / 64f, v = (y + 0.5f) / 64f;
                        float side = 1f - Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2.2f);
                        float along = Mathf.Pow(1f - v, 1.3f) * Mathf.Clamp01(v * 8f);
                        p.Px[y * 64 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(side * along));
                    }
                pendingTextures.Add(SavePng(p, "Beam"));
            }

            Color W = Color.white;
            // rounded panel (9-sliced)
            { var p = new Painter(96, 96); p.Fill(RRect(0, 0, 1, 1, 0.4f), W); SaveSprite(p, "UI_Round", new Vector4(40, 40, 40, 40)); }
            { var p = new Painter(96, 96); p.Fill(Minus(RRect(0, 0, 1, 1, 0.4f), RRect(0.07f, 0.07f, 0.93f, 0.93f, 0.33f)), W); SaveSprite(p, "UI_RoundOutline", new Vector4(40, 40, 40, 40)); }
            { var p = new Painter(128, 128); p.Fill(Circle(0.5f, 0.5f, 0.49f), W); SaveSprite(p, "UI_Circle"); }
            { var p = new Painter(256, 256); p.Fill(Ring(0.5f, 0.5f, 0.38f, 0.49f), W); SaveSprite(p, "UI_Ring"); }
            { var p = new Painter(256, 256); p.Fill(Star(0.5f, 0.47f, 0.21f, 0.49f, 5), W); SaveSprite(p, "Icon_Star"); }
            // coin (coloured)
            {
                var p = new Painter(128, 128);
                p.Fill(Circle(0.5f, 0.5f, 0.48f), Hex(0xC98A00));
                p.Fill(Circle(0.5f, 0.5f, 0.42f), Hex(0xFFC93C));
                p.Fill(Arc(0.5f, 0.5f, 0.34f, 0.40f, 100f, 200f), Hex(0xFFF1B0, 0.9f));
                p.Fill(Star(0.5f, 0.48f, 0.12f, 0.27f, 5), Hex(0xE09A00));
                SaveSprite(p, "Icon_Coin");
            }
            { var p = new Painter(128, 128); p.Fill(Union(RRect(0.24f, 0.2f, 0.42f, 0.8f, 0.05f), RRect(0.58f, 0.2f, 0.76f, 0.8f, 0.05f)), W); SaveSprite(p, "Icon_Pause"); }
            { var p = new Painter(128, 128); p.Fill(Poly(0.3f, 0.18f, 0.3f, 0.82f, 0.82f, 0.5f), W); SaveSprite(p, "Icon_Play"); }
            {
                var p = new Painter(128, 128);
                p.Fill(Arc(0.5f, 0.5f, 0.24f, 0.36f, 60f, 350f), W);
                p.Fill(Poly(0.62f, 0.86f, 0.9f, 0.6f, 0.58f, 0.52f), W);
                SaveSprite(p, "Icon_Retry");
            }
            {
                var p = new Painter(128, 128);
                p.Fill(Union(Poly(0.12f, 0.52f, 0.5f, 0.86f, 0.88f, 0.52f), RRect(0.22f, 0.14f, 0.78f, 0.56f, 0.03f)), W);
                p.Cut(RRect(0.43f, 0.14f, 0.57f, 0.38f, 0.02f));
                SaveSprite(p, "Icon_Home");
            }
            { var p = new Painter(128, 128); p.Fill(Union(Poly(0.2f, 0.18f, 0.2f, 0.82f, 0.66f, 0.5f), RRect(0.68f, 0.18f, 0.8f, 0.82f, 0.03f)), W); SaveSprite(p, "Icon_Next"); }
            { var p = new Painter(128, 128); p.Fill(Union(Poly(0.12f, 0.5f, 0.46f, 0.84f, 0.46f, 0.16f), RRect(0.4f, 0.4f, 0.88f, 0.6f, 0.04f)), W); SaveSprite(p, "Icon_Back"); }
            {
                var p = new Painter(128, 128);
                p.Fill(Union(RRect(0.1f, 0.22f, 0.9f, 0.74f, 0.08f), RRect(0.34f, 0.66f, 0.62f, 0.82f, 0.04f)), W);
                p.Cut(Circle(0.5f, 0.48f, 0.19f));
                p.Fill(Circle(0.5f, 0.48f, 0.12f), W);
                SaveSprite(p, "Icon_Camera");
            }
            // steering wheel (coloured)
            {
                var p = new Painter(384, 384);
                p.Fill(Ring(0.5f, 0.5f, 0.355f, 0.49f), Hex(0x23272E));
                p.Fill(Ring(0.5f, 0.5f, 0.455f, 0.49f), Hex(0x3B414B));
                p.Fill(Ring(0.5f, 0.5f, 0.355f, 0.375f), Hex(0x3B414B));
                p.Fill(Arc(0.5f, 0.5f, 0.37f, 0.48f, 60f, 120f), Hex(0xE9A23B));
                p.Fill(Capsule(0.5f, 0.5f, 0.14f, 0.44f, 0.055f), Hex(0x2C3139));
                p.Fill(Capsule(0.5f, 0.5f, 0.86f, 0.44f, 0.055f), Hex(0x2C3139));
                p.Fill(Capsule(0.5f, 0.5f, 0.5f, 0.12f, 0.06f), Hex(0x2C3139));
                p.Fill(Circle(0.5f, 0.5f, 0.15f), Hex(0x1C1F24));
                p.Fill(Ring(0.5f, 0.5f, 0.12f, 0.15f), Hex(0x4A515C));
                p.Fill(Star(0.5f, 0.5f, 0.035f, 0.075f, 5), Hex(0xE9A23B));
                SaveSprite(p, "Wheel");
            }
            // pedals (coloured)
            {
                var p = new Painter(170, 290);
                p.Fill(RRect(0.02f, 0.02f, 0.98f, 0.98f, 0.16f), Hex(0x2B3038));
                p.Fill(RRect(0.08f, 0.05f, 0.92f, 0.95f, 0.12f), Hex(0x9AA5B1));
                for (int i = 0; i < 7; i++) { float y0 = 0.14f + i * 0.11f; p.Fill(RRect(0.18f, y0, 0.82f, y0 + 0.045f, 0.02f), Hex(0x5E6874)); }
                p.Fill(Poly(0.5f, 0.93f, 0.66f, 0.86f, 0.34f, 0.86f), Hex(0x2EBF6E));
                SaveSprite(p, "Pedal_Gas");
            }
            {
                var p = new Painter(230, 200);
                p.Fill(RRect(0.02f, 0.02f, 0.98f, 0.98f, 0.18f), Hex(0x2B3038));
                p.Fill(RRect(0.06f, 0.07f, 0.94f, 0.93f, 0.14f), Hex(0x9AA5B1));
                for (int i = 0; i < 5; i++) { float y0 = 0.2f + i * 0.13f; p.Fill(RRect(0.16f, y0, 0.84f, y0 + 0.06f, 0.02f), Hex(0x5E6874)); }
                p.Fill(RRect(0.4f, 0.84f, 0.6f, 0.9f, 0.02f), Hex(0xE5484D));
                SaveSprite(p, "Pedal_Brake");
            }
            {
                var p = new Painter(128, 128);
                p.Fill(Union(Arc(0.5f, 0.56f, 0.15f, 0.24f, 0f, 180f), Rect(0.26f, 0.42f, 0.35f, 0.58f), Rect(0.65f, 0.42f, 0.74f, 0.58f)), W);
                p.Fill(RRect(0.2f, 0.12f, 0.8f, 0.52f, 0.06f), W);
                p.Cut(Union(Circle(0.5f, 0.35f, 0.06f), Rect(0.475f, 0.2f, 0.525f, 0.34f)));
                SaveSprite(p, "Icon_Lock");
            }
            {
                var p = new Painter(128, 128);
                p.Fill(Poly(0.22f, 0.1f, 0.78f, 0.1f, 0.78f, 0.74f, 0.6f, 0.9f, 0.22f, 0.9f), W);
                p.Cut(RRect(0.3f, 0.7f, 0.52f, 0.82f, 0.03f));
                p.Fill(Capsule(0.8f, 0.78f, 0.9f, 0.9f, 0.05f), W);
                p.Cut(Union(Capsule(0.32f, 0.22f, 0.68f, 0.58f, 0.035f), Capsule(0.32f, 0.58f, 0.68f, 0.22f, 0.035f)));
                SaveSprite(p, "Icon_Fuel");
            }
            Shape speaker = Poly(0.12f, 0.38f, 0.3f, 0.38f, 0.52f, 0.18f, 0.52f, 0.82f, 0.3f, 0.62f, 0.12f, 0.62f);
            { var p = new Painter(128, 128); p.Fill(Union(speaker, Arc(0.52f, 0.5f, 0.14f, 0.2f, 300f, 60f), Arc(0.52f, 0.5f, 0.27f, 0.33f, 305f, 55f)), W); SaveSprite(p, "Icon_Sound"); }
            { var p = new Painter(128, 128); p.Fill(Union(speaker, Capsule(0.64f, 0.36f, 0.88f, 0.64f, 0.04f), Capsule(0.64f, 0.64f, 0.88f, 0.36f, 0.04f)), W); SaveSprite(p, "Icon_SoundOff"); }
            {
                var p = new Painter(128, 128);
                var teeth = new List<Shape> { Circle(0.5f, 0.5f, 0.3f) };
                for (int i = 0; i < 8; i++) teeth.Add(Rotated(RRect(0.44f, 0.72f, 0.56f, 0.9f, 0.02f), 0.5f, 0.5f, i * 45f));
                p.Fill(Union(teeth.ToArray()), W);
                p.Cut(Circle(0.5f, 0.5f, 0.13f));
                SaveSprite(p, "Icon_Settings");
            }
            { var p = new Painter(128, 128); p.Fill(Union(Capsule(0.18f, 0.52f, 0.4f, 0.28f, 0.07f), Capsule(0.4f, 0.28f, 0.82f, 0.74f, 0.07f)), W); SaveSprite(p, "Icon_Check"); }
            Shape carShape = Union(RRect(0.06f, 0.3f, 0.94f, 0.56f, 0.08f), Poly(0.26f, 0.55f, 0.36f, 0.76f, 0.66f, 0.76f, 0.78f, 0.55f));
            {
                var p = new Painter(128, 128);
                p.Fill(carShape, W);
                p.Cut(Union(Circle(0.27f, 0.3f, 0.12f), Circle(0.73f, 0.3f, 0.12f)));
                p.Fill(Union(Circle(0.27f, 0.3f, 0.09f), Circle(0.73f, 0.3f, 0.09f)), W);
                p.Cut(Union(Poly(0.38f, 0.58f, 0.44f, 0.71f, 0.5f, 0.71f, 0.5f, 0.58f), Poly(0.54f, 0.58f, 0.54f, 0.71f, 0.63f, 0.71f, 0.7f, 0.58f)));
                SaveSprite(p, "Icon_Car");
            }
            {
                var p = new Painter(128, 128);
                p.Fill(Union(Arc(0.5f, 0.62f, 0.0f, 0.26f, 180f, 360f), Rect(0.24f, 0.62f, 0.76f, 0.86f), Rect(0.45f, 0.24f, 0.55f, 0.4f), RRect(0.3f, 0.12f, 0.7f, 0.24f, 0.03f),
                    Arc(0.24f, 0.66f, 0.06f, 0.12f, 90f, 270f), Arc(0.76f, 0.66f, 0.06f, 0.12f, 270f, 90f)), W);
                SaveSprite(p, "Icon_Trophy");
            }
            { var p = new Painter(128, 128); p.Fill(Union(Poly(0.5f, 0.9f, 0.14f, 0.5f, 0.86f, 0.5f), RRect(0.4f, 0.1f, 0.6f, 0.55f, 0.03f)), W); SaveSprite(p, "Icon_Arrow"); }
            {
                var p = new Painter(128, 128);
                var wrench = Union(Capsule(0.3f, 0.3f, 0.66f, 0.66f, 0.07f), Circle(0.72f, 0.72f, 0.17f));
                p.Fill(wrench, W);
                p.Cut(Union(Rotated(Rect(0.66f, 0.72f, 0.78f, 0.95f), 0.72f, 0.72f, -45f), Circle(0.3f, 0.3f, 0.035f)));
                SaveSprite(p, "Icon_Wrench");
            }
            {
                var p = new Painter(128, 128);
                p.Fill(RRect(0.18f, 0.08f, 0.25f, 0.92f, 0.02f), W);
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 5; c++)
                        p.Fill(Rect(0.25f + c * 0.12f, 0.5f + r * 0.1f, 0.37f + c * 0.12f, 0.6f + r * 0.1f), (r + c) % 2 == 0 ? W : new Color(1, 1, 1, 0.35f));
                SaveSprite(p, "Icon_Flag");
            }
            {
                var p = new Painter(128, 128);
                // a bulb horn: squeeze bulb, tube and flared trumpet, with sound arcs (unlike the loudspeaker "sound" icon)
                p.Fill(Union(Circle(0.17f, 0.42f, 0.13f), Capsule(0.27f, 0.46f, 0.5f, 0.5f, 0.045f),
                    Poly(0.45f, 0.44f, 0.45f, 0.56f, 0.72f, 0.8f, 0.72f, 0.2f), RRect(0.71f, 0.17f, 0.79f, 0.83f, 0.03f),
                    Arc(0.78f, 0.5f, 0.09f, 0.14f, 320f, 40f)), W);
                SaveSprite(p, "Icon_Horn");
            }

            // app icon (coloured)
            {
                var p = new Painter(256, 256);
                p.Fill(RRect(0.02f, 0.02f, 0.98f, 0.98f, 0.22f), Hex(0xFF8A1E));
                p.Fill(RRect(0.02f, 0.02f, 0.98f, 0.5f, 0.22f), Hex(0xF06A12));
                p.Fill(Rect(0.02f, 0.3f, 0.98f, 0.5f), Hex(0xF06A12));
                p.Fill(Rect(0.02f, 0.18f, 0.98f, 0.3f), Hex(0x2F3237));
                for (int i = 0; i < 5; i++) p.Fill(Rect(0.06f + i * 0.2f, 0.235f, 0.16f + i * 0.2f, 0.25f), Hex(0xF2C230));
                Shape body = Union(RRect(0.14f, 0.3f, 0.86f, 0.5f, 0.07f), Poly(0.3f, 0.49f, 0.39f, 0.66f, 0.63f, 0.66f, 0.73f, 0.49f));
                p.Fill(body, Hex(0xE63946));
                p.Fill(Union(Poly(0.4f, 0.52f, 0.45f, 0.62f, 0.5f, 0.62f, 0.5f, 0.52f), Poly(0.53f, 0.52f, 0.53f, 0.62f, 0.61f, 0.62f, 0.67f, 0.52f)), Hex(0x2C3E50));
                p.Fill(Union(Circle(0.32f, 0.3f, 0.09f), Circle(0.7f, 0.3f, 0.09f)), Hex(0x1F2023));
                p.Fill(Union(Circle(0.32f, 0.3f, 0.045f), Circle(0.7f, 0.3f, 0.045f)), Hex(0xC9CDD3));
                p.Fill(Star(0.5f, 0.82f, 0.04f, 0.09f, 5), Hex(0xFFF1B0));
                pendingTextures.Add(SavePng(p, "AppIcon"));
            }

            ConfigureImports();
            return "textures written to " + TexDir;
        }
    }
}
