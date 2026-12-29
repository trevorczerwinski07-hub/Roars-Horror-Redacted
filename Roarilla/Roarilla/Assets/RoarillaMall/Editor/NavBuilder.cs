using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>Works out where the crawler can go underground, by testing every quarter metre of floor against the solid parts of the map.</summary>
    public static class NavBuilder
    {
        struct Tri { public Vector3 a, b, c; }
        const float Bin = 1f;

        /// <summary>The crawler: fits anywhere, walks the passage behind the screens.</summary>
        public static NavMap Make(MallMap map) { return Make(map, .30f, 0, q => true, false); }
        /// <summary>The tall man: needs headroom, keeps to the lobby, the two hallways and the theaters.</summary>
        public static NavMap Tall(MallMap map) { return Make(map, .40f, 2.35f, q => q.z < 64.8f && Mathf.Abs(q.x) < 27.0f, true); }

        /// <summary>The counter worker, upstairs: from behind the popcorn counter out to the lobby, the hallways and the theaters. Never past the front doors.</summary>
        public static NavMap Upstairs(MallMap map) { return Make(map, .30f, 2.15f, q => q.z > 3.7f && q.z < 64.8f && Mathf.Abs(q.x) < 27.0f, true, true); }

        static NavMap Make(MallMap map, float Wide, float head, Func<Vector3, bool> allowed, bool big, bool upper = false)
        {
            var n = new NavMap { cell = .25f }; float baseY = upper ? 0 : MallMap.UnderY; Xf c = map.cinema.At(0, baseY, 0); Vector3 p0 = c.Pt(new Vector3(-30, 0, .8f)), p1 = c.Pt(new Vector3(30, 0, 69.4f)); n.origin = new Vector3(Mathf.Min(p0.x, p1.x), baseY + MallMap.Low - .12f, Mathf.Min(p0.z, p1.z)); n.wide = (int)(Mathf.Abs(p1.x - p0.x) / n.cell); n.deep = (int)(Mathf.Abs(p1.z - p0.z) / n.cell); n.floor = new byte[n.wide * n.deep];
            int bw = (int)(n.wide * n.cell / Bin) + 3, bd = (int)(n.deep * n.cell / Bin) + 3; var bins = new List<Tri>[bw * bd]; float top = n.origin.y + 3.1f;
            foreach (MeshBuf m in map.g.cols.Values)
            {
                if (upper ? !m.zone.StartsWith("Cin") || m.zone == "CinStairs" || m.zone == "CinBack" : !m.zone.StartsWith("Und") && m.zone != "CinStairs") continue; for (int i = 0; i < m.t.Count; i += 3)
                {
                    var t = new Tri { a = m.v[m.t[i]], b = m.v[m.t[i + 1]], c = m.v[m.t[i + 2]] }; if (Mathf.Min(t.a.y, Mathf.Min(t.b.y, t.c.y)) > top) continue; int x0 = B(Mathf.Min(t.a.x, Mathf.Min(t.b.x, t.c.x)) - n.origin.x, bw), x1 = B(Mathf.Max(t.a.x, Mathf.Max(t.b.x, t.c.x)) - n.origin.x, bw), z0 = B(Mathf.Min(t.a.z, Mathf.Min(t.b.z, t.c.z)) - n.origin.z, bd), z1 = B(Mathf.Max(t.a.z, Mathf.Max(t.b.z, t.c.z)) - n.origin.z, bd);
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int k = z * bw + x; if (bins[k] == null) bins[k] = new List<Tri>(); bins[k].Add(t); }
                }
            }
            Func<Vector3, Vector3, Vector3?> hit = (p, d) =>
            {   // nearest thing between p and p + d
                float best = 1.0001f; Vector3 nor = Vector3.zero; int x0 = B(Mathf.Min(p.x, p.x + d.x) - n.origin.x, bw), x1 = B(Mathf.Max(p.x, p.x + d.x) - n.origin.x, bw), z0 = B(Mathf.Min(p.z, p.z + d.z) - n.origin.z, bd), z1 = B(Mathf.Max(p.z, p.z + d.z) - n.origin.z, bd);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { List<Tri> l = bins[z * bw + x]; if (l == null) continue; foreach (Tri t in l) { Vector3 e = t.b - t.a, f = t.c - t.a, h = Vector3.Cross(d, f); float k = Vector3.Dot(e, h); if (k > -1e-9f && k < 1e-9f) continue; float s = 1 / k; Vector3 o = p - t.a; float u = s * Vector3.Dot(o, h); if (u < 0 || u > 1) continue; Vector3 r = Vector3.Cross(o, e); float v = s * Vector3.Dot(d, r); if (v < 0 || u + v > 1) continue; float w = s * Vector3.Dot(f, r); if (w >= 0 && w < best) { best = w; nor = Vector3.Cross(e, f); } } }
                return best <= 1 ? (Vector3?)new Vector3(best, nor.y, 0) : null;
            };
            Parallel.For(0, n.deep, z =>
            {
                for (int x = 0; x < n.wide; x++)
                {
                    Vector3 p = new Vector3(n.origin.x + (x + .5f) * n.cell, top - .6f, n.origin.z + (z + .5f) * n.cell); Vector3? f = hit(p, new Vector3(0, -2.8f, 0)); if (f == null || f.Value.y <= 0) continue; float y = p.y - 2.8f * f.Value.x; int h = Mathf.RoundToInt((y - n.origin.y) / NavMap.Rise); if (h < 1 || h > 150 || !allowed(c.Inv(new Vector3(p.x, y, p.z)))) continue; bool free = head <= 0 || hit(new Vector3(p.x, y + .30f, p.z), new Vector3(0, head - .30f, 0)) == null;
                    foreach (float up in head > 0 ? new[] { .50f, .78f, 1.35f, 1.95f } : new[] { .50f, .78f }) for (int k = 0; k < 8 && free; k++) { float a = k * .785398f; if (hit(new Vector3(p.x, y + up, p.z), new Vector3(Mathf.Cos(a) * Wide, 0, Mathf.Sin(a) * Wide)) != null) free = false; } if (free) n.floor[z * n.wide + x] = (byte)h;
                }
            });
            // where it roams: all the way round behind the six screens, or stops all over the lobby and hallways
            var r = new List<Vector3>(); const float X = 28.25f, Z = 66.05f, A = 24.8f; Action<float, float, float, float> leg = (ax, az, bx, bz) => { int k = Mathf.Max(1, Mathf.RoundToInt((Mathf.Abs(bx - ax) + Mathf.Abs(bz - az)) / 4.5f)); for (int i = 0; i < k; i++) { float t = i / (float)k; r.Add(c.Pt(new Vector3(Mathf.Lerp(ax, bx, t), MallMap.Low, Mathf.Lerp(az, bz, t)))); } }; if (big) { foreach (Vector2 q in new[] { V2(0, 5.5f), V2(-8.5f, 5), V2(8.5f, 5), V2(-9.5f, 10.5f), V2(8.8f, 9), V2(0, 9.5f), V2(-3.6f, 11.8f), V2(3.6f, 11.8f), V2(-9.2f, 16), V2(8.6f, 16.2f), V2(-7.6f, 20.5f), V2(7.6f, 20.5f), V2(-9.5f, 26), V2(9.5f, 26), V2(-9.5f, 33), V2(9.5f, 33), V2(-9.5f, 40), V2(9.5f, 40), V2(-9.5f, 47), V2(9.5f, 47) }) r.Add(c.Pt(new Vector3(q.x, 0, q.y))); }
            else { leg(-X, A, -X, Z); leg(-X, Z, X, Z); leg(X, Z, X, A); r.Add(c.Pt(new Vector3(X, MallMap.Low, A))); }
            // move any stop that landed in clutter, and drop what cannot be reached from her passage
            for (int i = 0; i < r.Count; i++) { int k = n.Nearest(r[i], 1.5f); if (k >= 0) r[i] = n.Point(k); } n.route = r.ToArray(); var ok = new bool[n.floor.Length]; var todo = new Queue<int>(); int s0 = n.At(r[r.Count / 2]); ok[s0] = true; todo.Enqueue(s0); while (todo.Count > 0) { int a = todo.Dequeue(), x = a % n.wide, z = a / n.wide; foreach (int b in new[] { x > 0 ? a - 1 : -1, x + 1 < n.wide ? a + 1 : -1, z > 0 ? a - n.wide : -1, z + 1 < n.deep ? a + n.wide : -1 }) if (b >= 0 && !ok[b] && n.Joined(a, b)) { ok[b] = true; todo.Enqueue(b); } } for (int i = 0; i < ok.Length; i++) if (!ok[i]) n.floor[i] = 0;
            // what can be seen from where: spread floor heights into the closed squares, then feel for walls between neighbours at head height
            var lie = new int[n.floor.Length]; for (int i = 0; i < lie.Length; i++) { lie[i] = n.floor[i]; if (lie[i] > 0) todo.Enqueue(i); } while (todo.Count > 0) { int a = todo.Dequeue(), x = a % n.wide, z = a / n.wide; foreach (int e in new[] { x > 0 ? a - 1 : -1, x + 1 < n.wide ? a + 1 : -1, z > 0 ? a - n.wide : -1, z + 1 < n.deep ? a + n.wide : -1 }) if (e >= 0 && lie[e] == 0) { lie[e] = lie[a]; todo.Enqueue(e); } }
            n.walls = new byte[n.floor.Length]; Parallel.For(0, n.deep, z => { for (int x = 0; x < n.wide; x++) { int i = z * n.wide + x; Vector3 p = new Vector3(n.origin.x + (x + .5f) * n.cell, n.origin.y + lie[i] * NavMap.Rise + 1.15f, n.origin.z + (z + .5f) * n.cell); byte w = 0; if (hit(p, new Vector3(n.cell, 0, 0)) != null) w |= 1; if (hit(p, new Vector3(0, 0, n.cell)) != null) w |= 2; n.walls[i] = w; } }); return n;
        }
        static Vector2 V2(float x, float z) { return new Vector2(x, z); }
        static int B(float v, int n) { return Mathf.Clamp((int)(v / Bin), 0, n - 1); }
    }
}
