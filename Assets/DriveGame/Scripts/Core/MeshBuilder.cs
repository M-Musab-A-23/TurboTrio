using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DriveGame
{
    /// <summary>
    /// Tiny flat-shaded mesh builder. Every face gets its own vertices (low-poly look) and its UVs point at one
    /// texel of the palette texture, so a whole car / building block / terrain chunk is a single draw call.
    /// Face winding is fixed automatically from an "outward" hint, so callers only list corners around a face.
    /// </summary>
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> Verts = new List<Vector3>(512);
        public readonly List<Vector3> Normals = new List<Vector3>(512);
        public readonly List<Vector2> UVs = new List<Vector2>(512);
        public readonly List<int> Tris = new List<int>(1024);

        Matrix4x4 m = Matrix4x4.identity;
        bool hasMatrix;

        public int VertexCount { get { return Verts.Count; } }

        public void Clear()
        {
            Verts.Clear(); Normals.Clear(); UVs.Clear(); Tris.Clear();
            ResetTransform();
        }

        public void SetTransform(Vector3 pos, Quaternion rot, Vector3 scale) { m = Matrix4x4.TRS(pos, rot, scale); hasMatrix = true; }
        public void SetTransform(Vector3 pos, Quaternion rot) { SetTransform(pos, rot, Vector3.one); }
        public void ResetTransform() { m = Matrix4x4.identity; hasMatrix = false; }

        Vector3 P(Vector3 p) { return hasMatrix ? m.MultiplyPoint3x4(p) : p; }
        Vector3 D(Vector3 d) { return hasMatrix ? m.MultiplyVector(d) : d; }

        // ------------------------------------------------------------------ primitives (local -> transformed)
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int color)
        {
            QuadWorld(P(a), P(b), P(c), P(d), D(outward), color);
        }

        /// <summary>Quad with its own normal per corner (curved surfaces such as car panels and tyres).</summary>
        public void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int color)
        {
            a = P(a); b = P(b); c = P(c); d = P(d);
            na = D(na).normalized; nb = D(nb).normalized; nc = D(nc).normalized; nd = D(nd).normalized;
            Vector3 face = Vector3.Cross(c - a, d - b);
            if (face.sqrMagnitude < 1e-14f) return; // degenerate
            if (Vector3.Dot(face, na + nb + nc + nd) < 0f)
            {
                Vector3 t = b; b = d; d = t;
                t = nb; nb = nd; nd = t;
            }
            Vector2 uv = Pal.UV(color);
            int i = Verts.Count;
            Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
            Normals.Add(na); Normals.Add(nb); Normals.Add(nc); Normals.Add(nd);
            for (int k = 0; k < 4; k++) UVs.Add(uv);
            Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            Tris.Add(i); Tris.Add(i + 2); Tris.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int color)
        {
            TriWorld(P(a), P(b), P(c), D(outward), color);
        }

        void QuadWorld(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(d - b, c - b);
            if (n.sqrMagnitude < 1e-14f) return; // degenerate
            if (Vector3.Dot(n, outward) < 0f) { Vector3 t = b; b = d; d = t; n = -n; }
            n.Normalize();
            Vector2 uv = Pal.UV(color);
            int i = Verts.Count;
            Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
            for (int k = 0; k < 4; k++) { Normals.Add(n); UVs.Add(uv); }
            Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            Tris.Add(i); Tris.Add(i + 2); Tris.Add(i + 3);
        }

        void TriWorld(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, outward) < 0f) { Vector3 t = b; b = c; c = t; n = -n; }
            n.Normalize();
            Vector2 uv = Pal.UV(color);
            int i = Verts.Count;
            Verts.Add(a); Verts.Add(b); Verts.Add(c);
            for (int k = 0; k < 3; k++) { Normals.Add(n); UVs.Add(uv); }
            Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
        }

        /// <summary>Axis-aligned (in builder space) box. bottom=false skips the hidden bottom face.</summary>
        public void Box(Vector3 center, Vector3 size, int color, bool bottom = false)
        {
            Box(center, size, Quaternion.identity, color, color, bottom);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot, int color, int topColor, bool bottom = false)
        {
            Vector3 h = size * 0.5f;
            Vector3 X = rot * new Vector3(h.x, 0, 0), Y = rot * new Vector3(0, h.y, 0), Z = rot * new Vector3(0, 0, h.z);
            Vector3 c = center;
            Quad(c + X - Y - Z, c + X + Y - Z, c + X + Y + Z, c + X - Y + Z, X, color);
            Quad(c - X - Y - Z, c - X + Y - Z, c - X + Y + Z, c - X - Y + Z, -X, color);
            Quad(c - X + Y - Z, c + X + Y - Z, c + X + Y + Z, c - X + Y + Z, Y, topColor);
            if (bottom) Quad(c - X - Y - Z, c + X - Y - Z, c + X - Y + Z, c - X - Y + Z, -Y, color);
            Quad(c - X - Y + Z, c + X - Y + Z, c + X + Y + Z, c - X + Y + Z, Z, color);
            Quad(c - X - Y - Z, c + X - Y - Z, c + X + Y - Z, c - X + Y - Z, -Z, color);
        }

        /// <summary>
        /// Hexahedron from 8 corners: b0..b3 bottom ring and t0..t3 top ring (same order). Good for tapered cabins,
        /// wedges and ramps. Faces whose corners collapse are skipped.
        /// </summary>
        public void Hexa(Vector3 b0, Vector3 b1, Vector3 b2, Vector3 b3, Vector3 t0, Vector3 t1, Vector3 t2, Vector3 t3,
                         int color, int topColor, bool bottom = false)
        {
            Vector3 centroid = (b0 + b1 + b2 + b3 + t0 + t1 + t2 + t3) * 0.125f;
            Face4(t0, t1, t2, t3, centroid, topColor);
            if (bottom) Face4(b0, b1, b2, b3, centroid, color);
            Face4(b0, b1, t1, t0, centroid, color);
            Face4(b1, b2, t2, t1, centroid, color);
            Face4(b2, b3, t3, t2, centroid, color);
            Face4(b3, b0, t0, t3, centroid, color);
        }

        void Face4(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centroid, int color)
        {
            Vector3 fc = (a + b + c + d) * 0.25f;
            Quad(a, b, c, d, fc - centroid, color);
        }

        /// <summary>Frustum-like block: bottom rectangle (bx,bz) at y0, top rectangle (tx,tz) at y1 shifted by topShiftZ.</summary>
        public void Taper(Vector3 baseCenter, float bx, float bz, float tx, float tz, float height, float topShiftZ, int color, int topColor)
        {
            Vector3 c = baseCenter;
            float y1 = height;
            Hexa(c + new Vector3(-bx / 2, 0, -bz / 2), c + new Vector3(bx / 2, 0, -bz / 2), c + new Vector3(bx / 2, 0, bz / 2), c + new Vector3(-bx / 2, 0, bz / 2),
                 c + new Vector3(-tx / 2, y1, -tz / 2 + topShiftZ), c + new Vector3(tx / 2, y1, -tz / 2 + topShiftZ),
                 c + new Vector3(tx / 2, y1, tz / 2 + topShiftZ), c + new Vector3(-tx / 2, y1, tz / 2 + topShiftZ), color, topColor);
        }

        static void Basis(Vector3 axis, out Vector3 u, out Vector3 v)
        {
            Vector3 helper = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            u = Vector3.Cross(axis, helper).normalized;
            v = Vector3.Cross(axis, u).normalized;
        }

        /// <summary>Cylinder / frustum of revolution along 'axis' (unit). r0 at the -axis end, r1 at the +axis end.</summary>
        public void Cylinder(Vector3 center, Vector3 axis, float r0, float r1, float length, int segments, int sideColor, int capColor, bool caps = true)
        {
            axis.Normalize();
            Vector3 u, v; Basis(axis, out u, out v);
            Vector3 a0 = center - axis * (length * 0.5f), a1 = center + axis * (length * 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float t0 = i * Mathf.PI * 2f / segments, t1 = (i + 1) * Mathf.PI * 2f / segments, tm = (t0 + t1) * 0.5f;
                Vector3 d0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0), d1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1), dm = u * Mathf.Cos(tm) + v * Mathf.Sin(tm);
                if (r0 > 0.0001f || r1 > 0.0001f)
                {
                    if (r1 <= 0.0001f) Tri(a0 + d0 * r0, a0 + d1 * r0, a1, dm, sideColor);
                    else if (r0 <= 0.0001f) Tri(a1 + d0 * r1, a1 + d1 * r1, a0, dm, sideColor);
                    else Quad(a0 + d0 * r0, a0 + d1 * r0, a1 + d1 * r1, a1 + d0 * r1, dm, sideColor);
                }
                if (caps)
                {
                    if (r0 > 0.0001f) Tri(a0, a0 + d0 * r0, a0 + d1 * r0, -axis, capColor);
                    if (r1 > 0.0001f) Tri(a1, a1 + d0 * r1, a1 + d1 * r1, axis, capColor);
                }
            }
        }

        /// <summary>Low-poly sphere (lat/long), flat shaded.</summary>
        public void Sphere(Vector3 center, float radius, int segments, int rings, int color)
        {
            for (int r = 0; r < rings; r++)
            {
                float p0 = Mathf.PI * r / rings - Mathf.PI / 2f, p1 = Mathf.PI * (r + 1) / rings - Mathf.PI / 2f;
                for (int s = 0; s < segments; s++)
                {
                    float q0 = Mathf.PI * 2f * s / segments, q1 = Mathf.PI * 2f * (s + 1) / segments;
                    Vector3 a = center + Sph(p0, q0) * radius, b = center + Sph(p0, q1) * radius;
                    Vector3 c = center + Sph(p1, q1) * radius, d = center + Sph(p1, q0) * radius;
                    Vector3 o = Sph((p0 + p1) * 0.5f, (q0 + q1) * 0.5f);
                    if (r == 0) Tri(a, c, d, o, color);
                    else if (r == rings - 1) Tri(a, b, c, o, color);
                    else Quad(a, b, c, d, o, color);
                }
            }
        }

        static Vector3 Sph(float lat, float lon)
        {
            float c = Mathf.Cos(lat);
            return new Vector3(c * Mathf.Cos(lon), Mathf.Sin(lat), c * Mathf.Sin(lon));
        }

        /// <summary>Extrudes a convex polygon given in the XY plane between z0 (front, faces -Z) and z1 (back).</summary>
        public void Prism(Vector2[] poly, float z0, float z1, int color, int sideColor)
        {
            int n = poly.Length;
            Vector2 c2 = Vector2.zero;
            for (int i = 0; i < n; i++) c2 += poly[i];
            c2 /= n;
            for (int i = 1; i < n - 1; i++)
            {
                Tri(new Vector3(poly[0].x, poly[0].y, z0), new Vector3(poly[i].x, poly[i].y, z0), new Vector3(poly[i + 1].x, poly[i + 1].y, z0), Vector3.back, color);
                Tri(new Vector3(poly[0].x, poly[0].y, z1), new Vector3(poly[i].x, poly[i].y, z1), new Vector3(poly[i + 1].x, poly[i + 1].y, z1), Vector3.forward, color);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                Vector2 mid = (a + b) * 0.5f;
                Vector3 outw = new Vector3(mid.x - c2.x, mid.y - c2.y, 0f);
                Quad(new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), new Vector3(b.x, b.y, z1), new Vector3(a.x, a.y, z1), outw, sideColor);
            }
        }

        /// <summary>Single quad on a wall: centre, in-plane right / up directions, outward normal and size.</summary>
        public void Panel(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, float w, float h, int color)
        {
            Vector3 r = right * (w * 0.5f), u = up * (h * 0.5f);
            Quad(center - r - u, center + r - u, center + r + u, center - r + u, normal, color);
        }

        /// <summary>Flat ground rectangle (y up) — one quad.</summary>
        public void Ground(Vector3 center, Vector2 size, int color)
        {
            Vector3 hx = new Vector3(size.x * 0.5f, 0, 0), hz = new Vector3(0, 0, size.y * 0.5f);
            Quad(center - hx - hz, center + hx - hz, center + hx + hz, center - hx + hz, Vector3.up, color);
        }

        /// <summary>Thin painted strip on the ground from a to b (y = height above ground).</summary>
        public void Stripe(Vector3 a, Vector3 b, float width, float height, int color)
        {
            Vector3 dir = b - a; dir.y = 0;
            if (dir.sqrMagnitude < 1e-6f) return;
            Vector3 side = new Vector3(dir.z, 0, -dir.x).normalized * (width * 0.5f);
            Vector3 up = new Vector3(0, height, 0);
            Quad(a - side + up, b - side + up, b + side + up, a + side + up, Vector3.up, color);
        }

        public void Append(MeshBuilder other)
        {
            int baseIndex = Verts.Count;
            for (int i = 0; i < other.Verts.Count; i++)
            {
                Verts.Add(P(other.Verts[i]));
                Normals.Add(hasMatrix ? D(other.Normals[i]).normalized : other.Normals[i]);
                UVs.Add(other.UVs[i]);
            }
            for (int i = 0; i < other.Tris.Count; i++) Tris.Add(other.Tris[i] + baseIndex);
        }

        // ------------------------------------------------------------------ output
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            Fill(mesh);
            return mesh;
        }

        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Verts);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, UVs);
            mesh.SetTriangles(Tris, 0, true);
            mesh.RecalculateBounds();
        }
    }
}
