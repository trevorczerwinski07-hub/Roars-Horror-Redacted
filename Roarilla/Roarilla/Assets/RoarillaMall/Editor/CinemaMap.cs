using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>
    /// Cinema 6, laid out from its front door with +z going in: lobby (z 3 to 23), a hallway each side of the ticket counter, three theaters off each hallway.
    /// A service passage runs behind all six screens, and stairs lead down from it to the same cinema again, wrecked and dark.
    /// Zones that start with "Cin" are upstairs and "Und" are underground.
    /// </summary>
    public partial class MallMap
    {
        const float LW = 13, LZ0 = 3, LZ1 = 23, LH = 8.0f, HX = 9.5f, HWide = 2.1f, HH = 3.7f, HZ1 = 49.4f;
        /// <summary>How far down the wrecked cinema is, and the floor height behind the screens.</summary>
        public const float UnderY = -14f, Low = -1.36f;
        const float TW = 12.4f, TD = 15.2f, DoorSide = 5.5f, PassH = 2.7f;
        static readonly Vector4 Wall = K(.88f, .76f, .60f), Coving = K(.84f, .76f, .64f), Brass = K(.80f, .64f, .36f), Walnut = K(.70f, .46f, .34f), WalnutDk = K(.56f, .36f, .27f), Oxblood = K(.50f, .10f, .10f), Bulb = K(1f, .80f, .50f, 1.25f), DeadBulb = K(.42f, .36f, .30f), Noir = K(.12f, .11f, .11f), Conc = K(.62f, .60f, .57f);
        bool ruin;
        /// <summary>The cinema front door.</summary>
        public Xf cinema;
        /// <summary>The popcorn counter upstairs, on the wall behind it, facing the lobby along -z.</summary>
        public Xf popcorn;
        /// <summary>Which theaters still have a working projector.</summary>
        public static bool Works(int n) { return n == 0 || n == 3; }

        public void Cinema(Xf c)
        {
            cinema = c; string home = g.zone; bool was = g.clean; System.Random rnd = g.rnd; g.rnd = new System.Random(66);
            ruin = false; g.clean = true; Level(c, "Cin"); g.clean = false; g.zone = "CinBack"; Backstage(c); g.zone = "CinStairs"; Stairs(c.At(0, Low, 67.3f));
            ruin = true; g.dead = true; Xf u = c.At(0, UnderY, 0); Level(u, "Und"); g.zone = "UndBack"; Backstage(u); g.dead = false; Wreck(u); ruin = false; g.Rot("Und");
            g.zone = home; g.clean = was; g.rnd = rnd;
        }
        void Level(Xf c, string z)
        {
            g.zone = z + "Lobby"; Entrance(c); Lobby(c); BackWall(c); TicketCounter(c.At(0, 0, 21)); Popcorn(c.At(LW, 0, 12.4f, 90)); Lounge(c);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1 : 1; g.zone = z + (s == 0 ? "HallL" : "HallR"); Hall(c.At(sx * HX, 0, LZ1 + .4f), s);
                for (int i = 0; i < 3; i++) { int n = s * 3 + i; g.zone = z + "T" + (n + 1); Theater(i < 2 ? c.At(sx * (HX + HWide + .3f), 0, 30.1f + i * 12.8f, sx * 90) : c.At(sx * HX, 0, HZ1 + .3f), n); }
            }
        }

        // ------------------------------------------------------------ small parts
        void BulbAt(Xf f, bool on, float r = .032f) { g.Lathe("Metal", f, 7, Brass, false, r * 1.25f, 0, r * 1.05f, r * .4f); g.Lathe(on ? "Glow" : "Gloss", f, 7, on ? Bulb : DeadBulb, false, r * .85f, r * .3f, r, r * 1.0f, r * .62f, r * 1.75f, 0, r * 2.0f); }
        void Cushion(string mat, Xf f, Vector2[] p, float w, float bevel, Vector4 tint)
        {
            MeshBuf b = g.Raw(mat); int n = p.Length, o = b.v.Count; Vector2 mid = Vector2.zero; foreach (Vector2 q in p) mid += q; mid = mid * (1f / n); var nor = new Vector2[n];
            for (int i = 0; i < n; i++) { Vector2 d = p[(i + 1) % n] - p[(i + n - 1) % n]; nor[i] = new Vector2(d.y, -d.x); nor[i] = nor[i] * (1 / nor[i].magnitude); if (Vector2.Dot(nor[i], p[i] - mid) < 0) nor[i] = nor[i] * -1f; }
            float[] xs = { -w / 2, -w / 2 + bevel, w / 2 - bevel, w / 2 }; for (int r = 0; r < 4; r++) for (int i = 0; i < n; i++) { bool end = r == 0 || r == 3; Vector2 q = end ? p[i] - nor[i] * bevel * .8f : p[i]; Vector3 k = V(end ? (r == 0 ? -.8f : .8f) : (r == 1 ? -.2f : .2f), nor[i].y, nor[i].x); b.v.Add(f.Pt(V(xs[r], q.y, q.x))); b.n.Add(f.Dir(k * (1 / k.magnitude))); b.uv.Add(new Vector2(xs[r] * 1.6f, i * .11f)); b.tint.Add(tint); }
            Action<int, int, int> tri = (x, y, z) => { Vector3 cr = Vector3.Cross(b.v[y] - b.v[x], b.v[z] - b.v[x]); bool ok = Vector3.Dot(cr, b.n[x] + b.n[y] + b.n[z]) >= 0; b.t.Add(x); b.t.Add(ok ? y : z); b.t.Add(ok ? z : y); };
            for (int r = 0; r < 3; r++) for (int i = 0; i < n; i++) { int a = o + r * n + i, d = o + r * n + (i + 1) % n; tri(a, d, d + n); tri(a, d + n, a + n); }
            foreach (int r in new[] { 0, 3 }) for (int i = 1; i + 1 < n; i++) tri(o + r * n, o + r * n + i, o + r * n + i + 1);
        }
        static Vector2 P2(float z, float y) { return new Vector2(z, y); }
        void Post(Xf f)
        { g.Lathe("Metal", f, 16, Brass, false, .165f, 0, .165f, .012f, .150f, .024f, .080f, .040f, .034f, .062f, .024f, .090f, .024f, .84f, .034f, .850f, .034f, .872f, .024f, .880f, .024f, .905f, .040f, .925f, .046f, .950f, .036f, .978f, 0, .990f); g.ColBox(f, 0, .49f, 0, .08f, .98f, .08f); }
        void Rope(Xf f, Vector3 a, Vector3 b)
        {
            var v = new Vector3[11]; float sag = .16f + .05f * (b - a).magnitude; for (int i = 0; i < 11; i++) { float t = i / 10f; v[i] = Vector3.Lerp(a, b, t) - V(0, sag * 4 * t * (1 - t), 0); } g.Tube("Velvet", f, v, .026f, K(.70f, .08f, .10f), 7);
            foreach (int e in new[] { 0, 10 }) { Vector3 d = v[e == 0 ? 1 : 9] - v[e]; g.Bar("Metal", f, v[e], v[e] + d * (.10f / d.magnitude), .031f, Brass, 8); }
        }
        /// <summary>A row of posts joined by rope. gone leaves one rope off. Underground most of them have been knocked over.</summary>
        void RopeLine(Xf f, Vector3[] p, int gone = -1)
        {
            if (ruin) { foreach (Vector3 q in p) if (g.Chance(.35f)) Post(f.At(q.x, 0, q.z)); else if (g.Chance(.75f)) Post(f.At(q.x + g.R(-.4f, .4f), .05f, q.z, g.R(0, 360), 0, 88)); return; }
            for (int i = 0; i < p.Length; i++) { Post(f.At(p[i].x, 0, p[i].z)); if (i > 0 && i != gone) Rope(f, V(p[i - 1].x, .86f, p[i - 1].z), V(p[i].x, .86f, p[i].z)); }
        }
        /// <summary>Plain frosted wall light.</summary>
        void Sconce(Xf w, bool on)
        {
            if (ruin && g.Chance(.4f)) { Cable(w.At(0, 0, -.03f), .4f); return; }
            g.Box("Metal", w, 0, 0, -.02f, .16f, .20f, .04f, Brass, 9, false); g.Box("Metal", w, 0, -.02f, -.07f, .04f, .04f, .10f, Brass, 9, false); Xf t = w.At(0, -.12f, -.14f); g.Lathe(on ? "Glow" : "Gloss", t, 14, on ? K(1f, .80f, .52f, .85f) : K(.60f, .56f, .48f), false, .055f, 0, .085f, .26f, .075f, .26f); g.Lathe("Metal", t, 14, Brass, false, 0, -.02f, .060f, -.02f, .064f, .02f);
            if (on) g.Lamp(w.Pt(V(0, .35f, -.45f)), 1.25f, .92f, .56f, 4.2f);
        }
        /// <summary>Wooden boards along the bottom of a wall and a plain moulding at the top. gaps are doorways: centre and width.</summary>
        void Dress(Xf b, float L, float H, float dado, params float[] gaps)
        {
            var cut = new List<Vector2>(); for (int i = 0; i + 1 < gaps.Length; i += 2) cut.Add(new Vector2(gaps[i] - gaps[i + 1] / 2, gaps[i] + gaps[i + 1] / 2)); cut.Sort((p, q) => p.x.CompareTo(q.x)); float at = -L / 2; cut.Add(new Vector2(L / 2, L / 2));
            foreach (Vector2 q in cut)
            {
                float l = q.x - at, m = (q.x + at) / 2; if (l > .12f)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.9f)); float pw = l / n; for (int i = 0; i < n; i++) { if (ruin && g.Chance(.22f)) continue; g.Box("Wood", b.At(at + pw * (i + .5f), dado / 2, -.02f, 0, ruin && g.Chance(.12f) ? -7 : 0), 0, 0, 0, pw - .012f, dado, .04f, WalnutDk * (.94f + .12f * ((i * 7) % 3) / 2f), .7f, false); }
                    g.Box("Wood", b, m, .08f, -.05f, l, .16f, .04f, WalnutDk * .8f, .8f, false); g.Box("Wood", b, m, dado + .02f, -.045f, l, .06f, .09f, Walnut, .8f, false);
                }
                at = q.y;
            }
            g.Box("Plaster", b, 0, H - .11f, -.06f, L, .22f, .12f, Coving, .8f, false);
        }
        void Letters(Xf f, string t, float h, float maxW, Vector4 c, float depth = .004f, string mat = "Gloss") { CosmeticModels.TextFit(g, f, t, h, maxW, c, depth, mat, .10f); }
        void Doorway(Xf f, string wall, float w, float h, float thick, Vector4 tint, float dx, float dw, float dh, string skip = "") { HoleWall(f, wall, w, h, thick, tint, skip, dx, dw, dh); }
        /// <summary>A straight wall in the plane of f with holes cut in it. holes: centre x, width, height.</summary>
        void Run(Xf f, string mat, float x0, float x1, float h, float thick, Vector4 tint, params float[] holes)
        {
            float at = x0; for (int i = 0; i + 2 < holes.Length; i += 3) { float a = holes[i] - holes[i + 1] / 2, b = holes[i] + holes[i + 1] / 2; g.Box(mat, f, (at + a) / 2, h / 2, 0, a - at, h, thick, tint, .9f, true, true); g.Box(mat, f, holes[i], (holes[i + 2] + h) / 2, 0, b - a, h - holes[i + 2], thick, tint, .9f, true, true); at = b; } g.Box(mat, f, (at + x1) / 2, h / 2, 0, x1 - at, h, thick, tint, .9f, true, true);
        }

        // ------------------------------------------------------------ way in
        void Entrance(Xf c)
        {
            const float w = 3.4f, h = 2.75f; g.Box("Concrete", c, 0, 0, .9f, 5.2f, .05f, 4.4f, Conc, .6f); g.Block(c, V(0, -.3f, 1.7f), V(4, .25f, 1.7f));
            foreach (float s in new[] { -1f, 1f })
            {
                g.Box("Metal", c, s * (w / 2 - .05f), h / 2, .2f, .10f, h, .50f, Brass, .8f); if (!ruin || s < 0) DoorLeaf(c.At(s * (w / 2 - .12f), 0, .42f, s * -78), s, 1.5f, h - .12f, true);
                g.Box("Plaster", c, s * 2.7f, 1.6f, 1.7f, .2f, 3.2f, 2.6f, Wall, .6f, true, true); Dress(c.At(s * 2.6f, 0, 1.7f, s * 90), 2.6f, 3.2f, 1.1f);
            }
            g.Box("Metal", c, 0, h - .05f, .2f, w, .10f, .50f, Brass, .8f); g.Flat("Plaster", c, 3.2f, false, Coving, .7f, -2.6f, .4f, 2.6f, .4f, 2.6f, 3f, -2.6f, 3f); g.Block(c, V(0, 3.35f, 1.7f), V(2.7f, .1f, 1.3f)); g.Lamp(c.Pt(V(0, 2.9f, 1.7f)), 1.7f, 1.25f, .80f, 5); Downlight(c.At(0, 3.2f, 1.7f), true, .26f);
            if (ruin)
            {   // no way out up here: bricked up, and the roof of the passage has come down
                g.Box("Brick", c, 0, 1.6f, .10f, 5.4f, 3.2f, .25f, K(.8f, .75f, .72f), .7f, true, true); Rubble(c.At(-.6f, 0, 1.3f), 1.7f, 42); Rubble(c.At(.4f, .5f, .8f), 1.0f, 18); g.Box("Concrete", c.At(1.2f, 1.1f, 1.2f, 18, -48, 6), 0, 0, 0, 1.3f, .22f, 2.6f, Conc, .7f, true, true);
            }
            else g.Flat("CineCarpet", c, .030f, true, K(1, 1, 1), .5f, -1.5f, .5f, 1.5f, .5f, 1.5f, 3.2f, -1.5f, 3.2f);
        }
        /// <summary>One door leaf hinged at x 0. glass makes it a framed glass door, otherwise a plain painted one with a round window.</summary>
        void DoorLeaf(Xf f, float side, float w, float h, bool glass)
        {
            float m = -side * w / 2; if (glass)
            {
                foreach (float x in new[] { .05f, w - .05f }) g.Box("Metal", f, -side * x, h / 2, 0, .10f, h, .05f, Brass, 1, false); foreach (float y in new[] { .14f, h - .06f }) g.Box("Metal", f, m, y, 0, w, y < 1 ? .28f : .12f, .05f, Brass, 1, false); if (!ruin) g.Card("Glass", f.At(m, h / 2 + .08f, 0), w - .2f, h - .4f, K(.80f, .86f, .84f), new Rect(0, 0, 1, 1)); foreach (float z in new[] { -.07f, .07f }) g.Bar("Metal", f, V(-side * (w - .16f), .92f, z), V(-side * (w - .16f), 1.42f, z), .017f, Brass, 8);
            }
            else
            {
                g.Box("Paint", f, m, h / 2, 0, w, h, .06f, K(.42f, .13f, .12f), .6f, false); foreach (float z in new[] { -1f, 1f }) { Xf q = f.At(m, h * .66f, z * .031f, 0, z * 90); g.Lathe("Metal", q, 18, K(.7f, .7f, .7f), false, .17f, 0, .17f, .014f, .145f, .014f); g.Lathe("Gloss", q, 18, K(.08f, .10f, .10f), false, .146f, .006f, 0, .007f); g.Box("Metal", f, m, .16f, z * .033f, w - .06f, .28f, .008f, K(.7f, .7f, .7f), 9, false); g.Box("Metal", f, -side * (w - .11f), 1.05f, z * .035f, .09f, .28f, .010f, K(.7f, .7f, .7f), 9, false); }
            }
            g.ColBox(f, m, h / 2, 0, w, h, .07f);
        }
        void Downlight(Xf f, bool on, float r) { Xf q = f.At(0, 0, 0, 0, 0, 180); g.Lathe("Metal", q, 20, K(.62f, .60f, .56f), false, r + .05f, 0, r + .04f, .03f, r, .035f); g.Lathe(on ? "Glow" : "Gloss", q, 20, on ? K(1f, .82f, .56f, .8f) : DeadBulb, false, r, .03f, r * .8f, .06f, 0, .075f); }

        // ------------------------------------------------------------ lobby
        void Lobby(Xf c)
        {
            float mz = (LZ0 + LZ1) / 2, dep = LZ1 - LZ0; Vector4 one = K(1, 1, 1); g.Flat("Terrazzo", c, .012f, true, one, .8f, -LW, LZ0, LW, LZ0, LW, LZ1 + .4f, -LW, LZ1 + .4f); g.Block(c, V(0, -.3f, 13), V(LW, .25f, 11)); foreach (float s in new[] { -1f, 1f }) g.Block(c, V(s * HX, -.3f, 37), V(HWide, .25f, 13));
            // walls: painted plaster over dark boards
            foreach (float s in new[] { -1f, 1f }) { g.Box("Plaster", c, s * (LW + .15f), LH / 2, mz, .3f, LH, dep, Wall, .75f, true, true); Dress(c.At(s * LW, 0, mz, s * 90), dep, LH, 1.25f); }
            Doorway(c.At(0, 0, LZ0 - .3f), "Plaster", LW * 2 + .6f, LH, .3f, Wall, 0, 5.2f, 3.2f, "z"); { Xf w = c.At(0, 0, LZ0, 180); Dress(w, LW * 2, LH, 1.25f, 0, 5.5f); foreach (float s in new[] { -1f, 1f }) { g.Box("Wood", w, s * 2.68f, 1.62f, -.04f, .18f, 3.24f, .12f, Walnut, .8f, false); Sconce(w.At(s * 8.0f, 2.9f, 0), s > 0); } g.Box("Wood", w, 0, 3.32f, -.04f, 5.54f, .20f, .12f, Walnut, .8f, false); }
            for (int i = 0; i < 3; i++) Sconce(c.At(-LW, 2.9f, LZ0 + 3.2f + i * 6.8f, -90), i != 2); Sconce(c.At(LW, 2.9f, LZ0 + 2.4f, 90), true);
            // ceiling raised in the middle, with light hidden around the edge
            const float ins = 3.0f, up = .60f; { float x = LW, a = LZ0, b = LZ1, x2 = LW - ins, a2 = LZ0 + ins, b2 = LZ1 - ins; g.Flat("Plaster", c, LH, false, Coving, .9f, -x, a, x, a, x2, a2, -x2, a2); g.Flat("Plaster", c, LH, false, Coving, .9f, -x, b, x, b, x2, b2, -x2, b2); foreach (float s in new[] { -1f, 1f }) { g.Flat("Plaster", c, LH, false, Coving, .9f, s * x, a, s * x, b, s * x2, b2, s * x2, a2); g.Box("Plaster", c, s * (x2 + .05f), LH + up / 2, mz, .1f, up, b2 - a2 + .2f, Coving, .8f, false); g.Box("Plaster", c, 0, LH + up / 2, s > 0 ? b2 + .05f : a2 - .05f, x2 * 2, up, .1f, Coving, .8f, false); g.Box("Plaster", c, s * (x2 - .09f), LH + .06f, mz, .18f, .12f, b2 - a2, Coving, 1, false); g.Box("Plaster", c, 0, LH + .06f, s > 0 ? b2 - .09f : a2 + .09f, x2 * 2, .12f, .18f, Coving, 1, false); }
                for (int e = 0; e < 4; e++) { bool lng = e < 2; float len = lng ? b2 - a2 : x2 * 2; int n = lng ? 6 : 8; for (int i = 0; i < n; i++) { bool on = !((e * 7 + i * 3) % 9 == 0); float q = -len / 2 + len * (i + .5f) / n; Vector3 p = lng ? V((e == 0 ? -1 : 1) * (x2 - .06f), LH + .15f, mz + q) : V(q, LH + .15f, e == 2 ? a2 + .06f : b2 - .06f); g.Box(on ? "Glow" : "Gloss", c, p.x, p.y, p.z, lng ? .05f : len / n - .05f, .035f, lng ? len / n - .05f : .05f, on ? K(1f, .78f, .48f, .95f) : DeadBulb, 9, false); } }
                g.Flat("Plaster", c, LH + up, false, Coving, .8f, -x2, a2, x2, a2, x2, b2, -x2, b2); g.Block(c, V(0, LH + up + .15f, mz), V(LW, .1f, dep / 2)); }
            for (int i = 0; i < 3; i++) foreach (float x in new[] { -6.6f, 0f, 6.6f }) Downlight(c.At(x, LH + up, 7.6f + i * 5.4f), !(i == 1 && x > 0 || i == 2 && x < 0), .34f);
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) g.Lamp(c.Pt(V(s * 5.6f, 6.4f, 6.2f + i * 5.6f)), 3.7f, 2.9f, 1.95f, 13f); g.Lamp(c.Pt(V(0, 7.6f, mz)), 1.9f, 1.5f, 1.05f, 10); foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { 7.5f, 13f, 18.5f }) g.Lamp(c.Pt(V(s * 9.2f, LH + .35f, z)), 1.5f, 1.15f, .74f, 5);
            for (int i = 0; i < 3; i++) foreach (float s in new[] { -1f, 1f }) Pillar(c.At(s * 5.6f, 0, 5.8f + i * 4.7f), LH, ruin && i == 1 && s > 0);
            // carpet from the doors to the counter
            Runner(c, 1.75f, LZ0 + .2f, 14.24f, .024f); Xf fan = c.At(0, 0, 21); { const int n = 18; const float r0 = 5.35f, r1 = 7.0f; for (int i = 0; i < n; i++) { float a = -64 + 128f * i / n, b = a + 128f / n; Func<float, float, Vector3> P = (r, d) => V(r * Mathf.Sin(d * .0174533f), .020f, -r * Mathf.Cos(d * .0174533f)); g.Quad("CineCarpet", fan.Pt(P(r0, a)), fan.Pt(P(r0, b)), fan.Pt(P(r1, b)), fan.Pt(P(r1, a)), fan.y, new Vector2(i * .36f, 0), new Vector2(i * .36f + .36f, 0), new Vector2(i * .36f + .36f, .82f), new Vector2(i * .36f, .82f), K(1, 1, 1), .6f); } }
            // ropes along the carpet, then lanes for the three ticket windows
            foreach (float s in new[] { -1f, 1f }) RopeLine(c, new[] { V(s * 2.05f, 0, 4.4f), V(s * 2.05f, 0, 6.6f), V(s * 2.05f, 0, 8.8f), V(s * 2.05f, 0, 11.0f) }, s > 0 ? 2 : -1); foreach (float x in new[] { -3.0f, -1.0f, 1.0f, 3.0f }) RopeLine(c, new[] { V(x, 0, 12.3f), V(x, 0, Mathf.Abs(x) > 2 ? 14.6f : 14.2f) });
            if (!ruin) { Xf d = c.At(3.4f, .05f, 9.6f, 35, 0, 88); Post(d); g.Tube("Velvet", c, new[] { V(2.1f, .86f, 8.8f), V(2.25f, .40f, 8.95f), V(2.5f, .035f, 9.2f), V(2.9f, .030f, 9.7f), V(3.3f, .030f, 9.4f) }, .026f, K(.70f, .08f, .10f), 7); }
            Papers(c.At(0, .006f, 9), ruin ? 40 : 9, ruin ? 9.5f : 7); Stain(c.At(-9.5f, .008f, 18.6f), 12, 3.2f); Stain(c.At(8.2f, .008f, 5.4f), 2, 2.4f); Stain(c.At(-3.6f, .008f, 5.0f), 15, 1.8f);
        }
        void Runner(Xf c, float half, float a, float b, float y) { g.Flat("CineCarpet", c, y, true, K(1, 1, 1), .6f, -half, a, half, a, half, b, -half, b); }
        void Pillar(Xf f, float h, bool broken)
        {
            Vector4 p = K(.84f, .75f, .62f); if (broken)
            {   // snapped off, with the rest of it lying across the floor
                g.Box("Wood", f, 0, .62f, 0, 1.0f, 1.24f, 1.0f, WalnutDk, .6f, true, true); g.Lathe("Plaster", f, 22, p, true, .42f, 1.2f, .42f, 1.9f, .30f, 2.1f, .22f, 1.95f, 0, 1.9f); g.Lathe("Plaster", f.At(1.2f, .42f, -1.2f, 28, 90), 22, p, true, 0, 0, .40f, .1f, .42f, 2.6f, .3f, 2.8f, 0, 2.7f); Rubble(f.At(.4f, 0, -1.0f), 2.2f, 40); g.Lathe("Plaster", f, 22, p, false, 0, h - 1.3f, .3f, h - 1.1f, .42f, h - 1.0f, .42f, h); return;
            }
            g.Box("Wood", f, 0, .62f, 0, 1.0f, 1.24f, 1.0f, WalnutDk, .6f, true, true); g.Box("Wood", f, 0, 1.26f, 0, 1.08f, .06f, 1.08f, Walnut, 1, false); g.Box("Wood", f, 0, .08f, 0, 1.06f, .16f, 1.06f, WalnutDk * .8f, 1, false); g.Lathe("Plaster", f, 24, p, true, .42f, 1.28f, .42f, h * .5f, .42f, h - .5f, .46f, h - .46f, .46f, h - .38f, .60f, h - .10f, .60f, h); g.Block(f, V(0, h / 2, 0), V(.30f, h / 2 - .1f, .30f));
        }

        /// <summary>The wall you see first: a hallway each side and the big CINEMA 6 made of light bulbs.</summary>
        void BackWall(Xf c)
        {
            Xf w = c.At(0, 0, LZ1); float a = HX - HWide, b = HX + HWide; foreach (float s in new[] { -1f, 1f }) { g.Box("Plaster", w, s * (b + LW) / 2, LH / 2, .2f, LW - b + .3f, LH, .4f, Wall, .75f, true, true); g.Box("Plaster", w, s * HX, (HH + LH) / 2, .2f, HWide * 2, LH - HH, .4f, Wall, .75f, true, true); }
            g.Box("Plaster", w, 0, LH / 2, .2f, a * 2, LH, .4f, Wall, .75f, true, true); Dress(w, LW * 2, LH, 1.25f, -HX, HWide * 2 + .3f, HX, HWide * 2 + .3f, 0, 9.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                Xf d = w.At(s * HX, 0, 0); foreach (float e in new[] { -1f, 1f }) { g.Box("Wood", d, e * (HWide + .08f), HH / 2, -.03f, .20f, HH, .14f, Walnut, .8f, false); if (!ruin || e * s > 0) Drape(d.At(e * (HWide - .42f), 0, .10f), .80f, HH - .08f, .14f, 4); } g.Box("Wood", d, 0, HH + .08f, -.03f, HWide * 2 + .36f, .20f, .14f, Walnut, .8f, false); g.Bar("Metal", d, V(-HWide, HH - .10f, .06f), V(HWide, HH - .10f, .06f), .028f, Brass, 9);
                Xf q = ruin && s > 0 ? d.At(-.5f, HH + .52f, -.12f, 0, 0, -13) : d.At(0, HH + .70f, -.06f); g.Box("Gloss", q, 0, 0, 0, 2.9f, .56f, .12f, Noir, .8f, false); CosmeticModels.TextFit(g, q.At(0, 0, -.063f), s < 0 ? "SCREENS 1 - 3" : "SCREENS 4 - 6", .28f, 2.5f, K(1f, .84f, .58f, .8f), .003f, "Glow", .10f); g.Lamp(d.Pt(V(0, HH + .5f, -1.0f)), 1.2f, .90f, .55f, 4.5f);
            }
            // the letters stand straight off the wall on two rails
            const float cy = 6.05f; foreach (float y in new[] { -.42f, .42f }) g.Bar("Metal", w, V(-4.9f, cy + y, -.05f), V(4.9f, cy + y, -.05f), .022f, K(.35f, .33f, .31f), 6); BulbLetters(w.At(0, cy, -.09f), "CINEMA 6", 1.75f, 9.8f, K(.74f, .10f, .08f), ruin);
            foreach (float x in new[] { -3.2f, 0, 3.2f }) g.Lamp(w.Pt(V(x, cy - .1f, -1.5f)), 1.7f, 1.05f, .60f, 6.5f);
        }
        /// <summary>Big metal letters with a row of light bulbs down the middle of every stroke.</summary>
        void BulbLetters(Xf f, string text, float h, float maxW, Vector4 paint, bool broken = false)
        {
            float w; StrokeFont.Lay(text, 'R', h, .20f, out w); if (w > maxW) h *= maxW / w; int n = 0, id = 0; foreach (List<Vector2[]> letter in StrokeFont.Lay(text, 'R', h, .20f, out w))
            {
                if (letter.Count == 0) continue; id++; float lo = 9e9f, hi = -9e9f; foreach (Vector2[] l in letter) foreach (Vector2 p in l) { lo = Mathf.Min(lo, p.x); hi = Mathf.Max(hi, p.x); } float mx = (lo + hi) / 2; Xf q = f.At(mx, 0, 0); if (broken) { if (id == 2) q = f.At(mx + .1f, -.35f, -.02f, 0, 0, -24); if (id == 5) continue; if (id == 6) q = f.At(mx, -.18f, -.10f, 0, -9, 8); }
                foreach (Vector2[] l in letter)
                {
                    var v = new Vector3[l.Length]; for (int i = 0; i < v.Length; i++) v[i] = V(l[i].x - mx, l[i].y, -.04f); g.Tube("Gloss", q, v, h * .088f, paint, 8);
                    float len = 0; for (int i = 0; i + 1 < l.Length; i++) len += (l[i + 1] - l[i]).magnitude; int k = Mathf.Max(2, Mathf.RoundToInt(len / (h * .125f))); for (int e = 0; e <= k; e++) { float at = len * e / k; int i = 0; while (i + 2 < l.Length && at > (l[i + 1] - l[i]).magnitude) { at -= (l[i + 1] - l[i]).magnitude; i++; } float seg = Mathf.Max(1e-5f, (l[i + 1] - l[i]).magnitude); Vector2 p = Vector2.Lerp(l[i], l[i + 1], at / seg); BulbAt(q.At(p.x - mx, p.y, -.04f - h * .080f, 0, -90), n++ % 17 != 5, h * .023f); }
                }
            }
        }

        // ------------------------------------------------------------ ticket counter
        /// <summary>Curved counter with a lit canopy over it. o is the middle of the curve; the front bows out towards -z.</summary>
        void TicketCounter(Xf o)
        {
            const float R = 4.9f, half = 58; const int n = 18; float da = 2 * half / n, sw = 2 * R * Mathf.Tan(da * .5f * .0174533f); Vector4 top = K(.17f, .155f, .15f);
            for (int i = 0; i < n; i++)
            {
                Xf s = o.At(0, 0, 0, -half + da * (i + .5f)).At(0, 0, -R); g.Box("Wood", s, 0, .47f, .16f, sw * 1.006f, .94f, .32f, Walnut * (i % 3 == 0 ? .95f : 1), .6f, true, true); g.Box("Wood", s, 0, .06f, .13f, sw * 1.02f, .12f, .32f, WalnutDk * .7f, .8f, false); g.Box("Gloss", s, 0, .965f, .16f, sw * 1.05f, .05f, .58f, top, .5f);
                if (ruin && (i == 11 || i == 12 || i == 15)) { if (i == 12) { g.Box("Paint", s.At(.2f, .62f, -.75f, 10, 58, 7), 0, 0, 0, sw * 2.1f, .50f, 1.1f, Oxblood, .6f, true); Rubble(s.At(0, 0, -.8f), 1.2f, 20); } continue; }
                Xf t = o.At(0, 0, 0, -half + da * (i + .5f)).At(0, ruin && i > 12 ? -.12f : 0, -R - .55f); float cw = 2 * (R + .55f) * Mathf.Tan(da * .5f * .0174533f); g.Box("Paint", t, 0, 2.92f, .60f, cw * 1.01f, .50f, 1.20f, Oxblood, .6f, false); g.Box("Plaster", t, 0, 2.65f, .62f, cw * 1.01f, .05f, 1.26f, Coving, .6f, false);
                foreach (float x in new[] { -.25f, .25f }) { BulbAt(t.At(x * cw, 2.92f, -.002f, 0, -90), (i * 3 + (x > 0 ? 1 : 0)) % 10 != 4, .036f); BulbAt(t.At(x * cw, 2.625f, .55f, 0, 0, 180), (i * 7 + (x > 0 ? 3 : 0)) % 11 != 2, .042f); }
            }
            foreach (float a in new[] { -40f, 0f, 40f }) g.Lamp(o.Pt(V((R - .1f) * Mathf.Sin(a * .0174533f), 2.30f, -(R - .1f) * Mathf.Cos(a * .0174533f))), 2.3f, 1.66f, .98f, 5.0f);
            { Xf t = o.At(0, 2.92f, -R - .68f, 0, 0, ruin ? 5 : 0); g.Box("Gloss", t, 0, 0, .02f, 2.3f, .60f, .16f, Noir, .8f, false); CosmeticModels.TextFit(g, t.At(0, 0, -.064f), "TICKETS", .36f, 2.0f, K(1f, .84f, .55f, 1.0f), .003f, "Glow", .11f); }
            foreach (float a in new[] { -56f, -19f, 19f, 56f }) { Xf s = o.At(0, 0, 0, a).At(0, 0, -R + .12f); g.Bar("Metal", s, V(0, .99f, 0), V(0, 2.63f, 0), .042f, Brass, 12, true); }
            foreach (float a in new[] { -37.5f, 0f, 37.5f }) { Xf s = o.At(0, 0, 0, a).At(0, 0, -R + .10f); foreach (float x in new[] { -.66f, .66f }) g.Bar("Metal", s, V(x, .99f, 0), V(x, 1.86f, 0), .016f, Brass, 8); if (!ruin) g.Card("Glass", s.At(0, 1.54f, 0), 1.3f, .62f, K(.80f, .88f, .86f), new Rect(0, 0, 1, 1)); if (!ruin || a == 0) Props.Register(g, ruin ? s.At(.2f, 1.03f, .30f, 215, 0, 14) : s.At(.30f, .992f, .34f, 180)); }
            foreach (float s in new[] { -1f, 1f }) { float x = s * R * Mathf.Sin(half * .0174533f), z = -R * Mathf.Cos(half * .0174533f), l = 2 - z; g.Box("Wood", o, x - s * .16f, .47f, z + l / 2, .32f, .94f, l, Walnut, .6f, true, true); g.Box("Gloss", o, x - s * .16f, .965f, z + l / 2, .56f, .05f, l, top, .5f); }
            // back of the booth: cupboards and a stopped clock
            Xf b = o.At(0, 0, 2); g.Box("Wood", b, 0, .50f, -.28f, 5.4f, 1.0f, .50f, WalnutDk, .6f, true, true); g.Box("Gloss", b, 0, 1.02f, -.29f, 5.5f, .05f, .56f, top, .5f); for (int i = 0; i < 6; i++) if (!(ruin && i % 3 == 1)) g.Box("Wood", b, -2.25f + i * .9f, .50f, -.54f, .82f, .80f, .02f, Walnut, 1, false);
            Xf k = b.At(0, 2.15f, -.01f, 0, -90); g.Lathe("Gloss", k, 28, Noir, false, .30f, 0, .30f, .05f, .27f, .05f); g.Lathe("Gloss", k, 28, K(.86f, .83f, .74f), false, .27f, .03f, 0, .031f); for (int i = 0; i < 12; i++) g.Box("Gloss", b.At(0, 2.15f, -.043f, 0, 0, i * 30), 0, .235f, 0, .012f, i % 3 == 0 ? .05f : .03f, .003f, Noir, 9, false); g.Box("Gloss", b.At(0, 2.15f, -.046f, 0, 0, -97), 0, .065f, 0, .018f, .15f, .003f, Noir, 9, false); g.Box("Gloss", b.At(0, 2.15f, -.049f, 0, 0, 42), 0, .09f, 0, .012f, .22f, .003f, Noir, 9, false);
            if (!ruin) for (int i = 0; i < 3; i++) g.Lathe("Card", b.At(-1.9f + i * .24f, 1.12f, -.3f, 20, 0, 90), 14, K(1.1f, .95f, .75f), false, .03f, -.04f, .075f, -.04f, .075f, .04f, .03f, .04f);
        }

        // ------------------------------------------------------------ popcorn
        void Popcorn(Xf w)
        {   // w is on the right hand wall, facing the room along -z
            if (!ruin) popcorn = w; const float L = 6.6f; Vector4 red = K(.70f, .13f, .11f), cream = K(.90f, .84f, .70f), top = K(.17f, .155f, .15f); const float fz = -2.15f;
            g.Box("Wood", w, 0, .48f, -.32f, L, .96f, .60f, WalnutDk, .6f, true, true); g.Box("Gloss", w, 0, .985f, -.33f, L + .06f, .05f, .66f, top, .5f); for (int i = 0; i < 7; i++) g.Box("Wood", w, -L / 2 + .47f + i * .943f, .48f, -.63f, .84f, .78f, .02f, Walnut, 1, false); SodaFountain(w.At(1.7f, 1.01f, -.36f)); if (!ruin) foreach (float x in new[] { -.4f, -.1f, .2f }) for (int k = 0; k < 7; k++) CupAt(w.At(x, 1.01f + k * .022f, -.34f), k == 6);
            g.Box("Wood", w, 0, .47f, fz, L, .94f, .62f, Walnut, .6f, true, true); g.Box("Gloss", w, 0, .965f, fz, L + .10f, .05f, .76f, top, .5f); g.Box("Wood", w, 0, .06f, fz - .02f, L + .02f, .12f, .64f, WalnutDk * .7f, .8f, false); for (int i = 1; i < 5; i++) g.Box("Wood", w, -L / 2 + i * L / 5, .53f, fz - .312f, .05f, .82f, .02f, WalnutDk, 1, false); g.Box("Wood", w, -(L / 2 - .15f), .47f, fz / 2 - .3f, .30f, .94f, -fz - 1.1f, Walnut, .6f, true, true); g.Box("Gloss", w, -(L / 2 - .15f), .965f, fz / 2 - .3f, .40f, .05f, -fz - 1.0f, top, .5f);
            if (ruin) { Xf m = w.At(-1.7f, .30f, fz - 1.15f, 24, 0, 97); PopcornMachine(m); Rubble(w.At(.8f, 0, fz - 1.0f), 1.0f, 12); } else { PopcornMachine(w.At(-1.55f, .992f, fz)); CandyCase(w.At(1.55f, .992f, fz)); Props.Register(g, w.At(.18f, .992f, fz + .02f, 180)); for (int i = 0; i < 4; i++) PopBox(w.At(-.62f + (i % 2) * .16f, .992f, fz - .08f + (i / 2) * .18f, i * 23), i != 1); }
            { PopBox(w.At(-.35f, .075f, fz - .75f, 40, 0, 90), false); for (int i = 0; i < 26; i++) { float a = g.R(0, 6.28f), r = .12f + .5f * Mathf.Sqrt((float)g.rnd.NextDouble()); Kernel(w.At(-.55f + r * Mathf.Cos(a), .026f, fz - .85f + r * .6f * Mathf.Sin(a), i * 50, i * 31), .017f); } }
            // striped awning
            const int n = 14; float sw = (L + .5f) / n; for (int i = 0; i < n; i++)
            {
                if (ruin && (i == 4 || i == 5 || i > 10)) continue; float x = -(L + .5f) / 2 + sw * (i + .5f), sag = ruin ? .25f * ((i * 5) % 3) : 0; Vector4 c = i % 2 == 0 ? red : cream; Vector3 a = V(x - sw / 2, 3.25f, 0), b = V(x + sw / 2, 3.25f, 0), d = V(x + sw / 2, 2.72f - sag, fz - .5f), e = V(x - sw / 2, 2.72f - sag, fz - .5f), nn = Vector3.Cross(e - a, b - a); nn = nn * ((nn.y < 0 ? -1 : 1) / nn.magnitude); g.Quad("Cloth", w.Pt(a), w.Pt(b), w.Pt(d), w.Pt(e), w.Dir(nn), new Vector2(0, 2), new Vector2(.6f, 2), new Vector2(.6f, 0), new Vector2(0, 0), c, .6f); Vector3 u = V(0, -.03f, 0); g.Quad("Cloth", w.Pt(a + u), w.Pt(b + u), w.Pt(d + u), w.Pt(e + u), w.Dir(nn * -1f), new Vector2(0, 2), new Vector2(.6f, 2), new Vector2(.6f, 0), new Vector2(0, 0), c * .85f, .6f); g.Box("Cloth", w, x, 2.60f - sag, fz - .5f, sw, .26f, .012f, c, 9, false);
            }
            foreach (float x in new[] { -L / 2 + .02f, L / 2 - .02f }) g.Bar("Metal", w, V(x, .99f, fz - .26f), V(x, 2.76f, fz - .26f), .026f, Brass, 10, true); g.Bar("Metal", w, V(-L / 2 - .25f, 2.72f, fz - .47f), V(L / 2 + .25f, 2.72f, fz - .47f), .018f, Brass, 8);
            BulbLetters(w.At(0, 4.05f, -.04f), "POPCORN", .78f, 4.6f, red, ruin);
            foreach (float x in new[] { -2f, 0f, 2f }) g.Lamp(w.Pt(V(x, 2.35f, fz + .7f)), 1.8f, 1.35f, .86f, 4.2f); g.Lamp(w.Pt(V(0, 4.1f, -1.2f)), 1.5f, .88f, .52f, 5);
            // one long price board
            { Xf p = ruin ? w.At(.3f, 1.95f, -.06f, 0, 0, -9) : w.At(0, 2.05f, -.03f); g.Box("Gloss", p, 0, 0, 0, 5.6f, 1.05f, .04f, K(.86f, .81f, .69f), .8f, false); string[] a = { "POPCORN", "DRINKS", "CANDY" }; string[][] it = { new[] { "SMALL", "LARGE", "BUTTER" }, new[] { "COLA", "ORANGE", "ROOT BEER" }, new[] { "TOFFEE", "MINTS", "GUM DROPS" } }; Vector4 ink = K(.16f, .13f, .12f); for (int i = 0; i < 3; i++) { float x = (i - 1) * 1.85f; Letters(p.At(x - .1f, .33f, -.022f), a[i], .15f, 1.3f, K(.62f, .12f, .10f)); for (int k = 0; k < 3; k++) { if (ruin && (i + k) % 3 == 1) continue; Letters(p.At(x - .20f, .09f - k * .20f, -.022f), it[i][k], .090f, .9f, ink); Letters(p.At(x + .60f, .09f - k * .20f, -.022f), new[] { "2", "4", "1" }[k], .095f, .3f, ink); } } }
        }
        void Kernel(Xf f, float r) { g.Ball("Gloss", f, r, r * .85f, r, K(1.0f, .93f, .70f), 5, false, .30f); }
        void PopBox(Xf f, bool full)
        { Vector4 red = K(.80f, .13f, .11f), wh = K(.96f, .93f, .86f); const int n = 16; for (int i = 0; i < n; i++) { float a = i * 6.2831853f / n, b = a + 6.2831853f / n; Func<float, float, float, Vector3> P = (r, t, y) => { float q = 1 / Mathf.Max(Mathf.Abs(Mathf.Cos(t)), Mathf.Abs(Mathf.Sin(t))); q = Mathf.Min(q, 1.25f); return V(r * q * Mathf.Cos(t), y, r * q * Mathf.Sin(t)); }; Vector3 p0 = P(.045f, a, 0), p1 = P(.045f, b, 0), p2 = P(.062f, b, .19f + .012f * ((i + 1) % 2)), p3 = P(.062f, a, .19f + .012f * (i % 2)), m = (p0 + p1 + p2 + p3) * .25f; m.y = 0; m = m * (1 / m.magnitude); foreach (float o in new[] { 1f, -1f }) g.Quad("Gloss", f.Pt(p0), f.Pt(p1), f.Pt(p2), f.Pt(p3), f.Dir(m * o), Vector2.zero, Vector2.right * .1f, Vector2.one * .1f, Vector2.up * .1f, (i % 2 == 0 ? red : wh) * (o > 0 ? 1 : .7f), 9); } if (full) for (int i = 0; i < 12; i++) { float a = i * 2.4f, r = .046f * Mathf.Sqrt((i + .5f) / 12); Kernel(f.At(r * Mathf.Cos(a), .188f + .022f * (1 - i / 12f), r * Mathf.Sin(a), i * 40, i * 33), .020f); } }
        void CupAt(Xf f, bool top) { g.Lathe("Gloss", f, 12, K(.80f, .13f, .11f), false, top ? 0 : .034f, top ? .002f : .098f, .034f, top ? .002f : .098f, .046f, .125f, .046f, .132f, .043f, .132f); if (top) g.Lathe("Gloss", f, 12, K(.80f, .13f, .11f), false, .034f, 0, .046f, .13f, .048f, .134f, .044f, .134f, .034f, .01f); }
        void PopcornMachine(Xf f)
        {
            Vector4 red = K(.80f, .12f, .10f), steel = K(.78f, .78f, .80f); const float w = 1.05f, d = .66f; g.Box("Gloss", f, 0, .10f, 0, w, .20f, d, red, .6f); foreach (float y in new[] { .005f, .20f }) g.Box("Metal", f, 0, y, 0, w + .03f, .022f, d + .03f, Brass, 1, false); g.Box("Gloss", f, 0, .10f, -d / 2 - .003f, w * .62f, .11f, .004f, K(.97f, .86f, .50f), 9, false); Letters(f.At(0, .10f, -d / 2 - .006f), "FRESH AND HOT", .055f, .56f, red);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) g.Box("Metal", f, x * (w / 2 - .02f), .58f, z * (d / 2 - .02f), .035f, .76f, .035f, Brass, 1, false); g.Card("Glass", f.At(0, .58f, -d / 2 + .015f), w - .07f, .74f, K(.88f, .92f, .92f), new Rect(0, 0, 1, 1)); foreach (float x in new[] { -1f, 1f }) g.Card("Glass", f.At(x * (w / 2 - .015f), .58f, 0, x * -90), d - .07f, .74f, K(.88f, .92f, .92f), new Rect(0, 0, 1, 1));
            Clay.Place(g, "Gloss", Clay.Keep("popheap", () => Clay.Wrap(p => { float h = .10f + .13f * Mathf.Exp(-(p.x + .16f) * (p.x + .16f) * 9 - p.z * p.z * 8) + .05f * Mathf.Sin(p.x * 5 + 1); float dd = Mathf.Max(p.y - h, Clay.Box(p, V(0, .1f, 0), .475f, .4f, .285f, .02f)); return dd * .7f + .016f * (Clay.N(p * 30) - .5f) + .010f * (Clay.N(p * 62) - .5f); }, (p, nn, o) => { Vector4 c = K(1.0f, .86f, .50f) * (.84f + .26f * Clay.N(p * 40)); c.w = 0; return c; }, V(-.50f, -.02f, -.31f), V(.50f, .30f, .31f), .0245f, .4f, .016f)), f.At(0, .205f, 0));
            g.Lathe("Metal", f.At(.16f, .64f, 0, 0, 0, -16), 18, steel, false, 0, -.02f, .10f, -.02f, .145f, .02f, .15f, .15f, .16f, .16f, .15f, .165f, .04f, .19f, .03f, .20f, 0, .20f); g.Bar("Metal", f, V(.16f, .82f, 0), V(.16f, .97f, 0), .014f, steel, 7); g.Bar("Metal", f, V(-.05f, .76f, 0), V(.38f, .70f, 0), .010f, steel, 6); g.Box("Glow", f, -.22f, .945f, 0, .30f, .018f, .10f, K(1f, .78f, .42f, 1.1f), 9, false); g.Lamp(f.Pt(V(-.1f, .80f, -.15f)), 1.4f, 1.0f, .52f, 1.6f);
            g.Box("Gloss", f, 0, 1.04f, 0, w + .05f, .16f, d + .05f, red, .6f, false); g.Box("Metal", f, 0, .965f, 0, w + .07f, .022f, d + .07f, Brass, 1, false); g.Box("Metal", f, 0, 1.12f, 0, w + .07f, .022f, d + .07f, Brass, 1, false); Letters(f.At(0, 1.043f, -d / 2 - .029f), "POPCORN", .095f, .8f, K(.98f, .86f, .46f)); g.Lathe("Gloss", f.At(0, 1.13f, 0), 4, red, false, .60f, 0, .42f, .10f, .18f, .19f, .10f, .20f); g.Ball("Metal", f.At(0, 1.36f, 0), .05f, .05f, .05f, Brass, 10, false); g.ColBox(f, 0, .55f, 0, w, 1.1f, d);
        }
        void SodaFountain(Xf f)
        {
            Vector4 steel = K(.78f, .78f, .80f); g.Box("Metal", f, 0, .06f, -.02f, 1.5f, .12f, .46f, steel, .6f); g.Box("Metal", f, 0, .40f, .12f, 1.5f, .62f, .20f, steel, .6f); g.Box("Metal", f, 0, .66f, -.03f, 1.5f, .30f, .42f, steel * .9f, .6f); Vector4[] c = { K(.55f, .10f, .08f), K(.92f, .48f, .10f), K(.36f, .20f, .10f), K(.30f, .60f, .24f), K(.86f, .80f, .30f) }; string[] t = { "COLA", "ORANGE", "ROOT", "LIME", "LEMON" }; for (int i = 0; i < 5; i++) { float x = -.58f + i * .29f; g.Box("Gloss", f, x, .70f, -.246f, .23f, .17f, .012f, c[i], 9, false); Letters(f.At(x, .70f, -.2535f), t[i], .05f, .19f, Cream); g.Lathe("Gloss", f.At(x, .43f, -.13f), 10, Noir, false, .014f, 0, .026f, .03f, .034f, .08f, .034f, .09f); g.Box("Metal", f, x, .40f, -.10f, .05f, .10f, .012f, steel, 9, false); } g.Box("Gloss", f, 0, .125f, -.05f, 1.36f, .010f, .30f, Noir, 9, false); for (int i = 0; i < 15; i++) g.Box("Metal", f, -.63f + i * .09f, .132f, -.05f, .016f, .006f, .30f, steel, 9, false); CupAt(f.At(-.29f, .135f, -.12f), false);
        }
        void CandyCase(Xf f)
        {
            const float w = 2.6f; g.Box("Metal", f, 0, .02f, 0, w, .04f, .60f, Brass, 1, false); g.Box("Metal", f, 0, .56f, .05f, w, .04f, .50f, Brass, 1); foreach (float x in new[] { -w / 2 + .02f, 0, w / 2 - .02f }) { g.Bar("Metal", f, V(x, .04f, -.28f), V(x, .56f, -.18f), .014f, Brass, 6); g.Bar("Metal", f, V(x, .04f, .28f), V(x, .56f, .28f), .014f, Brass, 6); } g.Card("Glass", f.At(0, .30f, -.232f, 0, 11), w - .04f, .53f, K(.86f, .92f, .92f), new Rect(0, 0, 1, 1)); g.Box("Glass", f, 0, .30f, 0, w - .06f, .012f, .40f, K(.8f, .9f, .9f), 9, false);
            for (int s = 0; s < 2; s++) for (int i = 0; i < 9; i++) if ((i * 5 + s * 3) % 7 > 1) Props.Candy(g, f.At(-1.12f + i * .28f, .045f + s * .265f, -.02f, g.R(-6, 6)), i + s * 3); g.Box("Glow", f, 0, .535f, -.12f, w - .2f, .012f, .03f, K(1f, .86f, .62f, .9f), 9, false); g.Lamp(f.Pt(V(0, .42f, -.35f)), .7f, .56f, .38f, 2.0f); g.ColBox(f, 0, .30f, 0, w, .56f, .58f);
        }
        void Lounge(Xf c)
        {
            if (ruin) { Bench2(c.At(-LW + 1.3f, .32f, 9.6f, -60, 92), 2.7f); Bench2(c.At(-LW + .62f, 0, 16.8f, -90), 2.7f); return; }
            foreach (float z in new[] { 9.2f, 16.8f }) Bench2(c.At(-LW + .62f, 0, z, -90), 2.7f); foreach (var q in new[] { V(-LW + .85f, 0, 4.0f), V(LW - .85f, 0, 4.0f) }) Palm(c.At(q.x, 0, q.z, g.R(0, 360)));
        }
        void Bench2(Xf f, float w)
        {
            g.Box("Wood", f, 0, .13f, 0, w - .1f, .14f, .56f, WalnutDk, .7f, false); foreach (float x in new[] { -w / 2 + .18f, w / 2 - .18f }) foreach (float z in new[] { -.22f, .22f }) g.Lathe("Metal", f.At(x, 0, z), 10, Brass, false, .022f, 0, .035f, .07f); Cushion("Velvet", f, new[] { P2(-.33f, .22f), P2(-.36f, .30f), P2(-.33f, .39f), P2(-.22f, .435f), P2(.0f, .445f), P2(.22f, .43f), P2(.30f, .40f), P2(.30f, .22f), P2(.0f, .20f) }, w, .06f, Oxblood * 1.15f); Cushion("Velvet", f, new[] { P2(.16f, .42f), P2(.18f, .70f), P2(.23f, .95f), P2(.30f, 1.02f), P2(.38f, 1.0f), P2(.42f, .92f), P2(.40f, .42f), P2(.28f, .38f) }, w, .06f, Oxblood * 1.15f); for (int i = 0; i < 7; i++) g.Lathe("Metal", f.At(-w / 2 + .3f + i * (w - .6f) / 6, .72f, .182f, 0, -80), 8, Brass, false, .016f, 0, .010f, .009f, 0, .011f); g.Bar("Metal", f, V(-w / 2 + .02f, .205f, -.335f), V(w / 2 - .02f, .205f, -.335f), .012f, Brass, 6); g.ColBox(f, 0, .22f, 0, w, .44f, .66f); g.ColBox(f, 0, .70f, .30f, w, .62f, .22f);
        }
        void Palm(Xf f)
        { g.Lathe("Metal", f, 22, Brass, true, .22f, 0, .24f, .03f, .20f, .06f, .30f, .34f, .33f, .52f, .35f, .55f, .33f, .57f, .29f, .54f); g.Lathe("Paint", f, 16, K(.22f, .15f, .10f), false, .30f, .52f, 0, .54f); g.Tube("Bark", f, new[] { V(0, .5f, 0), V(.03f, .95f, .02f), V(.0f, 1.45f, .05f) }, .042f, K(.8f, .7f, .6f), 7); for (int i = 0; i < 13; i++) { float a = i * 137.5f, L = g.R(.75f, 1.15f); bool dry = i % 4 == 1; Props.Blade(g, f.At(0, 1.42f, .05f, a, g.R(-20, -48)), L, L * .062f, g.R(1.1f, 2.1f), dry ? K(.55f, .44f, .22f) : K(.28f, .44f, .22f) * g.R(.85f, 1.15f)); } }

        // ------------------------------------------------------------ hallways
        void Hall(Xf h, int side)
        {   // h is at the lobby end, looking down the hallway; side 0 = left
            float L = HZ1 - LZ1 - .4f, s = side == 0 ? -1 : 1; g.Flat("CineCarpet", h, .016f, true, K(1, 1, 1), .8f, -HWide, 0, HWide, 0, HWide, L + .3f, -HWide, L + .3f); g.Flat("Plaster", h, HH, false, Coving, .8f, -HWide, 0, HWide, 0, HWide, L, -HWide, L); g.Block(h, V(0, HH + .15f, L / 2), V(HWide + .2f, .1f, L / 2));
            float[] dz = { 30.1f - LZ1 - .4f, 42.9f - LZ1 - .4f }; const float dw = 2.5f, dh = 2.7f;
            // inner wall is solid, outer wall has two theater doors
            g.Box("Plaster", h, -s * (HWide + .15f), HH / 2, L / 2, .3f, HH, L, Wall, .8f, true, true); Dress(h.At(-s * HWide, 0, L / 2, -s * 90), L, HH, 1.1f); float at = 0; foreach (float z in new[] { dz[0], dz[1], L + 5 }) { float b = Mathf.Min(L, z - dw / 2), l = b - at; g.Box("Plaster", h, s * (HWide + .15f), HH / 2, at + l / 2, .3f, HH, l, Wall, .8f, true, true); if (z < L) g.Box("Plaster", h, s * (HWide + .15f), (dh + HH) / 2, z, .3f, HH - dh, dw, Wall, .8f, true, true); at = z + dw / 2; }
            float yaw = s * 90; Func<float, float> along = z => s > 0 ? L / 2 - z : z - L / 2; Dress(h.At(s * HWide, 0, L / 2, yaw), L, HH, 1.1f, along(dz[0]), dw + .3f, along(dz[1]), dw + .3f); Doorway(h.At(0, 0, L), "Plaster", HWide * 2, HH, .3f, Wall, 0, dw, dh, "Z"); Dress(h.At(0, 0, L), HWide * 2, HH, 1.1f, 0, dw + .3f);
            for (int i = 0; i < 3; i++) Portal(i < 2 ? h.At(s * HWide, 0, dz[i], yaw) : h.At(0, 0, L), side * 3 + i, dw, dh);
            for (int i = 0; i < 3; i++) Sconce(h.At(-s * HWide, 2.15f, 4.4f + i * 8.4f, -s * 90), i != 1 || side == 0);
            for (int i = 0; i < 6; i++) { bool on = (i + side * 2) % 4 != 3; Downlight(h.At(0, HH, 2.3f + i * 4.2f), on, .24f); if (on) g.Lamp(h.Pt(V(0, HH - .5f, 2.3f + i * 4.2f)), 1.5f, 1.12f, .72f, 6.2f, i == 2 && side == 1); }
            Papers(h.At(0, .008f, L / 2), ruin ? 16 : 5, 1.6f, 11); Stain(h.At(.6f, .010f, 17), 2, 2.0f); if (side == 1) Post(h.At(-1.4f, .05f, 11.2f, 20, 0, 88)); PopBox(h.At(s * -1.3f, .075f, 7.4f, 60, 0, 90), false); for (int i = 0; i < 14; i++) Kernel(h.At(s * -1.3f + g.R(-.5f, .5f), .028f, 7.4f + g.R(-.4f, .4f), i * 47, i * 29), .016f);
        }
        /// <summary>Theater doorway: wooden frame, two doors and the screen number. The number is only lit where the theater still works.</summary>
        void Portal(Xf w, int n, float dw, float dh)
        {
            bool on = Works(n); foreach (float s in new[] { -1f, 1f }) { g.Box("Wood", w, s * (dw / 2 + .06f), dh / 2, .02f, .18f, dh, .26f, Walnut, .8f, false); if (ruin && (n * 3 + (s > 0 ? 1 : 0)) % 4 == 1) { DoorLeaf(w.At(s * .4f, .05f, -.9f, s * 20 + n * 9, 88), s, dw / 2 - .04f, dh - .06f, false); continue; } DoorLeaf(w.At(s * (dw / 2 - .03f), .02f, .12f, s * -(on ? 84 : s < 0 ? 70 : 38)), s, dw / 2 - .04f, dh - .06f, false); } g.Box("Wood", w, 0, dh + .06f, .02f, dw + .30f, .18f, .26f, Walnut, .8f, false);
            Xf q = w.At(0, dh + .52f, -.05f, 0, 0, ruin && n % 2 == 1 ? 11 : 0); g.Box("Gloss", q, 0, 0, 0, .62f, .56f, .10f, Noir, .7f, false); CosmeticModels.TextFit(g, q.At(0, 0, -.053f), (n + 1).ToString(), .36f, .4f, on ? K(1f, .84f, .58f, .85f) : K(.50f, .46f, .40f), .003f, on ? "Glow" : "Gloss", .12f); if (on) g.Lamp(w.Pt(V(0, dh + .1f, -.8f)), 1.0f, .78f, .48f, 3.6f);
        }

        // ------------------------------------------------------------ theaters
        /// <summary>One theater. t is in the doorway, looking down the aisle at the screen. The rows step down as you go.</summary>
        void Theater(Xf t, int n)
        {
            const float W = TW, D = TD, H = 5.0f, step = .17f, pitch = 1.08f, z0 = 2.2f; const int rows = 8; float low = Low, ds = n < 3 ? 1 : -1; Vector4 floor = K(.40f, .30f, .30f), cloth = K(.44f, .11f, .11f), wall = K(.46f, .34f, .30f); bool on = Works(n);
            // shell
            g.Box("Carpet", t, 0, -.10f, z0 / 2 - .15f, W, .20f, z0 + .3f, floor, .9f); for (int i = 0; i < rows; i++) g.Box("Carpet", t, 0, -step * (i + 1) - .15f, z0 + pitch * (i + .5f), W, .30f, pitch, floor, .9f, true, false, "yXx"); float zf = z0 + pitch * rows; g.Box("Carpet", t, 0, low - .10f, (zf + D) / 2, W, .20f, D - zf, floor, .9f);
            foreach (float s in new[] { -1f, 1f }) g.Box("Plaster", t, s * (W / 2 + .15f), (H + low) / 2 - .1f, D / 2, .3f, H - low + .2f, D, wall, .95f, true, true, s > 0 ? "X" : "x"); HoleWall(t.At(0, low, D), "Plaster", W + .6f, H - low, .1f, wall * .7f, "Z", ds * DoorSide, 1.15f, 2.4f); Doorway(t, "Plaster", W + .6f, H, .15f, wall, 0, 2.5f, 2.7f, "z"); g.Flat("Plaster", t, H, false, K(.32f, .29f, .28f), 1.1f, -W / 2, 0, W / 2, 0, W / 2, D, -W / 2, D); g.Block(t, V(0, H + .15f, D / 2), V(W / 2, .1f, D / 2)); g.Block(t, V(0, low - .4f, D / 2), V(W / 2, .15f, D / 2));
            Xf back = t.At(0, 0, .15f, 180);
            // sound panels and a few plain lights
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) { float y = -step * (.6f + 2.4f * i) + .75f; if (!(ruin && g.Chance(.4f))) { Xf p = t.At(s * (W / 2), y + 1.45f, 2.6f + i * 2.7f, s * 90, 0, ruin && g.Chance(.3f) ? 9 : 0); g.Box("Cloth", p, 0, 0, -.04f, 2.3f, 2.7f, .08f, cloth * .72f, .8f, false); } if (i < 3 && i != 1) Sconce(t.At(s * (W / 2), y + 1.3f, 3.95f + i * 2.7f, s * 90), on); }
            // seats, left and right of the aisle
            for (int r = 0; r < rows; r++) foreach (float s in new[] { -1f, 1f })
            {
                float y = -step * (r + 1), z = z0 + pitch * (r + .45f); const int seats = 7; const float sp = .62f, a = 1.12f; bool crushed = n == 2 && s > 0 && r > 2 && r < 6 || ruin && (n * 5 + r * 3 + (s > 0 ? 2 : 0)) % 7 == 0;
                // 0 = missing, 1 = standing, 2 = torn off and lying on the floor. An upright seat always has a leg on both sides
                var kind = new int[seats]; for (int k = 0; k < seats; k++) kind[k] = crushed || (ruin ? g.Chance(.30f) : Gone(n, r, s, k)) ? 0 : ruin && g.Chance(.14f) ? 2 : 1;
                for (int k = 0; k <= seats; k++) if (!crushed && (!ruin || k > 0 && kind[k - 1] == 1 || k < seats && kind[k] == 1 || g.Chance(.5f))) Arm(t.At(s * (a + k * sp), y, z), cloth);
                for (int k = 0; k < seats; k++) { if (kind[k] == 2) Seat(t.At(s * (a + (k + .5f) * sp), y - .06f, z - .52f, g.R(-12, 12), 82), cloth, false); else if (kind[k] == 1) Seat(t.At(s * (a + (k + .5f) * sp), y, z, 0, ruin ? g.R(-4, 4) : 0), cloth * g.R(.92f, 1.06f), (r * 7 + k * 3 + n) % 9 == 0); }
                if (!crushed) { g.ColBox(t, s * (a + seats * sp / 2), y + .24f, z + .02f, seats * sp + .06f, .48f, .50f); g.ColBox(t, s * (a + seats * sp / 2), y + .66f, z - .24f, seats * sp + .06f, .50f, .14f); } else if (ruin) Rubble(t.At(s * 3.3f, y, z), .9f, 9);
                if (on && r % 2 == 0) g.Box("Glow", t, s * (a - .045f), y + .10f, z, .010f, .05f, .12f, K(1f, .62f, .30f, .8f), 9, false);
            }
            // stage, screen and curtains; on one side there is a gap that leads behind the screen
            float zs = D - .55f; g.Box("Wood", t, 0, low + .20f, D - .75f, W - .1f, .40f, 1.5f, WalnutDk * .8f, .8f); Screen(t.At(0, low + 2.57f, zs), 8.0f, 3.75f, n);
            float dh = H - low - .5f; if (!(ruin && n % 2 == 0)) Drape(t.At(ds * 4.60f, low + .40f, zs - .10f), .50f, dh, .16f, 3); Drape(t.At(-ds * (W / 2 - .85f), low + .40f, zs - .10f), 1.65f, dh, .20f, 6); g.Box("Velvet", t, 0, H - .28f, zs - .30f, W, .56f, .05f, K(.40f, .06f, .08f), 1, false);
            Xf gap = t.At(ds * DoorSide, low, D); foreach (float s in new[] { -1f, 1f }) g.Box("Wood", gap, s * .60f, 1.4f, .02f, .08f, 2.0f, .16f, WalnutDk, 1, false); g.Box("Wood", gap, 0, 2.44f, .02f, 1.28f, .08f, .16f, WalnutDk, 1, false);
            // projection window over the door
            g.Box("Gloss", back, 0, 3.62f, -.02f, 1.1f, .46f, .05f, Noir, 9, false);
            if (on)
            {
                g.Lathe("Glow", back.At(-.2f, 3.62f, -.05f, 0, -90), 14, K(.80f, .88f, 1f, .7f), false, .09f, 0, 0, .02f);
                // these follow the projector (see CinemaPower)
                g.Lamp(t.Pt(V(0, 1.2f, D - 2.6f)), 1.5f, 1.6f, 1.9f, 9f, true);
                g.Lamp(t.Pt(V(0, H - .5f, 2.2f)), 1.5f, 1.10f, .72f, 8f); g.Lamp(t.Pt(V(0, H - 1.0f, 8.0f)), 1.0f, .74f, .52f, 10f);
            }
            else { g.Lamp(t.Pt(V(0, 3.2f, 2.0f)), .75f, .56f, .38f, 8f); g.Lamp(t.Pt(V(ds * DoorSide, .6f, D - .5f)), .34f, .30f, .24f, 5f); g.Lamp(t.Pt(V(0, H - 1.2f, 9f)), .26f, .26f, .28f, 10f); }
            for (int i = 0; i < 6; i++) Downlight(t.At((i % 2 * 2 - 1) * 3.1f, H, 2.4f + i / 2 * 4.2f), on && i < 2, .17f);
            // what happened in each one
            if (n == 0) { PopBox(t.At(.5f, low + .02f, D - 3.4f), true); PopBox(t.At(.68f, low + .02f, D - 3.5f, 30), true); }
            if (n == 2 || ruin) { Rubble(t.At(3.3f, -step * 4.5f, 6.8f), 1.9f, ruin ? 14 : 22); for (int i = 0; i < 5; i++) g.Box("Plaster", t.At(3.2f + g.R(-1, 1), H - .02f, 6.6f + g.R(-1, 1), g.R(0, 90)), 0, 0, 0, g.R(.9f, 1.6f), .012f, g.R(.9f, 1.6f), Noir * .3f, 9, false); for (int i = 0; i < 3; i++) Cable(t.At(2.6f + i * .7f, H, 6.4f + i * .5f), g.R(1f, 1.9f)); }
            if (n == 5) { Crate(t.At(3.6f, low, D - 2.7f, 20), .7f, false); Crate(t.At(2.7f, low, D - 2.5f, -12), .55f, false); }
            if (n == 1 || n == 4) { Stain(t.At(-ds * 2.4f, .2f + low + 2.4f, D - .012f), 1, 2.4f, true); g.Box("Card", t.At(ds * 1.2f, .012f, 1.4f, 24), 0, 0, 0, .5f, .012f, .7f, K(.7f, .62f, .5f), 9, false); }
            Stain(t.At(1.5f - n * .5f, low + .010f, D - 3.4f), n % 2 == 0 ? 12 : 2, 2.2f); for (int i = 0; i < (ruin ? 9 : 3); i++) g.Card("Decal", t.At(g.R(-.7f, .7f), low + .012f + i * .001f, D - 4 + i % 3 * .6f, g.R(0, 360), 90), .34f, .34f, K(1, 1, 1), MallTextures.Cell(10));
        }
        static bool Gone(int n, int r, float s, int k) { if (n == 5 && s < 0 && r == 7) return true; return (n * 31 + r * 17 + k * 7 + (s > 0 ? 5 : 0)) % 29 == 3; }
        void Seat(Xf f, Vector4 c, bool down)
        {   // faces the screen (+z); the cushion folds up unless somebody left it down
            Cushion("Velvet", f, new[] { P2(-.17f, .36f), P2(-.20f, .62f), P2(-.24f, .84f), P2(-.28f, .93f), P2(-.34f, .93f), P2(-.36f, .84f), P2(-.31f, .36f) }, .54f, .045f, c); g.Box("Wood", f, 0, .63f, -.330f, .50f, .50f, .012f, WalnutDk, 9, false, false, "xXyYz"); Xf q = down ? f.At(0, .40f, -.13f) : f.At(0, .42f, -.12f, 0, -74); Cushion("Velvet", q, new[] { P2(0, .05f), P2(.10f, .075f), P2(.30f, .07f), P2(.40f, .045f), P2(.42f, 0), P2(.38f, -.045f), P2(0, -.045f) }, .50f, .045f, c * 1.05f);
        }
        void Arm(Xf f, Vector4 c) { g.Box("Metal", f, 0, .28f, -.06f, .035f, .56f, .30f, K(.26f, .25f, .25f), 9, false, false, "y"); g.Box("Wood", f, 0, .595f, -.02f, .075f, .035f, .42f, Walnut, 9, false, false, "y"); }
        void Screen(Xf f, float w, float h, int n)
        {
            if (ruin)
            {   // nothing left to watch
                g.Box("Paint", f, 0, 0, .06f, w + .4f, h + .3f, .05f, K(.06f, .06f, .06f), 1.5f, false); if (n % 3 == 0) { Xf q = f.At(.3f, -.55f, -.12f, 0, 5, 9); g.Box("Cloth", q, 0, 0, 0, w * .96f, h * .9f, .03f, K(.52f, .47f, .38f), .7f, false); g.Card("Graffiti", q.At(-1.4f, .1f, -.017f), 5.2f, 2.6f, K(1, 1, 1), MallTextures.Painting(30), .7f); return; }
                Vector4 rag = K(.50f, .45f, .36f); int m = 15; for (int i = 0; i < m; i++) { float a = -w / 2 + w * i / m, b = a + w / m, l = h * (n % 3 == 1 ? g.R(.12f, .95f) : g.R(.45f, 1.0f)), z0 = g.R(-.06f, .02f); Vector3 p = V(a, h / 2, 0), q = V(b, h / 2, 0), r = V(b + g.R(-.1f, .12f), h / 2 - l * g.R(.7f, 1f), z0), s = V(a + g.R(-.1f, .2f), h / 2 - l, z0 - .05f); foreach (float e in new[] { -1f, 1f }) g.Quad("Cloth", f.Pt(p), f.Pt(q), f.Pt(r), f.Pt(s), f.z * e, new Vector2(a, 1), new Vector2(b, 1), new Vector2(b, 0), new Vector2(a, 0), rag * (.85f + .3f * ((i * 5) % 4) / 4f), .7f); } return;
            }
            g.Box("Paint", f, 0, 0, .06f, w + .44f, h + .4f, .05f, K(.05f, .05f, .05f), 1.5f, false); foreach (float s in new[] { -1f, 1f }) { g.Box("Velvet", f, s * (w / 2 + .10f), 0, 0, .20f, h + .40f, .06f, K(.06f, .06f, .06f), 2, false); g.Box("Velvet", f, 0, s * (h / 2 + .10f), 0, w + .4f, .20f, .06f, K(.06f, .06f, .06f), 2, false); }
            g.Card("Photo" + (n + 1), f.At(0, 0, .01f), w, h, K(.62f, .60f, .56f), new Rect(0, 0, 1, 1), .7f);
        }

        // ------------------------------------------------------------ behind the screens
        /// <summary>A bare service passage that runs behind all six screens, in a U around the building.</summary>
        void Backstage(Xf c)
        {
            const float X = 27.2f, X1 = 29.3f, A = 23.7f, B = 65.0f, B1 = 67.1f, W = 1.15f, T = 2.4f; Xf b = c.At(0, Low, 0); Vector4 brick = K(.70f, .70f, .62f), grey = K(.60f, .58f, .54f);
            foreach (bool up in new[] { true, false }) { float y = up ? 0 : PassH; Vector4 t = up ? grey : grey * .8f; string m = up ? "ServiceFloor" : "ServiceCeil"; float w = X1 - X; Vector3 n = b.y * (up ? 1f : -1f);
                foreach (float s in new[] { -1f, 1f }) g.Quad(m, b.Pt(V(s * X, y, A)), b.Pt(V(s * X1, y, A)), b.Pt(V(s * X1, y, B1)), b.Pt(V(s * X, y, B1)), n, V2(0, 0), V2(1, 0), V2(1, (B1 - A) / w), V2(0, (B1 - A) / w), t, .7f); g.Quad(m, b.Pt(V(-X, y, B)), b.Pt(V(-X, y, B1)), b.Pt(V(X, y, B1)), b.Pt(V(X, y, B)), n, V2(0, 0), V2(1, 0), V2(1, 2 * X / w), V2(0, 2 * X / w), t, .7f);
                // the pictures above are only a surface: this is what you stand on, and what stops you going up through the roof
                float sy = up ? -.10f : PassH + .10f; foreach (float s in new[] { -1f, 1f }) g.ColBox(b, s * (X + X1) / 2, sy, (A + B1) / 2, X1 - X, .20f, B1 - A); g.ColBox(b, 0, sy, (B + B1) / 2, 2 * X, .20f, B1 - B); }
            foreach (float y in new[] { -.2f, PassH + .2f }) { foreach (float s in new[] { -1f, 1f }) g.Block(b, V(s * (X + X1) / 2, y, (A + B1) / 2), V((X1 - X) / 2, .1f, (B1 - A) / 2)); g.Block(b, V(0, y, (B + B1) / 2), V(X, .1f, (B1 - B) / 2)); }
            foreach (float s in new[] { -1f, 1f })
            {
                Run(b.At(s * (X + .05f), 0, 0, -90), "Plaster", A - .2f, B, PassH, .10f, brick, 30.1f + DoorSide, W, T, 42.9f + DoorSide, W, T); Run(b.At(s * (X1 + .1f), 0, 0, -90), "Plaster", A - .2f, B1 + .2f, PassH, .2f, brick); g.Box("Plaster", b, s * (X + X1) / 2, PassH / 2, A - .1f, X1 - X, PassH, .2f, brick, .9f, true, true);
                
            }
            Run(b.At(0, 0, B + .05f), "Plaster", -X - .1f, X + .1f, PassH, .10f, brick, -HX + DoorSide, W, T, HX - DoorSide, W, T); Run(b.At(0, 0, B1 + .1f), "Plaster", -X1, X1, PassH, .2f, brick, 0, 3.4f, 2.4f);
            // blockwork, pillars, beams and pipes: everything that makes it a building rather than a tunnel
            foreach (float s in new[] { -1f, 1f }) { Service(b.At(s * (X + .10f), 0, 0, -s * 90), s, A, B, 1, 30.1f + DoorSide, W + .25f, 42.9f + DoorSide, W + .25f); Service(b.At(s * X1, 0, 0, s * 90), -s, A, B1, 2); } Service(b.At(0, 0, B + .10f, 180), -1, -X, X, 3, -HX + DoorSide, W + .25f, HX - DoorSide, W + .25f); Service(b.At(0, 0, B1), 1, -X1, X1, 4, 0, 3.4f);
            Works(b, X, X1, A, B, B1);
            // steps, frames and painted numbers at each gap
            for (int n = 0; n < 6; n++)
            {
                float s = n < 3 ? -1 : 1; int i = n % 3; Xf d = i < 2 ? b.At(s * (X + .1f), 0, 30.1f + i * 12.8f + DoorSide, -s * 90) : b.At(s * (HX - DoorSide), 0, B + .1f, 180);   // faces into the passage
                g.Box("Wood", d, 0, .20f, .10f, W, .40f, .24f, WalnutDk, 1); g.Box("Wood", d, 0, .10f, -.16f, W, .20f, .30f, Walnut, 1); foreach (float e in new[] { -1f, 1f }) g.Box("Wood", d, e * (W / 2 + .05f), 1.2f, -.01f, .10f, 2.4f, .05f, Walnut, 1, false); g.Box("Wood", d, 0, 2.45f, -.01f, W + .2f, .10f, .05f, Walnut, 1, false); Letters(d.At(1.05f, 1.55f, -.006f), (n + 1).ToString(), .55f, .6f, K(.80f, .76f, .66f), .002f, "Paint");
            }
            // work lights: about half still burn
            for (int i = 0; i < 15; i++) { float u = -61 + i * 122f / 14, x, z; if (Mathf.Abs(u) < 27) { x = u; z = 66.05f; } else { x = Mathf.Sign(u) * 28.25f; z = 66.05f - (Mathf.Abs(u) - 27); } bool on = i % 2 == 1 || i == 6; Xf q = b.At(x, PassH, z, 0, 0, 180); g.Lathe("Metal", q, 10, Rust, false, .09f, 0, .09f, .05f, .05f, .07f); g.Lathe(on ? "Glow" : "Gloss", q, 10, on ? K(1f, .78f, .46f, .9f) : DeadBulb, false, .045f, .07f, .06f, .13f, .04f, .18f, 0, .20f); for (int k = 0; k < 4; k++) g.Tube("Metal", q.At(0, 0, 0, k * 45), new[] { V(-.085f, .05f, 0), V(-.085f, .18f, 0), V(0, .24f, 0), V(.085f, .18f, 0), V(.085f, .05f, 0) }, .006f, Rust, 4); if (on) g.Lamp(b.Pt(V(x, PassH - .45f, z)), 1.5f, 1.10f, .68f, 7.5f); }
            // stored junk
            foreach (var q in new[] { V(-28.9f, 0, 26.0f), V(28.8f, 0, 39.5f), V(-28.95f, 0, 55.0f), V(28.9f, 0, 58.0f) }) { Crate(b.At(q.x, 0, q.z, g.R(-9, 9)), .62f, false); if (g.Chance(.6f)) Crate(b.At(q.x, .62f, q.z, g.R(-20, 20)), .45f, false); }
            foreach (var q in new[] { V(-27.6f, 0, 40.0f), V(12f, 0, 65.35f), V(-14f, 0, 66.75f), V(27.6f, 0, 27.2f) }) for (int k = 0; k < 6; k++) g.Lathe("Metal", b.At(q.x + g.R(-.02f, .02f), k * .045f, q.z + g.R(-.02f, .02f)), 18, K(.52f, .52f, .54f), false, .19f, 0, .19f, .040f, .17f, .043f, .05f, .043f, .05f, .036f, 0, .036f);
            for (int k = 0; k < 3; k++) { Xf r = b.At(18.5f, .13f + (k == 2 ? .22f : 0), 66.78f - (k == 1 ? .26f : k == 2 ? .13f : 0), 0, 0, 90); g.Lathe("Carpet", r, 12, K(.42f, .22f, .20f), true, 0, -1.4f, .125f, -1.4f, .125f, 1.4f, 0, 1.4f); }
            foreach (var q in new[] { V(-20f, 0, 66.6f), V(8.6f, 0, 66.6f) }) { Xf row = b.At(q.x, 0, q.z, 180); for (int k = 0; k < 2; k++) Seat(row.At(k * .62f, 0, 0), Oxblood, k == 0); for (int k = 0; k < 3; k++) { Arm(row.At((k - .5f) * .62f, 0, 0), Oxblood); g.Box("Metal", row, (k - .5f) * .62f, .012f, -.06f, .07f, .024f, .40f, K(.30f, .29f, .28f), 9, false); } g.Bar("Metal", row, V(-.31f, .33f, -.10f), V(.93f, .33f, -.10f), .022f, K(.30f, .29f, .28f), 8); g.ColBox(row, .31f, .30f, -.05f, 1.28f, .60f, .50f); } { Xf l = b.At(-7.4f, 0, 66.98f, 0, 9); foreach (float x in new[] { -.2f, .2f }) g.Bar("Wood", l, V(x, 0, -.38f), V(x, 2.5f, -.38f), .028f, Walnut, 6); for (int k = 0; k < 8; k++) g.Bar("Wood", l, V(-.2f, .28f + k * .28f, -.38f), V(.2f, .28f + k * .28f, -.38f), .018f, Walnut, 6); }
            Papers(b.At(0, 0, 66.05f), ruin ? 24 : 10, 22, .8f); foreach (var q in new[] { V(-3, 0, 66), V(20, 0, 66.2f), V(-28.2f, 0, 46), V(28.3f, 0, 50) }) Stain(b.At(q.x, 0, q.z), g.Chance(.5f) ? 12 : 2, 1.9f);
        }
        static Vector2 V2(float u, float v) { return new Vector2(u, v); }
        /// <summary>
        /// The inside face of one hallway wall. w sits on the wall at floor level facing into the hallway along -z; dir says which way x runs. a to b is the length covered, holes are doorways: centre and width.
        /// Painted blockwork, a kerb along the floor, pillars, and patches where the wall has been opened up or mended.
        /// </summary>
        void Service(Xf w, float dir, float a, float b, int seed, params float[] holes)
        {
            Func<float, float, bool> free = (at, half) => { if (at - half < a + .1f || at + half > b - .1f) return false; for (int i = 0; i + 1 < holes.Length; i += 2) if (Mathf.Abs(at - holes[i]) < holes[i + 1] / 2 + half) return false; return true; }; Vector4 one = K(1, 1, 1); float T = PassH; var cut = new List<Vector2>(); for (int i = 0; i + 1 < holes.Length; i += 2) cut.Add(new Vector2(holes[i] - holes[i + 1] / 2, holes[i] + holes[i + 1] / 2)); cut.Sort((p, q) => p.x.CompareTo(q.x)); cut.Add(new Vector2(b, b)); float from = a;
            Action<float, float, float> face = (x0, x1, y0) => g.Quad("ServiceWall", w.Pt(V(dir * x0, y0, -.004f)), w.Pt(V(dir * x1, y0, -.004f)), w.Pt(V(dir * x1, T, -.004f)), w.Pt(V(dir * x0, T, -.004f)), w.z * -1f, V2(x0 / T + seed * .37f, y0 / T), V2(x1 / T + seed * .37f, y0 / T), V2(x1 / T + seed * .37f, 1), V2(x0 / T + seed * .37f, 1), one, .7f);
            foreach (Vector2 q in cut) { if (q.x - from > .05f) { face(from, q.x, 0); g.Box("Concrete", w, dir * (from + q.x) / 2, .065f, -.030f, q.x - from, .13f, .06f, K(.52f, .51f, .48f), .8f, false); } if (q.y > q.x) face(q.x, q.y, 2.50f); from = q.y; }
            // pillars, every 4.4 metres, with chamfered corners and knocked edges
            for (float at = Mathf.Ceil(a / 4.4f) * 4.4f; at < b; at += 4.4f) if (free(at, .30f)) { g.Box("Concrete", w, dir * at, T / 2, -.055f, .34f, T, .11f, K(.70f, .68f, .63f), .7f, true); foreach (float e in new[] { -1f, 1f }) g.Box("Concrete", w, dir * at + e * .19f, T / 2, -.030f, .05f, T, .06f, K(.60f, .58f, .54f), .7f, false); g.Box("Paint", w, dir * at, .60f, -.1125f, .342f, 1.00f, .004f, K(.56f, .45f, .14f) * (ruin ? .55f : .85f), .6f, false); for (int k = 0; k < 4; k++) g.Quad("Paint", w.Pt(V(dir * at - .171f, .14f + k * .25f, -.1155f)), w.Pt(V(dir * at + .171f, .24f + k * .25f, -.1155f)), w.Pt(V(dir * at + .171f, .355f + k * .25f, -.1155f)), w.Pt(V(dir * at - .171f, .255f + k * .25f, -.1155f)), w.z * -1f, V2(0, 0), V2(.3f, 0), V2(.3f, .1f), V2(0, .1f), Noir, .6f); }
            var rn = new System.Random(seed * 71 + (ruin ? 5 : 0)); Func<float, float, float> R = (x, y) => x + (float)rn.NextDouble() * (y - x); int n = Mathf.RoundToInt((b - a) / 7);
            // render that has come away, showing the brick behind it
            for (int i = 0; i < n * (ruin ? 2 : 1); i++) { float at = R(a, b), rx = R(.35f, ruin ? 1.05f : .7f), ry = R(.25f, .6f), y = R(.75f, 2.0f), off = Mathf.Repeat(at + 2.2f, 4.4f) - 2.2f; if (Mathf.Abs(off) < rx + .28f || !free(at, rx + .15f)) continue; Broken(w, dir * at, y, rx, ry, rn); }
            // a few flush things on the wall: vents, a fuse box with its pipe, a locked steel door
            for (int i = 0; i < n; i++)
            {
                float at = Mathf.Ceil(a / 4.4f) * 4.4f + 2.2f + i * 8.8f + (seed % 2) * 4.4f; if (at > b) break; int kind = (i + seed) % 3; if (kind == 2 && free(at, .75f) && seed != 1 && seed != 3) SteelDoor(w.At(dir * at, 0, 0)); else if (kind == 1 && free(at, .5f)) FuseBox(w.At(dir * at, 1.42f, 0)); else if (free(at, .5f)) { Xf v = w.At(dir * at, ruin && i % 2 == 0 ? .42f : 2.20f, 0); g.Box("Metal", v, 0, 0, -.012f, .62f, .32f, .024f, K(.50f, .49f, .46f), 9, false); g.Box("Paint", v, 0, 0, -.026f, .53f, .23f, .006f, K(.03f, .03f, .03f), 9, false); for (int k = 0; k < 8; k++) g.Box("Metal", v.At(0, -.098f + k * .028f, -.032f, 0, 38), 0, 0, 0, .53f, .022f, .003f, K(.46f, .45f, .42f), 9, false); }
            }
            for (int i = 0; i < n; i++) { float at = R(a, b); if (free(at, .6f)) Stain(w.At(dir * at, R(1.5f, 2.1f), -.012f), ruin ? (i % 2 == 0 ? 1 : 2) : 1, R(1.1f, 1.9f), true); }
        }
        /// <summary>A ragged hole in the plaster with brick showing and crumbs of it on the floor.</summary>
        void Broken(Xf w, float x, float y, float rx, float ry, System.Random rn)
        {
            const int n = 46; var e = new Vector2[n]; float ph = (float)rn.NextDouble() * 9; for (int i = 0; i < n; i++) { float a = i * 6.2831853f / n, k = .80f + .16f * Mathf.Sin(a * 3 + ph) + .10f * Mathf.Sin(a * 7 + ph * 2) + .20f * (float)rn.NextDouble(); e[i] = new Vector2(x + rx * k * Mathf.Cos(a), Mathf.Clamp(y + ry * k * Mathf.Sin(a), .16f, PassH - .12f)); }
            Vector3 nn = w.z * -1f; Func<Vector2, float, Vector3> P = (q, z) => w.Pt(V(q.x, q.y, z)); Func<Vector2, Vector2> U = q => q / 1.6f; var c = new Vector2(x, y); for (int i = 0; i < n; i++)
            {
                Vector2 p = e[i], q = e[(i + 1) % n], m0 = (p + c) * .5f, m1 = (q + c) * .5f; g.Quad("Brick", P(c, -.006f), P(m0, -.006f), P(m1, -.006f), P(c, -.006f), nn, U(c), U(m0), U(m1), U(c), K(.80f, .76f, .72f), 9); g.Quad("Brick", P(m0, -.006f), P(p, -.006f), P(q, -.006f), P(m1, -.006f), nn, U(m0), U(p), U(q), U(m1), K(.62f, .58f, .55f), 9);
                // the broken edge of the plaster stands proud of the brick and catches the light
                Vector2 po = c + (p - c) * 1.022f + new Vector2(0, .003f), qo = c + (q - c) * 1.022f + new Vector2(0, .003f); Vector2 d = ((p + q) * .5f - c).normalized; Vector3 slope = (w.x * -d.x + w.y * -d.y + nn * .8f); slope = slope * (1 / slope.magnitude); g.Quad("Plaster", P(p, -.007f), P(q, -.007f), P(qo, -.020f), P(po, -.020f), slope, U(p), U(q), U(qo), U(po), K(.80f, .77f, .69f), 9); Vector2 pp = c + (p - c) * 1.050f, qq = c + (q - c) * 1.050f; g.Quad("Plaster", P(po, -.020f), P(qo, -.020f), P(qq, -.005f), P(pp, -.005f), nn, U(po), U(qo), U(qq), U(pp), K(.46f, .44f, .39f), 9);
            }
            for (int i = 0; i < 9; i++) { float s = .02f + .05f * (float)rn.NextDouble(); Props.Rock(g, w.At(x + ((float)rn.NextDouble() - .5f) * rx * 2, s * .3f, -.10f - .25f * (float)rn.NextDouble(), i * 77, i * 31), s * 1.3f, K(.78f, .74f, .66f)); }
        }
        void SteelDoor(Xf d)
        {
            Vector4 c = ruin ? K(.30f, .25f, .21f) : K(.30f, .34f, .33f), f = K(.24f, .25f, .24f); g.Box("Metal", d, 0, 1.03f, -.018f, .92f, 2.06f, .036f, c, .6f, true); foreach (float s in new[] { -1f, 1f }) g.Box("Metal", d, s * .51f, 1.06f, -.035f, .10f, 2.12f, .07f, f, .8f, false); g.Box("Metal", d, 0, 2.11f, -.035f, 1.12f, .10f, .07f, f, .8f, false);
            g.Box("Metal", d, 0, .16f, -.039f, .84f, .26f, .006f, K(.55f, .55f, .54f), 9, false); foreach (float y in new[] { .75f, 1.60f }) { g.Box("Metal", d, 0, y, -.038f, .74f, .012f, .006f, f, 9, false); } foreach (float y in new[] { .28f, 1.05f, 1.84f }) g.Bar("Metal", d, V(-.455f, y - .06f, -.045f), V(-.455f, y + .06f, -.045f), .014f, K(.45f, .45f, .44f), 8);
            g.Box("Metal", d, .36f, 1.02f, -.041f, .055f, .20f, .010f, K(.60f, .59f, .56f), 9, false); g.Tube("Metal", d, new[] { V(.36f, 1.05f, -.04f), V(.36f, 1.05f, -.09f), V(.33f, 1.05f, -.10f), V(.24f, 1.05f, -.10f) }, .010f, K(.62f, .61f, .58f), 8); g.Lathe("Metal", d.At(.36f, .965f, -.046f, 0, -90), 10, K(.7f, .62f, .4f), false, .012f, 0, .012f, .004f, 0, .004f);
        }
        void FuseBox(Xf f)
        {
            Vector4 c = ruin ? K(.34f, .30f, .26f) : K(.43f, .45f, .44f); g.Box("Metal", f, 0, 0, -.055f, .44f, .60f, .11f, c * .8f, 9, false); if (ruin) { g.Box("Paint", f, 0, 0, -.112f, .38f, .54f, .004f, K(.05f, .05f, .05f), 9, false); for (int i = 0; i < 8; i++) g.Box("Gloss", f, -.08f + (i % 2) * .16f, .17f - i / 2 * .10f, -.122f, .09f, .05f, .02f, i % 3 == 0 ? K(.30f, .08f, .07f) : Noir, 9, false); g.Box("Metal", f.At(-.21f, 0, -.115f, 112), .20f, 0, 0, .40f, .58f, .012f, c, 9, false); for (int i = 0; i < 3; i++) Cable(f.At(-.1f + i * .1f, -.24f, -.12f), .35f + i * .1f); }
            else { g.Box("Metal", f, 0, 0, -.118f, .41f, .57f, .014f, c, 9, false); g.Box("Metal", f, .15f, 0, -.132f, .03f, .09f, .016f, K(.62f, .61f, .58f), 9, false); g.Box("Paint", f, 0, .17f, -.1265f, .10f, .09f, .002f, K(.62f, .50f, .12f), 9, false); }
            foreach (float x in new[] { -.10f, .06f }) { g.Bar("Metal", f, V(x, .30f, -.05f), V(x, PassH - 1.42f, -.05f), .013f, K(.55f, .55f, .54f), 8); foreach (float y in new[] { .55f, 1.0f }) g.Box("Metal", f, x, y, -.034f, .05f, .02f, .068f, K(.5f, .5f, .5f), 9, false); }
        }
        /// <summary>Overhead: concrete beams, a run of round ducting, a lagged pipe and a pair of thin ones, all on hangers.</summary>
        void Works(Xf b, float X, float X1, float A, float B, float B1)
        {
            float T = PassH; Vector4 beam = K(.64f, .62f, .57f), tin = ruin ? K(.48f, .38f, .30f) : K(.62f, .63f, .63f), lag = K(.66f, .62f, .52f), iron = K(.42f, .30f, .23f); Func<float, Vector3> mid = u => Mathf.Abs(u) < X ? V(u, 0, (B + B1) / 2) : V(Mathf.Sign(u) * (X + X1) / 2, 0, 66.05f - (Mathf.Abs(u) - X + .2f));
            for (int k = -14; k <= 14; k++) { float at = k * 4.4f; if (Mathf.Abs(at) < X - .4f) g.Box("Concrete", b, at, T - .06f, (B + B1) / 2, .30f, .12f, B1 - B, beam, .7f, false); } foreach (float s in new[] { -1f, 1f }) for (float z = Mathf.Ceil(A / 4.4f) * 4.4f; z < B - .3f; z += 4.4f) g.Box("Concrete", b, s * (X + X1) / 2, T - .06f, z, X1 - X, .12f, .30f, beam, .7f, false);
            // each run goes up one side, along the back and down the other, hugging the outside wall
            Action<float, float, float, string, Vector4, int> line = (inset, y, r, mat, c, seg) => { float x = X1 - inset, z = B1 - inset, q = .26f; var v = new List<Vector3> { V(-x, y, A) }; for (int i = 0; i <= 5; i++) { float a = i / 5f * 1.5707963f; v.Add(V(-x + q * (1 - Mathf.Cos(a)), y, z - q * (1 - Mathf.Sin(a)))); } for (int i = 0; i <= 5; i++) { float a = i / 5f * 1.5707963f; v.Add(V(x - q * (1 - Mathf.Sin(a)), y, z - q * (1 - Mathf.Cos(a)))); } v.Add(V(x, y, A)); for (int i = 0; i + 1 < v.Count; i++) { float len = (v[i + 1] - v[i]).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f)); for (int k = 0; k < n; k++) g.Bar(mat, b, Vector3.Lerp(v[i], v[i + 1], k / (float)n), Vector3.Lerp(v[i], v[i + 1], (k + 1) / (float)n), r, c * (.92f + .12f * ((k * 7 + i) % 3) / 2f), seg); } };
            line(.21f, T - .30f, .135f, "Metal", tin, 14); line(.45f, T - .20f, .050f, "Cloth", lag, 10); line(.57f, T - .165f, .018f, "Metal", iron, 7); line(.63f, T - .165f, .018f, "Metal", iron, 7);
            // flanges on the duct, bands on the lagging, straps up to the ceiling
            for (int k = -27; k <= 27; k++) { float u = k * 2.2f; bool side = Mathf.Abs(u) > X - .3f; float s = Mathf.Sign(u); Xf j = side ? b.At(s * X1, T, 66.05f - (Mathf.Abs(u) - X + .3f) - .4f, s * 90) : b.At(u, T, B1, 0); if (side && 66.05f - (Mathf.Abs(u) - X + .3f) - .4f < A + .2f) continue; g.Bar("Metal", j, V(-.022f, -.30f, -.21f), V(.022f, -.30f, -.21f), .150f, tin * .86f, 14); if (k % 2 == 0) { g.Box("Metal", j, 0, -.30f, -.21f, .025f, .30f, .30f, iron, 9, false); g.Box("Metal", j, 0, -.075f, -.21f, .025f, .15f, .02f, iron, 9, false); g.Box("Metal", j, .3f, -.115f, -.52f, .03f, .015f, .34f, iron, 9, false); foreach (float z in new[] { -.36f, -.68f }) g.Bar("Metal", j, V(.3f, 0, z), V(.3f, -.12f, z), .005f, iron, 5); } g.Bar("Metal", j, V(.6f, -.20f, -.45f), V(.625f, -.20f, -.45f), .054f, K(.5f, .5f, .5f), 10); }
            // valves on the lagged pipe
            foreach (float u in new[] { -15.4f, 6.6f, 22f }) { Xf j = b.At(u + .9f, T - .20f, B1 - .45f); g.Ball("Metal", j, .07f, .06f, .06f, iron, 10, false); g.Bar("Metal", j, V(0, 0, 0), V(0, -.16f, -.03f), .010f, iron, 6); var ring = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = i * .3926991f; ring[i] = V(.075f * Mathf.Cos(a), -.16f, -.03f + .075f * Mathf.Sin(a)); } g.Tube("Paint", j, ring, .009f, K(.48f, .10f, .08f), 7); foreach (float a in new[] { 0f, 1.05f, 2.09f }) g.Bar("Paint", j, V(.075f * Mathf.Cos(a), -.16f, -.03f + .075f * Mathf.Sin(a)), V(-.075f * Mathf.Cos(a), -.16f, -.03f - .075f * Mathf.Sin(a)), .006f, K(.48f, .10f, .08f), 5); }
        }
        /// <summary>Four flights of concrete stairs going round a dividing wall. f is the top landing, going in along +z.</summary>
        void Stairs(Xf f)
        {
            const int N = 18; const float drop = 3.5f, tread = .27f, z0 = 1.5f, half = 1.9f, end = z0 + N * tread, far = end + 1.5f; float rise = drop / N, bot = UnderY; Vector4 c = K(.62f, .60f, .56f), brick = K(.66f, .66f, .59f);
            float hi = PassH + .1f, wh = hi - bot; foreach (float s in new[] { -1f, 1f }) g.Box("Plaster", f, s * (half + .1f), (hi + bot) / 2, far / 2, .2f, wh, far + .4f, brick, 1, true, true); g.Box("Plaster", f, 0, (hi + bot) / 2, far + .1f, half * 2 + .4f, wh, .2f, brick, 1, true, true); g.Box("Plaster", f, 0, (bot + PassH) / 2 + .0f, -.1f, half * 2 + .4f, -bot - PassH - .02f, .2f, brick, 1, true, true); foreach (float y in new[] { 0f, bot }) foreach (float s in new[] { -1f, 1f }) g.Box("Plaster", f, s * 1.8f, y + PassH / 2, .02f, .22f, PassH, .06f, brick, 1, false);
            g.Flat("Plaster", f, hi, false, c * .8f, 1, -half, 0, half, 0, half, far, -half, far); g.Block(f, V(0, hi + .1f, far / 2), V(half, .1f, far / 2)); g.Box("Plaster", f, 0, (hi + bot) / 2, (z0 + end) / 2, .10f, wh, end - z0, brick, 1, true, true);
            g.Box("Plaster", f, half / 2 + .025f, hi / 2, z0 + .05f, half - .05f, hi, .10f, brick, 1, true, true); g.Box("Plaster", f, -half / 2 - .025f, bot + 3.3f, z0 + .05f, half - .05f, 6.6f, .10f, brick, 1, true, true);
            // landings
            foreach (float y in new[] { 0f, -7f, bot }) g.Box("Plaster", f, 0, y - .1f, (z0 - .22f) / 2, half * 2, .2f, z0 + .22f, c, .9f, true, true); foreach (float y in new[] { -3.5f, -10.5f }) g.Box("Plaster", f, 0, y - .1f, (end + far) / 2, half * 2, .2f, far - end, c, .9f, true, true);
            for (int k = 0; k < 4; k++)
            {
                float s = k % 2 == 0 ? -1 : 1, top = -k * drop; for (int i = 0; i < N; i++) { float z = s < 0 ? z0 + (i + .5f) * tread : end - (i + .5f) * tread; g.Box("Plaster", f, s * (half + .05f) / 2, top - rise * (i + 1) - .16f, z, half - .05f, .32f, tread + .02f, c * (.92f + .16f * ((i * 5 + k) % 3) / 2f), 1.2f, true, false, "xX"); }
                Vector3 a = V(s * (half - .07f), top + .9f, s < 0 ? z0 : end), b = V(s * (half - .07f), top - drop + .9f, s < 0 ? end : z0); g.Bar("Metal", f, a, b, .024f, Rust, 8); for (int i = 0; i < 4; i++) { Vector3 p = Vector3.Lerp(a, b, (i + .5f) / 4); g.Bar("Metal", f, p, p + V(s * .07f, -.05f, 0), .012f, Rust, 5); }
            }
            // light gives out on the way down
            Downlight(f.At(0, hi, .75f), true, .12f); g.Lamp(f.Pt(V(0, hi - .5f, .8f)), 1.5f, 1.10f, .68f, 7); g.Box("GlowFlicker", f, 0, -1.0f, far - .03f, .5f, .07f, .05f, K(.85f, 1f, .88f, .9f), 9, false); g.Lamp(f.Pt(V(0, -1.2f, far - .5f)), .7f, .85f, .7f, 5.5f, true); g.Lamp(f.Pt(V(0, -5.4f, .8f)), .34f, .37f, .42f, 6); g.Lamp(f.Pt(V(0, -9.2f, far - .7f)), .24f, .28f, .34f, 6);
            Stain(f.At(-.9f, .002f, .8f), 2, 1.3f); Stain(f.At(.4f, -7 + .002f, .7f), 12, 1.3f); Rubble(f.At(1.3f, bot, 1.0f), .5f, 9); Papers(f.At(0, -3.5f, end + .7f), 4, 1.3f, .5f);
        }

        // ------------------------------------------------------------ what is only underground
        void Wreck(Xf c)
        {
            g.zone = "UndLobby"; Rubble(c.At(-7.6f, 0, 12.5f), 2.9f, 55); Rubble(c.At(8.0f, 0, 18.4f), 1.8f, 26); Rubble(c.At(-2.6f, 0, 7.0f), 1.0f, 10); BeamDown(c.At(-8.3f, 0, 9.4f, 35));
            for (int i = 0; i < 11; i++) { float x = g.R(-9f, 9f), z = g.R(7, 19); g.Box("Plaster", c.At(x, LH + .585f, z, g.R(0, 90)), 0, 0, 0, g.R(1.0f, 2.6f), .02f, g.R(1.0f, 2.2f), Noir * .3f, 9, false); if (i % 2 == 0) Cable(c.At(x, LH + .58f, z), g.R(1.5f, 4.5f)); }
            // the M that fell off the sign, leaning on the counter
            g.dead = true; BulbLetters(c.At(-4.3f, .74f, 14.6f, 34, 14, 8), "M", 1.5f, 3, K(.74f, .10f, .08f)); g.dead = false;
            for (int i = 0; i < 9; i++) Stain(c.At(g.R(-11, 11), .006f + i * .001f, g.R(4, 21)), i % 3 == 0 ? 12 : i % 3 == 1 ? 15 : 2, g.R(2.2f, 4.4f)); for (int i = 0; i < 12; i++) { float s = i % 2 == 0 ? -1 : 1; Stain(c.At(s * (LW - .012f), g.R(3.2f, 6.2f), g.R(4, 22), s * 90), i % 3 == 2 ? 2 : 1, g.R(2.4f, 4.0f), true); }
            for (int s = -1; s < 2; s += 2) { g.zone = s < 0 ? "UndHallL" : "UndHallR"; Xf h = c.At(s * HX, 0, LZ1 + .4f); Rubble(h.At(s * .8f, 0, 13.5f), 1.1f, 16); for (int i = 0; i < 6; i++) { g.Box("Plaster", h.At(g.R(-1.2f, 1.2f), HH - .02f, 2 + i * 4.1f, g.R(0, 90)), 0, 0, 0, g.R(.6f, 1.5f), .012f, g.R(.6f, 1.4f), Noir * .3f, 9, false); Cable(h.At(g.R(-1.2f, 1.2f), HH, 2 + i * 4.1f), g.R(.6f, 1.9f)); Stain(h.At(g.R(-.8f, .8f), .010f + i * .001f, 2 + i * 4.2f), i % 2 == 0 ? 2 : 12, 2.2f); } }
            // barely enough light to find your way: cold, and from nowhere in particular
            foreach (float x in new[] { -6f, 6f }) foreach (float z in new[] { 7f, 17f }) g.Lamp(c.Pt(V(x, 5.6f, z)), 0.68f, 0.85f, 1.05f, 13); foreach (float x in new[] { -HX, HX }) foreach (float z in new[] { 28f, 37f, 46f }) g.Lamp(c.Pt(V(x, 3.0f, z)), 0.41f, 0.51f, 0.65f, 7);
            for (int n = 0; n < 6; n++) { float s = n < 3 ? -1 : 1; Xf t = n % 3 < 2 ? c.At(s * (HX + HWide + .3f), 0, 30.1f + n % 3 * 12.8f, s * 90) : c.At(s * HX, 0, HZ1 + .3f); g.Lamp(t.Pt(V(0, 3.6f, 8)), 0.58f, 0.71f, 0.88f, 12); } for (int i = 0; i < 7; i++) { float u = -54 + i * 18f; g.Lamp(c.Pt(Mathf.Abs(u) < 27 ? V(u, .6f, 66.05f) : V(Mathf.Sign(u) * 28.25f, .6f, 66.05f - (Mathf.Abs(u) - 27))), 0.41f, 0.51f, 0.65f, 8); }
        }
    }
}
