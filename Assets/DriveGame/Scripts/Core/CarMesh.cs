using System.Collections.Generic;
using UnityEngine;

namespace DriveGame
{
    public enum CarStyle { Coupe, Sedan, Hatch, SUV, Taxi, Police, Van, Truck, Bus }

    /// <summary>
    /// Procedural car bodies: smooth lofted panels with rounded sides, open wheel arches, a glasshouse with pillars
    /// and modelled lights, grille, mirrors and trim. Cars face +Z and stand on y = 0.
    /// </summary>
    public static class CarMesh
    {
        /// <summary>Everything that shapes one vehicle. Keys are (z, height) points from tail to nose.</summary>
        public sealed class Spec
        {
            public float length, width, ground, wheelR, wheelW, axleF, axleR;
            public Vector2[] belt;                 // bonnet / window-line / boot height along the car
            public Vector2[] roof;                 // glasshouse outline; first and last points sit on the belt
            public float roofFrom, roofTo;         // painted roof panel (the slopes outside it are glass)
            public float cabinBase, cabinTop;      // half widths of the glasshouse at belt and roof
            public float[] pillars = new float[0]; // z of the painted window pillars
            public float glassFrom = -100f;        // no side windows behind this (vans)
            public float noseTaper = 0.13f, tailTaper = 0.09f;
            public float[] doors = new float[0];
            public float zMin = -1000f, zMax = 1000f; // body limits (truck cab only covers the front)
        }

        public static float Sample(Vector2[] keys, float z)
        {
            if (z <= keys[0].x) return keys[0].y;
            for (int i = 1; i < keys.Length; i++)
                if (z <= keys[i].x) return Mathf.Lerp(keys[i - 1].y, keys[i].y, (z - keys[i - 1].x) / Mathf.Max(0.0001f, keys[i].x - keys[i - 1].x));
            return keys[keys.Length - 1].y;
        }

        static Vector2 K(float z, float y) { return new Vector2(z, y); }

        static float Back(Spec s) { return Mathf.Max(-s.length * 0.5f, s.zMin); }
        static float Front(Spec s) { return Mathf.Min(s.length * 0.5f, s.zMax); }

        /// <summary>Half width of the body at z (rounded in at the nose and tail).</summary>
        public static float HalfWidth(Spec s, float z)
        {
            float mid = (Back(s) + Front(s)) * 0.5f, half = (Front(s) - Back(s)) * 0.5f;
            float t = Mathf.Clamp((z - mid) / half, -1f, 1f);
            float k = t > 0f ? s.noseTaper : s.tailTaper;
            float t2 = t * t;
            return s.width * 0.5f * (1f - k * t2 * t2 * t2);
        }

        static float ArchRadius(Spec s) { return s.wheelR + 0.07f; }

        static float LowEdge(Spec s, float z)
        {
            float end = Mathf.Min(z - Back(s), Front(s) - z);
            float y = s.ground + Mathf.Max(0f, 0.18f - end) * 0.6f; // bumpers tuck up at the very ends
            float r = ArchRadius(s);
            float dzF = z - s.axleF, dzR = z - s.axleR;
            if (Mathf.Abs(dzF) < r) y = Mathf.Max(y, s.wheelR + Mathf.Sqrt(r * r - dzF * dzF));
            if (Mathf.Abs(dzR) < r) y = Mathf.Max(y, s.wheelR + Mathf.Sqrt(r * r - dzR * dzR));
            return y;
        }

        static List<float> Stations(float a, float b, float step, IEnumerable<float> extra)
        {
            var list = new List<float> { a, b };
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / step));
            for (int i = 1; i < n; i++) list.Add(a + (b - a) * i / n);
            foreach (var z in extra) if (z > a && z < b) list.Add(z);
            list.Sort();
            for (int i = list.Count - 1; i > 0; i--) if (list[i] - list[i - 1] < 0.012f) list.RemoveAt(i < list.Count - 1 ? i : i - 1);
            return list;
        }

        const int Side = 7; // points from the bottom edge of the side panel to the centre line on top

        static Vector3[] BodySection(Spec s, float z)
        {
            float w = HalfWidth(s, z), low = LowEdge(s, z), top = Mathf.Max(Sample(s.belt, z), low + 0.1f), h = top - low;
            return new[]
            {
                new Vector3(w * 0.94f, low, z),
                new Vector3(w * 0.99f, low + Mathf.Min(0.07f, h * 0.2f), z),
                new Vector3(w, low + h * 0.55f, z),
                new Vector3(w * 0.975f, top - Mathf.Min(0.1f, h * 0.25f), z),
                new Vector3(w * 0.9f, top - 0.012f, z),
                new Vector3(w * 0.5f, top + 0.025f, z),
                new Vector3(0f, top + 0.035f, z),
            };
        }

        /// <summary>Joins consecutive cross-sections into a smooth skin, mirrored to both sides.</summary>
        static void Skin(MeshBuilder mb, List<Vector3[]> sec, System.Func<int, int, int> color)
        {
            int n = sec.Count, m = sec[0].Length;
            var nor = new Vector3[n, m];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    Vector3 along = sec[Mathf.Min(n - 1, i + 1)][j] - sec[Mathf.Max(0, i - 1)][j];
                    Vector3 up = sec[i][Mathf.Min(m - 1, j + 1)] - sec[i][Mathf.Max(0, j - 1)];
                    Vector3 v = Vector3.Cross(up, along);
                    if (v.sqrMagnitude < 1e-12f) v = new Vector3(1f, 0f, 0f);
                    if (sec[i][j].x < 0.001f) v.x = 0f;
                    nor[i, j] = v.normalized;
                }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < m - 1; j++)
                {
                    int c = color(i, j);
                    Vector3 a = sec[i][j], b = sec[i + 1][j], cc = sec[i + 1][j + 1], d = sec[i][j + 1];
                    mb.SmoothQuad(a, b, cc, d, nor[i, j], nor[i + 1, j], nor[i + 1, j + 1], nor[i, j + 1], c);
                    mb.SmoothQuad(Mirror(a), Mirror(b), Mirror(cc), Mirror(d), Mirror(nor[i, j]), Mirror(nor[i + 1, j]), Mirror(nor[i + 1, j + 1]), Mirror(nor[i, j + 1]), c);
                }
        }

        static Vector3 Mirror(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }

        static void Cap(MeshBuilder mb, Vector3[] sec, Vector3 dir, int color)
        {
            Vector3 c = new Vector3(0f, (sec[0].y + sec[sec.Length - 1].y) * 0.5f, sec[0].z);
            Vector3 bottom = new Vector3(0f, sec[0].y, sec[0].z);
            for (int side = 0; side < 2; side++)
            {
                for (int j = 0; j < sec.Length - 1; j++)
                    mb.Tri(c, side == 0 ? sec[j] : Mirror(sec[j]), side == 0 ? sec[j + 1] : Mirror(sec[j + 1]), dir, color);
                mb.Tri(c, bottom, side == 0 ? sec[0] : Mirror(sec[0]), dir, color);
            }
        }

        static void Body(MeshBuilder mb, Spec s, int paint)
        {
            float a = Back(s), b = Front(s), r = ArchRadius(s);
            var extra = new List<float> { a + 0.09f, a + 0.18f, b - 0.09f, b - 0.18f };
            foreach (var k in s.belt) extra.Add(k.x);
            foreach (var axle in new[] { s.axleF, s.axleR })
                for (int i = 0; i <= 10; i++) extra.Add(axle - Mathf.Cos(Mathf.PI * i / 10f) * r);
            var z = Stations(a, b, 0.24f, extra);
            var sec = new List<Vector3[]>(z.Count);
            foreach (var zz in z) sec.Add(BodySection(s, zz));
            Skin(mb, sec, (i, j) => j == 0 ? Pal.Dark : paint);
            Cap(mb, sec[0], Vector3.back, paint);
            Cap(mb, sec[sec.Count - 1], Vector3.forward, paint);

            // underside and wheel wells (so nothing is see-through)
            float inner = s.width * 0.5f - s.wheelW - 0.06f;
            mb.Quad(new Vector3(-inner, s.ground, a + 0.1f), new Vector3(inner, s.ground, a + 0.1f),
                    new Vector3(inner, s.ground, b - 0.1f), new Vector3(-inner, s.ground, b - 0.1f), Vector3.down, Pal.Dark);
            for (int i = 0; i < z.Count - 1; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float y0 = LowEdge(s, z[i]), y1 = LowEdge(s, z[i + 1]);
                    mb.Quad(new Vector3(side * inner, y0, z[i]), new Vector3(side * sec[i][0].x, y0, z[i]),
                            new Vector3(side * sec[i + 1][0].x, y1, z[i + 1]), new Vector3(side * inner, y1, z[i + 1]), Vector3.down, Pal.Dark);
                }
            foreach (var axle in new[] { s.axleF, s.axleR })
            {
                if (axle < a || axle > b) continue;
                float wellTop = Mathf.Min(s.wheelR + r, Mathf.Min(Sample(s.belt, axle - r), Sample(s.belt, axle + r)) - 0.06f);
                mb.Box(new Vector3(0f, (s.ground + wellTop) * 0.5f, axle), new Vector3(inner * 2f, wellTop - s.ground, r * 1.9f), Pal.Dark);
                // arch lip
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 12; i++)
                    {
                        float t0 = Mathf.PI * i / 12f, t1 = Mathf.PI * (i + 1) / 12f;
                        float z0 = axle + Mathf.Cos(t0) * r, z1 = axle + Mathf.Cos(t1) * r;
                        float x0 = side * (HalfWidth(s, z0) + 0.012f), x1 = side * (HalfWidth(s, z1) + 0.012f);
                        float o = r + 0.055f;
                        mb.Quad(new Vector3(x0, s.wheelR + Mathf.Sin(t0) * r, z0), new Vector3(x1, s.wheelR + Mathf.Sin(t1) * r, z1),
                                new Vector3(x1, s.wheelR + Mathf.Sin(t1) * o, axle + Mathf.Cos(t1) * o), new Vector3(x0, s.wheelR + Mathf.Sin(t0) * o, axle + Mathf.Cos(t0) * o),
                                new Vector3(side, 0f, 0f), Pal.Dark);
                    }
            }
        }

        static void Cabin(MeshBuilder mb, Spec s, int paint)
        {
            if (s.roof == null) return;
            float a = s.roof[0].x, b = s.roof[s.roof.Length - 1].x, full = 0f;
            foreach (var k in s.roof) full = Mathf.Max(full, k.y - Sample(s.belt, k.x));
            var extra = new List<float> { s.roofFrom, s.roofTo };
            foreach (var k in s.roof) extra.Add(k.x);
            foreach (var p in s.pillars) { extra.Add(p - 0.055f); extra.Add(p + 0.055f); }
            var z = Stations(a, b, 0.3f, extra);
            var sec = new List<Vector3[]>(z.Count);
            foreach (var zz in z)
            {
                float belt = Sample(s.belt, zz) - 0.02f, top = Mathf.Max(belt, Sample(s.roof, zz)), h = top - belt;
                System.Func<float, float> w = y => Mathf.Lerp(s.cabinBase, s.cabinTop, Mathf.Clamp01((y - belt) / Mathf.Max(0.1f, full)));
                float y1 = belt + h * 0.86f;
                sec.Add(new[]
                {
                    new Vector3(w(belt), belt, zz),
                    new Vector3(w(y1), y1, zz),
                    new Vector3(w(top) * 0.9f, top, zz),
                    new Vector3(w(top) * 0.5f, top + 0.03f * Mathf.Clamp01(h * 4f), zz),
                    new Vector3(0f, top + 0.042f * Mathf.Clamp01(h * 4f), zz),
                });
            }
            Skin(mb, sec, (i, j) =>
            {
                float mid = (z[i] + z[i + 1]) * 0.5f;
                if (j == 1) return paint;                         // roof rails / pillar frame
                if (j >= 2) return mid > s.roofFrom && mid < s.roofTo ? paint : Pal.Glass;
                if (mid < s.glassFrom) return paint;
                foreach (var p in s.pillars) if (Mathf.Abs(mid - p) < 0.06f) return Pal.Dark;
                return Pal.Glass;
            });
            // chrome line under the side windows
            for (int i = 0; i < z.Count - 1; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p0 = sec[i][0], p1 = sec[i + 1][0];
                    mb.Quad(new Vector3(side * (p0.x + 0.008f), p0.y + 0.012f, p0.z), new Vector3(side * (p1.x + 0.008f), p1.y + 0.012f, p1.z),
                            new Vector3(side * (p1.x + 0.006f), p1.y + 0.04f, p1.z), new Vector3(side * (p0.x + 0.006f), p0.y + 0.04f, p0.z), new Vector3(side, 0f, 0f), Pal.Chrome);
                }
        }

        static void Face(MeshBuilder mb, float x, float y, float z, float w, float h, float dir, int color)
        {
            mb.Panel(new Vector3(x, y, z), Vector3.right, Vector3.up, new Vector3(0f, 0f, dir), w, h, color);
        }

        /// <summary>Where the rear lamps sit: x from the centre, height and z of the tail face.</summary>
        public static Vector3 TailLamp(Spec s)
        {
            float a = -s.length * 0.5f;
            float y = Mathf.Min(Sample(s.belt, a) - 0.13f, 1.05f);
            float lw = Mathf.Min(0.42f, s.width * 0.2f);
            return new Vector3(s.width * 0.5f * (1f - s.tailTaper) - lw * 0.55f, y, a);
        }

        public static Vector3 HeadLamp(Spec s)
        {
            float b = s.length * 0.5f;
            float y = Mathf.Min(Sample(s.belt, b) - 0.14f, 1.0f);
            return new Vector3(s.width * 0.5f * (1f - s.noseTaper) - 0.23f, y, b);
        }

        static void Details(MeshBuilder mb, Spec s, int paint)
        {
            float a = -s.length * 0.5f, b = s.length * 0.5f;
            float hwF = HalfWidth(s, Front(s)), hwR = s.width * 0.5f * (1f - s.tailTaper);
            Vector3 head = HeadLamp(s), tail = TailLamp(s);
            float lw = Mathf.Min(0.42f, s.width * 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                Face(mb, side * head.x, head.y, b + 0.006f, 0.4f, 0.15f, 1f, Pal.Chrome);
                Face(mb, side * head.x, head.y, b + 0.011f, 0.34f, 0.105f, 1f, Pal.Headlight);
                Face(mb, side * (head.x + 0.1f), head.y - 0.11f, b + 0.009f, 0.14f, 0.045f, 1f, Pal.Indicator);
                Face(mb, side * tail.x, tail.y, a - 0.006f, lw, 0.15f, -1f, Pal.Dark);
                Face(mb, side * tail.x, tail.y, a - 0.011f, lw - 0.05f, 0.105f, -1f, Pal.Taillight);
                // exhaust
                mb.Cylinder(new Vector3(side * hwR * 0.55f, s.ground + 0.07f, a + 0.02f), Vector3.forward, 0.055f, 0.055f, 0.14f, 10, Pal.Chrome, Pal.Black);
            }
            // grille with bars, lower intake, splitter, diffuser and number plates
            float gw = Mathf.Max(0.3f, (head.x - 0.24f) * 2f), gy = head.y - 0.02f;
            Face(mb, 0f, gy, b + 0.007f, gw, 0.17f, 1f, Pal.Dark);
            for (int i = -1; i <= 1; i++) Face(mb, 0f, gy + i * 0.047f, b + 0.012f, gw * 0.9f, 0.013f, 1f, Pal.Chrome);
            float iy = s.ground + 0.17f;
            Face(mb, 0f, iy, b + 0.007f, hwF * 1.35f, 0.12f, 1f, Pal.Rubber);
            mb.Box(new Vector3(0f, s.ground + 0.075f, b - 0.04f), new Vector3(hwF * 1.82f, 0.07f, 0.16f), Pal.Rubber);
            mb.Box(new Vector3(0f, s.ground + 0.1f, a + 0.04f), new Vector3(hwR * 1.84f, 0.14f, 0.14f), Pal.Rubber);
            Face(mb, 0f, iy, b + 0.014f, 0.44f, 0.11f, 1f, Pal.White);
            Face(mb, 0f, Mathf.Max(s.ground + 0.27f, tail.y - 0.1f), a - 0.012f, 0.44f, 0.11f, -1f, Pal.White);
        }

        static void Mirrors(MeshBuilder mb, Spec s, int paint, float z, float y)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float w = HalfWidth(s, z);
                mb.Box(new Vector3(side * (w + 0.02f), y, z), new Vector3(0.12f, 0.04f, 0.06f), Pal.Dark);
                mb.Taper(new Vector3(side * (w + 0.11f), y - 0.02f, z), 0.13f, 0.13f, 0.1f, 0.07f, 0.11f, -0.02f, paint, paint);
                Face(mb, side * (w + 0.11f), y + 0.035f, z - 0.068f, 0.1f, 0.075f, -1f, Pal.GlassLight);
            }
        }

        static void Doors(MeshBuilder mb, Spec s)
        {
            if (s.doors.Length == 0) return;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < s.doors.Length; i++)
                {
                    float z = s.doors[i], x = side * (HalfWidth(s, z) + 0.004f);
                    float y0 = Mathf.Max(LowEdge(s, z) + 0.08f, s.ground + 0.1f), y1 = Sample(s.belt, z) - 0.09f;
                    mb.Panel(new Vector3(x, (y0 + y1) * 0.5f, z), Vector3.forward, Vector3.up, new Vector3(side, 0f, 0f), 0.014f, y1 - y0, Pal.Dark);
                    if (i == s.doors.Length - 1) continue; // handle near the rear edge of each door
                    mb.Box(new Vector3(x, y1 - 0.06f, z + 0.17f), new Vector3(0.02f, 0.035f, 0.15f), Pal.Chrome);
                }
        }

        static void Stripes(MeshBuilder mb, Spec s)
        {
            var z = Stations(Back(s) + 0.02f, Front(s) - 0.02f, 0.2f, new[] { s.roof[0].x, s.roof[s.roof.Length - 1].x });
            foreach (var x in new[] { -0.2f, 0.2f })
                for (int i = 0; i < z.Count - 1; i++)
                {
                    float z0 = z[i], z1 = z[i + 1], mid = (z0 + z1) * 0.5f;
                    bool cabin = mid > s.roof[0].x && mid < s.roof[s.roof.Length - 1].x;
                    if (cabin && (mid < s.roofFrom || mid > s.roofTo)) continue;
                    float y0 = cabin ? Sample(s.roof, z0) + 0.047f : Sample(s.belt, z0) + 0.042f;
                    float y1 = cabin ? Sample(s.roof, z1) + 0.047f : Sample(s.belt, z1) + 0.042f;
                    mb.Quad(new Vector3(x - 0.075f, y0, z0), new Vector3(x + 0.075f, y0, z0), new Vector3(x + 0.075f, y1, z1), new Vector3(x - 0.075f, y1, z1), Vector3.up, Pal.White);
                }
        }

        // ------------------------------------------------------------------ the fleet
        public static Spec Coupe()
        {
            return new Spec
            {
                length = 4.2f, width = 1.82f, ground = 0.22f, wheelR = 0.34f, wheelW = 0.24f, axleF = 1.32f, axleR = -1.32f,
                belt = new[] { K(-2.1f, 0.78f), K(-1.9f, 0.86f), K(-1.35f, 0.87f), K(-0.9f, 0.86f), K(0.7f, 0.86f), K(1.32f, 0.84f), K(1.75f, 0.76f), K(2.1f, 0.6f) },
                roof = new[] { K(-1.55f, 0.85f), K(-1.05f, 1.12f), K(-0.65f, 1.27f), K(-0.25f, 1.31f), K(0.1f, 1.27f), K(0.85f, 0.84f) },
                roofFrom = -0.7f, roofTo = 0.12f, cabinBase = 0.79f, cabinTop = 0.6f,
                pillars = new[] { -0.55f }, doors = new[] { -0.6f, 0.62f }, noseTaper = 0.17f, tailTaper = 0.11f,
            };
        }

        public static Spec Sedan()
        {
            return new Spec
            {
                length = 4.3f, width = 1.8f, ground = 0.25f, wheelR = 0.33f, wheelW = 0.24f, axleF = 1.36f, axleR = -1.36f,
                belt = new[] { K(-2.15f, 0.86f), K(-1.95f, 0.95f), K(-1.3f, 0.95f), K(0.9f, 0.9f), K(1.7f, 0.8f), K(2.15f, 0.68f) },
                roof = new[] { K(-1.55f, 0.94f), K(-0.95f, 1.38f), K(-0.3f, 1.45f), K(0.3f, 1.41f), K(1.05f, 0.88f) },
                roofFrom = -0.95f, roofTo = 0.32f, cabinBase = 0.79f, cabinTop = 0.63f,
                pillars = new[] { -0.25f, -1.05f }, doors = new[] { -1.02f, -0.22f, 0.75f },
            };
        }

        public static Spec Hatch()
        {
            return new Spec
            {
                length = 3.8f, width = 1.72f, ground = 0.25f, wheelR = 0.31f, wheelW = 0.24f, axleF = 1.2f, axleR = -1.2f,
                belt = new[] { K(-1.9f, 0.9f), K(-1.7f, 0.96f), K(0.75f, 0.9f), K(1.4f, 0.8f), K(1.9f, 0.66f) },
                roof = new[] { K(-1.88f, 0.94f), K(-1.62f, 1.38f), K(-1.2f, 1.49f), K(-0.3f, 1.5f), K(0.2f, 1.42f), K(0.95f, 0.88f) },
                roofFrom = -1.55f, roofTo = 0.2f, cabinBase = 0.76f, cabinTop = 0.62f,
                pillars = new[] { -0.3f, -1.3f }, doors = new[] { -0.3f, 0.72f }, tailTaper = 0.07f,
            };
        }

        public static Spec SUV()
        {
            return new Spec
            {
                length = 4.5f, width = 1.92f, ground = 0.33f, wheelR = 0.40f, wheelW = 0.26f, axleF = 1.45f, axleR = -1.45f,
                belt = new[] { K(-2.25f, 1.08f), K(-2.05f, 1.14f), K(0.85f, 1.1f), K(1.7f, 1.0f), K(2.25f, 0.86f) },
                roof = new[] { K(-2.22f, 1.12f), K(-1.98f, 1.7f), K(-1.5f, 1.82f), K(0.1f, 1.82f), K(0.45f, 1.74f), K(1.15f, 1.07f) },
                roofFrom = -1.92f, roofTo = 0.45f, cabinBase = 0.87f, cabinTop = 0.74f,
                pillars = new[] { -0.3f, -1.4f }, doors = new[] { -1.15f, -0.28f, 0.8f }, noseTaper = 0.09f, tailTaper = 0.06f,
            };
        }

        static Spec Van()
        {
            return new Spec
            {
                length = 4.9f, width = 1.95f, ground = 0.3f, wheelR = 0.36f, wheelW = 0.24f, axleF = 1.6f, axleR = -1.7f,
                belt = new[] { K(-2.45f, 1.17f), K(1.5f, 1.15f), K(2.1f, 1.04f), K(2.45f, 0.86f) },
                roof = new[] { K(-2.43f, 1.16f), K(-2.34f, 2.0f), K(-2.0f, 2.1f), K(0.9f, 2.1f), K(1.25f, 2.0f), K(2.08f, 1.05f) },
                roofFrom = -2.36f, roofTo = 1.25f, cabinBase = 0.91f, cabinTop = 0.84f,
                pillars = new[] { 0.35f }, glassFrom = 0.3f, doors = new[] { -1.0f, 0.35f, 1.55f }, noseTaper = 0.1f, tailTaper = 0.03f,
            };
        }

        static Spec Bus()
        {
            return new Spec
            {
                length = 9.0f, width = 2.45f, ground = 0.34f, wheelR = 0.5f, wheelW = 0.32f, axleF = 3.0f, axleR = -2.6f,
                belt = new[] { K(-4.5f, 1.4f), K(4.5f, 1.3f) },
                roof = new[] { K(-4.49f, 1.4f), K(-4.42f, 2.82f), K(-4.1f, 2.96f), K(3.9f, 2.96f), K(4.3f, 2.82f), K(4.49f, 1.32f) },
                roofFrom = -4.4f, roofTo = 4.3f, cabinBase = 1.19f, cabinTop = 1.13f,
                pillars = new[] { -3.3f, -2.1f, -0.9f, 0.3f, 1.5f, 2.7f, 3.75f }, doors = new[] { 2.6f, 3.7f }, noseTaper = 0.04f, tailTaper = 0.03f,
            };
        }

        static Spec TruckCab()
        {
            return new Spec
            {
                length = 6.6f, width = 2.2f, ground = 0.42f, wheelR = 0.45f, wheelW = 0.32f, axleF = 2.35f, axleR = -2.1f,
                belt = new[] { K(1.45f, 1.55f), K(2.9f, 1.52f), K(3.3f, 1.38f) },
                roof = new[] { K(1.46f, 1.54f), K(1.52f, 2.45f), K(1.8f, 2.55f), K(2.65f, 2.55f), K(2.95f, 2.45f), K(3.24f, 1.46f) },
                roofFrom = 1.5f, roofTo = 2.95f, cabinBase = 1.05f, cabinTop = 0.98f,
                pillars = new[] { 2.05f }, glassFrom = 2.05f, doors = new[] { 2.0f, 2.95f }, noseTaper = 0.07f, tailTaper = 0.02f, zMin = 1.45f,
            };
        }

        public static Spec For(CarStyle style)
        {
            switch (style)
            {
                case CarStyle.Coupe: return Coupe();
                case CarStyle.Hatch: return Hatch();
                case CarStyle.SUV: return SUV();
                case CarStyle.Van: return Van();
                case CarStyle.Truck: return TruckCab();
                case CarStyle.Bus: return Bus();
                default: return Sedan();
            }
        }

        /// <summary>Body of a car (everything except the wheels).</summary>
        public static void Build(MeshBuilder mb, CarStyle style, int paint, bool stripes)
        {
            var s = For(style);
            Body(mb, s, paint);
            Cabin(mb, s, paint);
            Details(mb, s, paint);
            Doors(mb, s);
            float mz = style == CarStyle.Truck ? 3.0f : s.roof[s.roof.Length - 1].x - 0.22f;
            if (style == CarStyle.Bus) mz = 4.25f;
            Mirrors(mb, s, paint, mz, Sample(s.belt, mz) + (style == CarStyle.Truck || style == CarStyle.Bus ? 0.45f : 0.08f));
            if (stripes) Stripes(mb, s);

            float roofZ = (s.roofFrom + s.roofTo) * 0.5f, roofY = Sample(s.roof, roofZ);
            if (style == CarStyle.Taxi)
            {
                mb.Taper(new Vector3(0f, roofY + 0.03f, roofZ), 0.74f, 0.3f, 0.6f, 0.2f, 0.19f, 0f, Pal.Taxi, Pal.Taxi);
                mb.Box(new Vector3(0f, roofY + 0.12f, roofZ), new Vector3(0.45f, 0.08f, 0.31f), Pal.Dark);
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 7; k++)
                    {
                        float z = -1.0f + k * 0.3f;
                        mb.Panel(new Vector3(side * (HalfWidth(s, z) + 0.008f), Sample(s.belt, z) - 0.16f + (k % 2) * 0.07f, z), Vector3.forward, Vector3.up,
                                 new Vector3(side, 0f, 0f), 0.15f, 0.07f, Pal.Dark);
                    }
            }
            if (style == CarStyle.Police)
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 8; k++)
                    {
                        float z = -0.95f + k * 0.22f;
                        mb.Panel(new Vector3(side * (HalfWidth(s, z) + 0.008f), 0.64f, z), Vector3.forward, Vector3.up, new Vector3(side, 0f, 0f), 0.23f, 0.34f, Pal.White);
                    }
                mb.Box(new Vector3(0f, roofY + 0.065f, roofZ), new Vector3(0.95f, 0.04f, 0.26f), Pal.Dark);
                mb.Box(new Vector3(-0.23f, roofY + 0.13f, roofZ), new Vector3(0.38f, 0.1f, 0.22f), Pal.BarrierRed);
                mb.Box(new Vector3(0.23f, roofY + 0.13f, roofZ), new Vector3(0.38f, 0.1f, 0.22f), Pal.CarBlue);
            }
            if (style == CarStyle.Truck)
            {
                mb.Box(new Vector3(0f, 0.68f, -0.9f), new Vector3(1.6f, 0.3f, 4.8f), Pal.Dark);
                Box(mb, 2.2f, 0.85f, 3.2f, -3.3f, 1.35f, 0.08f, Pal.CarWhite);
                mb.Box(new Vector3(0f, 1.42f, -0.98f), new Vector3(2.21f, 0.3f, 4.4f), paint);
                for (int side = -1; side <= 1; side += 2)
                {
                    mb.Panel(new Vector3(side * 0.85f, 0.95f, -3.33f), Vector3.right, Vector3.up, Vector3.back, 0.26f, 0.2f, Pal.Taillight);
                    mb.Box(new Vector3(side * 0.92f, 1.0f, -2.1f), new Vector3(0.32f, 0.06f, 1.15f), Pal.Dark);
                }
                mb.Box(new Vector3(0f, 0.62f, -3.28f), new Vector3(2.0f, 0.16f, 0.1f), Pal.Steel);
            }
        }

        /// <summary>A cargo box with softly rounded top edges between z0 and z1.</summary>
        static void Box(MeshBuilder mb, float width, float y0, float y1, float z0, float z1, float r, int color)
        {
            float hw = width * 0.5f;
            var poly = new[] { new Vector2(-hw, y0), new Vector2(hw, y0), new Vector2(hw, y1 - r), new Vector2(hw - r, y1), new Vector2(-hw + r, y1), new Vector2(-hw, y1 - r) };
            mb.Prism(poly, z0, z1, color, color);
        }

        // ------------------------------------------------------------------ wheels
        static void Ring(MeshBuilder mb, float x0, float r0, float x1, float r1, int seg, int color)
        {
            Vector2 d = new Vector2(x1 - x0, r1 - r0);
            Vector2 n = new Vector2(-d.y, d.x).normalized;   // (axial, radial), pointing out of the profile
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * 2f * i / seg, a1 = Mathf.PI * 2f * (i + 1) / seg;
                Vector3 u0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)), u1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1));
                Vector3 ax = new Vector3(n.x, 0f, 0f);
                mb.SmoothQuad(new Vector3(x0, 0f, 0f) + u0 * r0, new Vector3(x0, 0f, 0f) + u1 * r0, new Vector3(x1, 0f, 0f) + u1 * r1, new Vector3(x1, 0f, 0f) + u0 * r1,
                              ax + u0 * n.y, ax + u1 * n.y, ax + u1 * n.y, ax + u0 * n.y, color);
            }
        }

        /// <summary>Wheel along the local X axis: rounded tyre and a five-spoke alloy on both faces.</summary>
        public static void Wheel(MeshBuilder mb, float r, float w)
        {
            float h = w * 0.5f;
            const int seg = 20;
            // tyre profile, walked from the -X bead over the tread to the +X bead
            Ring(mb, -h, r * 0.66f, -h, r * 0.87f, seg, Pal.Tire);
            Ring(mb, -h, r * 0.87f, -h * 0.68f, r, seg, Pal.Tire);
            Ring(mb, -h * 0.68f, r, h * 0.68f, r, seg, Pal.Tire);
            Ring(mb, h * 0.68f, r, h, r * 0.87f, seg, Pal.Tire);
            Ring(mb, h, r * 0.87f, h, r * 0.66f, seg, Pal.Tire);
            for (int side = -1; side <= 1; side += 2)
            {
                mb.Cylinder(new Vector3(side * (h - 0.045f), 0f, 0f), Vector3.right, r * 0.63f, r * 0.63f, 0.03f, seg, Pal.MetalDark, Pal.MetalDark);
                for (int i = 0; i < seg; i++)   // polished outer lip
                {
                    float a0 = Mathf.PI * 2f * i / seg, a1 = Mathf.PI * 2f * (i + 1) / seg;
                    Vector3 u0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)), u1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1));
                    Vector3 o = new Vector3(side * (h - 0.004f), 0f, 0f);
                    mb.Quad(o + u0 * (r * 0.57f), o + u1 * (r * 0.57f), o + u1 * (r * 0.67f), o + u0 * (r * 0.67f), new Vector3(side, 0f, 0f), Pal.Chrome);
                }
                for (int k = 0; k < 5; k++)
                {
                    mb.SetTransform(new Vector3(side * (h - 0.02f), 0f, 0f), Quaternion.Euler(k * 72f, 0f, 0f));
                    mb.Box(new Vector3(0f, r * 0.33f, 0f), new Vector3(0.024f, r * 0.52f, r * 0.13f), Pal.Rim, true);
                    mb.ResetTransform();
                }
                mb.Cylinder(new Vector3(side * (h - 0.008f), 0f, 0f), Vector3.right, r * 0.16f, r * 0.16f, 0.026f, 10, Pal.Rim, Pal.Chrome);
            }
        }
    }
}
