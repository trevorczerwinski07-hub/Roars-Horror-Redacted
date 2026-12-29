using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>A position plus three axes. Lets us build things rotated without needing GameObjects.</summary>
    public struct Xf
    {
        public Vector3 p, x, y, z;
        public static Xf Id { get { return new Xf { p = new Vector3(0, 0, 0), x = new Vector3(1, 0, 0), y = new Vector3(0, 1, 0), z = new Vector3(0, 0, 1) }; } }
        public Vector3 Dir(Vector3 v) { return x * v.x + y * v.y + z * v.z; }
        public Vector3 Pt(Vector3 v) { return p + Dir(v); }
        public Vector3 Inv(Vector3 w) { Vector3 d = w - p; return new Vector3(Vector3.Dot(d, x), Vector3.Dot(d, y), Vector3.Dot(d, z)); }
        public Vector3 InvDir(Vector3 d) { return new Vector3(Vector3.Dot(d, x), Vector3.Dot(d, y), Vector3.Dot(d, z)); }
        public Xf Mul(Xf c) { return new Xf { p = Pt(c.p), x = Dir(c.x), y = Dir(c.y), z = Dir(c.z) }; }
        /// <summary>Child frame at a local position, turned by yaw, then pitch, then roll (degrees, Unity directions).</summary>
        public Xf At(float px, float py, float pz, float yaw = 0, float pitch = 0, float roll = 0)
        {
            const float D = 0.0174532925f;
            float cy = Mathf.Cos(yaw * D), sy = Mathf.Sin(yaw * D), cp = Mathf.Cos(pitch * D), sp = Mathf.Sin(pitch * D), cr = Mathf.Cos(roll * D), sr = Mathf.Sin(roll * D);
            var Y = new Xf { x = new Vector3(cy, 0, -sy), y = new Vector3(0, 1, 0), z = new Vector3(sy, 0, cy) };
            var P = new Xf { x = new Vector3(1, 0, 0), y = new Vector3(0, cp, sp), z = new Vector3(0, -sp, cp) };
            var R = new Xf { x = new Vector3(cr, sr, 0), y = new Vector3(-sr, cr, 0), z = new Vector3(0, 0, 1) };
            Xf c = Y.Mul(P).Mul(R);
            c.p = new Vector3(px, py, pz);
            return Mul(c);
        }
    }

    public class MeshBuf
    {
        public string mat, zone;
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<Vector4> tint = new List<Vector4>();   // rgb = paint colour, a = glow
        public List<int> t = new List<int>();
        /// <summary>Throws away everything added after the first n corners.</summary>
        public void Trim(int n) { int k = v.Count - n; if (k <= 0) return; v.RemoveRange(n, k); this.n.RemoveRange(n, k); uv.RemoveRange(n, k); tint.RemoveRange(n, k); int e = t.Count; while (e > 0 && (t[e - 1] >= n || t[e - 2] >= n || t[e - 3] >= n)) e -= 3; t.RemoveRange(e, t.Count - e); }
        public Color[] light;                              // rgb = steady light / 2, a = flickering light / 2
    }

    public class Blocker { public Xf f; public Vector3 h; public Vector3 min, max; }
    public class Lamp { public Vector3 p; public Color c; public float range; public bool flicker; public List<Blocker> near; }
    public class KeyInfo { public string label; public Xf f; public Vector3 size; }

    /// <summary>Collects geometry into one mesh per material per zone, then works out the lighting for every vertex.</summary>
    public class Geo
    {
        public Dictionary<string, MeshBuf> bufs = new Dictionary<string, MeshBuf>();
        public Dictionary<string, MeshBuf> cols = new Dictionary<string, MeshBuf>();
        public List<Blocker> blockers = new List<Blocker>();
        public List<Lamp> lamps = new List<Lamp>();
        public string zone = "Atrium";
        public System.Random rnd = new System.Random(1987);

        static readonly Dictionary<string, float> Tile = new Dictionary<string, float> {
            {"Floor",4f},{"Plaster",6f},{"Brick",4f},{"Ceiling",4.8f},{"Concrete",3f},{"Shutter",3.2f},{"Wood",2.4f},{"Metal",1.5f},{"Card",1f},{"Paint",3f},{"Tile",1.6f},{"Leaf",1f},{"Stone",.7f},{"Plush",.55f},{"Fiber",.8f},{"Gloss",.6f},{"Plastic",.5f},{"Cos",.10f},{"Velvet",.5f},{"Wallpaper",1.2f},{"Marble",1.6f},{"Peg",.5f},{"Terrazzo",3.2f},{"CineCarpet",2.4f},{"Bark",.6f},{"Machine",.9f},{"Polish",.8f},{"Cloth",.5f},{"Label",.6f},{"Carpet",4f}};

        public float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        public bool Chance(float p) { return rnd.NextDouble() < p; }
        public static Vector4 C(float r, float g, float b, float glow = 0) { return new Vector4(r, g, b, glow); }
        public static readonly Vector4 White = new Vector4(1, 1, 1, 0);
        static float TileOf(string m) { float f; return Tile.TryGetValue(m, out f) ? f : 1f; }

        /// <summary>Uses polished metal without rust.</summary>
        public bool clean;
        /// <summary>Nothing works: no light comes from anything that is built while this is on.</summary>
        public bool dead;
        MeshBuf Buf(Dictionary<string, MeshBuf> d, string mat)
        {
            if (dead && (mat == "Glow" || mat == "GlowFlicker")) mat = "Gloss";
            if (mat == "Metal" && (clean || zone.EndsWith("_D"))) mat = "Polish";
            string k = zone + "_" + mat; MeshBuf b;
            if (!d.TryGetValue(k, out b)) { b = new MeshBuf { mat = mat, zone = zone }; d[k] = b; }
            return b;
        }

        public MeshBuf Raw(string mat) { return Buf(bufs, mat); }
        static void Tri(MeshBuf b, int i, int j, int k, Vector3 n)
        {
            Vector3 c = Vector3.Cross(b.v[j] - b.v[i], b.v[k] - b.v[i]);
            b.t.Add(i); if (Vector3.Dot(c, n) >= 0) { b.t.Add(j); b.t.Add(k); } else { b.t.Add(k); b.t.Add(j); }
        }

        static int Vert(MeshBuf b, Vector3 p, Vector3 n, Vector2 uv, Vector4 tint)
        { b.v.Add(p); b.n.Add(n); b.uv.Add(uv); b.tint.Add(tint); return b.v.Count - 1; }

        /// <summary>A four sided face (corners in order), cut into small pieces so the lighting has detail.</summary>
        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector4 tint, float cell)
        {
            var m = Buf(bufs, mat);
            int nu = Mathf.Clamp((int)Math.Ceiling(Mathf.Max((b - a).magnitude, (c - d).magnitude) / cell), 1, 64);
            int nv = Mathf.Clamp((int)Math.Ceiling(Mathf.Max((d - a).magnitude, (c - b).magnitude) / cell), 1, 64);
            int s = m.v.Count;
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, w = j / (float)nv;
                    Vector3 p = (a * (1 - u) + b * u) * (1 - w) + (d * (1 - u) + c * u) * w;
                    Vector2 q = (ua * (1 - u) + ub * u) * (1 - w) + (ud * (1 - u) + uc * u) * w;
                    Vert(m, p, n, q, tint);
                }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    int q = s + j * (nu + 1) + i;
                    Tri(m, q, q + 1, q + nu + 2, n); Tri(m, q, q + nu + 2, q + nu + 1, n);
                }
        }

        /// <summary>Where small things go, so they can be switched off when nobody is near.</summary>
        public string Near { get { return zone.EndsWith("_D") ? zone : zone + "_D"; } }
        /// <summary>One flat triangle, facing away from mid.</summary>
        public void Face(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 mid, Vector4 tint)
        { var m = Buf(bufs, mat); Vector3 n = Vector3.Cross(b - a, c - a); float l = n.magnitude; if (l < 1e-10f) return; n = n * (1 / l); if (Vector3.Dot(n, (a + b + c) * .33333f - mid) < 0) n = n * -1f; int s = Vert(m, a, n, new Vector2(a.x + a.y, a.z + a.y), tint); Vert(m, b, n, new Vector2(b.x + b.y, b.z + b.y), tint); Vert(m, c, n, new Vector2(c.x + c.y, c.z + c.y), tint); Tri(m, s, s + 1, s + 2, n); }

        public void ColQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            var m = Buf(cols, "Collider"); int s = m.v.Count;
            m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d);
            Tri(m, s, s + 1, s + 2, n); Tri(m, s, s + 2, s + 3, n);
        }

        /// <summary>A free standing picture: signs, posters, stains. Local x is right, local y is up, facing local -z.</summary>
        public void Card(string mat, Xf f, float w, float h, Vector4 tint, Rect uv, float cell = 1.5f)
        {
            Vector3 a = f.Pt(new Vector3(-w / 2, -h / 2, 0)), b = f.Pt(new Vector3(w / 2, -h / 2, 0)), c = f.Pt(new Vector3(w / 2, h / 2, 0)), d = f.Pt(new Vector3(-w / 2, h / 2, 0));
            Quad(mat, a, b, c, d, f.z * -1f, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax), tint, cell);
        }

        public static readonly Vector3[] FaceN = { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1) };

        /// <summary>Box centred at (cx,cy,cz) in frame f. skip = faces to leave out, any of "x X y Y z Z" (capital = positive side).</summary>
        public void Box(string mat, Xf f, float cx, float cy, float cz, float sx, float sy, float sz, Vector4 tint, float cell = 1.2f, bool solid = true, bool block = false, string skip = "")
        {
            Vector3 c = new Vector3(cx, cy, cz), h = new Vector3(sx / 2, sy / 2, sz / 2);
            float ts = 1f / TileOf(mat);
            const string names = "XxYyZz";
            for (int i = 0; i < 6; i++)
            {
                Vector3 n = FaceN[i];
                Vector3 U = i < 2 ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0), V = (i == 2 || i == 3) ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0);
                float hu = i < 2 ? h.z : h.x, hv = (i == 2 || i == 3) ? h.z : h.y, hn = i < 2 ? h.x : i < 4 ? h.y : h.z;
                Vector3 o = c + n * hn;
                Vector3 a = o - U * hu - V * hv, b = o + U * hu - V * hv, d = o - U * hu + V * hv, e = o + U * hu + V * hv;
                if (solid) ColQuad(f.Pt(a), f.Pt(b), f.Pt(e), f.Pt(d), f.Dir(n));
                if (skip.IndexOf(names[i]) >= 0) continue;
                Quad(mat, f.Pt(a), f.Pt(b), f.Pt(e), f.Pt(d), f.Dir(n), Q(a, U, V, ts), Q(b, U, V, ts), Q(e, U, V, ts), Q(d, U, V, ts), tint, cell);
            }
            if (block) Block(f, c, h);
        }
        static Vector2 Q(Vector3 p, Vector3 U, Vector3 V, float s) { return new Vector2(Vector3.Dot(p, U) * s, Vector3.Dot(p, V) * s); }

        /// <summary>Invisible solid box.</summary>
        public void ColBox(Xf f, float cx, float cy, float cz, float sx, float sy, float sz)
        {
            Vector3 c = new Vector3(cx, cy, cz), h = new Vector3(sx / 2, sy / 2, sz / 2);
            for (int i = 0; i < 6; i++)
            {
                Vector3 n = FaceN[i], U = i < 2 ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0), V = (i == 2 || i == 3) ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0);
                Vector3 o = c + n * (i < 2 ? h.x : i < 4 ? h.y : h.z); U = U * (i < 2 ? h.z : h.x); V = V * ((i == 2 || i == 3) ? h.z : h.y);
                ColQuad(f.Pt(o - U - V), f.Pt(o + U - V), f.Pt(o + U + V), f.Pt(o - U + V), f.Dir(n));
            }
        }

        public void Block(Xf f, Vector3 c, Vector3 h)
        {
            var b = new Blocker { f = f, h = h }; b.f.p = f.Pt(c);
            Vector3 e = new Vector3(
                Mathf.Abs(f.x.x) * h.x + Mathf.Abs(f.y.x) * h.y + Mathf.Abs(f.z.x) * h.z,
                Mathf.Abs(f.x.y) * h.x + Mathf.Abs(f.y.y) * h.y + Mathf.Abs(f.z.y) * h.z,
                Mathf.Abs(f.x.z) * h.x + Mathf.Abs(f.y.z) * h.y + Mathf.Abs(f.z.z) * h.z);
            b.min = b.f.p - e; b.max = b.f.p + e; blockers.Add(b);
        }

        /// <summary>Flat floor or ceiling piece from a convex outline (x,z pairs), cut on a grid.</summary>
        public void Flat(string mat, Xf f, float y, bool up, Vector4 tint, float cell, params float[] xz)
        {
            var poly = new List<Vector2>(); for (int i = 0; i < xz.Length; i += 2) poly.Add(new Vector2(xz[i], xz[i + 1]));
            Vector3 n = f.y * (up ? 1f : -1f);
            for (int i = 1; i + 1 < poly.Count; i++)
            {
                var m0 = Buf(cols, "Collider"); int s = m0.v.Count;
                m0.v.Add(f.Pt(new Vector3(poly[0].x, y, poly[0].y))); m0.v.Add(f.Pt(new Vector3(poly[i].x, y, poly[i].y))); m0.v.Add(f.Pt(new Vector3(poly[i + 1].x, y, poly[i + 1].y)));
                Tri(m0, s, s + 1, s + 2, n);
            }
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); }
            var m = Buf(bufs, mat); float ts = 1f / TileOf(mat);
            var shared = new Dictionary<long, int>();
            for (float gx = (float)Math.Floor(x0 / cell) * cell; gx < x1; gx += cell) for (float gz = (float)Math.Floor(z0 / cell) * cell; gz < z1; gz += cell)
                {
                    var c = Clip(Clip(Clip(Clip(poly, 0, gx, 1), 0, gx + cell, -1), 1, gz, 1), 1, gz + cell, -1);
                    if (c.Count < 3) continue;
                    var id = new int[c.Count];
                    for (int i = 0; i < c.Count; i++)
                    {
                        long key = ((long)Mathf.RoundToInt(c[i].x * 500) << 32) ^ (uint)Mathf.RoundToInt(c[i].y * 500);
                        if (!shared.TryGetValue(key, out id[i])) { id[i] = Vert(m, f.Pt(new Vector3(c[i].x, y, c[i].y)), n, c[i] * ts, tint); shared[key] = id[i]; }
                    }
                    for (int i = 1; i + 1 < c.Count; i++) if (id[0] != id[i] && id[i] != id[i + 1] && id[0] != id[i + 1]) Tri(m, id[0], id[i], id[i + 1], n);
                }
        }
        static List<Vector2> Clip(List<Vector2> p, int ax, float lim, int sgn)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                float da = ((ax == 0 ? a.x : a.y) - lim) * sgn, db = ((ax == 0 ? b.x : b.y) - lim) * sgn;
                if (da >= 0) o.Add(a);
                if ((da > 0 && db < 0) || (da < 0 && db > 0)) o.Add(a + (b - a) * (da / (da - db)));
            }
            return o;
        }

        /// <summary>Spins an outline around local y. prof = radius,height pairs from bottom to top.</summary>
        public void Lathe(string mat, Xf f, int seg, Vector4 tint, bool solid, params float[] prof)
        {
            var m = Buf(bufs, mat); float ts = 1f / TileOf(mat); float run = 0;
            for (int k = 0; k + 3 < prof.Length; k += 2)
            {
                float r0 = prof[k], y0 = prof[k + 1], r1 = prof[k + 2], y1 = prof[k + 3];
                float len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0)); if (len < 1e-5f) continue;
                int s = m.v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * 6.2831853f / seg, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    Vector3 n = f.Dir(new Vector3(ca * (y1 - y0) / len, (r0 - r1) / len, sa * (y1 - y0) / len));
                    float u = i * Mathf.Max(1, Mathf.Round(6.2831853f * Mathf.Max(r0, r1) * ts)) / seg;
                    Vert(m, f.Pt(new Vector3(ca * r0, y0, sa * r0)), n, new Vector2(u, run * ts), tint);
                    Vert(m, f.Pt(new Vector3(ca * r1, y1, sa * r1)), n, new Vector2(u, (run + len) * ts), tint);
                }
                for (int i = 0; i < seg; i++)
                {
                    int q = s + i * 2; Vector3 n = m.n[q] + m.n[q + 2];
                    if (r0 > 1e-4f) Tri(m, q, q + 2, r1 > 1e-4f ? q + 3 : q + 1, n);
                    if (r1 > 1e-4f) Tri(m, q, q + 3, q + 1, n);
                    if (solid) ColQuad(m.v[q], m.v[q + 2], m.v[q + 3], m.v[q + 1], n);
                }
                run += len;
            }
        }

        /// <summary>Stretched ball.</summary>
        public void Ball(string mat, Xf f, float rx, float ry, float rz, Vector4 tint, int seg = 12, bool solid = true, float rough = 0)
        {
            var m = Buf(bufs, mat); int rows = seg / 2 + 1, s = m.v.Count; float ts = 1f / TileOf(mat);
            for (int j = 0; j <= rows; j++) for (int i = 0; i <= seg; i++)
                {
                    float a = i * 6.2831853f / seg, b = j * 3.14159265f / rows;
                    Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    float k = 1 + rough * Mathf.Sin(i % seg * 12.9898f + j * 78.233f);
                    Vector3 nn = new Vector3(d.x / rx, d.y / ry, d.z / rz); nn = nn * (1f / nn.magnitude);
                    Vert(m, f.Pt(new Vector3(d.x * rx * k, d.y * ry * k, d.z * rz * k)), f.Dir(nn), new Vector2(a * rx * ts, b * ry * ts), tint);
                }
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                {
                    int q = s + j * (seg + 1) + i; Vector3 n = m.n[q] + m.n[q + seg + 2];
                    if (j > 0) Tri(m, q, q + 1, q + seg + 2, n); if (j < rows - 1) Tri(m, q, q + seg + 2, q + seg + 1, n);
                    if (solid) ColQuad(m.v[q], m.v[q + 1], m.v[q + seg + 2], m.v[q + seg + 1], n);
                }
        }

        /// <summary>Round bar between two local points.</summary>
        public void Bar(string mat, Xf f, Vector3 a, Vector3 b, float r, Vector4 tint, int seg = 6, bool solid = false)
        {
            Vector3 d = b - a; float L = d.magnitude; if (L < 1e-4f) return; d = d * (1 / L);
            Vector3 s = Vector3.Cross(Mathf.Abs(d.y) < .9f ? new Vector3(0, 1, 0) : new Vector3(1, 0, 0), d); s = s * (1 / s.magnitude);
            var l = new Xf { p = a, y = d, x = s, z = Vector3.Cross(s, d) };
            Lathe(mat, f.Mul(l), seg, tint, solid, r, 0, r, L);
        }

        /// <summary>A bent glass tube along a line of points.</summary>
        public void Tube(string mat, Xf f, Vector3[] pts, float r, Vector4 tint, int seg = 6)
        {
            var q = new List<Vector3>(); foreach (Vector3 v in pts) if (q.Count == 0 || (v - q[q.Count - 1]).magnitude > r * .25f) q.Add(v);
            if (q.Count < 2) return; var m = Buf(bufs, mat); int s = m.v.Count, n = q.Count; bool loop = n > 3 && (q[0] - q[n - 1]).magnitude < r * .6f;
            // pick the axis the tube never points along, so it can't twist
            Vector3 z = new Vector3(0, 0, 1); float worst = 9; foreach (Vector3 ax in new[] { new Vector3(0, 0, 1), new Vector3(0, 1, 0), new Vector3(1, 0, 0) }) { float most = 0; for (int i = 0; i + 1 < n; i++) { Vector3 e = q[i + 1] - q[i]; most = Mathf.Max(most, Mathf.Abs(Vector3.Dot(e, ax)) / e.magnitude); } if (most < worst - .01f) { worst = most; z = ax; } }
            float ts = 1f / TileOf(mat), run = 0, wrap = Mathf.Max(1, Mathf.Round(6.2831853f * r * ts));
            for (int i = 0; i < n; i++)
            {
                if (i > 0) run += (q[i] - q[i - 1]).magnitude;
                Vector3 a = i > 0 ? q[i] - q[i - 1] : loop ? q[n - 1] - q[n - 2] : q[1] - q[0], b = i < n - 1 ? q[i + 1] - q[i] : loop ? q[1] - q[0] : a;
                a = a * (1 / a.magnitude); b = b * (1 / b.magnitude); Vector3 t = a + b; t = t.magnitude < .15f ? a : t * (1 / t.magnitude);
                Vector3 side = Vector3.Cross(t, z); side = side * (1 / Mathf.Max(.01f, side.magnitude)); Vector3 up = Vector3.Cross(side, t); float w = Mathf.Min(1.6f, 1 / Mathf.Max(.5f, Vector3.Dot(a, t)));
                for (int k = 0; k < seg; k++) { float an = k * 6.2831853f / seg; Vector3 d = side * (Mathf.Cos(an) * w) + up * Mathf.Sin(an); Vert(m, f.Pt(q[i] + d * r), f.Dir(d * (1 / d.magnitude)), new Vector2(k / (float)seg * wrap, run * ts), tint); }
            }
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < seg; k++) { int c = s + i * seg + k, d = s + i * seg + (k + 1) % seg; Vector3 nn = m.n[c] + m.n[d]; Tri(m, c, d, d + seg, nn); Tri(m, c, d + seg, c + seg, nn); }
            if (!loop) foreach (int e in new[] { 0, n - 1 }) { Vector3 dir = f.Dir(e == 0 ? q[0] - q[1] : q[n - 1] - q[n - 2]); for (int k = 1; k + 1 < seg; k++) Tri(m, s + e * seg, s + e * seg + k, s + e * seg + k + 1, dir); }
        }

        /// <summary>Painted lettering, centred on f, facing local -z. Thick depth gives raised letters.</summary>
        public void Text(string mat, Xf f, string s, float h, Vector4 tint, float depth = .06f, float broken = 0, char font = 'R', float bold = .062f)
        {
            float w; float r = h * bold;
            foreach (List<Vector2[]> letter in StrokeFont.Lay(s, font, h, .05f, out w))
            {
                if (letter.Count == 0 || Chance(broken)) continue;
                foreach (Vector2[] l in letter)
                {
                    if (depth >= .03f) { var v = new Vector3[l.Length]; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(l[i].x, l[i].y, -r * .6f); Tube(mat, f, v, r, tint); continue; }
                    for (int i = 0; i + 1 < l.Length; i++)
                    {
                        Vector2 d = l[i + 1] - l[i]; float L = d.magnitude; if (L < 1e-5f) continue; d = d * (1 / L); Vector2 o = new Vector2(-d.y, d.x) * r, a = l[i] - d * (r * .55f), b = l[i + 1] + d * (r * .55f);
                        Quad(mat, f.Pt(new Vector3(a.x - o.x, a.y - o.y, -depth)), f.Pt(new Vector3(b.x - o.x, b.y - o.y, -depth)), f.Pt(new Vector3(b.x + o.x, b.y + o.y, -depth)), f.Pt(new Vector3(a.x + o.x, a.y + o.y, -depth)), f.z * -1f, a, b, b, a, tint, 9);
                    }
                }
            }
        }

        /// <summary>The coloured haze around one neon sign. Painted into a shared picture later.</summary>
        public class Halo { public float w, h, size; public List<Vector2[]> lines = new List<Vector2[]>(); }
        public readonly List<Halo> halos = new List<Halo>();
        public const int HaloCols = 4, HaloRows = 32;

        /// <summary>Dirty patches that follow the building instead of the texture, so nothing repeats.</summary>
        public void Weather()
        {
            foreach (MeshBuf m in bufs.Values)
            {
                float k; if (!Grime.TryGetValue(m.mat, out k)) continue;
                for (int i = 0; i < m.v.Count; i++)
                {
                    Vector3 p = m.v[i]; float n = Noise(p * .34f) * .6f + Noise(p * .9f + new Vector3(31, 7, 3)) * .4f, d = Mathf.Clamp01((n - .46f) / .32f) * k;
                    if (m.mat != "Floor" && m.mat != "Carpet" && m.mat != "Ceiling") { float y = p.y > 5 ? p.y - 5 : p.y; d += .22f * Mathf.Clamp01(1 - y / .8f) * (.5f + n); }
                    Vector4 t = m.tint[i]; m.tint[i] = new Vector4(t.x * (1 - d), t.y * (1 - d * 1.06f), t.z * (1 - d * 1.16f), t.w);
                }
            }
        }
        /// <summary>Filth and damp over everything in the zones that start with this name, and no glow left in anything.</summary>
        public void Rot(string start)
        {
            foreach (MeshBuf m in bufs.Values) if (m.zone.StartsWith(start) && m.mat != "Decal" && m.mat != "Graffiti") for (int i = 0; i < m.v.Count; i++)
                    { Vector3 p = m.v[i]; float n = Noise(p * .55f) * .6f + Noise(p * 1.7f + new Vector3(5, 9, 1)) * .4f, d = .16f + .56f * Mathf.Clamp01((n - .38f) / .34f), mould = .5f * Mathf.Clamp01((Noise(p * .8f + new Vector3(17, 3, 40)) - .52f) / .2f); Vector4 t = m.tint[i]; if (t.w > 0) t = new Vector4(.40f, .36f, .30f, 0); float grey = (t.x + t.y + t.z) / 3; t = new Vector4(Mathf.Lerp(t.x, grey, .35f), Mathf.Lerp(t.y, grey, .35f), Mathf.Lerp(t.z, grey, .35f), 0); d = 1 - d; m.tint[i] = new Vector4(t.x * d * (1 - mould * .55f), t.y * d * (1 - mould * .22f), t.z * d * (1 - mould * .5f), 0); }
        }
        static readonly Dictionary<string, float> Grime = new Dictionary<string, float> { {"Plaster",.38f},{"Wood",.32f},{"Brick",.4f},{"Concrete",.3f},{"Floor",.34f},{"Carpet",.4f},{"Ceiling",.36f},{"Shutter",.36f},{"Tile",.4f} };
        static float Rnd(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1103515245u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float Noise(Vector3 p)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y), z = (int)Math.Floor(p.z); float fx = p.x - x, fy = p.y - y, fz = p.z - z; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            Func<int, float> pl = k => Mathf.Lerp(Mathf.Lerp(Rnd(x, y, z + k), Rnd(x + 1, y, z + k), fx), Mathf.Lerp(Rnd(x, y + 1, z + k), Rnd(x + 1, y + 1, z + k), fx), fy); return Mathf.Lerp(pl(0), pl(1), fz);
        }

        /// <summary>One snowflake. The shader makes it fall and turns it to face you.</summary>
        public void Flake(Vector3 p, float size, float speed, float phase, float sway)
        {
            var m = Buf(bufs, "Snow"); int s = m.v.Count; var t = new Vector4(size, speed, phase, sway); Vector3 n = new Vector3(0, -1, 0);
            Vert(m, p, n, new Vector2(0, 0), t); Vert(m, p, n, new Vector2(1, 0), t); Vert(m, p, n, new Vector2(1, 1), t); Vert(m, p, n, new Vector2(0, 1), t);
            m.t.Add(s); m.t.Add(s + 1); m.t.Add(s + 2); m.t.Add(s); m.t.Add(s + 2); m.t.Add(s + 3);
        }

        public void Lamp(Vector3 p, float r, float g, float b, float range, bool flicker = false)
        { if (dead) return; lamps.Add(new Lamp { p = p, c = new Color(r, g, b, 1), range = range, flicker = flicker }); }

        // ---------------------------------------------------------------- lighting
        static bool Hit(Blocker b, Vector3 o, Vector3 d, float max)
        {
            Vector3 lo = b.f.Inv(o), ld = b.f.InvDir(d); float t0 = 0, t1 = max;
            for (int a = 0; a < 3; a++)
            {
                float oo = a == 0 ? lo.x : a == 1 ? lo.y : lo.z, dd = a == 0 ? ld.x : a == 1 ? ld.y : ld.z, h = a == 0 ? b.h.x : a == 1 ? b.h.y : b.h.z;
                if (dd < 1e-7f && dd > -1e-7f) { if (oo > h || oo < -h) return false; continue; }
                float i = 1 / dd, u = (-h - oo) * i, w = (h - oo) * i; if (u > w) { float q = u; u = w; w = q; }
                if (u > t0) t0 = u; if (w < t1) t1 = w; if (t0 > t1) return false;
            }
            return t1 > .03f;
        }
        static bool Blocked(List<Blocker> l, Vector3 o, Vector3 d, float max)
        {
            Vector3 e = o + d * max; float ax = Mathf.Min(o.x, e.x), bx = Mathf.Max(o.x, e.x), ay = Mathf.Min(o.y, e.y), by = Mathf.Max(o.y, e.y), az = Mathf.Min(o.z, e.z), bz = Mathf.Max(o.z, e.z);
            for (int i = 0; i < l.Count; i++)
            {
                var b = l[i];
                if (b.min.x > bx || b.max.x < ax || b.min.y > by || b.max.y < ay || b.min.z > bz || b.max.z < az) continue;
                if (Hit(b, o, d, max)) return true;
            }
            return false;
        }

        public Vector3 moonDir; public Color moonCol, ambient;
        public Func<Vector3, float> moonMask = p => 1f;

        public void Light(Action<float> progress)
        {
            foreach (var l in lamps)
            {
                l.near = new List<Blocker>();
                foreach (var b in blockers) if (Dist(b, l.p) < l.range) l.near.Add(b);
            }
            const float G = 3f; var grid = new Dictionary<long, List<Blocker>>();
            Func<int, int, long> K = (x, z) => ((long)x << 32) ^ (uint)z;
            foreach (var b in blockers) for (int x = (int)Math.Floor((b.min.x - 1.3f) / G); x <= (int)Math.Floor((b.max.x + 1.3f) / G); x++) for (int z = (int)Math.Floor((b.min.z - 1.3f) / G); z <= (int)Math.Floor((b.max.z + 1.3f) / G); z++)
                    { List<Blocker> l; if (!grid.TryGetValue(K(x, z), out l)) grid[K(x, z)] = l = new List<Blocker>(); l.Add(b); }
            var dirs = new List<Vector3>();
            for (int i = 0; i < 22; i++) { float y = 1 - 2 * (i + .5f) / 22, r = Mathf.Sqrt(1 - y * y), a = i * 2.399963f; dirs.Add(new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a))); }
            var empty = new List<Blocker>(); int done = 0;
            foreach (var m in bufs.Values)
            {
                m.light = new Color[m.v.Count];
                if (m.mat == "Sky" || m.mat == "Moon" || m.mat == "Beam" || m.mat == "Snow" || m.mat.StartsWith("Neon") || m.mat.StartsWith("Halo")) { for (int i = 0; i < m.light.Length; i++) m.light[i] = new Color(.5f, .5f, .5f, 0); continue; }
                var mm = m; float amb0 = m.zone.StartsWith("Und") ? .55f : 1; bool well = m.zone == "CinStairs";
                Parallel.For(0, m.v.Count, i =>
                {
                    Vector3 n = mm.n[i], p = mm.v[i] + n * .035f; bool soft = mm.mat == "Leaf" || mm.mat == "Glass";
                    List<Blocker> l; if (!grid.TryGetValue(K((int)Math.Floor(p.x / G), (int)Math.Floor(p.z / G)), out l)) l = empty;
                    float open = 0, tot = 0;
                    foreach (var d in dirs) { float w = Vector3.Dot(d, n); if (w <= .05f) continue; tot += w; if (!Blocked(l, p, d, 1.3f)) open += w; }
                    float ao = tot > 0 ? open / tot : 1; ao = .22f + .78f * ao;
                    float amb = well ? Mathf.Lerp(1, .55f, Mathf.Clamp01(-p.y / 9)) : amb0, r = ambient.r * ao * amb, g = ambient.g * ao * amb, b = ambient.b * ao * amb, fl = 0;
                    float nm = Vector3.Dot(n, moonDir); if (soft) nm = .4f + .3f * Mathf.Abs(nm);
                    if (nm > 0) { float k = moonMask(p); if (k > 0 && !Blocked(blockers, p, moonDir, 40)) { r += moonCol.r * nm * k; g += moonCol.g * nm * k; b += moonCol.b * nm * k; } }
                    foreach (var q in lamps)
                    {
                        Vector3 d = q.p - p; float D2 = d.sqrMagnitude; if (D2 > q.range * q.range) continue;
                        float D = Mathf.Sqrt(D2) + 1e-4f; d = d * (1 / D);
                        float c = Vector3.Dot(n, d) * .8f + .2f; if (soft) c = Mathf.Abs(c) * .6f + .3f; if (c <= 0) continue;
                        float f = 1 - D / q.range; f = f * f / (1 + D2 * .12f); if (f * c < .002f) continue;
                        if (Blocked(q.near, p, d, D - .12f)) continue;
                        f *= c * (.5f + .5f * ao);
                        if (q.flicker) fl += f * q.c.g; else { r += q.c.r * f; g += q.c.g * f; b += q.c.b * f; }
                    }
                    mm.light[i] = new Color(Mathf.Clamp01(r * .5f), Mathf.Clamp01(g * .5f), Mathf.Clamp01(b * .5f), Mathf.Clamp01(fl * .5f));
                });
                done++; if (progress != null) progress(done / (float)bufs.Count);
            }
        }
        static float Dist(Blocker b, Vector3 p)
        {
            float x = Mathf.Max(0, Mathf.Max(b.min.x - p.x, p.x - b.max.x)), y = Mathf.Max(0, Mathf.Max(b.min.y - p.y, p.y - b.max.y)), z = Mathf.Max(0, Mathf.Max(b.min.z - p.z, p.z - b.max.z));
            return Mathf.Sqrt(x * x + y * y + z * z);
        }
    }
}
