using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>The layout: an eight sided atrium with a fountain and skylight, four wings, and the shops.</summary>
    public partial class MallMap
    {
        public readonly Geo g = new Geo();
        public readonly List<KeyInfo> keys = new List<KeyInfo>();
        public Xf spawn, screen, fountain;
        public float screenW = 1.06f, screenH = .62f;

        const float R0 = 18, W0 = 6, RI = 14, HI = 11, BAL = 5, WH = 4.6f, SKY = 7, WEND = 44;   // sizes in metres
        const float RIC = RI + 4 - 9.657f + 0;                                                      // inner balcony corner (keeps the walkway 4 m deep)
        static readonly Vector4 Cream = Geo.C(.95f, .90f, .78f), Dark = Geo.C(.22f, .22f, .24f), Grey = Geo.C(.6f, .6f, .6f), Teal = Geo.C(.35f, .62f, .60f), Rust = Geo.C(.62f, .36f, .22f), Off = Geo.C(.42f, .43f, .40f);
        static Vector4 K(float r, float gg, float b, float glow = 0) { return Geo.C(r, gg, b, glow); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public void Build()
        {
            Clay.Forget();
            float sq = .70710678f;
            g.moonDir = V(-Mathf.Cos(60 * .0174533f) * sq, Mathf.Sin(60 * .0174533f), -Mathf.Cos(60 * .0174533f) * sq);
            g.moonCol = new Color(.95f, 1.22f, 1.75f, 1); g.ambient = new Color(.060f, .075f, .098f, 1);
            g.moonMask = p =>
            {
                if (p.y > 12.4f) return .5f;
                float t = (HI + .3f - p.y) / g.moonDir.y, x = p.x + g.moonDir.x * t, z = p.z + g.moonDir.z * t;
                float ax = Mathf.Abs(x), az = Mathf.Abs(z); if (ax > SKY || az > SKY) return 0;
                Func<float, float> bar = q => { float m = (q + 70) % 2.8f; m = Mathf.Min(m, 2.8f - m); return Mathf.Clamp01((m - .10f) / .28f); };
                return .12f + .88f * Mathf.Min(bar(x), bar(z));
            };
            g.Lamp(V(0, 10.6f, 0), .50f, .66f, .98f, 24);
            g.Lamp(V(0, 6f, 0), .16f, .22f, .32f, 17);

            Atrium();
            for (int q = 0; q < 4; q++) { g.zone = "Wing" + "NESW"[q]; Wing(Xf.Id.At(0, 0, 0, q * 90), q); }
            g.zone = "Sky"; Sky(); Snow();
            g.Weather();
        }

        // ------------------------------------------------------------ neon signs
        enum Glow { On, Dim, Flicker, Broken }
        static readonly Vector4 Pink = K(1f, .22f, .62f), Cyan = K(.18f, .85f, 1f), Red = K(1f, .16f, .14f), Orange = K(1f, .48f, .12f), Yellow = K(1f, .82f, .25f), Green = K(.25f, 1f, .42f), Blue = K(.28f, .45f, 1f), Violet = K(.68f, .32f, 1f), WarmWhite = K(1f, .84f, .66f);

        /// <summary>Neon sign centred on f, facing local -z. frame: tube border. lit: how much it lights the room.</summary>
        void Neon(Xf f, string text, float h, Vector4 col, Glow state, bool frame = false, Vector4? second = null, float lit = 1, float maxW = 99)
        {
            float w, gap = 0; var lay = StrokeFont.Lay(text, 'R', h, .10f, out w);
            float k = Mathf.Min(1, maxW / (w + gap + (frame ? h * .9f : 0))); h *= k; w *= k; Vector4 c2 = second ?? col;
            float r = Mathf.Clamp(h * .030f, .005f, .016f), power = state == Glow.Dim ? .30f : 1.0f; string mat = state == Glow.Flicker ? "NeonFlicker" : "Neon"; int dead = state == Glow.Broken ? g.rnd.Next(1, Mathf.Max(2, text.Length)) : -1;
            var halo = new Geo.Halo { size = h }; float ox = gap * .5f; Vector4 off = K(.52f, .52f, .54f);
            Action<Vector2[], float, float, float, Vector4, bool> tube = (l, sc, dx, dy, c, on) =>
            {
                var v = new Vector3[l.Length]; var flat = new Vector2[l.Length]; for (int i = 0; i < v.Length; i++) { flat[i] = new Vector2(l[i].x * sc + dx, l[i].y * sc + dy); v[i] = V(flat[i].x, flat[i].y, -.05f); }
                if (on) { g.Tube(mat, f, v, r, K(c.x, c.y, c.z, power), 5); halo.lines.Add(flat); } else g.Tube("Paint", f, v, r, off, 5);
                // little clips that hold the glass
                foreach (int e in new[] { 0, v.Length - 1 }) g.Bar("Paint", f, V(v[e].x, v[e].y, -.05f), V(v[e].x, v[e].y, 0), r * .8f, Dark, 4);
            };
            for (int i = 0; i < lay.Count; i++) foreach (Vector2[] l in lay[i]) tube(l, k, ox, 0, col, i != dead);
            float W = w + gap;
            if (frame) { float a = W * .5f + h * .42f, b = h * .92f, q = h * .3f; var l = new List<Vector2>(); for (int c = 0; c < 4; c++) for (int i = 0; i <= 4; i++) { float an = (c * 90 + i * 22.5f) * .0174533f; l.Add(new Vector2((c == 0 || c == 3 ? a - q : q - a) + q * Mathf.Cos(an), (c < 2 ? b - q : q - b) + q * Mathf.Sin(an))); } l.Add(l[0]); tube(l.ToArray(), 1, 0, 0, c2, true); W = a * 2; }
            // coloured haze around the glass
            halo.w = W + h * 4.6f; halo.h = h * 5.8f; int id = g.halos.Count; g.halos.Add(halo); if (id >= Geo.HaloCols * Geo.HaloRows) throw new Exception("Too many neon signs");
            float cu = 1f / Geo.HaloCols, cv = 1f / Geo.HaloRows; g.Card(state == Glow.Flicker ? "HaloFlicker" : "Halo", f.At(0, 0, -.012f), halo.w, halo.h, K(col.x, col.y, col.z, power * .95f), new Rect(id % Geo.HaloCols * cu, id / Geo.HaloCols * cv, cu, cv), 9);
            float e2 = lit * (state == Glow.Dim ? .22f : state == Glow.Flicker ? .30f : .95f); if (lit > 0) g.Lamp(f.Pt(V(0, -.15f, -.75f)), (col.x * col.x + .02f) * e2, (col.y * col.y + .02f) * e2, (col.z * col.z + .02f) * e2, 6.2f);
        }

        struct Sign { public string text; public Vector4 col, col2; public bool frame; }
        static Sign S(string t, Vector4 c, Vector4? c2 = null, bool frame = false) { return new Sign { text = t.ToUpperInvariant(), col = c, col2 = c2 ?? c, frame = frame }; }
        static readonly Sign[][] Shops = {
            new[] { S("ARCADE", Pink, Cyan, true), S("Shoes", Cyan, null), S("Pizza", Red, Yellow), S("BOOKS", WarmWhite, Green, true), S("KEYS CUT", Yellow), S("Pets", Green, Orange) },
            new[] { S("PHARMACY", Green, Red), S("VIDEO", Blue, Pink, true), S("CAMERAS", WarmWhite), S("Hair", Pink, Violet), S("Gifts", Orange, Yellow), S("Donuts", Pink, Orange) },
            new[] { S("Noodles", Red, Yellow), S("Cafe", Orange, Cyan), S("BURGERS", Yellow, Red, true), S("Candy", Pink, Cyan), S("GROCERY", Green), S("Bakery", WarmWhite, Orange) },
            new[] { S("TV & RADIO", Cyan, Yellow), S("Posters", Violet), S("Jewels", Cyan, WarmWhite), S("COMICS", Yellow, Red, true), S("WATCHES", Orange), S("SPORTS", Blue, Red, true) } };
        static readonly Sign[] Upper = { S("Bridal", Pink, WarmWhite), S("FURNITURE", Orange), S("Lighting", Yellow, Yellow), S("TRAVEL", Cyan), S("Tailor", Violet, Violet), S("ANTIQUES", WarmWhite), S("GAMES", Green, Pink, true), S("Carpets", Red, Orange) };
        void Put(Xf f, Sign n, float h, Glow st, float maxW, float lit = 1) { Neon(f, n.text, h, n.col, st, n.frame, n.col2, lit, maxW); }

        // ------------------------------------------------------------ wall art: each painting and poster is used once, then never again
        int nextArt; readonly int[] nextPin = { 0, 10, 19 }; static readonly int[] lastPin = { 10, 18, 25 };
        static readonly int[] ArtOrder = { 30, 25, 24, 31, 23, 29, 27, 28, 22, 26 };
        void Art(Xf f, float w) { if (nextArt >= ArtOrder.Length) return; g.Card("Graffiti", f.At(0, 0, 0, 0, 0, g.R(-4, 4)), w, w * .5f, K(1, 1, 1), MallTextures.Painting(ArtOrder[nextArt++]), .7f); }
        /// <summary>kind 0 = missing person, 1 = advert, 2 = film. Falls back to another kind when one runs out.</summary>
        void Pin(Xf f, int kind, float size) { for (int t = 0; t < 3; t++) { int k = (kind + t) % 3; if (k == 2 && nextPin[k] == 22) nextPin[k]++; if (nextPin[k] >= lastPin[k]) continue; g.Card("Poster", f, size, size, K(1, 1, 1), MallTextures.Poster(nextPin[k]++), .7f); return; } }

        // ------------------------------------------------------------ one-off wall stains
        readonly List<int> bag = new List<int>();
        int Next(int lo, int hi) { for (int tries = 0; tries < 2; tries++) { for (int i = 0; i < bag.Count; i++) if (bag[i] >= lo && bag[i] <= hi) { int v = bag[i]; bag.RemoveAt(i); return v; } var all = new List<int>(); for (int i = lo; i <= hi; i++) all.Insert(g.rnd.Next(all.Count + 1), i); bag.AddRange(all); } return lo; }
        /// <summary>Scatters n different stains over a wall (f = bottom middle of the wall, facing local -z).</summary>
        void WallStains(Xf f, float w, float h, int n, bool wood = false)
        {
            for (int i = 0; i < n; i++)
            {
                float x = (i + g.R(.2f, .8f)) / n * w - w / 2, pick = g.R(0, 1), sw, sh, y; int c;
                if (pick < .45f || wood) { c = Next(0, 5); sh = Mathf.Min(h * .85f, g.R(1.2f, 2.8f)); sw = sh * g.R(.45f, .85f); y = h - sh / 2 - g.R(0, .05f); }
                else { c = pick < .65f ? Next(6, 9) : pick < .88f ? Next(10, 13) : Next(14, 15); sh = sw = g.R(.7f, 1.7f); if (c > 13) sh = Mathf.Min(h * .8f, sw * 1.7f); sw *= g.R(.8f, 1.2f); y = g.R(sh / 2 + .1f, Mathf.Max(sh / 2 + .15f, h - sh / 2 - .2f)); }
                x = Mathf.Clamp(x, -w / 2 + sw / 2, w / 2 - sw / 2); if (sw > w) continue; Rect u = MallTextures.Cell(c); if (g.Chance(.5f)) u = new Rect(u.x + u.width, u.y, -u.width, u.height);
                g.Card("Stain", f.At(x, y, -.010f - i * .0006f, 0, 0, c < 6 || c > 13 ? 0 : g.R(-40, 40)), sw, sh, K(1, 1, 1), u, .7f);
            }
        }

        /// <summary>Snow falling outside, above the skylight.</summary>
        void Snow() { for (int i = 0; i < 3000; i++) { float a = g.R(0, 6.2832f), q = Mathf.Sqrt((float)g.rnd.NextDouble()) * 27; g.Flake(V(Mathf.Cos(a) * q - 1.5f, 12.2f + g.R(0, 18), Mathf.Sin(a) * q - 1.5f), g.R(.09f, .24f), g.R(.8f, 1.7f), g.R(0, 6.28f), g.R(.15f, .55f)); } }

        // ------------------------------------------------------------ atrium
        void Atrium()
        {
            Xf w = Xf.Id;
            g.Flat("Floor", w, 0, true, K(1, 1, 1), .36f, -W0, -R0, W0, -R0, R0, -W0, R0, W0, W0, R0, -W0, R0, -R0, W0, -R0, -W0);
            g.Block(w, V(0, -.25f, 0), V(60, .25f, 60));
            fountain = w; Fountain(w);

            for (int q = 0; q < 4; q++)
            {
                Xf s = w.At(0, 0, 0, q * 90), d = s.At(12, 0, 12, 45);
                // ceiling round the skylight
                g.Flat("Ceiling", s, HI, false, K(.8f, .8f, .8f), 1f, -SKY, SKY, SKY, SKY, R0, W0, R0, W0 + .001f, W0, R0, -W0, R0);
                g.Flat("Ceiling", s, HI, false, K(.8f, .8f, .8f), 1f, -SKY, SKY, -W0, R0, -R0, W0, -SKY, SKY - .001f);
                g.Block(s, V(0, HI + .15f, SKY + 7), V(R0, .15f, 7));
                SkylightSide(s, q);
                // balcony: straight part then corner part
                bool stairs = q == 2, fallen = q == 3;
                Walkway(s, new[] { -RIC, RI, RIC, RI, W0, R0, -W0, R0 }, V(0, BAL - .18f, 16), V(W0 - .8f, .18f, 2));
                if (!fallen) { Walkway(s, new[] { RIC, RI, RI, RIC, R0, W0, W0, R0 }, V(0, 0, 0), V(0, 0, 0)); g.Block(d, V(0, BAL - .18f, -2), V(7.2f, .18f, 2)); }
                Rail(s, V(-RIC, BAL, RI), V(stairs ? -2.75f : RIC, BAL, RI), q == 1 ? 2 : -1);
                if (stairs) Rail(s, V(2.75f, BAL, RI), V(RIC, BAL, RI), -1);
                if (!fallen) Rail(s, V(RIC, BAL, RI), V(RI, BAL, RIC), q == 0 ? 3 : -1);
                // columns at the balcony corners
                foreach (float sx in new[] { -RIC, RIC })
                {
                    Column(s.At(sx, 0, RI));
                }
                // wall over the wing opening
                g.Box("Plaster", s, 0, (WH + HI) / 2 + .1f, R0 + .2f, W0 * 2, HI - WH - .2f, .4f, Cream, .9f, true, true);
                WallStains(s.At(0, BAL, R0), W0 * 2, HI - BAL, 2);
                g.Box("Paint", s, 0, WH + .16f, R0 - .06f, W0 * 2, .5f, .16f, Teal, 1);
                UpperShop(s.At(0, BAL, R0), 6.5f, q, false);
                // diagonal walls
                Diagonal(d, q, fallen);
            }
            Escalators(w.At(0, 0, 0, 180));
            FallenBalcony(w.At(0, 0, 0, 270).At(12, 0, 12, 45));

            // things standing around
            Planter(w.At(-8.6f, 0, 2.6f), 1.15f, true); Planter(w.At(8.8f, 0, -3.2f), 1.15f, true); Planter(w.At(2.6f, 0, 9.2f), 1.0f, false); Planter(w.At(-7.4f, 0, -7.8f, 20, 0, 0), 1.0f, true);
            Bench(w.At(-5.2f, 0, 4.6f, -48), false); Bench(w.At(5.6f, 0, -4.4f, 128), true); Bench(w.At(5.4f, 0, 5.4f, 45), false); Bench(w.At(-9.2f, 0, -1.6f, 262), false);
            Directory(w.At(3.4f, 0, 13f, 14)); Directory(w.At(-12.4f, 0, -3.2f, 250));
            Cart(w.At(7.6f, 0, 8.6f, 70)); Cart(w.At(-3.9f, .32f, -11.6f, 30, 0, 90)); Bin(w.At(10.7f, 0, 3.6f), false); Bin(w.At(-4.8f, 0, 11.4f), true); WetSign(w.At(1.4f, 0, 5.9f, 200)); WetSign(w.At(6.6f, .1f, 1.7f, 40, 84));
            Rubble(w.At(-1.8f, 0, 7.4f), 1.6f, 16); Rubble(w.At(3.0f, 0, -9.8f), 1.2f, 10); Boxes(w.At(12.6f, 0, 6.6f, 30), 3); Figures.Rocket(g, w.At(-13f, 0, 4.4f, -80));
            BeamDown(w.At(-6.2f, 0, 8.6f, 25));
            for (int i = 0; i < 22; i++) { float a = g.R(0, 6.28f), r = g.R(4.4f, 14); Litter(w.At(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r, g.R(0, 360)), i); }
            foreach (var p in new[] { V(4.6f, 0, 7.4f), V(-3.4f, 0, 5.8f), V(8.4f, 0, 1.6f), V(-6.5f, 0, -4.4f) }) Stain(w.At(p.x, 0, p.z, g.R(0, 360)), 12, g.R(2.4f, 3.6f));
            Papers(w, 40, 13);
        }

        void Walkway(Xf s, float[] poly, Vector3 bc, Vector3 bh)
        {
            g.Flat("Carpet", s, BAL, true, K(.62f, .40f, .38f), 1f, poly); g.Flat("Concrete", s, BAL - .36f, false, Grey, 1f, poly);
            if (bh.x > 0) g.Block(s, bc, bh);
            Vector3 a = V(poly[0], 0, poly[1]), b = V(poly[2], 0, poly[3]), n = Vector3.Cross(b - a, V(0, 1, 0)); n = n * (1 / n.magnitude); if (Vector3.Dot(n, a + b) > 0) n = n * -1f;
            float L = (b - a).magnitude; Vector3 u = V(0, .48f, 0);
            Vector3 lo = a + V(0, BAL - .42f, 0), lo2 = b + V(0, BAL - .42f, 0);
            g.Quad("Paint", s.Pt(lo), s.Pt(lo2), s.Pt(lo2 + u), s.Pt(lo + u), s.Dir(n), new Vector2(0, 0), new Vector2(L / 2, 0), new Vector2(L / 2, .24f), new Vector2(0, .24f), Teal, .9f);
            g.ColQuad(s.Pt(lo), s.Pt(lo2), s.Pt(lo2 + u), s.Pt(lo + u), s.Dir(n));
        }

        void Rail(Xf s, Vector3 a, Vector3 b, int gap)
        {
            float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.25f)); Vector3 st = (b - a) * (1f / n);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = a + st * i, q = p + st;
                g.Bar("Metal", s, p, p + V(0, 1.08f, 0), .035f, Grey, 6);
                if (i == gap) { g.Bar("Metal", s, p + V(0, 1.05f, 0), p + st * .55f + V(.1f, .35f, -.3f), .04f, Grey, 6, true); continue; }
                g.Bar("Metal", s, p + V(0, 1.08f, 0), q + V(0, 1.08f, 0), .05f, Grey, 8, true);
                for (int k = 1; k < 4; k++) g.Bar("Metal", s, p + V(0, k * .27f, 0), q + V(0, k * .27f, 0), .018f, Grey, 5);
                Vector3 n1 = Vector3.Cross(st, V(0, 1, 0)); g.ColQuad(s.Pt(p), s.Pt(q), s.Pt(q + V(0, 1.1f, 0)), s.Pt(p + V(0, 1.1f, 0)), s.Dir(n1)); g.ColQuad(s.Pt(p), s.Pt(q), s.Pt(q + V(0, 1.1f, 0)), s.Pt(p + V(0, 1.1f, 0)), s.Dir(n1 * -1f));
            }
            g.Bar("Metal", s, b, b + V(0, 1.08f, 0), .035f, Grey, 6);
        }

        void Column(Xf f)
        {
            g.Lathe("Concrete", f, 14, K(.9f, .88f, .82f), true, .62f, 0, .62f, .35f, .50f, .5f); g.Lathe("Plaster", f, 14, Cream, true, .42f, .5f, .42f, 2.2f, .42f, BAL - .4f);
            g.Lathe("Paint", f, 14, Teal, false, .455f, 1.15f, .455f, 1.42f); g.Lathe("Plaster", f, 14, Cream, true, .40f, BAL, .40f, 7.5f, .40f, HI - .7f); g.Lathe("Concrete", f, 14, Cream, false, .40f, HI - .7f, .72f, HI);
            g.Block(f, V(0, HI / 2, 0), V(.30f, HI / 2, .30f));
        }

        void SkylightSide(Xf s, int q)
        {
            // curb, frame bars, panes, vines
            g.Box("Concrete", s, 0, HI + .45f, SKY + .2f, SKY * 2 + .8f, 1.1f, .4f, Grey, 1f, false);
            g.Box("Metal", s, 0, HI + .04f, SKY - .05f, SKY * 2, .22f, .22f, Dark, 1f);
            if (q < 2) for (int i = 0; i < 6; i++)
                {
                    float x = -SKY + i * 2.8f; g.Box("Metal", s, x, HI + .85f, 0, i % 2 == 0 ? .16f : .10f, .20f, SKY * 2, Dark, 2f, false);
                }
            if (q == 0) for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++)
                    {
                        if (g.Chance(.44f)) continue;
                        float x = -SKY + 1.4f + i * 2.8f, z = -SKY + 1.4f + j * 2.8f; Xf p = s.At(x, HI + .95f, z, 0, -90);
                        g.Card("Glass", p, 2.7f, 2.7f, K(.7f, .8f, .9f), new Rect(i * .2f, j * .2f, .45f, .45f));
                    }
            for (int i = 0; i < 6; i++) Vine(s.At(g.R(-6.4f, 6.4f), HI + .1f, SKY - .2f), g.R(1.2f, 4.6f));
            // roof trusses reach out over the balcony
            foreach (float x in new[] { -4.2f, 0, 4.2f })
            {
                g.Box("Metal", s, x, HI - .10f, 12.6f, .14f, .14f, 10.8f, Dark, 1.2f, false); g.Box("Metal", s, x, HI - .62f, 12.6f, .10f, .10f, 10.8f, Dark, 1.2f);
                for (int i = 0; i < 7; i++) g.Bar("Metal", s, V(x, HI - .1f, 7.4f + i * 1.5f), V(x, HI - .62f, 8.15f + i * 1.5f), .03f, Dark, 4);
            }
        }

        void Vine(Xf f, float L)
        {
            Vector3 p = V(0, 0, 0); int n = (int)(L / .28f) + 1; float ph = g.R(0, 6);
            for (int i = 0; i < n; i++)
            {
                Vector3 q = V(.10f * Mathf.Sin(ph + i * .7f), -(i + 1) * .28f, .08f * Mathf.Cos(ph + i * .5f)); g.Bar("Paint", f, p, q, .012f, K(.20f, .22f, .11f), 4);
                for (int k = 0; k < 2; k++) g.Card("Leaf", f.At(q.x, q.y, q.z, g.R(0, 360), g.R(-50, 30), g.R(-40, 40)), .16f, .26f, K(.8f, .95f, .7f), new Rect(0, 0, 1, 1));
                p = q;
            }
        }

        void UpperShop(Xf f, float w, int i, bool diag)
        {
            g.Box("Shutter", f, 0, 1.45f, -.04f, w, 2.9f, .08f, Grey, .9f, false); g.Box("Metal", f, -w / 2 - .1f, 1.5f, -.08f, .2f, 3f, .16f, Dark); g.Box("Metal", f, w / 2 + .1f, 1.5f, -.08f, .2f, 3f, .16f, Dark);
            g.Box("Paint", f, 0, 3.4f, -.10f, w + .4f, .85f, .2f, K(.13f, .12f, .14f)); Put(f.At(0, 3.4f, -.2f), Upper[(i + (diag ? 4 : 0)) % 8], .40f, new[] { Glow.Dim, Glow.On, Glow.Flicker, Glow.On, Glow.On, Glow.Dim, Glow.On, Glow.Broken }[i + (diag ? 4 : 0)], w - .3f, .8f);
            if (i == 1 && !diag) Art(f.At(0, 1.5f, -.09f), 2.3f);
        }

        // ------------------------------------------------------------ fountain
        void Fountain(Xf f)
        {
            Vector4 st = K(.95f, .95f, .92f);
            for (int i = 0; i < 8; i++)
            {
                Xf s = f.At(0, 0, 0, i * 45); bool broke = i == 5;
                g.Box("Tile", s, 0, .30f, 3.45f, 2.98f, .60f, .34f, White1, .5f, true, true); 
                if (!broke) g.Box("Concrete", s, 0, .66f, 3.45f, 3.14f, .13f, .62f, st, .5f);
                else { g.Box("Concrete", s, -.95f, .66f, 3.45f, 1.2f, .13f, .62f, st, .5f); g.Box("Concrete", s.At(.9f, .10f, 4.15f, 24, 8, 14), 0, 0, 0, 1.1f, .13f, .6f, st, .5f); }
                g.Box("Concrete", s, 0, .07f, 3.95f, 3.65f, .14f, .8f, st, .6f);
            }
            g.Lathe("Tile", f, 16, K(.5f, .5f, .5f), true, 3.4f, .06f, .01f, .06f);
            g.Lathe("Water", f, 24, K(.8f, .9f, .9f), false, 3.32f, .40f, 2.4f, .401f, 1.4f, .402f, .3f, .403f);
            g.Lathe("Concrete", f, 14, st, true, .95f, 0, .95f, .55f, .55f, .75f, .42f, 1.35f, .60f, 1.55f, 1.70f, 1.86f, 1.86f, 2.04f, 1.74f, 2.06f, .9f, 1.80f, .38f, 1.76f);
            g.Lathe("Concrete", f, 12, st, true, .38f, 1.70f, .28f, 2.45f, .40f, 2.60f, .98f, 2.80f, 1.08f, 2.94f, .98f, 2.95f, .5f, 2.82f); g.Lathe("Concrete", f, 12, st, true, .5f, 2.8f, .5f, 3.05f, .01f, 3.05f);
            g.Block(f, V(0, 1, 0), V(.5f, 1, .5f)); g.Block(f, V(0, 1.95f, 0), V(1.2f, .1f, 1.2f)); g.Block(f, V(0, 2.85f, 0), V(.7f, .1f, .7f));
            Figures.Statue(g, f.At(0, 3.03f, 0, 225)); g.Lamp(V(4.2f, 6.4f, 4.2f), .55f, .70f, .92f, 7.5f);
            Figures.StoneArm(g, f.At(2.05f, .46f, 1.55f, 35, 82));
            for (int i = 0; i < 9; i++) { float a = g.R(0, 6.28f), r = g.R(1.2f, 3f); Xf p = f.At(Mathf.Cos(a) * r, .425f, Mathf.Sin(a) * r, g.R(0, 360)); if (i % 3 == 0) g.Lathe("Card", p.At(0, 0, 0, 0, 86), 8, K(.9f, .5f, .4f), false, .035f, 0, .05f, .14f); else Stain(p, i % 3 == 1 ? 11 : 10, .5f); }
            for (int i = 0; i < 5; i++) { float a = i * 1.3f; g.Card("Decal", f.At(Mathf.Cos(a) * 3.64f, .32f, Mathf.Sin(a) * 3.64f, -a * 57.3f - 90), .01f, .01f, K(1, 1, 1), MallTextures.Cell(1)); }
            for (int i = 0; i < 8; i++) if (i != 5) g.Card("Decal", f.At(0, 0, 0, i * 45 + 180).At(g.R(-.6f, .6f), .30f, -3.625f), 1.3f, .52f, K(1, 1, 1), MallTextures.Cell(i % 2 == 0 ? 13 : 1));
        }
        static readonly Vector4 White1 = new Vector4(1, 1, 1, 0);


        // ------------------------------------------------------------ escalators and the fallen balcony
        void Escalators(Xf f)
        {
            const float run = 7.1f; float ang = Mathf.Atan2(BAL, run) * 57.29578f, L = Mathf.Sqrt(run * run + BAL * BAL);
            foreach (float x in new[] { -1.35f, 1.35f })
            {
                int n = 19; for (int i = 0; i < n; i++) { float h = (i + 1) * BAL / n; bool gone = x > 0 && (i == 8 || i == 9); if (gone) continue; g.Box("Metal", f, x, h - .19f, RI - run + (i + .5f) * run / n, 1.5f, .38f, run / n + .02f, K(.62f, .62f, .62f), 1.5f, false); g.Box("Paint", f, x, h - .012f, RI - run + i * run / n + .02f, 1.5f, .03f, .045f, K(.75f, .60f, .12f), 2, false, false, "yZ"); }
                Xf s = f.At(x, BAL / 2, RI - run / 2, 0, -ang);
                if (x < 0) g.ColBox(s, 0, -.10f, 0, 1.5f, .2f, L); else { g.ColBox(s, 0, -.10f, -L * .28f, 1.5f, .2f, L * .43f); g.ColBox(s, 0, -.10f, L * .285f, 1.5f, .2f, L * .43f); }
                g.Box("Metal", s, 0, -.52f, 0, 1.7f, .30f, L, Dark, 1f, true, true);
                foreach (float e in new[] { -.86f, .86f }) { g.Box("Paint", s, e, -.02f, 0, .12f, .75f, L + .4f, K(.50f, .53f, .55f), 1f); g.Box("Glass", s, e, .60f, 0, .03f, .5f, L, K(.7f, .8f, .8f), 1.5f, false); EscalatorRail(f, s, x + e, L, RI - run); }
            }
        }

        /// <summary>Handrail with its glass side: up the slope, level at both landings, then curling down into a steel foot.</summary>
        void EscalatorRail(Xf f, Xf s, float x, float L, float z0)
        {
            Vector4 rub = K(.10f, .10f, .10f), steel = K(.50f, .53f, .55f); Vector3 a = f.Inv(s.Pt(V(0, .92f, -L / 2 + .25f))), b = f.Inv(s.Pt(V(0, .92f, L / 2 - .35f))); float y0 = .96f, y1 = BAL + .96f, zb = z0 - 1.15f, zt = RI + .75f; var v = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float t = (90 - i * 22.5f) * .0174533f; v.Add(V(x, y0 - .33f + .33f * Mathf.Sin(t), zb - .33f * Mathf.Cos(t))); } v.Reverse(); v.Insert(0, V(x, y0 - .66f, zb + .55f)); v.Add(V(x, y0, a.z - .75f)); v.Add(V(x, y0 + .03f, a.z - .42f)); v.Add(V(x, a.y, a.z)); v.Add(V(x, b.y, b.z)); v.Add(V(x, y1 - .04f, b.z + .42f)); v.Add(V(x, y1, b.z + .75f)); for (int i = 0; i <= 8; i++) { float t = (90 - i * 22.5f) * .0174533f; v.Add(V(x, y1 - .33f + .33f * Mathf.Sin(t), zt + .33f * Mathf.Cos(t))); } v.Add(V(x, y1 - .66f, zt - .55f)); g.Tube("Paint", f, v.ToArray(), .052f, rub, 9);
            foreach (int k in new[] { 0, 1 }) { float base0 = k == 0 ? 0 : BAL, y = k == 0 ? y0 : y1, z = k == 0 ? zb : zt, inner = k == 0 ? z0 + .25f : RI - .35f, m = (z + inner) / 2, l = Mathf.Abs(inner - z) + .5f; g.Box("Paint", f, x, base0 + .17f, m, .13f, .34f, l, steel, .8f); g.Box("Metal", f, x, base0 + .345f, m, .15f, .022f, l + .02f, K(.72f, .73f, .75f), 1, false); g.Lathe("Paint", f.At(x, base0, k == 0 ? m - l / 2 : m + l / 2), 14, steel, false, .066f, 0, .066f, .34f, 0, .345f); g.Box("Glass", f, x, base0 + .62f, m, .03f, .54f, l - .25f, K(.7f, .8f, .8f), 1.5f, false); g.ColBox(f, x, base0 + .5f, m, .12f, 1.0f, l); }
            g.ColBox(s, x - s.p.x * 0 - f.Inv(s.p).x, .92f, 0, .12f, .12f, L);
        }

        void FallenBalcony(Xf d)
        {
            // one walkway corner has dropped and now works as a ramp up to the first floor
            Xf s = d.At(-.3f, 2.35f, -3.1f, 3, -40, 2);
            g.Box("Concrete", s, 0, 0, 0, 6.2f, .34f, 7.0f, Grey, .7f, true, true); g.Box("Carpet", s, -.4f, .18f, .1f, 5.0f, .03f, 6.6f, K(.62f, .40f, .38f), .8f, false);
            for (int i = 0; i < 9; i++) g.Bar("Metal", s, V(-2.8f + i * .7f, g.R(-.08f, .08f), 3.4f), V(-2.8f + i * .7f + g.R(-.2f, .2f), g.R(-.1f, .4f), 3.4f + g.R(.4f, 1.0f)), .016f, Rust, 5);
            for (int i = 0; i < 4; i++) g.Bar("Metal", s, V(3.0f, .1f, -2.6f + i * 1.3f), V(3.0f + g.R(0, .4f), 1.1f, -2.6f + i * 1.3f + g.R(-.4f, .4f)), .035f, Grey, 6);
            Rubble(d.At(-1.5f, 0, -6.9f), 2.6f, 34); Rubble(d.At(3.7f, 0, -4.6f), 1.8f, 20); Rubble(d.At(-4.2f, 0, -3.4f), 1.6f, 18);
            foreach (float e in new[] { -6.6f, 6.6f }) g.Box("Concrete", d.At(e, BAL - .2f, -1.2f, 0, 0, e > 0 ? -7 : 7), 0, 0, 0, 1.5f, .34f, 2.2f, Grey, .7f);
        }

        // ------------------------------------------------------------ the four corner shops
        void Diagonal(Xf d, int q, bool fallen)
        {
            const float half = 8.485f; float ow = q == 0 ? 7.4f : 6.8f, oh = 3.3f;
            float sw = half - ow / 2;
            g.Box("Plaster", d, -(ow / 2 + sw / 2), BAL / 2, .2f, sw, BAL, .4f, Cream, .8f, true, true); g.Box("Plaster", d, ow / 2 + sw / 2, BAL / 2, .2f, sw, BAL, .4f, Cream, .8f, true, true);
            g.Box("Plaster", d, 0, (oh + BAL) / 2, .2f, ow, BAL - oh, .4f, Cream, .8f, true, true); g.Box("Plaster", d, 0, (BAL + HI) / 2, .2f, half * 2, HI - BAL, .4f, Cream, .9f, true, true);
            foreach (float s in new[] { -1f, 1f }) { g.Box("Tile", d, s * (ow / 2 + sw / 2), .45f, -.03f, sw, .9f, .06f, K(.8f, .8f, .8f), .8f, false); g.Box("Metal", d, s * (ow / 2 + .02f), oh / 2, .18f, .16f, oh, .5f, Dark, 1); }
            WallStains(d.At(0, BAL, 0), half * 2, HI - BAL, 3); foreach (float s in new[] { -1f, 1f }) WallStains(d.At(s * (ow / 2 + sw / 2), .95f, 0), sw - .1f, BAL - 1.5f, 1);
            UpperShop(d.At(0, BAL, 0), 9, q, true);
            g.Box("Paint", d, 0, oh + .55f, -.12f, ow + .9f, .95f, .24f, K(.12f, .12f, .14f)); Put(d.At(0, oh + .55f, -.24f), new[] { S("ROOM CODE", Green, Cyan, true), S("Denim", Blue, Pink), S("Toy Attic", Orange, Yellow), S("RECORDS", Violet, Pink) }[q], .40f, new[] { Glow.On, Glow.On, Glow.Flicker, Glow.Dim }[q], ow - .2f);
            if (fallen) { g.Box("Shutter", d, 0, oh / 2, .16f, ow, oh, .08f, Grey, .8f, true, true); return; }
            float dep = 8, w = ow + .8f;
            Room(d, w, dep, 3.6f, q == 0 ? "Carpet" : q == 1 ? "Wood" : "Floor", q == 0 ? K(.62f, .75f, .60f) : q == 1 ? K(.9f, .85f, .8f) : K(.95f, .8f, .8f), q == 0 ? "Wood" : "Plaster", q == 0 ? K(1.0f, .92f, .82f) : q == 1 ? K(.7f, .78f, .85f) : K(.92f, .80f, .55f), q == 0);
            if (q == 0) { g.zone = "Spawn"; SpawnShop(d, w, dep); g.zone = "Shop"; CosmeticShop(d.At(0, 0, dep + .2f)); g.zone = "Atrium"; }
            if (q == 1) { g.zone = "Clothes"; Clothes(d, w, dep); } if (q == 2) { g.zone = "Toys"; Toys(d, w, dep); } g.zone = "Atrium";
            Shards(d, ow);
        }

        void Shards(Xf d, float ow)
        {
            for (int i = 0; i < 7; i++) { float x = g.R(-ow / 2, ow / 2); if (Mathf.Abs(x) < 1.3f) continue; g.Box("Glass", d.At(x, .012f, g.R(-.7f, .9f), g.R(0, 360)), 0, 0, 0, g.R(.08f, .3f), .012f, g.R(.05f, .2f), K(.8f, 1, 1), 2, false); }
        }

        void Room(Xf d, float w, float dep, float h, string floor, Vector4 fc, string wall, Vector4 wc, bool door = false, bool neat = false, Vector3? hole = null)
        {
            g.Flat(floor, d, .012f, true, fc, .7f, -w / 2, 0, w / 2, 0, w / 2, dep, -w / 2, dep); g.Flat("Ceiling", d, h, false, K(.8f, .8f, .78f), .9f, -w / 2, .4f, w / 2, .4f, w / 2, dep, -w / 2, dep);
            g.Box(wall, d, -w / 2 - .1f, h / 2, dep / 2 + .2f, .2f, h, dep - .4f, wc, .7f, true, true, "x"); g.Box(wall, d, w / 2 + .1f, h / 2, dep / 2 + .2f, .2f, h, dep - .4f, wc, .7f, true, true, "X");
            if (hole != null) HoleWall(d.At(0, 0, dep), wall, w + .4f, h, .2f, wc, "Z", hole.Value.x, hole.Value.y, hole.Value.z); else if (!door) g.Box(wall, d, 0, h / 2, dep + .1f, w + .4f, h, .2f, wc, .7f, true, true, "Z"); else HoleWall(d.At(0, 0, dep), wall, w + .4f, h, .2f, wc, "Z");
            g.Block(d, V(0, h + .1f, dep / 2 + .2f), V(w / 2, .1f, dep / 2 - .2f));
            if (neat) return;
            for (int i = 0; i < 4; i++) { float x = g.R(-w / 2 + .8f, w / 2 - .8f), z = g.R(1, dep - 1); g.Box("Paint", d, x, h - .005f, z, .56f, .012f, .56f, K(.02f, .02f, .02f), 2, false); if (i < 2) g.Box("Ceiling", d.At(x + .4f, .04f, z + .2f, g.R(0, 90), g.R(-4, 4)), 0, 0, 0, .56f, .03f, .56f, K(.8f, .8f, .8f), 1, false); if (i == 1) Cable(d.At(x, h, z), 1.1f); }
            foreach (float s in new[] { -1f, 1f }) WallStains(d.At(s * w / 2, 0, dep / 2 + .2f, s * 90), dep - .8f, h, wall == "Tile" ? 0 : g.rnd.Next(1, 3), wall == "Wood"); if (!door) WallStains(d.At(0, 0, dep), w - .4f, h, g.rnd.Next(0, 3), wall == "Wood");
        }

        /// <summary>Your starting shop: an old camping store that somebody has been living in.</summary>
        void SpawnShop(Xf d, float w, float dep)
        {
            spawn = d.At(-.6f, 0, 4.4f, 180);
            g.Lamp(d.Pt(V(-.8f, 2.7f, 4.2f)), 2.6f, 1.75f, 1.0f, 10.5f); g.Lamp(d.Pt(V(0, 4.0f, -1.6f)), .95f, .55f, .22f, 6.5f); g.Lamp(d.Pt(V(-1.35f, .7f, 5.2f)), 1.0f, .52f, .18f, 4.0f);
            // string lights
            Vector3 pv = V(-w / 2 + .1f, 3.2f, 2.2f); for (int i = 1; i <= 16; i++) { float t = i / 16f; Vector3 p = V(-w / 2 + .1f + t * (w - .2f), 3.2f - .42f * Mathf.Sin(t * 9.42f) * Mathf.Sin(t * 9.42f), 2.2f + 3.4f * t); g.Bar("Paint", d, pv, p, .009f, K(.08f, .08f, .08f), 4); if (i < 16) g.Ball("Glow", d.At(p.x, p.y - .06f, p.z), .035f, .05f, .035f, i % 7 == 3 ? K(.15f, .12f, .10f) : K(1f, .66f, .28f, 1.4f), 6, false); pv = p; }
            Computer(d.At(w / 2 - .42f, 0, 3.7f, 90));
            // tent, lantern, sleeping bag
            Xf t0 = d.At(-2.65f, 0, 6.6f, 8); Tent(t0); Lantern(d.At(-1.35f, 0, 5.2f)); Props.SleepSpot(g, d.At(-2.75f, .012f, 4.45f, 8));
            // the radio, on a small crate between the tent and where you wake up
            Crate(d.At(-1.75f, 0, 4.35f, -72), .36f, false); radio = d.At(-1.75f, .366f, 4.35f, -78); Props.LobbyRadio(g, radio); radioKnob = radio.At(0, .100f, -.0745f);
            Shelf(d.At(-w / 2 + .3f, 0, 2.4f, -90), 2.4f, "camp"); Crate(d.At(3.5f, 0, 1.35f, 12), .7f);
            Pin(d.At(w / 2 - .012f, 2.1f, 5.15f, 90, 0, -5), 0, .75f);
            g.Box("Carpet", d.At(.4f, .022f, 4.3f, 4), 0, 0, 0, 2.2f, .02f, 2.6f, K(.85f, .42f, .32f), .5f, false); Papers(d.At(0, .012f, 4), 3, 3);
            // boards leaning on one half of the shop front
            for (int i = 0; i < 5; i++) g.Box("Wood", d.At(-2.9f + g.R(-.08f, .08f), .55f + i * .58f, .1f, 0, 0, g.R(-7, 7)), 0, 0, 0, 2.0f, .2f, .05f, K(1, .95f, .9f), .8f);
        }

        // ------------------------------------------------------------ the cosmetics shop
        public class Item { public string id, name; public CosmeticSlot slot; public int price; public Xf show, button; public float scale; public Vector3 middle; public MeshBuf left, right; }
        public readonly List<Item> stock = new List<Item>();
        public static readonly Vector3 ButtonSize = new Vector3(.38f, .10f, .05f);
        public Xf coinCounter, shopMiddle;
        const float DoorX = 1.2f, DoorW = 4.0f, DoorH = 2.7f;

        /// <summary>Everything for sale. Change names and prices here, then build the mall again. Keep the first word (the id) the same.</summary>
        static readonly object[][] Stock = {
            // left wall
            new object[] { "party_hat", "PARTY HAT", CosmeticSlot.Head, 150 }, new object[] { "bucket", "BUCKET", CosmeticSlot.Head, 200 }, new object[] { "traffic_cone", "TRAFFIC CONE", CosmeticSlot.Head, 300 },
            new object[] { "top_hat", "TOP HAT", CosmeticSlot.Head, 450 }, new object[] { "mushroom", "MUSHROOM", CosmeticSlot.Head, 550 }, new object[] { "horns", "HORNS", CosmeticSlot.Head, 750 },
            // back wall
            new object[] { "headphones", "HEADPHONES", CosmeticSlot.Head, 1200 }, new object[] { "mannequin_mask", "BROKEN MASK", CosmeticSlot.Face, 1500 }, new object[] { "crown", "CROWN", CosmeticSlot.Head, 5000 },
            new object[] { "halo", "HALO", CosmeticSlot.Head, 4000 }, new object[] { "gold_chain", "GOLD CHAIN", CosmeticSlot.Neck, 2500 }, new object[] { "glow_bands", "GLOW BANDS", CosmeticSlot.Hands, 1800 },
            // right wall
            new object[] { "spiked_bands", "SPIKED BANDS", CosmeticSlot.Hands, 600 }, new object[] { "mittens", "MITTENS", CosmeticSlot.Hands, 250 }, new object[] { "scarf", "SCARF", CosmeticSlot.Neck, 350 }, new object[] { "bow_tie", "BOW TIE", CosmeticSlot.Neck, 200 },
            new object[] { "star_shades", "STAR SHADES", CosmeticSlot.Face, 500 }, new object[] { "monocle", "MONOCLE", CosmeticSlot.Face, 400 }, new object[] { "round_glasses", "GLASSES", CosmeticSlot.Face, 250 }, new object[] { "clown_nose", "CLOWN NOSE", CosmeticSlot.Face, 100 } };

        /// <summary>A wall with the big shop doorway in it. f = bottom middle, wall goes from z 0 to thick.</summary>
        void HoleWall(Xf f, string mat, float w, float h, float thick, Vector4 c, string skip, float DoorX = DoorX, float DoorW = DoorW, float DoorH = DoorH)
        {
            float a = DoorX - DoorW / 2, b = DoorX + DoorW / 2;
            g.Box(mat, f, (-w / 2 + a) / 2, h / 2, thick / 2, a + w / 2, h, thick, c, .7f, true, true, skip); g.Box(mat, f, (b + w / 2) / 2, h / 2, thick / 2, w / 2 - b, h, thick, c, .7f, true, true, skip); g.Box(mat, f, DoorX, (DoorH + h) / 2, thick / 2, DoorW, h - DoorH, thick, c, .7f, true, true, skip);
        }

        void CosmeticShop(Xf s)
        {
            g.clean = true;
            const float W = 12, D = 11, H = 4.3f; Vector4 dark = K(.13f, .11f, .15f), gold = K(.92f, .70f, .30f), wood = K(.62f, .42f, .34f); Vector4 one = K(1, 1, 1);
            Room(s, W, D, H, "Floor", K(.80f, .70f, .88f), "Wallpaper", one, false, true, V(BackX, BackW, BackH)); HoleWall(s, "Wallpaper", W + .4f, H, .4f, one, "z");
            // doorway and the big sign
            g.Box("Marble", s, DoorX, 0, .1f, DoorW, .05f, .7f, one, .7f); foreach (float x in new[] { -1f, 1f }) { g.Box("Wood", s, DoorX + x * (DoorW / 2 - .06f), DoorH / 2, .1f, .12f, DoorH, .66f, wood, .7f); g.Bar("Metal", s, V(DoorX + x * (DoorW / 2 - .13f), 0, -.18f), V(DoorX + x * (DoorW / 2 - .13f), DoorH - .1f, -.18f), .022f, gold, 8); } g.Box("Wood", s, DoorX, DoorH - .06f, .1f, DoorW, .12f, .66f, wood, .7f);
            g.Box("Paint", s, DoorX, 3.14f, -.26f, 3.0f, .84f, .12f, K(.11f, .11f, .13f)); Neon(s.At(DoorX, 3.14f, -.32f), "SHOP", .40f, Pink, Glow.On, true, Cyan, .9f);
            Trim(s.At(-W / 2, 0, D / 2 + .2f, -90), D - .4f, H, wood, gold); Trim(s.At(W / 2, 0, D / 2 + .2f, 90), D - .4f, H, wood, gold); Trim(s.At(0, 0, D), W, H, wood, gold, BackX, BackW);
            // round rug with a sunburst
            shopMiddle = s.At(0, 0, 5.6f); Sun(shopMiddle, 2.35f, .018f);
            g.Lamp(shopMiddle.Pt(V(0, 2.5f, 0)), 3.4f, 2.8f, 2.5f, 10.5f); g.Lamp(s.Pt(V(3.4f, 3.4f, 2.4f)), 2.6f, 2.2f, 2.1f, 8); g.Lamp(s.Pt(V(-3.6f, 3.4f, 3.2f)), 2.6f, 2.2f, 2.1f, 8); g.Lamp(s.Pt(V(0, 3.4f, 9)), 2.2f, 1.8f, 1.5f, 8);
            // glowing line round the ceiling
            { var v = new List<Vector3>(); float a = W / 2 - .75f, b = D / 2 - .85f, q = .8f; for (int c = 0; c < 4; c++) for (int i = 0; i <= 6; i++) { float an = (c * 90 + i * 15) * .0174533f; v.Add(V((c == 0 || c == 3 ? a - q : q - a) + q * Mathf.Cos(an), H - .035f, D / 2 + .1f + (c < 2 ? b - q : q - b) + q * Mathf.Sin(an))); } v.Add(v[0]); g.Tube("Glow", s, v.ToArray(), .022f, K(1f, .35f, .72f, 1.0f), 6); for (int i = 0; i < v.Count; i++) v[i] = V(v[i].x * .955f, v[i].y, D / 2 + .1f + (v[i].z - D / 2 - .1f) * .95f); g.Tube("Glow", s, v.ToArray(), .014f, K(.30f, .75f, 1f, 1.0f), 6); }
            // raised stage with curtains for the rare things
            g.Box("Wood", s, RareX, .06f, D - .85f, 7.2f, .12f, 1.7f, wood, .7f); g.Box("Velvet", s, RareX, .125f, D - .85f, 6.9f, .012f, 1.6f, K(.62f, .10f, .16f), .6f, false); g.Box("Metal", s, RareX, .105f, D - 1.705f, 7.22f, .030f, .020f, gold, 1, false);
            foreach (float x in new[] { BackX - BackW / 2 - .24f, BackX + BackW / 2 + .30f }) Drape(s.At(x, 0, D - .20f), .62f, 3.95f, .11f, 3); WardrobeDoor(s.At(BackX, 0, D), wood, gold);
            foreach (float x in new[] { -1f, 1f }) { if (x < 0) Drape(s.At(x * 5.25f, 0, D - .20f), 1.35f, 3.95f, .12f, 6); Drape(s.At(x * (W / 2 - .18f), 0, D - .95f, x * 90), 1.2f, 3.95f, .10f, 5); if (x < 0) g.Tube("Metal", s, new[] { V(x * 4.62f, 1.35f, D - .30f), V(x * 5.25f, 1.22f, D - .40f), V(x * 5.90f, 1.35f, D - .30f) }, .026f, gold, 7); }
            g.Bar("Metal", s, V(-W / 2, 4.0f, D - .22f), V(W / 2, 4.0f, D - .22f), .030f, gold, 9);
            // displays
            for (int i = 0; i < Stock.Length; i++)
            {
                bool rare = i >= 6 && i < 12; Xf wall = i < 6 ? s.At(-W / 2, 0, 3.75f + i * 1.24f, -90) : rare ? s.At(RareX + (i - 8.5f) * 1.16f, .12f, D, 0) : s.At(W / 2, 0, 9.55f - (i - 12) * 1.18f, 90);
                Alcove(wall, i < 6 ? Cyan : rare ? Yellow : i < 16 ? Orange : Green, rare); Stand(wall.At(0, 0, -.46f), Stock[i], rare);
            }
            Plaque(s.At(-W / 2, 2.88f, 6.85f, -90), "HATS", 1.9f, Cyan); Plaque(s.At(RareX, 2.50f, D), "RARE", 1.7f, Yellow); Plaque(s.At(W / 2, 2.88f, 7.78f, 90), "NECK & HANDS", 3.3f, Orange); Plaque(s.At(W / 2, 2.88f, 3.06f, 90), "FACE", 1.8f, Green);
            CoinSign(s.At(RareX, 3.52f, D - .10f)); Desk(s, W, wood, gold);
            // bits and pieces
            Pin(s.At(4.15f, 1.85f, .412f, 180), 1, 1.1f); 
            Wardrobe(s.At(DressX, 0, D + .2f)); g.clean = false;
        }

        const float BackX = 4.0f, BackW = 2.4f, BackH = 2.5f, RareX = -1.4f, DressX = 2.0f;   // doorway to the dressing room
        /// <summary>Skirting, panels and ceiling edge along one wall, with an optional gap for a doorway.</summary>
        void Trim(Xf b, float L, float H, Vector4 wood, Vector4 gold, float gapX = 0, float gapW = 0)
        {
            Action<float, float> low = (a, c) => { float m = (a + c) / 2, l = c - a; if (l < .1f) return; g.Box("Wood", b, m, .09f, -.025f, l, .18f, .05f, wood, .8f, false); g.Box("Wood", b, m, .40f, -.012f, l, .50f, .024f, wood * .8f, .8f, false); g.Box("Metal", b, m, .665f, -.022f, l, .028f, .044f, gold, 1.2f, false); };
            if (gapW > 0) { low(-L / 2, gapX - gapW / 2 - .08f); low(gapX + gapW / 2 + .08f, L / 2); } else low(-L / 2, L / 2);
            g.Box("Wood", b, 0, H - .10f, -.06f, L, .20f, .12f, wood, .8f, false); g.Box("Metal", b, 0, H - .215f, -.05f, L, .022f, .05f, gold, 1.2f, false);
            for (float x = -L / 2 + .5f; x < L / 2; x += 1.0f) if (gapW <= 0 || Mathf.Abs(x - gapX) > gapW / 2 + .14f) g.Box("Wood", b, x, .40f, -.028f, .06f, .46f, .02f, wood, 9, false);
        }
        void WardrobeDoor(Xf f, Vector4 wood, Vector4 gold)
        {
            g.Box("Marble", f, 0, 0, .275f, BackW, .05f, .72f, K(1, 1, 1), .7f, false); foreach (float x in new[] { -1f, 1f }) { g.Box("Wood", f, x * (BackW / 2 - .05f), BackH / 2, .275f, .10f, BackH, .67f, wood, .7f); g.Bar("Metal", f, V(x * (BackW / 2 - .02f), 0, -.07f), V(x * (BackW / 2 - .02f), BackH, -.07f), .020f, gold, 8); } g.Box("Wood", f, 0, BackH - .05f, .275f, BackW, .10f, .67f, wood, .7f);
            g.Box("Gloss", f, 0, BackH + .50f, -.15f, 2.55f, .72f, .16f, K(.11f, .11f, .13f), .8f, false); foreach (float y in new[] { -1f, 1f }) g.Box("Metal", f, 0, BackH + .50f + y * .35f, -.235f, 2.50f, .018f, .014f, gold, 9, false); Neon(f.At(0, BackH + .50f, -.232f), "WARDROBE", .30f, Violet, Glow.On, false, null, .7f, 2.2f);
        }

        // ------------------------------------------------------------ dressing room
        public Xf mirror, panel; public const float MirrorW = 1.9f, MirrorH = 2.25f, MirrorY = .10f; const float MirX = -.9f;
        /// <summary>The room behind the shop with the mirror machine. m is on the shop side wall, looking in along +z.</summary>
        void Wardrobe(Xf m)
        {
            string home = g.zone; g.zone = "Wardrobe"; const float W = 8, D = 6.6f, H = 3.7f; Vector4 one = K(1, 1, 1), gold = K(.92f, .70f, .30f), wood = K(.62f, .42f, .34f); float dx = BackX - DressX;
            Room(m, W, D, H, "Floor", K(.80f, .70f, .88f), "Wallpaper", one, false, true, V(MirX, MirrorW + .3f, MirrorY + MirrorH + .1f)); HoleWall(m.At(0, 0, 0), "Wallpaper", W + .4f, H, .4f, one, "z", dx, BackW, BackH);
            Trim(m.At(-W / 2, 0, D / 2 + .1f, -90), D - .2f, H, wood, gold); Trim(m.At(W / 2, 0, D / 2 + .1f, 90), D - .2f, H, wood, gold); Trim(m.At(0, 0, D), W, H, wood, gold, MirX, 3.5f); Trim(m.At(0, 0, .4f, 180), W, H, wood, gold, -dx, BackW);
            // neon lines round the ceiling, like the shop
            foreach (float q in new[] { 0f, 1f }) { var v = new List<Vector3>(); float a = W / 2 - .7f - q * .16f, b = D / 2 - .75f - q * .16f, r = .7f; for (int c = 0; c < 4; c++) for (int i = 0; i <= 5; i++) { float an = (c * 90 + i * 18) * .0174533f; v.Add(V((c == 0 || c == 3 ? a - r : r - a) + r * Mathf.Cos(an), H - .035f, D / 2 + .1f + (c < 2 ? b - r : r - b) + r * Mathf.Sin(an))); } v.Add(v[0]); g.Tube("Glow", m, v.ToArray(), q == 0 ? .020f : .013f, q == 0 ? K(.62f, .30f, 1f, 1.0f) : K(.30f, .75f, 1f, 1.0f), 6); }
            g.Lamp(m.Pt(V(-.9f, 3.0f, 4.2f)), 2.8f, 2.35f, 2.2f, 8.5f); g.Lamp(m.Pt(V(2.4f, 3.0f, 2.0f)), 2.0f, 1.7f, 1.6f, 7); g.Lamp(m.Pt(V(-2.8f, 3.0f, 1.6f)), 1.9f, 1.6f, 1.55f, 7);
            Sun(m.At(-.9f, 0, 4.15f), 1.55f / 1f, .018f);
            Mirror(m.At(MirX, 0, D), gold, wood);
            // furniture
            g.zone = "Wardrobe_D"; Vanity(m.At(W / 2, 0, 2.6f, 90), gold, wood); Planter(m.At(W / 2 - .56f, 0, D - .56f), .42f, false);
            foreach (float x in new[] { -3.62f, 3.55f }) if (x < 0) Drape(m.At(x, 0, D - .06f), .72f, 3.4f, .11f, 3); foreach (float x in new[] { dx - BackW / 2 - .34f, dx + BackW / 2 + .34f }) Drape(m.At(x, 0, .46f, 180), .62f, 3.4f, .11f, 3); g.Bar("Metal", m, V(dx - 1.9f, 3.43f, .50f), V(dx + 1.9f, 3.43f, .50f), .024f, gold, 8);
            g.zone = home;
        }
        /// <summary>Dressing table with a ring of bulbs, brushes, perfume and a stool.</summary>
        void Vanity(Xf f, Vector4 gold, Vector4 wood)
        {
            g.Box("Wood", f, 0, .60f, -.27f, 1.5f, .16f, .46f, wood * 1.1f, .6f); g.Box("Marble", f, 0, .695f, -.28f, 1.58f, .035f, .52f, K(1, 1, 1), .6f); foreach (float x in new[] { -.66f, .66f }) foreach (float z in new[] { -.44f, -.09f }) g.Lathe("Wood", f.At(x, 0, z), 9, wood, false, .018f, 0, .028f, .03f, .020f, .06f, .030f, .30f, .022f, .34f, .034f, .40f, .030f, .52f); for (int i = 0; i < 3; i++) { g.Box("Wood", f, (i - 1) * .48f, .60f, -.503f, .44f, .115f, .012f, wood * .85f, 9, false); g.Lathe("Metal", f.At((i - 1) * .48f, .60f, -.509f, 0, -90), 10, gold, false, .008f, 0, .007f, .010f, .016f, .015f, .012f, .024f, 0, .026f); }
            // glass with an arched brass frame and warm bulbs
            const float R = .46f, y0 = .74f, y1 = 1.32f; var arch = new List<Vector3> { V(-R, y0, -.05f) }; for (int i = 0; i <= 14; i++) { float a = (180 - i * 180f / 14) * .0174533f; arch.Add(V(R * Mathf.Cos(a), y1 + R * Mathf.Sin(a), -.05f)); } arch.Add(V(R, y0, -.05f)); g.Tube("Metal", f, arch.ToArray(), .030f, gold, 8); for (int i = 1; i + 1 < arch.Count; i++) if (i % 2 == 1) { Vector3 q = arch[i]; Xf b = f.At(q.x * .97f, q.y, q.z - .026f, 0, -90); g.Lathe("Metal", b, 8, gold, false, .018f, 0, .016f, .010f); g.Ball("Glow", b.At(0, .026f, 0), .022f, .022f, .022f, K(1f, .84f, .62f, 1.2f), 8, false); } foreach (float x in new[] { -R, R }) for (int i = 0; i < 3; i++) { Xf b = f.At(x * .97f, .86f + i * .16f, -.076f, 0, -90); g.Lathe("Metal", b, 8, gold, false, .018f, 0, .016f, .010f); g.Ball("Glow", b.At(0, .026f, 0), .022f, .022f, .022f, K(1f, .84f, .62f, 1.2f), 8, false); }
            Vector3 mid = V(0, 1.2f, -.045f); for (int i = 0; i + 1 < arch.Count + 1; i++) { Vector3 a = arch[i % arch.Count], b = arch[(i + 1) % arch.Count]; a.z = b.z = -.045f; Func<Vector3, Vector4> c = v => Mix4(K(.20f, .22f, .30f), K(.62f, .66f, .76f), Mathf.Clamp01((v.y - .7f) + v.x * .5f)); g.Quad("Gloss", f.Pt(mid), f.Pt(a), f.Pt(b), f.Pt(mid), f.z * -1f, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, c((a + b) * .5f), 9); } foreach (float q in new[] { -.10f, .02f }) g.Box("Gloss", f.At(q * 1.4f, 1.28f, -.0465f, 0, 0, -32), 0, 0, 0, q < 0 ? .035f : .014f, .62f, .001f, K(.78f, .84f, .92f), 9, false); g.Lamp(f.Pt(V(0, 1.35f, -.7f)), 1.1f, .85f, .60f, 3.2f);
            // things on top
            float t = .713f; Vector4[] pc = { K(.86f, .40f, .55f), K(.30f, .55f, .70f), K(.88f, .68f, .32f) }; for (int i = 0; i < 3; i++) { Xf p = f.At(-.58f + i * .10f, t, -.26f - (i % 2) * .07f); g.Lathe("Gloss", p, i == 1 ? 6 : 12, pc[i], false, 0, 0, .030f, 0, .036f, .012f, .034f, .055f, .014f, .070f, .012f, .080f); g.Lathe("Metal", p, 9, gold, false, .016f, .078f, .016f, .094f, .010f, .100f, 0, .101f); g.Ball("Gloss", p.At(0, .112f, 0), .015f, .015f, .015f, pc[i], 8, false); }
            g.Lathe("Gloss", f.At(.55f, t, -.24f), 14, K(.92f, .90f, .86f), false, 0, 0, .040f, 0, .044f, .01f, .040f, .10f, .035f, .10f, .032f, .02f); for (int i = 0; i < 5; i++) { float a = i * 1.3f; Vector3 q = V(.55f + .028f * Mathf.Cos(a), t + .02f, -.24f + .028f * Mathf.Sin(a)), e = V(.55f + .055f * Mathf.Cos(a), t + .17f + .02f * (i % 3), -.24f + .055f * Mathf.Sin(a)); g.Bar("Gloss", f, q, e, .004f, Hue(i), 5); g.Bar("Metal", f, e, e + (e - q) * .12f, .0055f, gold, 6); g.Ball("Velvet", f.At(e.x + (e.x - q.x) * .25f, e.y + .035f, e.z + (e.z - q.z) * .25f), .012f, .022f, .012f, K(.42f, .26f, .20f), 7, false); }
            g.Box("Gloss", f, .22f, t + .03f, -.30f, .16f, .06f, .11f, K(.44f, .20f, .52f), 9, false); g.Box("Metal", f, .22f, t + .062f, -.30f, .165f, .006f, .115f, gold, 9, false); g.Box("Metal", f, .22f, t + .046f, -.357f, .018f, .022f, .004f, gold, 9, false);
            // stool
            Xf s = f.At(.05f, 0, -.86f); g.Lathe("Velvet", s, 20, K(.50f, .24f, .62f), true, .19f, .40f, .205f, .42f, .205f, .47f, .18f, .495f, .06f, .505f, 0, .500f); g.Lathe("Metal", s, 20, gold, false, .19f, .375f, .205f, .380f, .205f, .405f, .19f, .41f); g.Ball("Metal", s.At(0, .503f, 0), .014f, .008f, .014f, gold, 8, false); for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * .0174533f; g.Tube("Wood", s, new[] { V(.15f * Mathf.Cos(a), .38f, .15f * Mathf.Sin(a)), V(.20f * Mathf.Cos(a), .22f, .20f * Mathf.Sin(a)), V(.17f * Mathf.Cos(a), .06f, .17f * Mathf.Sin(a)), V(.21f * Mathf.Cos(a), 0, .21f * Mathf.Sin(a)) }, .017f, wood, 7); }
        }
        static Vector4 Mix4(Vector4 a, Vector4 b, float t) { return a * (1 - t) + b * t; }
        /// <summary>The mirror machine. f is on the back wall, facing the room.</summary>
        void Mirror(Xf f, Vector4 gold, Vector4 wood)
        {
            const float w = MirrorW, h = MirrorH, y0 = MirrorY, deep = .42f, X = w / 2; Vector4 shell = K(.30f, .22f, .42f), dark = K(.10f, .09f, .13f), steel = K(.70f, .71f, .76f); mirror = f.At(0, 0, -deep + .06f);
            // the space behind the glass
            const float rw = 3.6f, rd = 4.4f, rh = 3.0f; Xf b = f.At(0, 0, -deep + .10f); g.Flat("Floor", b, .012f, true, K(.80f, .70f, .88f), .5f, -rw / 2, 0, rw / 2, 0, rw / 2, rd, -rw / 2, rd); g.Flat("Ceiling", b, rh, false, K(.7f, .7f, .7f), .8f, -rw / 2, 0, rw / 2, 0, rw / 2, rd, -rw / 2, rd); foreach (float s in new[] { -1f, 1f }) g.Box("Wallpaper", b, s * (rw / 2 + .05f), rh / 2, rd / 2, .1f, rh, rd, K(1, 1, 1), .6f, false); g.Box("Wallpaper", b, 0, rh / 2, rd + .05f, rw, rh, .1f, K(1, 1, 1), .6f, false); Trim(b.At(0, 0, rd), rw, rh, wood, gold); foreach (float s in new[] { -1f, 1f }) Drape(b.At(s * 1.32f, 0, rd - .08f), .8f, 2.75f, .11f, 4); g.Lathe("Carpet", b.At(0, .012f, .9f), 28, K(.62f, .13f, .28f), false, .82f, .004f, 0, .005f); g.Lathe("Carpet", b.At(0, .013f, .9f), 28, K(.90f, .72f, .42f), false, .74f, .005f, .64f, .0055f); g.Lamp(b.Pt(V(0, 2.5f, .7f)), 2.6f, 2.3f, 2.3f, 4.5f); g.Lamp(b.Pt(V(0, 1.2f, .25f)), 1.1f, .9f, 1.2f, 3f); g.Lamp(b.Pt(V(0, 2.5f, 2.9f)), 2.2f, 1.9f, 1.9f, 4.5f);
            // cabinet: two fat pillars, a stepped top and a foot, all bolted together
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (X + .36f); g.Box("Machine", f, x, 1.34f, -deep / 2, .62f, 2.68f, deep, shell, .5f, true, true); g.Box("Metal", f, s * (X + .055f), y0 + h / 2, -deep - .006f, .030f, h + .02f, .030f, gold, .6f, false);
                for (int i = 0; i < 9; i++) g.Bar("Gloss", f, V(s * (X + .640f), .30f + i * .26f, -deep + .01f), V(s * (X + .640f), .48f + i * .26f, -deep + .01f), .024f, shell * (i % 2 == 0 ? 1.5f : 1.2f), 7); foreach (float y in new[] { .16f, 2.60f }) { g.Box("Metal", f, x, y, -deep / 2 - .012f, .66f, .055f, deep + .03f, gold, .8f, false); for (int i = 0; i < 4; i++) g.Lathe("Metal", f.At(x - .24f + i * .16f, y, -deep - .027f, 0, -90), 6, steel, false, .014f, 0, .013f, .007f, .006f, .009f, 0, .009f); }
                // light bar beside the glass
                g.Box("Metal", f, s * (X + .135f), y0 + h / 2, -deep - .012f, .090f, h - .10f, .024f, dark * 1.6f, .6f, false); g.Lathe("Glow", f.At(s * (X + .135f), y0 + .10f, -deep - .030f), 9, K(1f, .88f, .78f, 1.15f), false, 0, 0, .022f, .01f, .022f, h - .21f, 0, h - .20f); for (int i = 0; i < 5; i++) g.Lathe("Metal", f.At(s * (X + .135f), y0 + .16f + i * (h - .34f) / 4, -deep - .030f), 9, gold, false, .026f, -.012f, .028f, 0, .026f, .012f);
                g.Lamp(f.Pt(V(s * (X + .10f), 1.5f, -deep - .55f)), .95f, .78f, .72f, 3.4f);
            }
            g.Box("Machine", f, 0, 2.72f, -deep / 2, w + 1.34f, .30f, deep + .05f, shell * .9f, .5f, true, true); g.Box("Machine", f, 0, 2.95f, -deep / 2, w + .74f, .18f, deep, shell * 1.15f, .6f, false); g.Box("Machine", f, 0, 3.09f, -deep / 2, w * .72f, .12f, deep - .06f, shell * 1.35f, .6f, false); foreach (float y in new[] { 2.575f, 2.865f, 3.035f }) g.Box("Metal", f, 0, y, -deep / 2 - .02f, y < 2.8f ? w + 1.36f : y < 3 ? w + .78f : w * .74f, .020f, deep + .035f, gold, .8f, false); g.Box("Machine", f, 0, y0 / 2, -deep / 2 - .06f, w + 1.34f, y0, deep + .12f, shell * .8f, .5f, true, true); g.Box("Metal", f, 0, y0 + .004f, -deep / 2 - .06f, w + 1.36f, .014f, deep + .14f, gold, .8f, false); g.Box("Metal", f, 0, y0 + h + .035f, -deep - .006f, w + .14f, .030f, .030f, gold, .8f, false); g.ColBox(f, 0, y0 + h / 2, -deep + .10f, w, h, .04f);
            Neon(f.At(0, 2.72f, -deep - .055f), "TRY IT ON", .150f, Cyan, Glow.On, false, null, .6f, 2.2f);
            // row of show bulbs along the crown
            for (int i = 0; i < 15; i++) { Xf q = f.At(-1.2f + i * .1714f, 2.95f, -deep - .004f, 0, -90); g.Lathe("Metal", q, 9, gold, false, .030f, 0, .026f, .012f); g.Ball(i % 2 == 0 ? "NeonFlicker" : "Glow", q.At(0, .026f, 0), .024f, .024f, .024f, K(1f, .80f, .50f, 1.05f), 8, false); }
            // left pillar: gauges, valves and pipes
            Xf l = f.At(-(X + .42f), 0, -deep); float[] gy = { 2.18f, 1.80f }; for (int i = 0; i < 2; i++) { Xf q = l.At(0, gy[i], 0, 0, -90); float r = i == 0 ? .135f : .105f; g.Lathe("Metal", q, 24, gold, false, r, 0, r, .026f, r * .90f, .036f, r * .86f, .026f); g.Lathe("Gloss", q, 24, K(.95f, .90f, .78f), false, r * .88f, .018f, 0, .019f); for (int k = 0; k <= 10; k++) { float a = (-140 + k * 28) * .0174533f; g.Box("Gloss", q.At(Mathf.Sin(a) * r * .74f, .0205f, -Mathf.Cos(a) * r * .74f, a * 57.2958f * -1f), 0, 0, 0, .004f, .001f, k % 5 == 0 ? .024f : .013f, k > 7 ? K(.85f, .14f, .10f) : dark, 9, false); } float n = (i == 0 ? 52 : -38) * .0174533f; g.Bar("Gloss", q, V(-Mathf.Sin(n) * r * .15f, .024f, Mathf.Cos(n) * r * .15f), V(Mathf.Sin(n) * r * .68f, .024f, -Mathf.Cos(n) * r * .68f), .0045f, K(.85f, .14f, .10f), 5); g.Lathe("Metal", q, 9, gold, false, .013f, .020f, .012f, .032f, 0, .034f); }
            foreach (float s in new[] { -1f, 1f }) g.Tube("Metal", l, new[] { V(s * .055f, 1.70f, -.022f), V(s * .055f, 1.52f, -.034f), V(s * .16f, 1.44f, -.034f), V(s * .16f, .80f, -.034f), V(s * .06f, .70f, -.034f), V(s * .06f, .40f, -.022f) }, .021f, s > 0 ? gold : K(.80f, .46f, .30f), 9); foreach (float y in new[] { 1.30f, .92f }) foreach (float s in new[] { -1f, 1f }) g.Lathe("Metal", l.At(s * .16f, y - .02f, -.034f), 10, steel, false, .022f, 0, .031f, .004f, .031f, .036f, .022f, .040f);
            for (int i = 0; i < 2; i++) { Xf q = l.At(i == 0 ? -.16f : .16f, 1.12f, -.060f, 0, -90); g.Tube("Metal", q, RingOf(.052f), .0085f, K(.82f, .16f, .14f), 6); for (int k = 0; k < 3; k++) { float a = k * 1.0472f; g.Bar("Metal", q, V(.052f * Mathf.Cos(a), 0, .052f * Mathf.Sin(a)), V(-.052f * Mathf.Cos(a), 0, -.052f * Mathf.Sin(a)), .0060f, K(.82f, .16f, .14f), 5); } g.Bar("Metal", q, V(0, -.03f, 0), V(0, .012f, 0), .011f, gold, 7); }
            for (int i = 0; i < 6; i++) { Xf q = l.At(-.125f + (i % 3) * .125f, .56f - (i / 3) * .115f, 0, 0, -90); g.Lathe("Metal", q, 12, gold, false, .034f, 0, .033f, .010f, .026f, .012f); g.Lathe("Glow", q, 12, i % 3 == 0 ? K(1f, .25f, .40f, .9f) : i % 3 == 1 ? K(1f, .75f, .25f, .9f) : K(.25f, .85f, 1f, .9f), false, .025f, .010f, .020f, .022f, 0, .026f); }
            // right pillar: a coil in a glass tube, and an arm that carries the touch screen
            Xf p = f.At(X + .42f, 0, -deep); g.Lathe("Metal", p.At(0, 1.56f, -.07f), 16, gold, false, 0, -.05f, .060f, -.05f, .092f, -.02f, .092f, .020f, .078f, .032f); g.Lathe("Metal", p.At(0, 2.34f, -.07f), 16, gold, false, .078f, -.032f, .092f, -.020f, .092f, .02f, .055f, .06f, .018f, .08f, 0, .10f); var coil = new List<Vector3>(); for (int i = 0; i <= 66; i++) { float a = i * .62f; coil.Add(V(.040f * Mathf.Cos(a), 1.60f + i * .0106f, -.07f + .040f * Mathf.Sin(a))); } g.Tube("Glow", p, coil.ToArray(), .0075f, K(1f, .30f, .75f, 1.1f), 5); g.Bar("Metal", p, V(0, 1.58f, -.07f), V(0, 2.32f, -.07f), .010f, steel, 6); g.Lathe("Glass", p.At(0, 0, -.07f), 16, K(.88f, .84f, 1f), false, .076f, 1.59f, .076f, 2.31f); g.Lamp(p.Pt(V(0, 1.95f, -.45f)), .55f, .14f, .40f, 2.2f);
            panel = f.At(2.18f, 1.02f, -1.10f, 38, 12); Xf t = panel; Vector3 arm = f.Inv(t.Pt(V(0, -.20f, .12f))); g.Tube("Gloss", f, new[] { V(X + .42f, .34f, -deep + .01f), V(X + .46f, .22f, -deep - .14f), V(X + .62f, .035f, -deep - .26f), V(arm.x - .28f, .022f, arm.z + .10f), V(arm.x - .06f, .06f, arm.z + .06f), V(arm.x - .02f, .24f, arm.z + .06f) }, .016f, K(.80f, .30f, .20f), 7); g.Lathe("Metal", f.At(X + .42f, .34f, -deep, 0, -90), 12, gold, false, .045f, 0, .045f, .014f, .024f, .022f, .020f, .05f);
            g.Lathe("Metal", f.At(arm.x, 0, arm.z + .06f), 24, steel * .8f, true, .27f, 0, .27f, .018f, .235f, .030f, .17f, .040f, .080f, .075f, .055f, .13f, .046f, .30f, .060f, .33f, .060f, .37f, .044f, .40f, .044f, arm.y); for (int i = 0; i < 10; i++) { float an = i * .62832f; g.Bar("Metal", f.At(arm.x, 0, arm.z + .06f), V(.052f * Mathf.Cos(an), .14f, .052f * Mathf.Sin(an)), V(.047f * Mathf.Cos(an), .31f, .047f * Mathf.Sin(an)), .007f, steel * .6f, 5); } g.Ball("Metal", f.At(arm.x, arm.y, arm.z + .05f), .085f, .085f, .085f, steel, 12, false);
            // screen housing: a plain grey box with a sunk black screen and room for the buttons
            Vector4 grey = K(.42f, .43f, .45f); Clay.Place(g, "Plastic", Clay.Keep("console", () => Clay.Wrap(q => Clay.Box(q, V(0, 0, .075f), .835f, .515f, .062f, .022f), (q, n, o) => K(1, 1, 1), V(-.92f, -.60f, -.07f), V(.92f, .60f, .22f), .030f, .5f, .03f)), t, 1, grey); g.Box("Plastic", t, -.225f, 0, .0085f, 1.13f, .96f, .016f, grey * .55f, 9, false); g.Box("Gloss", t, -.225f, 0, .0030f, 1.09f, .92f, .008f, K(.012f, .014f, .014f), 9, false); foreach (float x in new[] { -.80f, .80f }) foreach (float y in new[] { -.485f, .485f }) { g.Lathe("Metal", t.At(x, y, .013f, 0, -90), 8, steel, false, .013f, 0, .011f, .005f, 0, .006f); g.Box("Gloss", t.At(x, y, .0065f, 0, 0, x * 60), 0, 0, 0, .016f, .003f, .002f, K(.1f, .1f, .1f), 9, false); } g.ColBox(t, 0, 0, .075f, 1.66f, 1.02f, .05f); g.Lamp(t.Pt(V(0, 0, -.5f)), .30f, .28f, .55f, 2.2f);
        }
        static Vector3[] RingOf(float r) { var v = new Vector3[19]; for (int i = 0; i < 19; i++) v[i] = V(r * Mathf.Cos(i * .349066f), 0, r * Mathf.Sin(i * .349066f)); return v; }
        void Plaque(Xf w, string text, float width, Vector4 col)
        { g.Box("Gloss", w, 0, 0, -.03f, width, .62f, .06f, K(.09f, .075f, .11f), .8f, false); foreach (float y in new[] { -1f, 1f }) g.Box("Metal", w, 0, y * .30f, -.062f, width - .04f, .016f, .012f, K(.92f, .70f, .30f), 9, false); foreach (float x in new[] { -1f, 1f }) g.Box("Metal", w, x * (width / 2 - .028f), 0, -.062f, .016f, .60f, .012f, K(.92f, .70f, .30f), 9, false); Neon(w.At(0, 0, -.062f), text, .29f, col, Glow.On, false, null, .6f, width - .3f); }

        /// <summary>Flat round rug made of coloured wedges and rings.</summary>
        void Sun(Xf f, float R, float y)
        {
            Vector4[] c = { K(.62f, .13f, .28f), K(.90f, .72f, .42f), K(.20f, .30f, .46f), K(.90f, .72f, .42f) }; const int n = 32;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2831853f / n, b = (i + 1) * 6.2831853f / n; float[] rr = { .001f, .13f, .20f, .27f, 1.45f, 1.62f, 2.05f, R }; Vector4[] rc = { K(.90f, .72f, .42f), K(.12f, .10f, .15f), K(.90f, .72f, .42f), c[i % 4], K(.12f, .10f, .15f), i % 2 == 0 ? K(.20f, .30f, .46f) : K(.62f, .13f, .28f), K(.88f, .70f, .40f) };
                for (int k = 0; k < 7; k++) { float r0 = rr[k], r1 = k == 3 && i % 4 == 0 ? 1.62f : rr[k + 1]; Vector3 p0 = V(r0 * Mathf.Cos(a), y + k * .0006f, r0 * Mathf.Sin(a)), p1 = V(r1 * Mathf.Cos(a), y + k * .0006f, r1 * Mathf.Sin(a)), p2 = V(r1 * Mathf.Cos(b), y + k * .0006f, r1 * Mathf.Sin(b)), p3 = V(r0 * Mathf.Cos(b), y + k * .0006f, r0 * Mathf.Sin(b)); g.Quad("Carpet", f.Pt(p0), f.Pt(p1), f.Pt(p2), f.Pt(p3), f.y, new Vector2(p0.x, p0.z) * .25f, new Vector2(p1.x, p1.z) * .25f, new Vector2(p2.x, p2.z) * .25f, new Vector2(p3.x, p3.z) * .25f, rc[k], .4f); }
            }
        }
        /// <summary>Hanging curtain with folds. f = bottom middle, facing local -z.</summary>
        void Drape(Xf f, float w, float h, float deep, int folds)
        {
            Vector4 c = K(.66f, .07f, .12f); int nx = folds * 6, ny = 8; Func<int, int, Vector3> P = (i, j) => { float t = i / (float)nx * 2 - 1, v = j / (float)ny, y = v * h, pinch = 1 - .42f * Mathf.Exp(-(y - 1.3f) * (y - 1.3f) * 2.2f) * 1f; return V(t * w * .5f * pinch, y, -deep * .5f * (1 + Mathf.Sin(t * folds * 3.1416f + .4f * Mathf.Sin(v * 5))) * (.6f + .4f * pinch)); };
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { Vector3 a = P(i, j), b = P(i + 1, j), d = P(i + 1, j + 1), e = P(i, j + 1), n = Vector3.Cross(e - a, b - a); n = n * ((n.z > 0 ? -1 : 1) / n.magnitude); float sh = .55f + .45f * Mathf.Clamp01(-a.z / deep); g.Quad("Velvet", f.Pt(a), f.Pt(b), f.Pt(d), f.Pt(e), f.Dir(n), new Vector2(i * .1f, j), new Vector2(i * .1f + .1f, j), new Vector2(i * .1f + .1f, j + 1), new Vector2(i * .1f, j + 1), c * sh, 9); }
        }
        /// <summary>Arched, softly lit wall niche behind one item.</summary>
        void Alcove(Xf w, Vector4 col, bool rare)
        {
            const float R = .44f, y0 = .70f, y1 = 1.52f; var arch = new List<Vector3> { V(-R, y0, -.045f) }; for (int i = 0; i <= 14; i++) { float a = (180 - i * 180f / 14) * .0174533f; arch.Add(V(R * Mathf.Cos(a), y1 + R * Mathf.Sin(a), -.045f)); } arch.Add(V(R, y0, -.045f)); arch.Add(arch[0]);
            Vector4 back = rare ? K(.42f, .06f, .12f) : K(.10f + col.x * .16f, .09f + col.y * .16f, .13f + col.z * .18f); Vector3 mid = V(0, 1.35f, -.012f); for (int i = 0; i + 1 < arch.Count; i++) { Vector3 a = V(arch[i].x, arch[i].y, -.012f), b = V(arch[i + 1].x, arch[i + 1].y, -.012f); g.Quad("Velvet", w.Pt(mid), w.Pt(a), w.Pt(b), w.Pt(mid), w.z * -1f, new Vector2(0, 0), new Vector2(a.x, a.y), new Vector2(b.x, b.y), new Vector2(0, 0), back, .35f); }
            g.Tube("Metal", w, arch.ToArray(), .026f, K(.92f, .70f, .30f), 7); var led = new List<Vector3>(); foreach (Vector3 v in arch) led.Add(V(v.x * .89f, v.y < y0 + .01f ? v.y + .05f : (v.y - y1) * .89f + y1, -.022f)); g.Tube("Glow", w, led.ToArray(), .010f, K(col.x, col.y, col.z, .95f), 5);
            // little spotlight
            g.Bar("Metal", w, V(0, 2.18f, 0), V(0, 2.22f, -.36f), .012f, K(.92f, .70f, .30f), 6); g.Lathe("Metal", w.At(0, 2.22f, -.36f, 0, 14), 12, K(.20f, .18f, .20f), false, .050f, -.10f, .044f, 0, .020f, .03f); g.Lathe("Glow", w.At(0, 2.22f, -.36f, 0, 14), 12, K(1f, .90f, .72f, 1.4f), false, 0, -.092f, .046f, -.092f); g.Lamp(w.Pt(V(0, 2.02f, -.40f)), rare ? 2.6f : 2.1f, rare ? 2.0f : 1.85f, rare ? 1.3f : 1.6f, 2.3f);
        }
        /// <summary>Arcade style coin display.</summary>
        void CoinSign(Xf f)
        {
            const float w = 3.7f, h = 1.0f; Vector4 red = K(.70f, .10f, .16f); g.Box("Gloss", f, 0, 0, .02f, w + .22f, h + .22f, .14f, red, .6f, false); foreach (float s in new[] { -1f, 1f }) { g.Box("Metal", f, 0, s * (h / 2 + .012f), -.058f, w + .04f, .028f, .03f, K(.92f, .70f, .30f), 1, false); g.Box("Metal", f, s * (w / 2 + .012f), 0, -.058f, .028f, h, .03f, K(.92f, .70f, .30f), 1, false); }
            g.Card("Led", f.At(0, 0, -.052f), w, h, K(1, 1, 1), new Rect(0, 0, w / .24f, h / .24f), 9);
            // two sets of bulbs that swap, so the frame chases
            for (int i = 0; i < 44; i++) { float t = i / 44f * 2 * (w + h + .24f), W = w + .12f, H = h + .12f; Vector3 p = t < W ? V(-W / 2 + t, H / 2, 0) : t < W + H ? V(W / 2, H / 2 - (t - W), 0) : t < 2 * W + H ? V(W / 2 - (t - W - H), -H / 2, 0) : V(-W / 2, -H / 2 + (t - 2 * W - H), 0); g.Ball(i % 2 == 0 ? "NeonFlicker" : "Neon", f.At(p.x, p.y, -.062f), .024f, .024f, .024f, i % 2 == 0 ? K(1f, .45f, .30f, .95f) : K(1f, .85f, .45f, .95f), 7, false); }
            CosmeticModels.Dots(g, f.At(0, .325f, -.062f), "YOUR COINS", .024f, K(.25f, .85f, 1f, 1.1f));
            // pixel coins either side
            string[] art = { "..####..", ".#oooo#.", "#oo##oo#", "#oo#ooo#", "#oo#ooo#", "#oo##oo#", ".#oooo#.", "..####.." }; foreach (float s in new[] { -1f, 1f }) for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { char c = art[y][x]; if (c == '.') continue; g.Box("Glow", f, s * 1.42f + (x - 3.5f) * .052f, -.10f + (3.5f - y) * .052f, -.062f, .046f, .046f, .016f, c == '#' ? K(.85f, .42f, .06f, .8f) : K(1f, .80f, .20f, 1.2f), 9, false, false, "Z"); }
            for (int i = 0; i < 22; i++) if (i % 3 != 2) g.Box("Glow", f, -.50f * 2.1f + i * .10f, -.425f, -.060f, .044f, .022f, .014f, i % 2 == 0 ? K(1f, .25f, .62f, .9f) : K(.45f, .30f, 1f, .9f), 9, false, false, "Z"); g.Lamp(f.Pt(V(0, -.2f, -.9f)), .9f, .62f, .25f, 4.5f); coinCounter = f.At(0, -.095f, -.064f);
        }
        /// <summary>Empty counter that joins the wall, with room to stand behind it and a gap to walk in.</summary>
        void Desk(Xf s, float W, Vector4 wood, Vector4 gold)
        {
            float x0 = -W / 2, x1 = -2.55f, z = 2.55f; Vector4 top = K(1.0f, .95f, .95f);
            g.Box("Wood", s, (x0 + x1) / 2, .33f, z, x1 - x0, .66f, .46f, wood, .6f, true, true); g.Box("Marble", s, (x0 + x1) / 2 + .04f, .69f, z, x1 - x0 + .12f, .055f, .60f, top, .5f); g.Box("Wood", s, x1 - .23f, .33f, 2.02f, .46f, .66f, .62f, wood, .6f, true, true); g.Box("Marble", s, x1 - .23f, .69f, 1.99f, .60f, .055f, .66f, top, .5f);
            for (float x = x0 + .16f; x < x1; x += .22f) g.Lathe("Wood", s.At(x, .06f, z + .235f), 8, wood * 1.25f, false, .035f, 0, .035f, .58f); for (float q = 1.80f; q < 2.6f; q += .22f) g.Lathe("Wood", s.At(x1 + .005f, .06f, q), 8, wood * 1.25f, false, .035f, 0, .035f, .58f);
            g.Bar("Metal", s, V(x0, .10f, z + .34f), V(x1 + .12f, .10f, z + .34f), .018f, gold, 8, true); g.Box("Glow", s, (x0 + x1) / 2, .645f, z + .262f, x1 - x0 - .1f, .012f, .012f, K(1f, .35f, .72f, 1.1f), 9, false);
            // shelves on the wall behind, with hat boxes and bags
            for (int i = 0; i < 2; i++) { float y = 1.15f + i * .62f; g.Box("Wood", s, -4.35f, y, .56f, 2.7f, .045f, .32f, wood, .6f); foreach (float x in new[] { -5.55f, -3.15f }) g.Tube("Metal", s, new[] { V(x, y - .02f, .68f), V(x, y - .10f, .60f), V(x, y - .20f, .42f) }, .010f, gold, 6); for (int k = 0; k < 5; k++) { if (k != i * 2 + 1) continue; Xf p = s.At(-5.4f + k * .52f, y + .022f, .57f, 180 + g.R(-8, 8)); if ((k + i) % 3 == 1) Bag(p, .24f, k); else HatBoxes(p, 1, .8f, k + i * 3); } }
            g.Box("Carpet", s, -4.4f, .016f, 1.45f, 2.6f, .012f, 1.3f, K(.30f, .24f, .40f), .5f, false);
        }
        void HatBoxes(Xf f, int n, float k = 1, int seed = 0)
        {
            Vector4[] c = { K(.86f, .40f, .55f), K(.24f, .46f, .52f), K(.88f, .72f, .40f), K(.44f, .28f, .56f), K(.80f, .76f, .70f) }; float y = 0;
            for (int i = 0; i < n; i++) { float r = (.21f - i * .032f) * k, h = (.19f - i * .015f) * k; Vector4 a = c[(seed + i * 2) % 5], b = c[(seed + i * 2 + 3) % 5]; Xf p = f.At(i * .018f, y, i * -.012f, i * 34); for (int q = 0; q < 12; q++) { float a0 = q * 30 * .0174533f, a1 = a0 + .5236f; Vector3 u = V(r * Mathf.Cos(a0), 0, r * Mathf.Sin(a0)), v = V(r * Mathf.Cos(a1), 0, r * Mathf.Sin(a1)), up = V(0, h, 0), m = (u + v) * .5f; g.Quad("Paint", p.Pt(u), p.Pt(v), p.Pt(v + up), p.Pt(u + up), p.Dir(m * (1 / m.magnitude)), new Vector2(q * .1f, 0), new Vector2(q * .1f + .1f, 0), new Vector2(q * .1f + .1f, .1f), new Vector2(q * .1f, .1f), q % 2 == 0 ? a : K(.90f, .86f, .78f), 9); } g.Lathe("Paint", p.At(0, h, 0), 20, b, false, r * 1.05f, -.045f * k, r * 1.05f, .012f, r * .98f, .018f, 0, .020f); g.Lathe("Velvet", p.At(0, h, 0), 20, a, false, r * 1.055f, -.030f * k, r * 1.055f, -.008f * k); if (i == n - 1) Clay.Place(g, "Velvet", Clay.Keep("bow", () => Clay.Wrap(Figures.BowShape, (q, t, o) => K(1, 1, 1), V(-.17f, -.19f, -.05f), V(.17f, .09f, .06f), .0105f, .3f, .025f)), p.At(0, h + .035f, 0, 20, 78), .62f * k, a); y += h + .02f; }
            if (n > 1) g.ColBox(f, 0, y / 2, 0, .36f, y, .36f);
        }
        void Bag(Xf f, float w, int i) { Vector4 c = i % 2 == 0 ? K(.86f, .42f, .56f) : K(.22f, .42f, .50f); g.Box("Card", f, 0, w * .6f, 0, w, w * 1.2f, w * .42f, c * 1.4f, .5f, false); g.Box("Paint", f, 0, w * .55f, -w * .212f, w * .55f, w * .34f, .002f, K(.93f, .89f, .80f), 9, false); CosmeticModels.TextFit(g, f.At(0, w * .55f, -w * .215f), "R", w * .20f, 1, c, .001f); foreach (float z in new[] { -1f, 1f }) g.Tube("Paint", f, new[] { V(-w * .22f, w * 1.18f, z * w * .16f), V(-w * .16f, w * 1.48f, z * w * .13f), V(w * .16f, w * 1.48f, z * w * .13f), V(w * .22f, w * 1.18f, z * w * .16f) }, .005f, K(.9f, .86f, .76f), 5); }
        void Stand(Xf p, object[] it, bool rare)
        {
            string id = (string)it[0]; int price = (int)it[3]; Vector4 dark = K(.17f, .16f, .20f), edge = rare ? K(.90f, .68f, .22f) : K(.52f, .48f, .60f);
            g.Box("Wood", p, 0, .27f, 0, .54f, .54f, .50f, K(.50f, .34f, .30f), .5f, true, true); g.Box("Marble", p, 0, .555f, 0, .60f, .035f, .56f, K(1, 1, 1), .5f); g.Lathe("Velvet", p.At(0, .572f, 0), 24, rare ? K(.72f, .10f, .18f) : K(.42f, .26f, .60f), false, .225f, 0, .23f, .012f, .215f, .024f, 0, .026f); g.Lathe("Metal", p.At(0, .572f, 0), 24, K(.92f, .70f, .30f), false, .245f, 0, .245f, .008f, .225f, .010f); foreach (float x in new[] { -.262f, .262f }) g.Lathe("Metal", p.At(x, 0, -.245f), 8, K(.92f, .70f, .30f), false, .016f, 0, .016f, .535f);
            // sloped panel: name, price, button
            Xf n = p.At(0, .44f, -.37f, 0, 38); g.Box("Paint", n, 0, 0, .02f, .54f, .36f, .04f, dark, .5f); g.Box("Paint", n, 0, .182f, .015f, .56f, .014f, .06f, edge, 9, false); g.Box("Paint", p, 0, .16f, -.32f, .48f, .32f, .20f, dark, .5f);
            CosmeticModels.TextFit(g, n.At(0, .098f, 0), (string)it[1], .046f, .47f, K(.95f, .93f, .88f), .002f);
            string cost = price.ToString(System.Globalization.CultureInfo.InvariantCulture); float cw; StrokeFont.Lay(cost, 'R', .046f, .05f, out cw); CosmeticModels.TextFit(g, n.At(.03f, .022f, 0), cost, .042f, .3f, K(1f, .80f, .30f), .002f);
            g.Lathe("Glow", n.At(.03f - cw / 2 - .04f, .022f, 0, 0, -90), 14, K(.95f, .72f, .22f, .10f), false, .024f, 0, .024f, .006f, 0, .006f);
            var m = new Item { id = id, name = (string)it[1], slot = (CosmeticSlot)it[2], price = price, button = n.At(0, -.085f, -.018f), left = CosmeticModels.Make(id) }; if (id == "mittens") m.right = CosmeticModels.Make(id, true);
            g.ColBox(m.button, 0, 0, 0, ButtonSize.x, ButtonSize.y, ButtonSize.z);
            Vector3 lo = V(9, 9, 9), hi = V(-9, -9, -9); foreach (Vector3 v in m.left.v) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            Vector3 size = hi - lo; m.middle = (lo + hi) * .5f; m.scale = Mathf.Min(2.4f, .50f / Mathf.Max(size.x, Mathf.Max(size.y, size.z))); m.show = p.At(0, .64f + size.y * m.scale * .5f + .05f, 0, 180); stock.Add(m);
        }

        void Tent(Xf f)
        {
            Vector4 c = K(.72f, .42f, .16f), c2 = K(.55f, .30f, .12f); float w = 1.05f, h = 1.35f, L = 1.1f;
            Vector3 a = V(-w, 0, -L), b = V(-w, 0, L), t = V(0, h, -L), u = V(0, h, L), e = V(w, 0, -L), k = V(w, 0, L);
            foreach (float s in new[] { 1f, -1f }) { Side(f, a, b, u, t, V(-h, w, 0) * s, c); Side(f, e, k, u, t, V(h, w, 0) * s, c); Side(f, b, k, u, u, V(0, 0, 1) * s, c2); }
            Side(f, V(w * .25f, 0, -L), e, t, t, V(0, 0, -1), c2); foreach (float q in new[] { -1f, 1f }) { for (int i = 0; i < 3; i++) { float z = -L + .04f + i * (L - .04f); g.Tube("Cloth", f, new[] { V(q * w * 1.006f, .01f, z), V(q * w * .5f + q * .012f, h * .5f + .008f, z), V(0, h + .012f, z) }, .011f, c * .72f, 5); g.Bar("Metal", f, V(q * w, .04f, z), V(q * (w + .24f), 0, z), .005f, K(.80f, .76f, .66f), 4); g.Bar("Metal", f, V(q * (w + .24f), -.01f, z), V(q * (w + .21f), .09f, z), .007f, Grey, 5); } g.Tube("Cloth", f, new[] { V(q * w, .012f, -L), V(q * w, .012f, L) }, .014f, c * .6f, 5); } g.Tube("Cloth", f, new[] { V(0, h - .06f, -L - .012f), V(w * .13f, h * .5f, -L - .012f), V(w * .25f, .01f, -L - .012f) }, .009f, K(.88f, .80f, .60f), 5); g.Box("Cloth", f.At(.62f, .46f, -.45f, -90, -52), 0, 0, 0, .34f, .24f, .006f, c * 1.25f, 9, false); g.Bar("Metal", f, V(0, 0, -L), V(0, h + .05f, -L), .02f, Grey, 5); g.Bar("Metal", f, V(0, h, -L), V(0, h, L), .02f, Grey, 5);
        }
        void Side(Xf f, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector4 col) { n = n * (1 / n.magnitude); g.Quad("Cloth", f.Pt(a), f.Pt(b), f.Pt(c), f.Pt(d), f.Dir(n), new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 1.6f), new Vector2(0, 1.6f), col, .3f); g.ColQuad(f.Pt(a), f.Pt(b), f.Pt(c), f.Pt(d), f.Dir(n)); }
        void Lantern(Xf f)
        {
            Vector4 c = K(.34f, .52f, .36f), m = K(.75f, .74f, .70f); g.Lathe("Gloss", f, 14, c, true, .125f, 0, .130f, .012f, .130f, .055f, .115f, .080f, .070f, .095f, .066f, .110f); g.Lathe("Glow", f, 12, K(1f, .62f, .26f, 1.5f), false, .030f, .115f, .042f, .16f, .026f, .22f, 0, .26f); g.Lathe("Glass", f, 14, K(1f, .90f, .75f), false, .072f, .110f, .090f, .17f, .088f, .25f, .066f, .305f); for (int i = 0; i < 4; i++) { float a = i * 1.5708f + .4f; g.Tube("Metal", f, new[] { V(.085f * Mathf.Cos(a), .10f, .085f * Mathf.Sin(a)), V(.104f * Mathf.Cos(a), .20f, .104f * Mathf.Sin(a)), V(.080f * Mathf.Cos(a), .31f, .080f * Mathf.Sin(a)) }, .0045f, m, 5); }
            g.Lathe("Gloss", f, 14, c, false, .085f, .300f, .100f, .312f, .092f, .335f, .050f, .365f, .050f, .385f, .030f, .398f, 0, .400f); g.Tube("Metal", f, new[] { V(-.095f, .315f, 0), V(-.110f, .40f, .01f), V(-.06f, .475f, .02f), V(.06f, .475f, .02f), V(.110f, .40f, .01f), V(.095f, .315f, 0) }, .0050f, m, 6); g.Lathe("Metal", f.At(.128f, .040f, 0, 0, 0, -90), 9, m, false, .008f, 0, .008f, .016f, .018f, .018f, .018f, .028f, 0, .030f);
        }

        /// <summary>The room code computer: desk, chunky old monitor and a keyboard with big keys for gorilla hands.</summary>
        void Computer(Xf f)
        {
            Vector4 beige = K(.80f, .75f, .62f), dk = K(.16f, .16f, .15f);
            g.Box("Wood", f, 0, .47f, -.18f, 2.1f, .07f, 1.05f, K(.95f, .85f, .75f), .4f, true, true); foreach (float x in new[] { -.98f, .98f }) g.Box("Wood", f, x, .22f, -.18f, .07f, .44f, 1.0f, K(.85f, .75f, .65f), .5f); g.Box("Wood", f, 0, .30f, .28f, 1.9f, .28f, .04f, K(.8f, .7f, .6f));
            Xf m = f.At(0, 1.09f, .05f, 0, 7); float fw = 1.34f, fh = .92f;
            g.Box("Paint", m, 0, 0, .10f, fw, fh, .26f, beige, .5f, true, true, ""); g.Box("Paint", m, 0, 0, .28f, fw * .72f, fh * .72f, .16f, beige, .5f);
            foreach (float s in new[] { -1f, 1f }) { g.Box("Paint", m, s * (screenW / 2 + .06f), .02f, -.05f, .12f, screenH + .16f, .08f, beige, .5f, false); g.Box("Paint", m, 0, .02f + s * (screenH / 2 + .05f), -.05f, screenW, .10f, .08f, beige, .5f, false); }
            g.Box("Paint", f, 0, .57f, .10f, .6f, .14f, .4f, beige); g.Box("Glow", m, .55f, -.40f, -.095f, .03f, .03f, .02f, K(.3f, 1f, .35f, 1.5f), 1, false);
            screen = m.At(0, .02f, -.036f); g.Lamp(m.Pt(V(0, 0, -.55f)), .18f, .80f, .30f, 3.4f);
            // keyboard
            Xf k = f.At(0, .64f, -.46f, 0, -24); g.Box("Paint", k, 0, -.045f, 0, 1.34f, .07f, .54f, beige, .5f);
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" }; float p = .108f, s0 = .094f;
            for (int r = 0; r < rows.Length; r++) for (int i = 0; i < rows[r].Length; i++) { float x = (i - 4.5f) * p + r * .012f - .06f, z = (1.5f - r) * p + .0f; Key(k, x, z, s0, s0, rows[r][i].ToString(), K(.86f, .82f, .70f), dk); }
            Key(k, .600f, 1.5f * p, .10f, s0, "DEL", K(.70f, .26f, .20f), Cream); Key(k, .555f, -1.0f * p + .0f, .19f, .20f, "JOIN", K(.24f, .52f, .28f), Cream);
            g.Card("Decal", f.At(-.80f, .72f, .26f, -6, 0, 5), .28f, .36f, K(1, 1, 1), MallTextures.Cell(10)); g.Lathe("Paint", f.At(.86f, .505f, -.45f), 10, K(.7f, .3f, .25f), false, .045f, 0, .05f, .11f, .042f, .11f, .04f, .02f);
            Neon(f.At(0, 1.84f, .40f), "ROOM CODE", .15f, Green, Glow.On, false, null, .35f); Cable(f.At(.9f, .9f, .3f), .7f);
            g.Lathe("Paint", f.At(-1.25f, 0, -.95f, 0), 12, dk, true, .24f, 0, .24f, .03f, .03f, .06f, .03f, .42f, .22f, .44f, .22f, .50f, .01f, .51f);
        }
        void Key(Xf k, float x, float z, float w, float h, string label, Vector4 cap, Vector4 ink)
        {
            g.Box("Paint", k, x, .012f, z, w, .05f, h, cap, 1, false, false, "y"); float th = label.Length == 1 ? .058f : w * .20f;
            g.Text("Paint", k.At(x, .0375f, z, 0, 90), label, th, ink, .002f); keys.Add(new KeyInfo { label = label, f = k.At(x, .02f, z), size = V(w * .92f, .07f, h * .92f) });
        }

        // ------------------------------------------------------------ other shops
        void Clothes(Xf d, float w, float dep)
        {
            string shell = g.zone; g.zone = shell + "_F";
            g.Lamp(d.Pt(V(-1.5f, 3.1f, 4.5f)), .9f, 1.2f, .95f, 9, true); g.Lamp(d.Pt(V(1.0f, 3.0f, 3.0f)), .42f, .50f, .50f, 8); Tube(d.At(-1.5f, 3.5f, 4.5f, 90), true, false); Tube(d.At(1.8f, 3.5f, 4.5f, 90), false, true);
            for (int i = 0; i < 2; i++) Rack(d.At(-1.9f + i * 3.4f, 0, 3.5f + i * 1.2f, g.R(-14, 14)));
            Figures.Mannequin(g, d.At(-2.7f, .3f, 1.0f, 12), 0); Figures.Mannequin(g, d.At(2.6f, .3f, 1.0f, -20), 3); Figures.Mannequin(g, d.At(.6f, 0, 7.0f, -4), 5); Figures.Mannequin(g, d.At(-.9f, .22f, 2.0f, 70, 0, 86), 1, true);
            foreach (float s in new[] { -1f, 1f }) g.Box("Wood", d, s * 2.6f, .15f, 1.0f, 1.8f, .3f, 1.1f, K(.8f, .8f, .8f), .6f); Counter(d.At(-1.9f, 0, 7.0f)); Shelf(d.At(2.6f, 0, dep - .28f), 2.4f, "clothes"); g.zone = shell; Papers(d.At(0, .012f, 4), 5, 3.2f); Art(d.At(1.0f, 2.3f, dep - .012f), 2.2f);
        }

        void Toys(Xf d, float w, float dep)
        {
            string shell = g.zone; g.zone = shell + "_F";
            g.Lamp(d.Pt(V(0, 2.6f, 5.6f)), 1.5f, .42f, .30f, 8); g.Lamp(d.Pt(V(0, 2.9f, 2.2f)), .55f, .52f, .48f, 7); g.Box("Glow", d, 0, 3.05f, dep - .06f, .5f, .12f, .06f, K(1f, .15f, .10f, 1.3f), 1, false);
            Shelf(d.At(-1.9f, 0, 3.4f, 90), 3.0f, "toys", true, 1); Shelf(d.At(-2.3f, 0, dep - .28f), 2.4f, "toys"); Shelf(d.At(2.3f, 0, dep - .28f), 2.4f, "toys");
            Figures.Bear(g, d.At(0, 0, 6.6f, 0), 1.9f, 0); Figures.Bear(g, d.At(-.9f, 0, 1.6f, 30), .62f, 1); Figures.Bear(g, d.At(2.9f, 0, 1.2f, -40), .66f, 2); Figures.Bear(g, d.At(.7f, .14f, 3.2f, 70, 0, 85), .55f, 3);
            for (int i = 0; i < 4; i++) { Vector3 p = V(g.R(-1, 3), .13f, g.R(.8f, 6)); Props.Beach(g, d.At(p.x, p.y, p.z, g.R(0, 360), g.R(0, 70)), .13f, i % 3 == 0 ? K(.82f, .2f, .16f) : i % 3 == 1 ? K(.20f, .56f, .42f) : K(.16f, .42f, .66f)); }
            for (int i = 0; i < 6; i++) { float s = .16f; Props.Block(g, d.At(g.R(.3f, 1.6f), 0, g.R(4.2f, 5.2f), g.R(0, 90)), s, "ROARILATOYSB"[i], Hue(i)); } g.zone = shell; Papers(d.At(0, .012f, 4), 8, 3);
        }

        void Rack(Xf f) { Props.Rack(g, f); }

        void Shelf(Xf f, float w, string store, bool back = false, int aisle = 0) { Props.Shelf(g, f, w, store, back, aisle); }

        void Counter(Xf f) { Props.Counter(g, f); }

        void Arcade(Xf f, int i, bool on) { Props.Arcade(g, f, i, on); }

        static string Goods(string sign) { switch (sign) { case "PETS": return "pets"; case "PHARMACY": return "medicine"; case "GROCERY": return "food"; case "SPORTS": return "sport"; case "VIDEO": return "video"; case "TV & RADIO": return "radio"; case "BOOKS": return "books"; case "GIFTS": return "gifts"; case "POSTERS": return "posters"; default: return "food"; } }
        void Shop(Xf d, float w, int kind, Sign sign, Glow state)
        {
            string goods = Goods(sign.text);
            const float dep = 7, oh = 3.0f; float h = 3.4f;
            // front frame and sign
            foreach (float s in new[] { -1f, 1f }) { g.Box("Brick", d, s * (w / 2 - .15f), WH / 2, .2f, .3f, WH, .4f, K(.95f, .92f, .9f), .8f, true, true); g.Box("Brick", d, s * (w / 2 - .02f), 1.4f, -.06f, .28f, 2.8f, .12f, K(.9f, .88f, .86f), .8f, false); }
            g.Box("Paint", d, 0, (oh + WH) / 2, .2f, w - .6f, WH - oh, .4f, K(.40f, .39f, .37f), .9f, true, true); g.Box("Paint", d, 0, oh + .62f, -.10f, w - .9f, .85f, .2f, K(.14f, .14f, .16f), 1); Put(d.At(0, oh + .62f, -.2f), sign, .36f, state, w - 1.6f);
            if (kind == 0) { g.Box("Shutter", d, 0, oh / 2, .18f, w - .6f, oh, .08f, K(.9f, .92f, .95f), .7f, true, true); if (g.Chance(.35f)) Art(d.At(g.R(-1.2f, 1.2f), 1.5f, .13f), g.R(2.3f, 3.2f)); return; }
            Room(d, w - .2f, dep, h, kind == 2 ? "Carpet" : kind == 4 ? "Wood" : "Floor", kind == 2 ? K(.62f, .34f, .30f) : K(.85f, .83f, .8f), kind == 5 ? "Tile" : "Plaster", kind == 2 ? K(.60f, .56f, .46f) : kind == 3 ? K(.85f, .70f, .55f) : K(.75f, .82f, .78f));
            // half shutter or broken window
            if (kind == 1 || kind == 5) g.Box("Shutter", d.At(0, 2.45f, .2f, 0, 0, 5), 0, 0, 0, w - .7f, 1.0f, .08f, K(.9f, .9f, .95f), .7f, true, true);
            else foreach (float s in new[] { -1f, 1f }) { float ww = w / 2 - 1.35f, x = s * (1.05f + ww / 2); g.Box("Paint", d, x, .20f, .2f, ww, .40f, .16f, Dark, 1); g.Box("Metal", d, s * 1.05f, oh / 2, .2f, .08f, oh, .12f, Dark); if (s > 0 || kind != 2) g.Card("Glass", d.At(x, 1.68f, .2f), ww, 2.56f, K(.7f, .8f, .8f), new Rect(0, 0, 1, 1)); if (s > 0) g.ColBox(d, x, 1.68f, .2f, ww, 2.56f, .04f); }
            Shards(d, w - 1);
            string shell = g.zone; g.zone = shell + "_F";
            switch (kind)
            {
                case 1: Shelf(d.At(-1.0f, 0, 3.7f, 90), 3.2f, goods, true, 1); Tube(d.At(.2f, 3.3f, 4.6f, 90), true, false); g.Lamp(d.Pt(V(.2f, 3.0f, 4.6f)), .62f, .74f, .70f, 7, true); Shelf(d.At(.3f, 0, dep - .28f), 3.6f, goods); Counter(d.At(2.2f, 0, 1.8f, 90)); Boxes(d.At(-2.7f, 0, 6.0f), 2); break;
                case 2: ArcadeRoom(d, w, dep); break;
                case 3: Counter(d.At(0, 0, 4.6f)); Counter(d.At(-2.25f, 0, 4.6f)); Kitchen(d, w, dep, sign.text); Table(d.At(-1.6f, 0, 2.2f, 10), false); Table(d.At(1.7f, 0, 2.3f, -30), true); g.Lamp(d.Pt(V(1.2f, 2.8f, 5.6f)), .85f, .9f, .7f, 6.5f, true); Tube(d.At(1.2f, 3.3f, 5.6f, 90), true, false); break;
                case 4: Shelf(d.At(.7f, 0, 3.9f, 90), 3.2f, goods, true, 1); Shelf(d.At(-w / 2 + .4f, 0, 3.8f, -90), 3.4f, goods); Props.Spill(g, d, goods, 3); Tube(d.At(1.0f, 3.3f, 3.6f, 90), true, false); g.Lamp(d.Pt(V(1.0f, 3.0f, 3.6f)), .82f, .66f, .46f, 7, true); break;
                case 5: for (int i = 0; i < 6; i++) { Xf t = d.At(-2.3f + (i % 3) * 1.1f, .270f + (i / 3) * .646f, dep - .5f, g.R(-3, 3)); Tv(t, i == 4 ? 2 : i == 1 ? 3 : 0, i, i > 2); } Counter(d.At(1.8f, 0, 3.2f, 90)); Shelf(d.At(w / 2 - .4f, 0, 5.4f, 90), 2.4f, goods); g.Box("Wood", d, -1.2f, .15f, dep - .5f, 3.6f, .3f, .8f, Grey); g.Lamp(d.Pt(V(-1.2f, 1.4f, dep - 1.4f)), .42f, .52f, .62f, 6.5f); break;
            }
            g.zone = shell; Papers(d.At(0, .012f, 3.5f), 4, 2.8f); if (kind != 2 && g.Chance(.4f)) Art(d.At(g.R(-1, 1), 2.45f, dep - .012f), 2.1f);
        }

        /// <summary>An old arcade: a few real looking cabinets, an air hockey table, a change machine and stools, most of it switched off.</summary>
        void ArcadeRoom(Xf d, float w, float dep)
        {
            float L = -w / 2 + .62f, R = w / 2 - .62f; Arcade(d.At(L, 0, 1.55f, -90), 0, false); Arcade(d.At(L, 0, 2.42f, -90), 1, true); Arcade(d.At(L, 0, 4.7f, -86), 2, false); Arcade(d.At(R, 0, 3.0f, 90), 3, false); Arcade(d.At(R, 0, 3.87f, 90), 0, true); Arcade(d.At(-1.5f, .38f, 5.95f, 24, -88), 1, false);
            foreach (float x in new[] { -1f, 1f }) { g.Box("Wood", d, x * (w / 2 - .115f), .50f, dep / 2 + .2f, .03f, 1.0f, dep - .5f, K(.52f, .34f, .26f), .7f, false); g.Box("Wood", d, x * (w / 2 - .125f), 1.01f, dep / 2 + .2f, .05f, .04f, dep - .5f, K(.36f, .24f, .19f), .7f, false); } g.Box("Wood", d, 0, .50f, dep - .015f, w - .3f, 1.0f, .03f, K(.52f, .34f, .26f), .7f, false); g.Box("Wood", d, 0, 1.01f, dep - .025f, w - .3f, .04f, .05f, K(.36f, .24f, .19f), .7f, false);
            Props.AirHockey(g, d.At(.35f, 0, 4.1f, 8)); Props.ChangeMachine(g, d.At(1.3f, 0, dep - .32f)); Props.Stool(g, d.At(-1.75f, 0, 2.55f)); Props.Stool(g, d.At(1.65f, .20f, 5.35f, 50, 0, 90));
            Tube(d.At(.3f, 3.3f, 4.0f, 90), true, false); g.Lamp(d.Pt(V(.3f, 3.0f, 4.0f)), 1.25f, .98f, .66f, 7f, true); g.Lamp(d.Pt(V(L + .9f, 1.3f, 2.42f)), .22f, .34f, .40f, 2.8f); g.Lamp(d.Pt(V(R - .9f, 1.3f, 3.87f)), .28f, .36f, .26f, 2.8f); g.Lamp(d.Pt(V(0, 2.4f, 1.4f)), .30f, .24f, .18f, 5);
        }
        /// <summary>Food counter: lit menu board, extractor hood, ovens, hanging pans and shelves of tins.</summary>
        void Kitchen(Xf d, float w, float dep, string sign)
        {
            string[] menu = sign == "PIZZA" ? new[] { "CHEESE SLICE", "3", "PEPPERONI", "4", "GARLIC BREAD", "2", "ROOT BEER", "1", "WHOLE PIE", "12", "MEATBALLS", "5" } : sign == "NOODLES" ? new[] { "BEEF RAMEN", "6", "FRIED RICE", "5", "DUMPLINGS", "4", "MISO SOUP", "2", "GREEN TEA", "1", "SPRING ROLL", "3" } : new[] { "BURGER", "4", "DOUBLE", "6", "FRIES", "2", "MILKSHAKE", "3", "HOT DOG", "3", "ONION RINGS", "2" };
            Vector4 steel = K(.70f, .71f, .73f), red = K(.72f, .18f, .14f), gold = K(.92f, .70f, .30f); float W = w - 1.2f; g.Box("Gloss", d, 0, 2.72f, 4.5f, W, .84f, .12f, red, .8f, false); foreach (float y in new[] { -1f, 1f }) g.Box("Metal", d, 0, 2.72f + y * .42f, 4.45f, W + .04f, .025f, .16f, gold, 1, false);
            for (int c = 0; c < 3; c++) { Xf p = d.At((c - 1) * W / 3, 2.72f, 4.435f); float pw = W / 3 - .12f; g.Box("Gloss", p, 0, 0, 0, pw, .70f, .014f, K(.13f, .12f, .12f), 9, false); for (int i = 0; i < 2; i++) { int k = c * 2 + i; float y = .235f - i * .150f; CosmeticModels.TextFit(g, p.At(-pw * .10f, y, -.0080f), menu[k * 2], .070f, pw * .62f, Cream, .001f, "Gloss", .09f); g.Lathe("Gloss", p.At(pw * .39f, y, -.0072f, 0, -90), 14, K(.92f, .70f, .20f), false, .058f, 0, .055f, .004f, 0, .005f); CosmeticModels.TextFit(g, p.At(pw * .39f, y, -.0130f), menu[k * 2 + 1], .062f, .085f, K(.2f, .08f, .06f), .001f, "Gloss", .12f); }
                // picture of the food
                Xf q = p.At(0, -.200f, -.008f); if (sign == "PIZZA") { g.Lathe("Gloss", q.At(0, 0, 0, 0, -90), 18, K(.80f, .54f, .24f), false, .125f, 0, .125f, .010f, .108f, .012f); g.Lathe("Gloss", q.At(0, 0, 0, 0, -90), 18, K(.95f, .76f, .30f), false, .110f, .011f, 0, .012f); for (int i = 0; i < 8; i++) { float a = i * 2.4f, r = .085f * Mathf.Sqrt((i + .6f) / 8); g.Lathe("Gloss", q.At(r * Mathf.Cos(a), r * Mathf.Sin(a), -.012f, 0, -90), 9, K(.74f, .18f, .12f), false, .020f, 0, .017f, .003f, 0, .003f); } } else if (sign == "NOODLES") { for (int i = 0; i < 7; i++) g.Box("Gloss", q, 0, .035f - i * .021f, -.004f, .30f - i * i * .0042f, .0215f, .006f, i % 3 == 1 ? K(.92f, .88f, .80f) : K(.75f, .20f, .16f), 9, false); for (int i = 0; i < 9; i++) g.Lathe("Gloss", q.At(-.11f + i * .0275f, .050f + .010f * (i % 2), -.003f, 0, -90), 9, i % 3 == 2 ? K(.40f, .62f, .28f) : K(.95f, .80f, .42f), false, .022f, 0, .014f, .004f, .010f, .001f); foreach (float x in new[] { .05f, .075f }) g.Bar("Gloss", q, V(x, .05f, -.010f), V(x + .09f, .125f, -.010f), .0045f, K(.55f, .32f, .18f), 5); } else { Vector4[] lay = { K(.84f, .56f, .26f), K(.42f, .24f, .14f), K(.95f, .74f, .22f), K(.45f, .66f, .28f), K(.80f, .24f, .18f) }; float[] ly = { -.075f, -.045f, -.022f, -.006f, .010f }, lh = { .034f, .028f, .014f, .016f, .014f }, lw = { .22f, .235f, .24f, .25f, .225f }; for (int i = 0; i < 5; i++) g.Box("Gloss", q, 0, ly[i], -.005f - i * .001f, lw[i], lh[i], .008f, lay[i], 9, false); for (int i = 0; i < 5; i++) g.Box("Gloss", q, 0, .026f + i * .012f, -.007f, .225f - i * i * .0085f, .0125f, .008f, lay[0], 9, false); for (int i = 0; i < 7; i++) g.Box("Gloss", q.At(-.066f + i * .022f, .046f + .012f * (i % 2), -.0118f, 0, 0, i * 40), 0, 0, 0, .009f, .005f, .001f, Cream, 9, false); } }
            // back of the kitchen
            float z = dep - .42f; for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * W / 4, cw = W / 4 - .02f; g.Box("Polish", d, x, .50f, z, cw, .92f, .74f, steel, .8f, true, true); g.Box("Polish", d, x, .97f, z, cw + .02f, .04f, .78f, steel * 1.1f, .8f, false); if (i % 2 == 0) { g.Box("Gloss", d, x, .50f, z - .38f, cw - .22f, .42f, .012f, K(.10f, .10f, .11f), 9, false); foreach (float e in new[] { -1f, 1f }) g.Box("Polish", d, x, .50f + e * .225f, z - .383f, cw - .18f, .024f, .018f, steel, 9, false); g.Bar("Polish", d, V(x - cw * .34f, .80f, z - .42f), V(x + cw * .34f, .80f, z - .42f), .013f, steel, 8); foreach (float e in new[] { -.34f, .34f }) g.Bar("Polish", d, V(x + cw * e, .80f, z - .42f), V(x + cw * e, .80f, z - .37f), .009f, steel, 6); for (int k = 0; k < 4; k++) g.Lathe("Gloss", d.At(x + (k - 1.5f) * .16f, .90f, z - .371f, 0, -90), 10, K(.12f, .12f, .13f), false, .026f, 0, .022f, .020f, 0, .021f); for (int k = 0; k < 4; k++) { Xf b = d.At(x + (k % 2 - .5f) * .50f, .992f, z + (k / 2 - .5f) * .34f); for (int r = 1; r < 4; r++) g.Tube("Gloss", b, RingOf(.042f * r), .0075f, K(.13f, .12f, .12f), 5); } if (i == 0) Pot(d.At(x - .25f, 1.0f, z + .17f), .15f, steel); else Pot(d.At(x + .25f, 1.0f, z - .15f), .12f, K(.62f, .20f, .16f)); }
                else foreach (float e in new[] { -1f, 1f }) { g.Box("Polish", d, x + e * cw * .245f, .48f, z - .375f, cw * .46f, .78f, .016f, steel * .92f, 9, false); g.Bar("Polish", d, V(x + e * .035f, .62f, z - .40f), V(x + e * .035f, .78f, z - .40f), .008f, steel, 6); }
            }
            g.Box("Polish", d, 0, 2.02f, z + .02f, W * .62f, .14f, .74f, steel, .8f, false); Vector3 h0 = V(-W * .31f, 2.09f, z - .35f), h1 = V(W * .31f, 2.09f, z - .35f), h2 = V(W * .16f, 2.55f, z + .10f), h3 = V(-W * .16f, 2.55f, z + .10f); Vector3 hn = Vector3.Cross(h3 - h0, h1 - h0); hn = hn * ((hn.z > 0 ? -1 : 1) / hn.magnitude); g.Quad("Polish", d.Pt(h0), d.Pt(h1), d.Pt(h2), d.Pt(h3), d.Dir(hn), Vector2.zero, Vector2.right * 3, new Vector2(2.4f, 1), new Vector2(.6f, 1), steel, .5f); g.Box("Polish", d, 0, 2.95f, z + .24f, W * .32f, .85f, .30f, steel, .8f, false); g.Box("Metal", d, 0, 1.955f, z - .355f, W * .62f, .02f, .02f, gold, 9, false);
            for (int i = 1; i < 5; i += 3) { float x = -W * .24f + i * W * .12f; g.Tube("Polish", d, new[] { V(x, 1.955f, z - .34f), V(x, 1.90f, z - .35f), V(x + .014f, 1.885f, z - .35f) }, .004f, steel, 4); if (i % 2 == 0) { g.Bar("Gloss", d, V(x, 1.89f, z - .35f), V(x, 1.72f, z - .35f), .009f, K(.12f, .11f, .11f), 6); g.Lathe("Polish", d.At(x, 1.61f, z - .35f, 0, -90), 14, steel, false, .115f, -.012f, .120f, .010f, .108f, .010f, .098f, -.004f, 0, -.004f); } else { g.Bar("Polish", d, V(x, 1.89f, z - .35f), V(x, 1.62f, z - .35f), .005f, steel, 5); g.Ball("Polish", d.At(x, 1.59f, z - .36f), .040f, .044f, .022f, steel, 9, false); } }
        }
        void Pot(Xf f, float r, Vector4 c) { g.Lathe("Polish", f, 18, c, false, r * .9f, 0, r, .012f, r, r * 1.15f, r * 1.05f, r * 1.2f, r * .96f, r * 1.2f, r * .95f, r * .9f, 0, r * .88f); foreach (float s in new[] { -1f, 1f }) g.Tube("Polish", f, new[] { V(s * r, r * .95f, -.04f), V(s * (r + .045f), r * .97f, -.03f), V(s * (r + .045f), r * .97f, .03f), V(s * r, r * .95f, .04f) }, .008f, c * .8f, 6); g.Lathe("Gloss", f, 16, K(.52f, .34f, .16f), false, r * .955f, r * .92f, 0, r * .95f); }
        void Tv(Xf f, int on, int kind, bool aerial) { Props.Tv(g, f, on, kind, aerial); }

        // ------------------------------------------------------------ wings
        void Wing(Xf f, int q)
        {
            const float z0 = R0 + .4f; float L = WEND - z0;
            g.Flat("Floor", f, 0, true, K(.95f, .95f, .95f), .62f, -W0, R0, W0, R0, W0, WEND, -W0, WEND); g.Flat("Ceiling", f, WH, false, K(.8f, .8f, .78f), .8f, -W0, z0, W0, z0, W0, WEND, -W0, WEND); g.Block(f, V(0, WH + .12f, z0 + L / 2), V(W0 + 8, .1f, L / 2));
            int[][] kinds = { new[] { 2, 0, 3, 4, 0, 1 }, new[] { 1, 5, 0, 0, 4, 0 }, new[] { 3, 0, 3, 0, 1, 0 }, new[] { 5, 4, 0, 2, 0, 1 } };
            Glow[] states = { Glow.On, Glow.Flicker, Glow.On, Glow.Dim, Glow.Broken, Glow.On, Glow.On, Glow.Dim, Glow.On, Glow.Flicker, Glow.Broken };
            for (int i = 0; i < 6; i++)
            {
                int side = i < 3 ? 1 : -1; float z = 24.6f + (i % 3) * 7.1f; Xf d = f.At(side * W0, 0, z, side * 90);
                string wing = g.zone; g.zone = wing + (i + 1); Shop(d, 7.1f, kinds[q][i], Shops[q][i], states[(q * 5 + i * 3) % states.Length]); g.zone = wing;
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Xf wl = f.At(s * W0, 0, 19.55f, s * 90); g.Box("Plaster", wl, 0, WH / 2, .2f, 3.1f, WH, .4f, Cream, .7f, true, true); g.Box("Tile", wl, 0, .45f, -.03f, 3.0f, .9f, .06f, K(.8f, .8f, .8f), .8f, false);
                Pin(wl.At(-.65f * s, 1.95f, -.012f, 0, 0, g.R(-5, 5)), 1, 1.2f); Pin(wl.At(.75f * s, 1.9f, -.012f, 0, 0, g.R(-3, 3)), s > 0 && q == 3 ? 2 : 0, 1.1f); WallStains(wl, 3.0f, WH, g.rnd.Next(0, 2));
                float tail = WEND - 42.35f; g.Box("Plaster", f, s * (W0 + .2f), WH / 2, 42.35f + tail / 2, .4f, WH, tail, Cream, .8f, true, true);
            }
            // lights: some dead, one flickering, one hanging by its wires
            for (int i = 0; i < 4; i++) { float z = 21.2f + i * 6.4f; bool fl = i == (q % 2 == 0 ? 1 : 2), on = i == (q % 2 == 0 ? 3 : 0), hang = i == (q + 2) % 4 && !fl && !on; Tube(f.At(0, WH - .06f, z), fl, hang, on); if (fl) { g.Lamp(f.Pt(V(0, WH - .7f, z)), .9f, 1.35f, 1.0f, 11.5f, true); } if (on) g.Lamp(f.Pt(V(0, WH - .7f, z)), .62f, .90f, .78f, 12.5f); }
            for (int i = 0; i < 9; i++) { float x = g.R(-4.8f, 4.8f), z = g.R(19.5f, 42); x = Mathf.Floor(x / .6f) * .6f + .3f; z = Mathf.Floor(z / .6f) * .6f + .3f; g.Box("Paint", f, x, WH - .004f, z, .57f, .012f, .57f, K(.02f, .02f, .02f), 2, false); if (i % 2 == 0) g.Box("Ceiling", f.At(x + g.R(-.5f, .5f), .035f, z + g.R(-.4f, .4f), g.R(0, 90), g.R(-5, 5)), 0, 0, 0, .57f, .035f, .57f, K(.85f, .85f, .8f), 1, false); if (i % 3 == 0) Cable(f.At(x, WH, z), g.R(.7f, 1.8f)); }
            // furniture down the middle
            Bench(f.At(-.9f, 0, 25.5f, 90 + g.R(-12, 12)), q == 1); Planter(f.At(.4f, 0, 29.2f), .95f, q % 2 == 0); Bin(f.At(3.9f, 0, 28.1f), q % 2 == 1); Bench(f.At(1.4f, 0, 33.6f, -80), q == 2); Vending(f.At(-4.95f, 0, 18.9f + .7f, -90), q); Vending(f.At(4.95f, 0, 42.75f, 90), q + 1);
            Boxes(f.At(-4.6f, 0, 34.8f, 20), 4); Cart(f.At(3.2f, 0, 36.4f, g.R(0, 360))); if (q != 0) Cart(f.At(-2.8f, .32f, 38.2f, 40, 0, 90)); WetSign(f.At(2.1f, 0, 22.4f, 190)); if (q == 0 || q == 3) Figures.Mannequin(g, f.At(q == 0 ? -2.4f : 2.7f, 0, 39.6f, 8), q == 0 ? 4 : 2); Rubble(f.At(-3.4f, 0, 30.6f), 1.3f, 14); if (q == 1) Figures.Racer(g, f.At(3.7f, 0, 32.2f, 70)); if (q == 3) Gumballs(f.At(4.7f, 0, 28.9f, 90));
            HangSign(f.At(0, WH, 18.9f), new[] { "NORTH EXIT", "EAST PARKING", "FOOD COURT", "CINEMA" }[q]);
            for (int i = 0; i < 15; i++) Litter(f.At(g.R(-5.4f, 5.4f), 0, g.R(19, 42), g.R(0, 360)), i); Papers(f.At(0, 0, 30), 26, 5.2f, 12); Stain(f.At(g.R(-2, 2), 0, 27), 12, 3.0f); Stain(f.At(g.R(-3, 3), 0, 37), 12, 3.6f);
            WingEnd(f.At(0, 0, WEND), q);
            if (q != 3) g.Block(f, V(0, 2.4f, WEND + .3f), V(W0 + .4f, 2.4f, .3f)); else { foreach (float s in new[] { -1f, 1f }) g.Block(f, V(s * 4.1f, 2.4f, WEND + .3f), V(2.3f, 2.4f, .3f)); g.Block(f, V(0, 3.8f, WEND + .3f), V(1.7f, 1f, .3f)); Cinema(f.At(0, 0, WEND)); }
        }

        void WingEnd(Xf d, int q)
        {
            if (q == 3) HoleWall(d, "Brick", W0 * 2, WH, .4f, K(.95f, .92f, .9f), "", 0, 3.4f, 2.75f); else g.Box("Brick", d, 0, WH / 2, .2f, W0 * 2, WH, .4f, K(.95f, .92f, .9f), .8f, true); Exit(d.At(q == 1 ? 3.6f : 0, 3.65f, -.12f)); g.Lamp(d.Pt(V(q == 1 ? 3.6f : 0, 3.3f, -.8f)), 1.35f, .12f, .08f, 10.5f);
            if (q == 0 || q == 2)
            {   // chained, boarded doors
                foreach (float s in new[] { -1f, 1f }) { g.Box("Metal", d, s * .98f, 1.4f, -.06f, 1.86f, 2.8f, .1f, K(.5f, .55f, .55f), .8f); g.Box("Glass", d, s * .98f, 1.75f, -.12f, 1.4f, 1.7f, .02f, K(.35f, .4f, .4f), 1, false); g.Bar("Metal", d, V(s * .22f, .95f, -.2f), V(s * .22f, 1.6f, -.2f), .03f, Grey, 6); }
                for (int i = 0; i < 6; i++) g.Box("Wood", d.At(g.R(-.2f, .2f), .45f + i * .45f, -.17f - (i % 2) * .05f, 0, 0, g.R(-11, 11)), 0, 0, 0, 4.2f, .2f, .05f, K(1, .95f, .88f), .8f);
                for (int i = 0; i < 9; i++) g.Bar("Metal", d, V(-.4f + i * .09f, 1.3f - .05f * Mathf.Sin(i * .39f), -.28f), V(-.31f + i * .09f, 1.3f - .05f * Mathf.Sin((i + 1) * .39f), -.28f - .03f * (i % 2)), .022f, Grey, 5);
                Art(d.At(-4.1f, 2.0f, -.012f), 2.7f); Art(d.At(4.1f, 2.0f, -.012f), 2.7f);
                if (q == 2) for (int i = 0; i < 4; i++) Table(d.At(-3.6f + i * 2.3f, 0, -2.6f - (i % 2) * 1.6f, g.R(0, 90)), i == 2);
            }
            else if (q == 1)
            {   // caved in
                Rubble(d.At(-1.6f, 0, -1.6f), 3.4f, 60); Rubble(d.At(-2.6f, .9f, -.8f), 2.0f, 30); Rubble(d.At(-2.4f, 1.8f, -.4f), 1.2f, 16); foreach (float x in new[] { -4.2f, -2f, .6f }) g.Box("Concrete", d.At(x, 1.7f, -1.5f, g.R(-16, 16), -52, g.R(-8, 8)), 0, 0, 0, 1.7f, .3f, 4.2f, Grey, .7f, true, true); BeamDown(d.At(1.9f, 0, -3.2f, 60)); for (int i = 0; i < 5; i++) Cable(d.At(-4 + i * 1.4f, WH, -1.6f), g.R(.8f, 2f));
                g.Box("Metal", d, 3.6f, 1.2f, -.05f, 1.3f, 2.4f, .1f, K(.45f, .25f, .2f), .7f); g.Bar("Metal", d, V(3.1f, 1.1f, -.16f), V(4.1f, 1.1f, -.16f), .035f, Grey, 6);
            }
            else
            {   // cinema
                g.Box("Paint", d, 0, 3.1f, -.7f, 7.4f, .8f, 1.4f, K(.35f, .10f, .10f), .8f, true, true); Neon(d.At(0, 3.12f, -1.41f), "CINEMA 6", .44f, Red, Glow.On, false, Yellow, 1.1f); for (int i = 0; i < 22; i++) g.Ball("Glow", d.At(-3.5f + i * .333f, 2.74f, -1.42f), .04f, .04f, .04f, g.Chance(.3f) ? K(1f, .7f, .3f, 1.3f) : K(.2f, .18f, .14f), 6, false); g.Lamp(d.Pt(V(0, 2.4f, -2.4f)), .8f, .34f, .16f, 7);
                foreach (float s in new[] { -1f, 1f }) { RopeLine(d, new[] { V(s * 2.1f, 0, -.7f), V(s * 2.1f, 0, -2.6f) }); }
            }
        }

        // ------------------------------------------------------------ props
        void Tube(Xf f, bool flicker, bool hang, bool on = false)
        {
            if (hang) { g.Bar("Paint", f, V(-.6f, .05f, 0), V(-.5f, -.9f, .1f), .01f, Dark, 4); g.Bar("Paint", f, V(.6f, .05f, 0), V(.55f, -.25f, .05f), .01f, Dark, 4); f = f.At(0, -.55f, .08f, 0, 0, 28); }
            g.Box("Metal", f, 0, 0, 0, 1.35f, .09f, .34f, K(.7f, .7f, .7f), 1, hang); foreach (float z in new[] { -.08f, .08f }) if (flicker || on) g.Bar(flicker ? "GlowFlicker" : "Glow", f, V(-.6f, -.06f, z), V(.6f, -.06f, z), .022f, flicker ? K(.85f, 1f, .88f, 1.7f) : K(.62f, .82f, .72f, .8f), 6); else g.Bar("Paint", f, V(-.6f, -.06f, z), V(.6f, -.06f, z), .022f, Off, 6);
        }
        void Cable(Xf f, float L) { Vector3 a = V(0, 0, 0); float ph = g.R(0, 6); int n = Mathf.Max(3, (int)(L / .18f)); for (int i = 1; i <= n; i++) { Vector3 b = V(.09f * Mathf.Sin(ph + i * .8f) * i / n, -L * i / n, .09f * Mathf.Cos(ph + i * .6f) * i / n); g.Bar("Paint", f, a, b, .011f, K(.07f, .07f, .07f), 4); a = b; } }
        void Stain(Xf f, int cell, float size, bool wall = false) { Xf c = wall ? f : f.At(0, .006f + g.R(0, .004f), 0, 0, 90); g.Card("Decal", c, size, size, K(1, 1, 1), MallTextures.Cell(cell), .7f); }
        void Litter(Xf f, int i)
        {
            switch (i % 6)
            {
                case 0: Stain(f, 0, g.R(.8f, 2)); break; case 1: Stain(f, 2, g.R(1, 2.2f)); break; case 2: Stain(f, 15, g.R(.8f, 1.4f)); break; case 3: Stain(f, 11, g.R(.8f, 1.5f)); break;
                case 4: g.Lathe("Paint", f.At(0, .035f, 0, 0, 90), 8, i % 4 == 0 ? K(.6f, .15f, .13f) : K(.3f, .45f, .5f), false, .002f, 0, .033f, .002f, .033f, .12f, .002f, .121f); break;
                default: g.Lathe("Card", f.At(0, .045f, 0, 0, 88), 9, K(1, .95f, .9f), false, .035f, 0, .05f, .15f, .043f, .15f, .03f, .01f); break;
            }
        }
        void Papers(Xf f, int n, float r, float rz = 0) { if (rz == 0) rz = r; for (int i = 0; i < n; i++) { float x = g.R(-r, r), z = g.R(-rz, rz); if (rz == r && r > 10 && x * x + z * z < 17) continue; g.Card("Decal", f.At(x, .014f + i * .0003f, z, g.R(0, 360), 90), .34f, .34f, K(1, 1, 1), MallTextures.Cell(10)); } }

        void Bench(Xf f, bool broken) { Props.Bench(g, f, broken); }
        void Planter(Xf f, float r, bool tree) { Props.Planter(g, f, r, tree, t => Props.Tree(g, t.At(0, .60f, 0), 1.35f)); }
        void Bin(Xf f, bool over) { Props.Bin(g, f, over); }
        void Boxes(Xf f, int n) { Props.Boxes(g, f, n); }
        /// <summary>Where the lobby radio and its mute button are.</summary>
        public Xf radio, radioKnob; public const float FountainEdge = 4.4f;
        void Crate(Xf f, float s, bool word = true)
        {
            for (int k = 0; k < 4; k++) { Xf q = f.At(0, s / 2, 0, k * 90); for (int i = 0; i < 4; i++) g.Box("Wood", q, (i - 1.5f) * s * .222f, 0, -s * .455f, s * .212f, s * .9f, s * .035f, K(.98f, .86f, .72f) * g.R(.82f, 1.08f), .6f, false); foreach (float y in new[] { -1f, 1f }) g.Box("Wood", q, 0, y * s * .44f, -s * .485f, s, s * .11f, s * .04f, K(.74f, .62f, .52f), 1, false); g.Box("Wood", q.At(0, 0, -s * .485f, 0, 0, 45), 0, 0, 0, s * 1.10f, s * .10f, s * .035f, K(.74f, .62f, .52f), 1, false); foreach (float x in new[] { -.45f, .45f }) foreach (float y in new[] { -.44f, .44f }) g.Lathe("Metal", q.At(x * s, y * s, -s * .505f, 0, -90), 6, Grey, false, .008f, 0, .006f, .003f, 0, .004f); }
            for (int i = 0; i < 4; i++) g.Box("Wood", f, (i - 1.5f) * s * .24f, s * .985f, 0, s * .23f, s * .03f, s * .98f, K(.98f, .86f, .72f) * g.R(.82f, 1.08f), .6f, false); g.ColBox(f, 0, s / 2, 0, s, s, s); g.Block(f, V(0, s / 2, 0), V(s * .42f, s * .44f, s * .42f)); if (word) TextOn(f.At(0, s * .72f, -s * .474f), "CAMP", s * .10f);
        }
        void TextOn(Xf f, string t, float h) { CosmeticModels.TextFit(g, f, t, h, 9, K(.12f, .10f, .09f), .0012f, "Gloss", .10f); }
        void Rubble(Xf f, float r, int n) { for (int i = 0; i < n; i++) { float a = g.R(0, 6.28f), q = Mathf.Sqrt((float)g.rnd.NextDouble()) * r, s = g.R(.09f, .24f) + .34f * Mathf.Pow((float)g.rnd.NextDouble(), 4) * (1.3f - q / r); Props.Rock(g, f.At(Mathf.Cos(a) * q, s * .30f, Mathf.Sin(a) * q, g.R(0, 360), g.R(-25, 25), g.R(-25, 25)), s * 1.25f, Grey * g.R(1.1f, 1.6f)); } for (int i = 0; i < n / 5; i++) { Xf p = f.At(g.R(-r, r) * .6f, g.R(.08f, .22f), g.R(-r, r) * .6f, g.R(0, 360), g.R(-30, 30)); g.Tube("Metal", p, new[] { V(-.35f, 0, 0), V(0, .03f, .02f), V(.30f, .12f, -.02f) }, .009f, Rust, 5); } Stain(f, 15, r * 2.2f); Stain(f.At(0, .002f, 0, 50), 2, r * 2.6f); }
        void BeamDown(Xf f) { Xf b = f.At(0, .95f, 0, 0, -17, 5); g.Box("Metal", b, 0, .14f, 0, .30f, .04f, 5.4f, Rust, .8f); g.Box("Metal", b, 0, -.14f, 0, .30f, .04f, 5.4f, Rust, .8f); g.Box("Metal", b, 0, 0, 0, .04f, .26f, 5.4f, Rust, .8f, true, true); Rubble(f.At(0, 0, 2.2f), .9f, 10); Crate(f.At(0, 0, 1.7f, 12), .95f); }
        void Cart(Xf f)
        {
            Vector4 c = K(.72f, .72f, .74f); Func<float, float, float, Vector3> P = (x, y, z) => V(x * .26f * (1 + .14f * z), y, z * .42f);
            for (int i = 0; i <= 5; i++) { float t = i / 5f * 2 - 1; foreach (float s in new[] { -1f, 1f }) g.Bar("Metal", f, P(s * .9f, .48f, t), P(s, .92f, t), .009f, c, 4); g.Bar("Metal", f, P(-.9f, .48f, t), P(.9f, .48f, t), .009f, c, 4); g.Bar("Metal", f, P(t * .9f, .48f, -1), P(t, .92f, -1), .009f, c, 4); g.Bar("Metal", f, P(t * .9f, .48f, 1), P(t, .92f, 1), .009f, c, 4); }
            foreach (float y in new[] { .62f, .77f, .92f }) { foreach (float s in new[] { -1f, 1f }) { g.Bar("Metal", f, P(s, y, -1), P(s, y, 1), y > .9f ? .016f : .009f, c, 5); g.Bar("Metal", f, P(-1, y, s), P(1, y, s), y > .9f ? .016f : .009f, c, 5); } }
            foreach (float s in new[] { -1f, 1f }) { g.Bar("Metal", f, P(s * .9f, .46f, 1), P(s * .8f, .12f, -1), .016f, c, 5); g.Bar("Metal", f, P(s * .8f, .12f, -1), P(s * .8f, .12f, 1), .016f, c, 5); foreach (float z in new[] { -1f, 1f }) g.Lathe("Paint", f.At(s * .21f, .06f, z * .38f, 0, 0, 90), 8, K(.1f, .1f, .1f), false, .01f, -.015f, .06f, -.015f, .06f, .015f, .01f, .015f); }
            g.Bar("Paint", f, V(-.30f, 1.0f, .52f), V(.30f, 1.0f, .52f), .022f, K(.6f, .15f, .12f), 7); g.ColBox(f, 0, .70f, 0, .54f, .46f, .88f); g.ColBox(f, 0, .12f, 0, .44f, .1f, .84f);
        }
        void WetSign(Xf f)
        {
            Vector4 y = K(.96f, .76f, .12f), k = K(.08f, .08f, .08f); foreach (float s in new[] { -1f, 1f })
            {
                Xf p = f.At(0, .32f, s * .11f, s > 0 ? 180 : 0, 18); Clay.Place(g, "Gloss", Clay.Keep("wet", () => Clay.Wrap(q => { float d = Clay.Box(q, V(0, 0, 0), .155f - q.y * .06f, .32f, .014f, .012f) * .9f; d = Clay.Cut(d, Clay.Box(q, V(0, .265f, 0), .045f, .016f, .05f, .012f), .006f); return Clay.Cut(d, Clay.Box(q, V(0, -.335f, 0), .085f, .045f, .05f, .03f), .01f); }, (q, n, o) => K(1, 1, 1), V(-.20f, -.35f, -.03f), V(.20f, .35f, .03f), .0145f, .4f, .02f)), p, 1, y);
                CosmeticModels.TextFit(g, p.At(0, -.135f, -.0150f), "WET FLOOR", .050f, .23f, k, .002f, "Gloss", .10f); foreach (float e in new[] { -1f, 1f }) g.Bar("Gloss", p, V(e * .100f, -.075f, -.0150f), V(0, .165f, -.0150f), .0060f, k, 4); g.Bar("Gloss", p, V(-.100f, -.075f, -.0150f), V(.100f, -.075f, -.0150f), .0060f, k, 4);
                g.Ball("Gloss", p.At(.008f, .078f, -.015f), .014f, .014f, .004f, k, 8, false); g.Bar("Gloss", p, V(.002f, .062f, -.015f), V(-.014f, .015f, -.015f), .0085f, k, 5); g.Bar("Gloss", p, V(-.014f, .015f, -.015f), V(.018f, -.010f, -.015f), .0070f, k, 5); g.Bar("Gloss", p, V(.018f, -.010f, -.015f), V(.034f, -.045f, -.015f), .0060f, k, 5); g.Bar("Gloss", p, V(-.014f, .015f, -.015f), V(-.034f, -.045f, -.015f), .0060f, k, 5); g.Bar("Gloss", p, V(0, .055f, -.015f), V(.034f, .035f, -.015f), .0050f, k, 5);
            }
        }
        void Directory(Xf f)
        {
            Vector4 brass = K(.92f, .70f, .30f), back = K(.16f, .30f, .30f); foreach (float s in new[] { -1f, 1f }) { g.Bar("Metal", f, V(s * .62f, 0, 0), V(s * .62f, 2.24f, 0), .036f, brass, 10, true); g.Ball("Metal", f.At(s * .62f, 2.29f, 0), .055f, .055f, .055f, brass, 10, false); g.Lathe("Metal", f.At(s * .62f, 0, 0), 14, brass, false, .13f, 0, .13f, .02f, .06f, .045f, .040f, .08f); }
            g.Box("Gloss", f, 0, 1.45f, 0, 1.2f, 1.36f, .09f, back, .6f, true, true); foreach (float s in new[] { 1f, -1f })
            {
                Xf p = s > 0 ? f : f.At(0, 0, 0, 180); g.Box("Gloss", p, 0, 1.99f, -.05f, 1.12f, .17f, .02f, K(.70f, .16f, .14f), 1, false); CosmeticModels.TextFit(g, p.At(0, 1.99f, -.061f), "MALL MAP", .095f, 1f, Cream, .003f, "Gloss", .09f); g.Box("Gloss", p, 0, 1.45f, -.048f, 1.08f, .84f, .008f, K(.90f, .86f, .74f), 1, false); foreach (float x in new[] { -1f, 1f }) { g.Box("Metal", p, x * .55f, 1.45f, -.055f, .018f, .88f, .02f, brass, 1, false); g.Box("Metal", p, 0, 1.45f + x * .43f, -.055f, 1.12f, .018f, .02f, brass, 1, false); }
                // the real plan of the mall: four wings of shops round the fountain
                Xf m = p.At(0, 1.45f, -.054f); Vector4 floor = K(.62f, .70f, .66f); g.Lathe("Gloss", m.At(0, 0, 0, 0, -90), 8, floor, false, .13f, 0, .13f, .004f, 0, .004f); g.Lathe("Gloss", m.At(0, 0, -.004f, 0, -90), 14, K(.26f, .52f, .66f), false, .035f, 0, .032f, .003f, 0, .003f);
                for (int q = 0; q < 4; q++) { Xf w = m.At(0, 0, 0, 0, 0, q * 90); g.Box("Gloss", w, 0, .23f, 0, .075f, .24f, .006f, floor, 1, false); for (int i = 0; i < 3; i++) foreach (float x in new[] { -1f, 1f }) g.Box("Gloss", w, x * .068f, .165f + i * .073f, 0, .052f, .064f, .008f, Hue(q * 6 + i + (x > 0 ? 3 : 0)), 1, false); }
                g.Lathe("Gloss", m.At(.075f, .070f, -.006f, 0, -90), 10, K(.9f, .10f, .10f), false, .014f, 0, .010f, .006f, 0, .008f); g.Bar("Gloss", m, V(.080f, .078f, -.006f), V(.30f, .30f, -.006f), .003f, K(.9f, .10f, .10f), 4); CosmeticModels.TextFit(g, m.At(.40f, .325f, -.004f), "YOU", .038f, .2f, K(.8f, .10f, .10f), .002f, "Gloss", .10f);
                for (int i = 0; i < 6; i++) { float x = -.47f + (i / 3) * .72f, y = -.24f - (i % 3) * .060f; g.Box("Gloss", m, x, y, -.002f, .034f, .034f, .006f, Hue(i * 4), 1, false); g.Box("Gloss", m, x + .10f, y, -.002f, .11f, .010f, .004f, K(.25f, .24f, .22f), 1, false); }
            }
        }
        static Vector4 Hue(int i) { Vector4[] c = { K(.78f, .26f, .20f), K(.92f, .66f, .22f), K(.26f, .50f, .68f), K(.36f, .58f, .36f), K(.62f, .38f, .62f), K(.88f, .50f, .30f) }; return c[i % 6]; }
        void HangSign(Xf f, string t) { foreach (float s in new[] { -1f, 1f }) g.Bar("Metal", f, V(s * 1.5f, 0, 0), V(s * 1.5f, -.45f, 0), .015f, Dark, 5); Xf p = f.At(0, -.72f, 0, 0, 0, g.R(-3, 3)); g.Box("Paint", p, 0, 0, 0, 3.8f, .52f, .10f, K(.12f, .24f, .24f), .8f); g.Text("Paint", p.At(0, 0, -.05f), t, .28f, Cream, .015f); g.Text("Paint", p.At(0, 0, .05f, 180), "FOUNTAIN", .28f, Cream, .015f); }
        void Exit(Xf f) { g.Box("Paint", f, 0, 0, 0, 1.0f, .40f, .12f, K(.10f, .10f, .10f)); Neon(f.At(0, 0, -.06f), "EXIT", .20f, Red, Glow.On, false, null, 0); }
        void Vending(Xf f, int i)
        {
            bool on = i % 3 == 0; Vector4 c = i % 2 == 0 ? K(.58f, .10f, .10f) : K(.10f, .24f, .46f), c2 = i % 2 == 0 ? K(.86f, .80f, .70f) : K(.72f, .82f, .90f), blk = K(.07f, .07f, .08f), steel = K(.62f, .63f, .66f); const string b = "Gloss";
            // cabinet built around a deep, open window
            g.Box(b, f, 0, .95f, .335f, .96f, 1.84f, .08f, c, .6f, false); g.Box(b, f, -.455f, .95f, 0, .05f, 1.84f, .74f, c, .6f, false); g.Box(b, f, .325f, .95f, -.02f, .31f, 1.84f, .70f, c, .6f, false); g.Box(b, f, -.13f, .245f, -.02f, .60f, .43f, .70f, c, .6f, false); g.Box(b, f, 0, 1.755f, -.02f, .96f, .27f, .72f, c, .6f, false); g.Box("Metal", f, 0, 1.88f, 0, .97f, .03f, .76f, steel, 1, false);
            foreach (float x in new[] { -.40f, .40f }) foreach (float z in new[] { -.28f, .28f }) g.Lathe("Metal", f.At(x, 0, z), 8, steel, false, .035f, 0, .025f, .035f);
            g.Box("Plastic", f, -.13f, 1.04f, .16f, .60f, 1.16f, .02f, blk * 1.8f, .4f, false); g.Box("Plastic", f, .165f, 1.04f, -.10f, .012f, 1.16f, .50f, blk * 2.2f, .4f, false); g.Box("Plastic", f, -.425f, 1.04f, -.10f, .012f, 1.16f, .50f, blk * 2.2f, .4f, false);
            if (on) { foreach (float x in new[] { -.405f, .145f }) g.Box("Glow", f, x, 1.04f, -.315f, .014f, 1.10f, .014f, K(.80f, .93f, 1f, 1.3f), 9, false); foreach (float y in new[] { .72f, 1.36f }) g.Lamp(f.Pt(V(-.13f, y, -.32f)), 1.5f, 1.8f, 2.0f, .95f); g.Lamp(f.Pt(V(-.05f, 1.2f, -1.0f)), .32f, .60f, .78f, 5.5f); }
            // shelves, coils and drinks standing inside
            Vector4[] can = { K(.78f, .10f, .10f), K(.10f, .34f, .68f), K(.12f, .52f, .28f), K(.92f, .56f, .10f), K(.45f, .18f, .56f), K(.90f, .88f, .82f) };
            for (int row = 0; row < 4; row++)
            {
                float y = .500f + row * .278f; g.Box("Metal", f, -.13f, y, -.085f, .575f, .014f, .46f, steel, .6f, false); g.Box("Plastic", f, -.13f, y - .004f, -.318f, .575f, .038f, .008f, K(.88f, .86f, .78f), 9, false);
                for (int col = 0; col < 5; col++)
                {
                    float x = -.36f + col * .115f; int kind = (row * 2 + col + i) % 6; bool tall = (row + i) % 2 == 1; int left = g.Chance(on ? .42f : .74f) ? 0 : g.rnd.Next(1, 3);
g.Box("Plastic", f, x + .0575f, y + .045f, -.10f, .004f, .075f, .40f, blk * 2.4f, 9, false);
                    for (int d = 3 - left; d < Mathf.Min(3, 5 - left); d++) { if (left == 0) break; Xf q = f.At(x, y + .008f, -.262f + d * .115f, g.R(0, 360)); if (tall) Bottle(q, can[kind]); else Can(q, can[kind], can[(kind + 5) % 6]); }
                }
            }
            if (i % 2 == 1) Can(f.At(.02f, .535f, -.285f, 0, 0, 82), can[3], can[5]);
            g.Card("Glass", f.At(-.13f, 1.04f, -.352f), .60f, 1.16f, K(.75f, .85f, .9f), new Rect(.1f * i % .5f, .2f, .3f, .5f), .6f); foreach (float x in new[] { -.435f, .175f }) g.Box("Metal", f, x, 1.04f, -.372f, .022f, 1.20f, .016f, steel, 1, false); foreach (float y in new[] { .455f, 1.625f }) g.Box("Metal", f, -.13f, y, -.372f, .63f, .022f, .016f, steel, 1, false);
            // lit header
            g.Box(on ? "Glow" : "Plastic", f, 0, 1.755f, -.384f, .90f, .20f, .012f, on ? K(.50f, .74f, .95f, .55f) : c2 * .8f, 9, false); foreach (float y in new[] { 1.65f, 1.86f }) g.Box("Metal", f, 0, y, -.388f, .93f, .014f, .020f, steel, 9, false); CosmeticModels.TextFit(g, f.At(0, 1.755f, -.391f), "COLD DRINKS", .105f, .80f, on ? K(.05f, .10f, .25f) : K(.20f, .18f, .20f), .001f, "Paint", .095f);
            // control panel
            g.Box("Plastic", f, .325f, 1.12f, -.376f, .20f, .86f, .012f, blk * 1.6f, 9, false); g.Box("Plastic", f, .325f, 1.47f, -.384f, .15f, .055f, .006f, K(.02f, .03f, .02f), 9, false); CosmeticModels.Dots(g, f.At(.325f, 1.47f, -.388f), on ? "1:25" : "----", .0052f, on ? K(.25f, 1f, .45f, 1.2f) : K(.06f, .08f, .06f));
            for (int k = 0; k < 12; k++) { Xf q = f.At(.277f + (k % 3) * .048f, 1.375f - (k / 3) * .048f, -.386f); g.Box("Plastic", q, 0, 0, 0, .038f, .038f, .012f, K(.76f, .75f, .72f), 9, false); CosmeticModels.TextFit(g, q.At(0, 0, -.0062f), "123456789A0B".Substring(k, 1), .017f, 1, blk, .0004f); }
            g.Box("Metal", f, .325f, 1.10f, -.386f, .13f, .095f, .010f, steel, 9, false); g.Box("Paint", f, .325f, 1.11f, -.393f, .085f, .010f, .004f, K(.01f, .01f, .01f), 9, false); if (on) g.Box("Glow", f, .325f, 1.082f, -.393f, .085f, .006f, .004f, K(.2f, 1f, .4f, .8f), 9, false);
            g.Box("Metal", f, .325f, .98f, -.386f, .075f, .075f, .010f, steel, 9, false); g.Box("Paint", f, .325f, .985f, -.393f, .008f, .042f, .004f, K(.01f, .01f, .01f), 9, false); g.Lathe("Metal", f.At(.325f, .885f, -.38f, 0, -90), 14, steel, false, .020f, 0, .020f, .010f, .016f, .016f, 0, .018f); g.Box("Paint", f, .325f, .765f, -.382f, .085f, .070f, .004f, K(.01f, .01f, .012f), 9, false); g.Tube("Metal", f, new[] { V(.278f, .725f, -.384f), V(.278f, .806f, -.384f), V(.372f, .806f, -.384f), V(.372f, .725f, -.384f), V(.278f, .725f, -.384f) }, .005f, steel, 5);
            // pick-up flap and painted stripes on the base
            g.Box("Paint", f, -.13f, .245f, -.371f, .46f, .20f, .008f, K(.015f, .015f, .018f), 9, false); g.Box("Plastic", f.At(-.13f, .272f, -.385f, 0, 12), 0, 0, 0, .44f, .145f, .010f, blk * 2.2f, 9, false); CosmeticModels.TextFit(g, f.At(-.13f, .275f, -.392f, 0, 12), "PUSH", .034f, 1, K(.80f, .79f, .74f), .001f); foreach (float y in new[] { .06f, .10f }) g.Box("Paint", f, -.13f, y, -.372f, .60f, .018f, .006f, c2, 9, false);
            foreach (float x in new[] { -.4815f, .4815f }) { g.Box("Paint", f, x, 1.22f, 0, .003f, .16f, .725f, c2, .8f, false); g.Box("Paint", f, x, 1.09f, 0, .003f, .035f, .725f, c2, .8f, false); }
            g.ColBox(f, 0, .95f, 0, .96f, 1.9f, .76f); g.Block(f, V(.32f, .95f, 0), V(.14f, .9f, .32f)); g.Block(f, V(0, .95f, .30f), V(.45f, .9f, .06f));
        }
        void Can(Xf f, Vector4 c, Vector4 band)
        { Vector4 al = K(.82f, .83f, .85f); g.Lathe("Metal", f, 10, al, false, .020f, 0, .026f, .004f); g.Lathe("Gloss", f, 10, c, false, .026f, .004f, .0305f, .012f, .0305f, .042f); g.Lathe("Gloss", f, 10, band, false, .0307f, .042f, .0307f, .072f); g.Lathe("Gloss", f, 10, c, false, .0305f, .072f, .0305f, .104f, .025f, .114f); g.Lathe("Metal", f, 10, al, false, .025f, .114f, .0245f, .119f, .022f, .119f, .021f, .115f, 0, .115f); g.Box("Metal", f, .004f, .1165f, 0, .016f, .0015f, .008f, al, 9, false); }
        void Bottle(Xf f, Vector4 c)
        { Vector4 q = K(c.x * .75f, c.y * .75f, c.z * .75f); g.Lathe("Gloss", f, 9, q, false, .024f, 0, .029f, .006f, .029f, .050f); g.Lathe("Gloss", f, 9, K(.92f, .90f, .84f), false, .0295f, .050f, .0295f, .088f); g.Lathe("Gloss", f, 9, q, false, .029f, .088f, .029f, .104f, .023f, .124f, .012f, .146f, .011f, .160f); g.Lathe("Plastic", f, 10, K(.90f, .88f, .82f), false, .0135f, .156f, .0135f, .172f, 0, .173f); }
        void Table(Xf f, bool tip) { Props.Table(g, f, tip); }
        void Gumballs(Xf f) { Props.Gumballs(g, f); }

        // ------------------------------------------------------------ night sky and moonbeams
        void Sky()
        {
            const float D = 90; Xf w = Xf.Id; var u = new Vector4(1, 1, 1, 0);
            g.Quad("Sky", V(-D, 40, -D), V(D, 40, -D), V(D, 40, D), V(-D, 40, D), V(0, -1, 0), new Vector2(0, 0), new Vector2(3, 0), new Vector2(3, 3), new Vector2(0, 3), u, 200);
            Vector3 m = g.moonDir * 38, z = g.moonDir, x = Vector3.Cross(V(0, 1, 0), z); x = x * (1 / x.magnitude); var f = new Xf { p = m, x = x, z = z, y = Vector3.Cross(z, x) };
            g.Card("Moon", f, 11, 11, u, new Rect(0, 0, 1, 1), 50);
            // soft beams between the window bars
            float t = (HI + .2f) / g.moonDir.y; Vector3 dn = g.moonDir * -t;
            for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++)
                {
                    float c = -5.6f + i * 2.8f; Vector3 o = k == 0 ? V(c, HI, 0) : V(0, HI, c), s = k == 0 ? V(0, 0, SKY) : V(SKY, 0, 0), a = o - s, b = o + s; Vector3 n = Vector3.Cross(b - a, dn); n = n * (1 / n.magnitude); float e = .055f * g.R(.6f, 1.2f);
                    foreach (float side in new[] { 1f, -1f }) g.Quad("Beam", a, b, b + dn, a + dn, n * side, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0), new Vector4(.55f, .72f, 1f, e), 50);
                }
        }
    }
}
