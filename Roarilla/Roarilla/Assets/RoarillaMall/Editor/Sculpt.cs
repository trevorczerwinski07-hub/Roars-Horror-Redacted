using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>Digital clay. Shapes are distance formulas that melt together, then get wrapped in one smooth skin.</summary>
    public static class Clay
    {
        public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        public static Vector3 Mir(Vector3 p) { return new Vector3(Mathf.Abs(p.x), p.y, p.z); }
        public static float Ball(Vector3 p, Vector3 c, float r) { return (p - c).magnitude - r; }
        public static float Egg(Vector3 p, Vector3 c, float rx, float ry, float rz)
        { float x = (p.x - c.x) / rx, y = (p.y - c.y) / ry, z = (p.z - c.z) / rz, k0 = Mathf.Sqrt(x * x + y * y + z * z), a = x / rx, b = y / ry, d = z / rz, k1 = Mathf.Sqrt(a * a + b * b + d * d); return k1 < 1e-6f ? -Mathf.Min(rx, Mathf.Min(ry, rz)) : k0 * (k0 - 1) / k1; }
        /// <summary>Tapered limb from a to b.</summary>
        public static float Limb(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        { Vector3 d = b - a, q = p - a; float t = Mathf.Clamp01(Vector3.Dot(q, d) / Vector3.Dot(d, d)); return (q - d * t).magnitude - (ra + (rb - ra) * t); }
        public static float Box(Vector3 p, Vector3 c, float hx, float hy, float hz, float r)
        { float x = Mathf.Abs(p.x - c.x) - hx + r, y = Mathf.Abs(p.y - c.y) - hy + r, z = Mathf.Abs(p.z - c.z) - hz + r, a = Mathf.Max(x, 0), b = Mathf.Max(y, 0), d = Mathf.Max(z, 0); return Mathf.Sqrt(a * a + b * b + d * d) + Mathf.Min(Mathf.Max(x, Mathf.Max(y, z)), 0) - r; }
        public static float RingY(Vector3 p, Vector3 c, float R, float r) { float x = p.x - c.x, z = p.z - c.z, q = Mathf.Sqrt(x * x + z * z) - R, y = p.y - c.y; return Mathf.Sqrt(q * q + y * y) - r; }
        /// <summary>Melt together.</summary>
        public static float U(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0) / k; return Mathf.Min(a, b) - h * h * k * .25f; }
        /// <summary>Carve b out of a.</summary>
        public static float Cut(float a, float b, float k) { return -U(-a, b, k); }
        public static float Both(float a, float b, float k) { return -U(-a, -b, k); }
        /// <summary>Turn a point around the x axis at c (degrees), to pose a part.</summary>
        public static Vector3 TurnX(Vector3 p, Vector3 c, float deg) { float a = deg * .0174533f, s = Mathf.Sin(a), k = Mathf.Cos(a), y = p.y - c.y, z = p.z - c.z; return new Vector3(p.x, c.y + k * y + s * z, c.z - s * y + k * z); }
        public static float Bump(float x, float w) { x /= w; return Mathf.Exp(-x * x); }
        static float Rnd(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1103515245u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        public static float N(Vector3 p)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y), z = (int)Math.Floor(p.z); float a = p.x - x, b = p.y - y, c = p.z - z; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c);
            float l = Mathf.Lerp(Mathf.Lerp(Rnd(x, y, z), Rnd(x + 1, y, z), a), Mathf.Lerp(Rnd(x, y + 1, z), Rnd(x + 1, y + 1, z), a), b), h = Mathf.Lerp(Mathf.Lerp(Rnd(x, y, z + 1), Rnd(x + 1, y, z + 1), a), Mathf.Lerp(Rnd(x, y + 1, z + 1), Rnd(x + 1, y + 1, z + 1), a), b); return Mathf.Lerp(l, h, c);
        }
        public static float F(Vector3 p) { return N(p) * .57f + N(p * 2.1f) * .29f + N(p * 4.3f) * .14f; }

        /// <summary>A bow tie without the hanging ribbon ends.</summary>
        public static float BowOnly(Vector3 p)
        {
            Vector3 m = Mir(p); float t = Mathf.Clamp01(m.x / .135f), w = .013f + .058f * t - .012f * t * t * t, d = Box(p, Vector3.zero, .135f - .010f * Mathf.Clamp01(1 - m.y / .05f), 1, .012f + .014f * t, .010f); d = Both(d, (m.y - w) * .9f, .012f); d += .0055f * Mathf.Sin(m.y * 210) * Mathf.Clamp01(1.25f - m.x * 9) + .010f * Bump(m.x - .055f, .028f) * (p.z > 0 ? -.6f : 0);
            return U(d, Egg(p, new Vector3(0, 0, .010f), .025f, .031f, .026f), .007f);
        }

        public class Skin { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<Vector4> tint = new List<Vector4>(); public List<int> t = new List<int>(); }

        /// <summary>Wraps a skin around the shape. paint gets the point, its direction and how open it is (0 = deep crease).</summary>
        public static Skin Wrap(Func<Vector3, float> d, Func<Vector3, Vector3, float, Vector4> paint, Vector3 lo, Vector3 hi, float cell, float uvSize, float crease = .05f)
        {
            // leave room all round: a surface touching the edge of the grid would come out with a piece missing
            Vector3 room = new Vector3(cell, cell, cell) * 2f; lo -= room; hi += room;
            int nx = (int)((hi.x - lo.x) / cell) + 2, ny = (int)((hi.y - lo.y) / cell) + 2, nz = (int)((hi.z - lo.z) / cell) + 2; var g = new float[nx * ny * nz];
            Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) g[(z * ny + y) * nx + x] = d(new Vector3(lo.x + x * cell, lo.y + y * cell, lo.z + z * cell)); });
            var id = new int[g.Length]; var raw = new List<Vector3>(); int sy = nx, sz = nx * ny; int[] off = { 0, 1, sy, sy + 1, sz, sz + 1, sz + sy, sz + sy + 1 }; int[] ea = { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 }, eb = { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
                    {
                        int i = (z * ny + y) * nx + x; id[i] = -1; int m = 0; for (int k = 0; k < 8; k++) if (g[i + off[k]] < 0) m |= 1 << k; if (m == 0 || m == 255) continue;
                        Vector3 s = Vector3.zero; int c = 0; for (int e = 0; e < 12; e++) { float a = g[i + off[ea[e]]], b = g[i + off[eb[e]]]; if (a < 0 == b < 0) continue; float t = a / (a - b); s += Vector3.Lerp(new Vector3(ea[e] & 1, ea[e] >> 1 & 1, ea[e] >> 2), new Vector3(eb[e] & 1, eb[e] >> 1 & 1, eb[e] >> 2), t); c++; }
                        s = s * (1f / c); id[i] = raw.Count; raw.Add(new Vector3(lo.x + (x + s.x) * cell, lo.y + (y + s.y) * cell, lo.z + (z + s.z) * cell));
                    }
            var pos = raw.ToArray(); var nor = new Vector3[pos.Length]; var col = new Vector4[pos.Length]; float h = cell * .30f;
            Func<Vector3, Vector3> grad = p => { Vector3 q = new Vector3(d(new Vector3(p.x + h, p.y, p.z)) - d(new Vector3(p.x - h, p.y, p.z)), d(new Vector3(p.x, p.y + h, p.z)) - d(new Vector3(p.x, p.y - h, p.z)), d(new Vector3(p.x, p.y, p.z + h)) - d(new Vector3(p.x, p.y, p.z - h))); float l = q.magnitude; return l < 1e-9f ? new Vector3(0, 1, 0) : q * (1 / l); };
            Parallel.For(0, pos.Length, i =>
            {
                Vector3 p = pos[i]; for (int k = 0; k < 2; k++) { Vector3 q = grad(p); float s = Mathf.Clamp(d(p), -cell * .35f, cell * .35f); p -= q * s; }
                Vector3 n = grad(p); pos[i] = p; nor[i] = n; float a = Mathf.Clamp01(d(p + n * crease) / crease), b = Mathf.Clamp01(d(p + n * (crease * .35f)) / (crease * .35f)); float open = Mathf.Clamp01(a * .6f + b * .4f); Vector4 c = paint(p, n, open); float f = .38f + .62f * open; col[i] = new Vector4(c.x * f, c.y * f, c.z * f, c.w);
            });
            var o = new Skin(); var seen = new Dictionary<int, int>();
            Action<int, int, int> tri = (a, b, c) =>
            {
                if (a < 0 || b < 0 || c < 0) return; Vector3 cr = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]), sum = nor[a] + nor[b] + nor[c]; if (cr.sqrMagnitude < 1e-14f) return; if (Vector3.Dot(cr, sum) < 0) { int w = b; b = c; c = w; }
                float ax = Mathf.Abs(sum.x), ay = Mathf.Abs(sum.y), az = Mathf.Abs(sum.z); int axis = ay > ax && ay > az ? 1 : ax > az ? 0 : 2;
                foreach (int i in new[] { a, b, c }) { int key = i * 3 + axis, j; if (!seen.TryGetValue(key, out j)) { j = o.v.Count; seen[key] = j; Vector3 p = pos[i]; o.v.Add(p); o.n.Add(nor[i]); o.tint.Add(col[i]); o.uv.Add((axis == 0 ? new Vector2(p.z, p.y) : axis == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * (1 / uvSize)); } o.t.Add(j); }
            };
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                    {
                        int i = (z * ny + y) * nx + x; bool s = g[i] < 0; int[] q = null;
                        if (g[i + 1] < 0 != s) { q = new[] { id[i], id[i - sy], id[i - sy - sz], id[i - sz] }; tri(q[0], q[1], q[2]); tri(q[0], q[2], q[3]); }
                        if (g[i + sy] < 0 != s) { q = new[] { id[i], id[i - 1], id[i - 1 - sz], id[i - sz] }; tri(q[0], q[1], q[2]); tri(q[0], q[2], q[3]); }
                        if (g[i + sz] < 0 != s) { q = new[] { id[i], id[i - 1], id[i - 1 - sy], id[i - sy] }; tri(q[0], q[1], q[2]); tri(q[0], q[2], q[3]); }
                    }
            return o;
        }

        static readonly Dictionary<string, Skin> kept = new Dictionary<string, Skin>();
        public static void Forget() { kept.Clear(); }
        /// <summary>Makes a skin once and reuses it for every copy of the same figure.</summary>
        public static Skin Keep(string key, Func<Skin> make) { Skin s; if (!kept.TryGetValue(key, out s)) kept[key] = s = make(); return s; }

        /// <summary>Places a finished skin in the map.</summary>
        public static void Place(Geo g, string mat, Skin s, Xf f, float scale = 1, Vector4? tint = null)
        {
            Vector4 k = tint ?? new Vector4(1, 1, 1, 1); MeshBuf b = g.Raw(mat); int o = b.v.Count;
            for (int i = 0; i < s.v.Count; i++) { b.v.Add(f.Pt(s.v[i] * scale)); b.n.Add(f.Dir(s.n[i])); b.uv.Add(s.uv[i]); Vector4 c = s.tint[i]; b.tint.Add(new Vector4(c.x * k.x, c.y * k.y, c.z * k.z, c.w)); }
            foreach (int t in s.t) b.t.Add(o + t);
        }
    }
}
