using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>Paints every texture in the mall with code, so there is nothing to download.</summary>
    public static class MallTextures
    {
        public class Tex { public int size, tall; public Color32[] px; public bool alpha; public bool clamp; }

        static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); } }
        static float H(int x, int y, int s) { return (Hash(x, y, s) & 0xffffff) / 16777215f; }
        static float Sm(float t) { return t * t * (3 - 2 * t); }
        static float Step(float a, float b, float x) { return Sm(Mathf.Clamp01((x - a) / (b - a))); }
        static int Mod(int a, int m) { a %= m; return a < 0 ? a + m : a; }
        static int Fl(float v) { return (int)Math.Floor(v); }

        /// <summary>Repeating noise. u and v go 0..1 across the picture, per = bumps across it.</summary>
        static float N(float u, float v, int per, int s)
        {
            float x = u * per, y = v * per; int xi = Fl(x), yi = Fl(y); float fx = Sm(x - xi), fy = Sm(y - yi);
            int x0 = Mod(xi, per), x1 = Mod(xi + 1, per), y0 = Mod(yi, per), y1 = Mod(yi + 1, per);
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0, s), H(x1, y0, s), fx), Mathf.Lerp(H(x0, y1, s), H(x1, y1, s), fx), fy);
        }
        static float F(float u, float v, int per, int s, int oct = 5)
        { float a = .5f, t = 0, w = 0; for (int i = 0; i < oct; i++) { t += a * N(u, v, per, s + i); w += a; a *= .5f; per *= 2; } return t / w; }
        /// <summary>Thin wandering lines, for cracks.</summary>
        static float Crack(float u, float v, int per, int s, float w)
        { float n = F(u, v, per, s, 4); return 1 - Step(0, w, Mathf.Abs(n - .5f)); }

        static Color Mix(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        static Color Mul(Color a, float k) { return new Color(a.r * k, a.g * k, a.b * k, a.a); }
        static Color RGB(float r, float g, float b, float a = 1) { return new Color(r, g, b, a); }

        static Tex Make(int size, Func<float, float, Color> f, bool alpha = false, bool clamp = false)
        {
            var t = new Tex { size = size, px = new Color32[size * size], alpha = alpha, clamp = clamp };
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = f((x + .5f) / size, (y + .5f) / size);
                    t.px[y * size + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255));
                }
            });
            return t;
        }

        public static Dictionary<string, Tex> All()
        {
            var d = new Dictionary<string, Tex>();
            // Mall floor: 8x8 polished tiles, checkered, chipped and filthy
            d["Floor"] = Make(1024, (u, v) =>
            {
                float x = u * 8, y = v * 8; int xi = Fl(x), yi = Fl(y); float fx = x - xi, fy = y - yi;
                float e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                bool dark = (xi + yi) % 2 == 0;
                Color c = dark ? RGB(.36f, .33f, .31f) : RGB(.70f, .66f, .58f);
                float speck = N(u, v, 256, 3); c = Mul(c, speck > .8f ? 1.18f : speck < .16f ? .72f : 1f);
                c = Mul(c, .9f + .2f * H(xi, yi, 5));
                float corner = Mathf.Min(fx, 1 - fx) + Mathf.Min(fy, 1 - fy);
                float chip = Step(.02f, 0, corner - .30f * Mathf.Max(0, H(Mod(xi + (fx > .5f ? 1 : 0), 8), Mod(yi + (fy > .5f ? 1 : 0), 8), 9) - .62f) - .05f * (N(u, v, 40, 4) - .5f));
                c = Mix(c, RGB(.27f, .25f, .23f), chip * .9f);
                if (H(xi, yi, 21) > .68f) c = Mix(c, RGB(.08f, .07f, .06f), Crack(u, v, 12, 30, .008f) * .9f);
                c = Mix(c, RGB(.10f, .09f, .08f), Step(.018f, .010f, e));
                float g = F(u, v, 5, 50, 7); c = Mix(c, RGB(.15f, .13f, .10f), Step(.46f, .90f, g) * .55f);
                c = Mix(c, RGB(.16f, .15f, .12f), Step(.10f, 0f, e) * .35f);
                return Mul(c, .86f + .28f * F(u, v, 16, 70, 3));
            });
            // Painted plaster: peeling, damp streaks
            d["Plaster"] = Make(2048, (u, v) =>
            {   // mostly clean, slightly uneven old paint. The stains are separate pictures, each placed once.
                Color c = RGB(.68f, .655f, .59f); c = Mul(c, .93f + .14f * F(u, v, 7, 101, 6)); c = Mul(c, .955f + .09f * N(u, v, 420, 104));
                float worn = Step(.62f, .72f, F(u, v, 9, 110, 6)); c = Mix(c, RGB(.56f, .535f, .48f), worn * .45f);
                float where = Step(.60f, .70f, F(u, v, 4, 141, 3)); return Mix(c, RGB(.24f, .22f, .19f), Crack(u, v, 9, 140, .0035f) * where * .6f);
            });
            d["Brick"] = Make(1024, (u, v) =>
            {
                float y = v * 24; int yi = Fl(y); float x = u * 8 + (yi % 2) * .5f; int xi = Mod(Fl(x), 8); float fx = x - Fl(x), fy = y - yi;
                float m = Mathf.Min(Mathf.Min(fx, 1 - fx) * 3f, Mathf.Min(fy, 1 - fy)) + .03f * (N(u, v, 80, 200) - .5f), h = H(xi, yi, 201);
                Color c = h > .9f ? RGB(.24f, .15f, .14f) : Mix(RGB(.42f, .22f, .165f), RGB(.32f, .17f, .14f), h); c = Mul(c, .78f + .42f * F(u, v, 64, 210, 3));
                return Mix(RGB(.36f, .34f, .31f), c, Step(.05f, .10f, m));
            });
            d["Ceiling"] = Make(1024, (u, v) =>
            {
                float x = u * 8, y = v * 8; int xi = Fl(x), yi = Fl(y); float fx = x - xi, fy = y - yi, e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                Color c = RGB(.62f, .60f, .54f); c = Mul(c, N(u, v, 512, 300) > .8f ? .7f : 1f); c = Mul(c, .84f + .28f * H(xi, yi, 301));
                float s = F(u, v, 5, 310, 6), k = .35f + .65f * H(xi, yi, 303), ring = Step(.61f, .67f, s) * (1 - Step(.67f, .78f, s) * .5f);
                c = Mix(c, RGB(.36f, .26f, .15f), ring * .65f * k); c = Mix(c, RGB(.20f, .19f, .16f), Step(.45f, .8f, F(u, v, 3, 320)) * .5f);
                return e < .022f ? Mul(RGB(.36f, .36f, .35f), .7f + 15 * e) : c;
            });
            d["Concrete"] = Make(512, (u, v) =>
            {
                Color c = Mul(RGB(.50f, .49f, .46f), .72f + .55f * F(u, v, 6, 400)); if (N(u, v, 90, 410) > .88f) c = Mul(c, .72f);
                c = Mix(c, RGB(.12f, .11f, .10f), Crack(u, v, 5, 420, .007f));
                return Mix(c, RGB(.20f, .24f, .14f), Step(.56f, .75f, F(u, v, 5, 430)) * .55f);
            });
            d["Shutter"] = Make(1024, (u, v) =>
            {
                float s = v * 20, f = s - Fl(s); float k = .55f + .5f * Mathf.Sin(f * 3.14159f); if (f < .07f) k = .25f;
                Color c = Mul(RGB(.50f, .52f, .52f), k * (.88f + .24f * F(u, v, 12, 500)));
                float r = F(u, v, 8, 510, 6) + (1 - f) * .06f; return Mix(c, Mul(RGB(.36f, .22f, .13f), .6f + .5f * k), Step(.64f, .80f, r) * .75f);
            });
            d["Wood"] = Make(1024, (u, v) =>
            {
                float y = v * 8; int yi = Fl(y); float f = y - yi, uu = u + H(yi, 0, 600), gr = N(uu, v, 6, 604) * .3f + .7f * F(uu, v * 6, 6, 601, 4);
                Color c = Mix(RGB(.45f, .345f, .25f), RGB(.33f, .245f, .17f), Step(.35f, .65f, gr)); c = Mul(c, .84f + .30f * H(yi, 1, 602));
                float kx = (uu * 3) % 1f - .5f, ky = f - .3f - .4f * H(yi, Fl(uu * 3), 605); float knot = H(yi, Fl(uu * 3), 606) > .72f ? Step(.10f, .03f, Mathf.Sqrt(kx * kx * 1.6f + ky * ky * .10f)) : 0; c = Mul(c, 1 - .45f * knot);
                if (f < .03f || f > .985f) c = Mul(c, .3f); return c;
            });
            d["Metal"] = Make(512, (u, v) =>
            {
                Color c = Mul(RGB(.46f, .47f, .48f), .85f + .3f * F(u * .5f, v, 60, 700, 3));
                float r = F(u, v, 5, 710, 6); c = Mix(c, Mul(RGB(.44f, .22f, .10f), .55f + .9f * F(u, v, 24, 720, 3)), Step(.50f, .60f, r));
                return c;
            });
            d["Card"] = Make(256, (u, v) =>
            {
                Color c = Mul(RGB(.56f, .42f, .27f), .92f + .1f * Mathf.Sin(u * 251)); c = Mul(c, .85f + .3f * F(u, v, 6, 800));
                if (Mathf.Abs(u - .5f) < .06f) c = Mix(c, RGB(.68f, .58f, .40f), .7f);
                return Mix(c, RGB(.25f, .18f, .11f), Step(.55f, .75f, F(u, v, 3, 810)) * .7f);
            });
            // Mostly white, so things can be painted any colour
            d["Paint"] = Make(1024, (u, v) =>
            {
                Color c = Mul(RGB(.90f, .89f, .86f), .86f + .24f * F(u, v, 10, 900));
                c = Mix(c, RGB(.34f, .30f, .26f), Step(.60f, .82f, F(u, v, 9, 910)) * .45f);
                return Mix(c, RGB(.22f, .20f, .18f), Crack(u, v, 13, 920, .003f) * Step(.55f, .65f, F(u, v, 5, 921, 3)) * .6f);
            });
            d["Tile"] = Make(1024, (u, v) =>
            {
                float x = u * 16, y = v * 16; int xi = Fl(x), yi = Fl(y); float fx = x - xi, fy = y - yi, e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                Color c = Mix(RGB(.16f, .42f, .44f), RGB(.30f, .60f, .58f), H(xi, yi, 1000)); if (H(xi, yi, 1001) > .93f) c = RGB(.20f, .19f, .17f);
                c = Mul(c, .85f + .3f * Mathf.Clamp01(e * 5)); if (e < .06f) c = RGB(.26f, .26f, .23f);
                return Mix(c, RGB(.13f, .15f, .09f), Step(.52f, .82f, F(u, v, 6, 1010)) * .5f);
            });
            d["Carpet"] = Make(1024, (u, v) =>
            {
                float n = N(u, v, 400, 1100); Color c = Mul(RGB(.50f, .47f, .46f), .55f + .7f * n);
                float x = u * 8 - Fl(u * 8) - .5f, y = v * 8 - Fl(v * 8) - .5f; if (Mathf.Abs(Mathf.Abs(x) + Mathf.Abs(y) - .3f) < .05f) c = Mul(c, 1.35f);
                return Mix(c, RGB(.12f, .10f, .08f), Step(.52f, .85f, F(u, v, 6, 1110)) * .4f);
            });
            d["Leaf"] = Make(256, (u, v) => { float s = Mathf.Abs(u - .5f), w = .30f * Mathf.Sin(Mathf.Clamp01(v) * 3.14159f); float a = s < w * (.85f + .3f * N(u, v, 14, 1200)) ? 1 : 0; Color c = Mul(RGB(.50f, .52f, .26f), .6f + .7f * F(u, v, 8, 1210)); if (s < .015f) c = Mul(c, 1.4f); c.a = a; return c; }, true, true);
            d["Stone"] = Make(1024, (u, v) => { float a = F(u, v, 6, 5000, 7), pit = Step(.66f, .80f, F(u, v, 60, 5010, 3)) * Step(.45f, .7f, N(u, v, 9, 5011)); Color c = Mul(RGB(.84f, .84f, .82f), .72f + .46f * a); c = Mul(c, .93f + .14f * N(u, v, 300, 5020)); c = Mix(c, RGB(.30f, .30f, .29f), pit * .7f); return Mix(c, RGB(.24f, .24f, .23f), Crack(u, v, 5, 5030, .006f) * Step(.5f, .62f, F(u, v, 4, 5031, 3)) * .8f); });
            d["Plush"] = Make(1024, (u, v) => { float b = 0; for (int i = 0; i < 3; i++) { float an = (F(u, v, 5, 5100 + i * 9, 3) - .5f) * 5 + i * 1.1f, uu = u + .012f * Mathf.Cos(an), vv = v + .012f * Mathf.Sin(an); b = Mathf.Max(b, N(uu * 1 + vv * 0, vv, 150 + i * 40, 5110 + i) * (.75f + .25f * N(uu, vv, 40, 5120 + i))); } float clump = F(u, v, 26, 5130, 3); return Mul(RGB(.98f, .97f, .95f), .34f + .62f * Step(.25f, .95f, b) * (.65f + .7f * clump)); });
            d["Fiber"] = Make(1024, (u, v) => { Color c = Mul(RGB(.95f, .94f, .92f), .92f + .1f * F(u, v, 8, 5200)); c = Mix(c, RGB(.50f, .44f, .37f), Crack(u, v, 12, 5210, .0030f) * Step(.50f, .60f, F(u, v, 5, 5211, 3)) * .8f); return Mix(c, RGB(.55f, .49f, .42f), Step(.72f, .75f, F(u, v, 24, 5220, 4)) * .6f); });
            d["Plastic"] = Make(512, (u, v) => Mul(RGB(.92f, .92f, .92f), .88f + .12f * N(u, v, 200, 5300) + .08f * F(u, v, 6, 5301)));
            d["Gloss"] = Make(1024, (u, v) => { Color c = Mul(RGB(.96f, .95f, .93f), .93f + .09f * F(u, v, 6, 5400)); float s = 0; for (int i = 0; i < 3; i++) { float a = .4f + i * 1.1f, x = u * Mathf.Cos(a) + v * Mathf.Sin(a); s = Mathf.Max(s, Step(.965f, .995f, N(x * 1f, .3f + i * .2f, 260, 5410 + i)) * Step(.5f, .7f, F(u, v, 7, 5420 + i, 3))); } return Mix(c, RGB(.62f, .60f, .57f), s * .5f); });
            d["Cosmetic"] = Fabrics();
            d["Glow"] = Make(4, (u, v) => RGB(1, 1, 1));
            d["Glass"] = Make(512, (u, v) => { float g = F(u, v, 4, 1300), k = Crack(u, v, 3, 1310, .004f); return Mix(RGB(.42f, .50f, .50f, .10f + .42f * Step(.45f, .8f, g)), RGB(.9f, .95f, .95f, .6f), k); }, true);
            d["Water"] = Make(512, (u, v) => { float a = F(u, v, 6, 1400), b = Mathf.Abs(F(u, v, 10, 1410) - .5f); Color c = Mix(RGB(.05f, .09f, .08f, .88f), RGB(.28f, .40f, .36f, .9f), Step(.035f, 0, b) * .8f); return Mix(c, RGB(.20f, .27f, .10f, .97f), Step(.56f, .62f, a)); }, true);
            d["Moon"] = Make(512, (u, v) =>
            {
                float x = u * 2 - 1, y = v * 2 - 1, r = Mathf.Sqrt(x * x + y * y) * 1.6f; float sea = F(u, v, 4, 1500, 5), c = Mathf.Lerp(1f, .62f, Step(.44f, .60f, sea));
                for (int i = 0; i < 26; i++) { float cx = H(i, 0, 1510), cy = H(i, 1, 1510), cr = .012f + .035f * H(i, 2, 1510) * H(i, 3, 1510), q = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) / cr; if (q < 1.25f) c *= q < 1 ? .84f + .1f * q : 1.12f; }
                float disc = Step(1f, .975f, r), limb = Mathf.Sqrt(Mathf.Max(0, 1 - r * r)) * .35f + .65f, halo = Mathf.Max(0, 1.6f - r) / .6f; halo = r > .97f ? halo * halo * .30f : 0;
                Color m = RGB(c * limb, .97f * c * limb, .88f * c * limb); return disc > 0 ? new Color(Mathf.Lerp(.65f, m.r, disc), Mathf.Lerp(.75f, m.g, disc), Mathf.Lerp(.95f, m.b, disc), Mathf.Max(disc, halo)) : RGB(.65f, .75f, .95f, halo);
            }, true, true);
            d["Sky"] = Make(1024, (u, v) =>
            {
                float cl = F(u, v, 5, 1600, 6), k = Step(.45f, .75f, cl); Color c = Mix(RGB(.030f, .045f, .095f), RGB(.13f, .16f, .23f), k * .8f);
                int xi = Fl(u * 170), yi = Fl(v * 170); if (H(xi, yi, 1610) > .955f) { float dx = u * 170 - xi - .5f, dy = v * 170 - yi - .5f, r = Mathf.Sqrt(dx * dx + dy * dy); float s = Step(.32f, .05f, r) * (.4f + .6f * H(xi, yi, 1611)) * (1 - k); c = Mix(c, RGB(.9f, .93f, 1f), s); }
                return c;
            });
            d["Shaft"] = Make(256, (u, v) => { float dx = u * 2 - 1, dy = v * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy); return RGB(1, 1, 1, Step(1, 0, r)); }, true, true);
            d["Decal"] = Decals(); d["Stain"] = Stains(); d["Graffiti"] = Graffiti(); d["Poster"] = Posters(); d["Label"] = Labels();
            d["Terrazzo"] = Make(1024, (u, v) =>
            {   // plain speckled tiles, each a slightly different shade
                float a = u * 4, b = v * 4, fa = a - Fl(a), fb = b - Fl(b), e = Mathf.Min(Mathf.Min(fa, 1 - fa), Mathf.Min(fb, 1 - fb)); float chip = N(u, v, 110, 7600), chip2 = N(u, v, 170, 7601); Color c = Mul(RGB(.56f, .51f, .44f), .86f + .20f * H(Fl(a), Fl(b), 7604) + .14f * (F(u, v, 5, 7602, 4) - .5f)); if (chip > .76f) c = Mix(c, RGB(.30f, .25f, .22f), .7f); if (chip2 > .80f) c = Mix(c, RGB(.78f, .74f, .66f), .6f);
                if (e < .008f) c = RGB(.17f, .145f, .125f); else if (e < .016f) c = Mul(c, .86f); float grime = F(u, v, 7, 7603, 5); return Mix(c, RGB(.20f, .17f, .14f), Step(.50f, .85f, grime) * .55f);
            });
            d["CineCarpet"] = Make(1024, (u, v) =>
            {   // worn red carpet with a small woven fleck
                float x = u * 12, y = v * 12; int r = Fl(y); x += (r % 2) * .5f; float px = Mathf.Abs(x - Fl(x) - .5f), py = Mathf.Abs(y - r - .5f); Color c = RGB(.40f, .055f, .06f); if (px * 1.5f + py < .17f) c = RGB(.68f, .47f, .22f); else if (px * 1.5f + py < .25f) c = RGB(.24f, .035f, .045f);
                float weave = .78f + .30f * N(u, v, 256, 7610) + .10f * Mathf.Sin(v * 1024 * 1.57f); float worn = F(u, v, 4, 7611, 5), dirt = F(u, v, 7, 7612, 5); c = Mix(Mul(c, weave), RGB(.33f, .19f, .16f), Step(.50f, .85f, worn) * .45f); return Mix(c, RGB(.13f, .08f, .07f), Step(.55f, .85f, dirt) * .5f);
            });
            d["Bark"] = Make(512, (u, v) =>
            {   // upright ridges with dark cracks between, broken into plates
                float bend = .16f * (F(u, v * .5f, 4, 7500, 4) - .5f), best = 1, next = 1; int cell = 0; float x = (u + bend) * 8, y = v * 2;
                for (int j = -1; j <= 1; j++) for (int q = -1; q <= 1; q++) { int cx = Fl(x) + q, cy = Fl(y) + j, wx = ((cx % 8) + 8) % 8, wy = ((cy % 2) + 2) % 2; float dx = x - cx - .15f - .7f * H(wx, wy, 7510), dy = (y - cy - H(wx, wy, 7511)) * .85f, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < best) { next = best; best = d; cell = wx + wy * 8; } else if (d < next) next = d; }
                float ridge = Step(.02f, .30f, next - best), fine = F(u, v * .22f, 40, 7503, 4), tone = H(cell, 3, 7512), moss = F(u, v, 4, 7513, 4);
                Color c = Mix(RGB(.10f, .065f, .045f), Mix(RGB(.46f, .34f, .24f), RGB(.50f, .43f, .34f), tone), .10f + .90f * ridge); if (moss > .60f) c = Mix(c, RGB(.36f, .38f, .22f), Step(.60f, .74f, moss) * .5f); return Mul(c, .52f + .86f * fine);
            });
            d["Polish"] = Make(512, (u, v) => { float s = F(u * .25f, v, 90, 7400, 3), b = F(u, v, 4, 7410, 4); Color c = Mul(RGB(.80f, .79f, .77f), .74f + .34f * s + .20f * (b - .5f)); return b > .66f ? Mix(c, RGB(.44f, .40f, .36f), Step(.66f, .80f, b) * .55f) : c; });
            d["Machine"] = Make(1024, (u, v) =>
            {   // hammered enamel with pressed diamonds, seams, screws, chips and scratches
                float gx = u * 8, gy = v * 8, a = gx + gy, b = gx - gy, da = Mathf.Abs(a - Mathf.Round(a)), db = Mathf.Abs(b - Mathf.Round(b)), line = Mathf.Min(da, db); float h = N(u, v, 70, 7420) * .6f + N(u, v, 130, 7421) * .4f; Color c = Mul(RGB(.92f, .90f, .93f), .80f + .22f * h);
                bool lt = da < db ? a > Mathf.Round(a) : b > Mathf.Round(b); if (line < .045f) c = Mul(c, line < .018f ? .58f : lt ? 1.16f : .86f); float ka = a - Mathf.Floor(a) - .5f, kb = b - Mathf.Floor(b) - .5f, k = Mathf.Sqrt(ka * ka + kb * kb); if (k < .10f) c = Mul(c, k < .05f ? 1.22f : ka + kb > 0 ? 1.12f : .72f);
                float sx = Mathf.Abs(u * 2 - Mathf.Round(u * 2)) * .5f, sy = Mathf.Abs(v * 2 - Mathf.Round(v * 2)) * .5f, seam = Mathf.Min(sx, sy); if (seam < .016f) { c = Mul(RGB(.90f, .88f, .92f), seam < .0035f ? .34f : .92f + .14f * h); float along = sx < sy ? v : u, q = along * 16 - Mathf.Round(along * 16), e = (seam - .0095f) * 16 ; float z = Mathf.Sqrt(q * q + e * e * 1.4f); if (z < .085f) c = Mul(RGB(.95f, .84f, .55f), Mathf.Abs(q - e) < .018f ? .45f : 1.05f - z * 3); }
                float chip = F(u, v, 11, 7430, 5) + (seam < .02f ? .10f : 0); if (chip > .77f) c = Mix(c, RGB(.42f, .40f, .44f), Step(.77f, .79f, chip)); float sc = N(u * 3 + v * .7f, v * .5f + u * .1f, 90, 7440); if (sc > .93f) c = Mul(c, 1.18f); return Mul(c, .84f + .30f * F(u, v, 3, 7450, 4));
            });
            d["Peg"] = Make(512, (u, v) => { float x = u * 10 - Fl(u * 10) - .5f, y = v * 10 - Fl(v * 10) - .5f, q = Mathf.Sqrt(x * x + y * y); Color c = Mul(RGB(.95f, .94f, .92f), .86f + .16f * F(u, v, 5, 7300, 4)); return q < .13f ? Mul(c, .16f) : q < .17f ? Mul(c, .72f) : c; });
            d["Cloth"] = Make(512, (u, v) => { float a = .5f + .5f * Mathf.Sin(u * 6.2831853f * 90), b = .5f + .5f * Mathf.Sin(v * 6.2831853f * 90); float w = (Fl(u * 90) + Fl(v * 90)) % 2 == 0 ? a : b; return Mul(RGB(.98f, .97f, .95f), (.66f + .22f * w) * (.80f + .34f * F(u, v, 5, 7310, 5))); });
            d["Wallpaper"] = Make(1024, (u, v) =>
            {   // art deco fans, faded and a little water marked
                float best = 0; float bx = 0, by = 0; float x = u * 4, y = v * 8; for (int j = 1; j >= -1; j--) { float ry = Fl(y) + j, off = Mod(Fl(ry), 2) * .5f, cx = Fl(x - off + .5f) + off, dx = x - cx, dy = (y - ry) * .5f; float q = Mathf.Sqrt(dx * dx + dy * dy); if (q < .5f && dy >= 0) { best = q; bx = dx; by = dy; break; } }
                float ring = Mathf.Abs(best * 8 - Mathf.Round(best * 8)), an = Mathf.Atan2(bx, by) * 5.1f, ray = Mathf.Abs(an - Mathf.Round(an)); float gold = Mathf.Max(best > .42f ? Step(.16f, .06f, Mathf.Abs(best * 8 - 3.75f) * .5f) : 0, best < .40f && best > .10f ? Step(.10f, .04f, ray * best * 2.6f) : 0); gold = Mathf.Max(gold, best < .10f ? .8f : 0);
                Color b = Mix(RGB(.235f, .125f, .27f), RGB(.185f, .10f, .225f), best * 2), c = Mix(b, RGB(.52f, .36f, .27f), gold * (.30f + .45f * F(u, v, 9, 7000, 4))); c = Mul(c, .86f + .24f * F(u, v, 5, 7010, 5)); return Mix(c, RGB(.13f, .09f, .11f), Step(.55f, .82f, F(u, v, 4, 7020)) * .5f);
            });
            d["Velvet"] = Make(512, (u, v) => Mul(RGB(.96f, .95f, .96f), .50f + .34f * F(u, v, 6, 7100, 4) + .20f * N(u, v, 160, 7101)));
            d["Marble"] = Make(1024, (u, v) => { float w = F(u, v, 3, 7200, 5), k = Mathf.Max(Crack(u + .2f * w, v, 3, 7210, .030f) * .8f, Crack(u, v + .2f * w, 6, 7220, .014f) * .55f); Color c = Mix(RGB(.13f, .115f, .15f), RGB(.20f, .175f, .215f), F(u, v, 5, 7230)); return Mix(c, RGB(.80f, .74f, .66f), k * .75f); });
            d["Led"] = Make(256, (u, v) => { float x = u * 8 - Fl(u * 8) - .5f, y = v * 8 - Fl(v * 8) - .5f; float q = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); return q < .40f ? Mul(RGB(.115f, .085f, .105f), 1.2f - q) : RGB(.020f, .017f, .024f); });
            return d;
        }

        /// <summary>Where picture number i sits on the 4x4 stain and poster sheet.</summary>
        public static Rect Cell(int i) { return new Rect((i % 4) * .25f + .002f, (i / 4) * .25f + .002f, .246f, .246f); }

        // ---- lettering: distance from a point to the nearest pen line
        class Pen { public List<Vector4> seg = new List<Vector4>(); public List<Vector4> drip = new List<Vector4>(); }
        static Pen Write(string[] lines, char font, float cx, float cy, float maxW, float lineH, int seed, bool drips)
        {
            var p = new Pen(); var rnd = new System.Random(seed);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue; float w, h = lineH * .66f; var lay = StrokeFont.Lay(lines[i], font, h, .06f, out w); float k = Mathf.Min(1, maxW / w), y = cy + ((lines.Length - 1) * .5f - i) * lineH, tilt = seed == 0 ? 0 : ((float)rnd.NextDouble() - .5f) * .10f;
                foreach (var letter in lay) foreach (Vector2[] l in letter) for (int j = 0; j + 1 < l.Length; j++)
                        {
                            Vector2 a = l[j] * k, b = l[j + 1] * k; p.seg.Add(new Vector4(cx + a.x, y + a.y + a.x * tilt, cx + b.x, y + b.y + b.x * tilt));
                            if (drips && rnd.NextDouble() < .10) p.drip.Add(new Vector4(cx + b.x, y + b.y + b.x * tilt, .05f + .16f * (float)rnd.NextDouble(), 0));
                        }
            }
            return p;
        }
        static float Near(Pen p, float x, float y)
        {
            float best = 9; foreach (Vector4 s in p.seg) { float dx = s.z - s.x, dy = s.w - s.y, l = dx * dx + dy * dy, t = l < 1e-9f ? 0 : Mathf.Clamp01(((x - s.x) * dx + (y - s.y) * dy) / l), ex = x - s.x - dx * t, ey = y - s.y - dy * t, q = ex * ex + ey * ey; if (q < best) best = q; }
            return Mathf.Sqrt(best);
        }
        static Color Spray(Pen p, float u, float v, Color c, int s)
        {
            float d = Near(p, u, v), a = Step(.026f, .014f, d) * .92f + .28f * Step(.075f, .018f, d) * N(u, v, 110, s);
            foreach (Vector4 q in p.drip) if (v < q.y && v > q.y - q.z && Mathf.Abs(u - q.x) < .0055f * (1 - .5f * (q.y - v) / q.z)) a = Mathf.Max(a, .8f);
            c.a = Mathf.Clamp01(a) * (.72f + .4f * F(u, v, 24, s, 3)); return c;
        }

        /// <summary>Sixteen different wall stains: 0-5 water runs, 6-9 damp patches, 10-13 fallen paint, 14-15 long cracks.</summary>
        static Tex Stains()
        {
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(3, Fl(U * 4)), cy = Mathf.Min(3, Fl(V * 4)), id = cy * 4 + cx, s = 3000 + id * 37; float u = U * 4 - cx, v = V * 4 - cy, x = u * 2 - 1, y = v * 2 - 1, edge = Step(1, .78f, Mathf.Abs(x)) * Step(1, .80f, Mathf.Abs(y));
                if (id < 6)
                {
                    float a = 0; int n = 3 + id % 3 * 2; for (int i = 0; i < n; i++) { float px = -.7f + 1.4f * H(i, 0, s), wob = .05f * (N(v, .5f, 6, s + i) - .5f), len = .5f + 1.35f * H(i, 1, s), t = (1 - v) * 2 / len, w = (.03f + .10f * H(i, 2, s)) * (1 - .55f * Mathf.Clamp01(t)); float q = Mathf.Abs(x - px - wob) / w; a = Mathf.Max(a, Step(1, .15f, q) * Step(1, .35f, t) * (.35f + .5f * H(i, 3, s)) + .25f * Step(.35f, 0, Mathf.Abs(q - .8f)) * Step(1, .5f, t)); }
                    a = Mathf.Max(a, Step(.35f, 0, (1 - v) + .25f * (F(u, 0.3f, 6, s + 9, 3) - .5f)) * .5f * Step(.95f, .4f, Mathf.Abs(x))); return RGB(.27f, .215f, .14f, a * (.55f + .6f * F(u, v, 10, s + 5)) * Step(1, .72f, Mathf.Abs(x)) * Step(0, .15f, v) * Step(1, .985f, v) * .72f);
                }
                if (id < 10) { float r = Mathf.Sqrt(x * x + y * y) + (F(u, v, 3, s, 5) - .5f) * 1.3f, body = Step(.78f, .45f, r), ring = Step(.10f, 0, Mathf.Abs(r - .68f)); return RGB(.30f, .245f, .165f, (body * .28f + ring * .42f) * edge * (.6f + .6f * F(u, v, 14, s + 3))); }
                if (id < 14)
                {
                    float n = F(u, v, 3, s, 7) - .55f * Mathf.Sqrt(x * x + y * y), k = Step(.18f, .20f, n) * edge, lip = Step(.155f, .175f, n) * (1 - k); Color c = Mul(RGB(.44f, .41f, .37f), .75f + .5f * F(u, v, 40, s + 4, 3)); if (F(u, v, 9, s + 8, 4) > .56f) c = Mul(RGB(.38f, .25f, .20f), .8f + .4f * N(u, v, 60, s + 6));
                    if (lip > 0) c = Mix(c, RGB(.80f, .78f, .72f), lip); else if (n < .23f) c = Mul(c, .72f); c.a = Mathf.Max(k, lip * .8f) * edge; return c;
                }
                { float px = .30f * (F(v, .2f + id * .1f, 3, s, 6) - .5f) * 3, w = .010f * (1.3f - Mathf.Abs(y)), d = Mathf.Abs(x - px), a = Step(w * 1.7f, w * .5f, d); for (int i = 0; i < 4; i++) { float by = -.6f + .4f * i, bx = .30f * (F((by + 1) * .5f, .2f + id * .1f, 3, s, 6) - .5f) * 3, t = (y - by) / .45f, dir = i % 2 == 0 ? 1 : -1; if (t > 0 && t < 1) a = Mathf.Max(a, Step(.010f, .003f, Mathf.Abs(x - bx - dir * t * (.25f + .15f * H(i, 0, s)) - .06f * (N(v, .3f, 20, s + i) - .5f))) * (1 - t)); } return RGB(.12f, .11f, .095f, a * edge * .85f); }
            }, true, true);
        }

        // ------------------------------------------------------------ packaging
        public static Rect Label(int i) { return new Rect((i % 8) * .125f + .001f, (i / 8) * .125f + .001f, .123f, .123f); }
        /// <summary>64 printed designs. 0-15 boxes, 16-23 medicine, 24-31 tins and jars, 32-39 films, 40-47 covers and pictures, 48-55 parcel labels, 56-58 arcade sides, 59 dark, 60-61 games, 62 test card, 63 static.</summary>
        static Tex Labels()
        {
            string[] n = { "CRUNCHO", "MOON POPS", "ZIPPY", "OAT KING", "FIZZ BITS", "BIG MIX", "CHOCO", "SNAP IT", "ROBO", "DINO", "TINY TOWN", "WOOF", "PURRFECT", "SPEEDY", "DOLLY", "BLAST", "CALM", "COLD X", "ACHE OFF", "VITA C", "SLEEP", "TUMMY", "ALLERGO", "BAND AID KIT", "SOUP", "BEANS", "CORN", "PEAS", "TUNA", "JAM", "PEACH", "TOMATO", "FANGS", "LASER", "THE FOG", "ROAD 9", "GHOUL", "ORBIT", "MIDNIGHT", "PUNCH", "ATLAS", "OCEANS", "TALES", "BIRDS", "STARS", "RECIPES", "MAPS", "NIGHT", "FRAGILE", "THIS SIDE UP", "SHIP TO", "HEAVY", "KEEP DRY", "TOYS", "RETURN", "GLASS" }; n[23] = "PLASTERS";
            Color[] A = { RGB(.82f, .17f, .13f), RGB(.13f, .33f, .62f), RGB(.95f, .70f, .16f), RGB(.16f, .48f, .32f), RGB(.90f, .44f, .58f), RGB(.44f, .24f, .58f), RGB(.93f, .45f, .13f), RGB(.14f, .56f, .60f) }, B = { RGB(.98f, .90f, .62f), RGB(.98f, .97f, .92f), RGB(.55f, .10f, .12f), RGB(.98f, .86f, .36f), RGB(.36f, .10f, .34f), RGB(.98f, .72f, .30f), RGB(.98f, .95f, .82f), RGB(.98f, .82f, .70f) };
            var pen = new Pen[64]; for (int i = 0; i < 56; i++) { bool med = i >= 16 && i < 24, tin = i >= 24 && i < 32, art = i >= 40 && i < 48, ship = i >= 48; pen[i] = Write(n[i].Contains(" ") && !med ? n[i].Split(' ') : new[] { n[i] }, 'R', .5f, ship ? .62f : med ? .60f : tin ? .70f : art ? .86f : .80f, ship ? .82f : .84f, n[i].Contains(" ") && !med ? .17f : .25f, 0, false); }
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(7, Fl(U * 8)), cy = Mathf.Min(7, Fl(V * 8)), i = cy * 8 + cx, s = 9000 + i * 11; float u = U * 8 - cx, v = V * 8 - cy, x = u * 2 - 1, y = v * 2 - 1; Color a = A[(i * 3 + i / 8) % 8], b = B[(i * 3 + i / 8) % 8], c = a; float wear = .92f + .14f * F(u, v, 5, s, 4), dT = i < 56 ? Near(pen[i], u, v) : 9; float r = Mathf.Sqrt(x * x + (y + .18f) * (y + .18f)), an = Mathf.Atan2(y + .18f, x);
                if (i < 16)
                {
                    int m = i % 8; if (m == 0) { if (Mathf.Sin(an * 14) > 0) c = Mix(a, b, .22f); if (r < .50f) c = b; for (int k = 0; k < 9; k++) { float q = k * 2.4f, z = .12f + .30f * H(k, 0, s), ox = x - z * Mathf.Cos(q), oy = y + .18f - z * Mathf.Sin(q), t = Mathf.Sqrt(ox * ox + oy * oy); if (t < .095f && t > .038f) c = Mix(RGB(.80f, .52f, .20f), a, H(k, 1, s) * .5f); } }
                    else if (m == 1) { c = Mix(a, RGB(.04f, .05f, .16f), .7f); if (r < .40f && Mathf.Sqrt((x - .16f) * (x - .16f) + (y + .08f) * (y + .08f)) > .33f) c = b; if (H(Fl(u * 26), Fl(v * 26), s) > .965f) c = b; }
                    else if (m == 2) { if (Mathf.Sin((x + y) * 13) > 0) c = b; if (r < .42f) c = RGB(.98f, .97f, .92f); if (Mathf.Abs(x + .5f * (y + .18f)) < .10f && r < .32f || Mathf.Abs(y + .18f) < .06f && r < .3f) c = a; }
                    else if (m == 3) { if (y < .18f) c = b; float hx = Mathf.Abs(x), hy = y + .2f; if (hy > .10f && hy < .30f + .12f * Mathf.Abs(Mathf.Sin(x * 9.4f)) && hx < .34f) c = RGB(.96f, .74f, .20f); if (hx * hx / .08f + (hy + .16f) * (hy + .16f) / .06f < 1) c = RGB(.86f, .66f, .48f); if ((hx - .11f) * (hx - .11f) + (hy + .10f) * (hy + .10f) < .0014f) c = RGB(.1f, .07f, .05f); if (Mathf.Abs(hy + .26f - x * x * .9f) < .018f && hx < .14f) c = RGB(.5f, .1f, .08f); }
                    else if (m == 4) { for (int k = 0; k < 16; k++) { float ox = -.85f + 1.7f * H(k, 0, s), oy = -.85f + 1.3f * H(k, 1, s), z = .05f + .12f * H(k, 2, s), t = Mathf.Sqrt((x - ox) * (x - ox) + (y - oy) * (y - oy)); if (t < z) c = t > z - .022f || Mathf.Sqrt((x - ox + z * .35f) * (x - ox + z * .35f) + (y - oy - z * .35f) * (y - oy - z * .35f)) < z * .22f ? RGB(1, 1, .96f) : Mix(a, b, .55f); } }
                    else if (m == 5) { int qx = Fl((u + .02f * Mathf.Sin(v * 9)) * 6), qy = Fl(v * 6); if (y < .24f) c = A[(qx * 5 + qy * 3 + i) % 8]; }
                    else if (m == 6) { if (Mathf.Abs(x) < .55f && Mathf.Abs(y + .22f) < .34f) { float gx = (x + .55f) / .275f, gy = (y + .56f) / .227f, e = Mathf.Min(Mathf.Min(gx - Fl(gx), 1 - gx + Fl(gx)), Mathf.Min(gy - Fl(gy), 1 - gy + Fl(gy))); c = Mul(RGB(.42f, .24f, .13f), e < .10f ? .62f : 1.1f); } }
                    else { float z = (an / 6.2831853f + 1) * 10; if (r < .62f + .10f * ((z - Fl(z)) > .5f ? 1 : 0)) c = b; if (r < .44f) c = a; if (Mathf.Abs(x) < .10f - (y + .18f) * .10f && Mathf.Abs(y + .18f) < .30f) c = b; }
                    if (v > .66f && v < .94f) c = Mix(c, m % 2 == 0 ? Mul(a, .55f) : a, .92f); if (dT < .040f) c = RGB(.10f, .08f, .08f); if (dT < .024f) c = m % 2 == 0 ? RGB(1, .98f, .90f) : b; if (v < .10f) { c = RGB(.95f, .93f, .86f); if (u > .70f && u < .95f && v > .02f && v < .085f) c = Fl(u * 90) * 7 % 5 < 2 ? RGB(.08f, .08f, .08f) : RGB(1, 1, 1); else if (u < .6f && u > .06f && (v > .06f && v < .072f || v > .03f && v < .042f)) c = RGB(.45f, .42f, .38f); }
                }
                else if (i < 24) { c = RGB(.96f, .96f, .94f); if (v < .30f) c = a; if (Mathf.Abs(v - .33f) < .012f) c = b; float px = x + .66f, py = y - .70f; if (Mathf.Abs(px) < .05f && Mathf.Abs(py) < .15f || Mathf.Abs(py) < .05f && Mathf.Abs(px) < .15f) c = a; if (dT < .022f) c = Mul(a, .75f); if (v > .38f && v < .42f && u > .08f && u < .92f && H(Fl(u * 40), 0, s) > .25f) c = RGB(.4f, .4f, .42f); if (v < .24f && v > .10f) { float pu = u * 6 - Fl(u * 6) - .5f, pv = (v - .17f) * 8; if (pu * pu + pv * pv < .11f) c = b; } }
                else if (i < 32) { if (v < .10f || v > .92f) c = b; float t = Mathf.Sqrt(x * x * 1.1f + (y + .24f) * (y + .24f) * 1.5f); if (t < .56f) c = b; if (t < .50f) c = RGB(.98f, .96f, .88f); for (int k = 0; k < 7; k++) { float q = k * .8976f, z = k == 0 ? 0 : .24f, ox = x - z * Mathf.Cos(q), oy = (y + .24f) * 1.2f - z * Mathf.Sin(q); if (Mathf.Sqrt(ox * ox + oy * oy) < .125f) c = Mix(A[(i * 5 + 2) % 8], RGB(1, 1, .9f), Mathf.Sqrt((ox + .04f) * (ox + .04f) + (oy - .05f) * (oy - .05f)) < .035f ? .7f : 0); } if (v > .56f && v < .84f) c = Mul(a, .72f); if (dT < .026f) c = b; }
                else if (i < 40) { c = Mix(RGB(.03f, .03f, .06f), a, Step(.9f, -.6f, y) * .9f); float m = Mathf.Sqrt((x - .3f) * (x - .3f) + (y - .05f) * (y - .05f)); if (m < .26f) c = Mix(b, RGB(1, 1, .9f), .4f); if (y < -.25f + .18f * Mathf.Sin(x * 7 + i) + .10f * Mathf.Sin(x * 19)) c = RGB(.03f, .03f, .04f); if (Mathf.Abs(x + .3f) < .05f + .10f * Step(.1f, -.5f, y) && y < .12f || (x + .3f) * (x + .3f) + (y - .17f) * (y - .17f) < .008f) c = RGB(.02f, .02f, .02f); if (dT < .026f) c = b; if (v < .06f) c = b; }
                else if (i < 48) { int m = i % 8; if (m == 0 || m == 6) { c = RGB(.86f, .80f, .64f); float k = F(u, v, 3, s, 5); if (k > .52f) c = Mix(RGB(.34f, .50f, .34f), RGB(.70f, .58f, .36f), (k - .52f) * 6); else if (Mathf.Abs(k - .5f) < .012f) c = RGB(.3f, .4f, .5f); if (Mathf.Abs(u * 6 - Mathf.Round(u * 6)) < .03f || Mathf.Abs(v * 6 - Mathf.Round(v * 6)) < .03f) c = Mul(c, .82f); } else if (m == 1) { c = Mix(RGB(.05f, .16f, .30f), RGB(.35f, .66f, .72f), v + .06f * Mathf.Sin(u * 20)); for (int k = 0; k < 5; k++) { float fx = -.7f + 1.4f * H(k, 0, s), fy = -.7f + 1.1f * H(k, 1, s), dx = x - fx, dy = y - fy; if (dx * dx / .02f + dy * dy / .006f < 1 || dx > .10f && dx < .20f && Mathf.Abs(dy) < (dx - .08f) * .6f) c = b; } } else if (m == 3) { c = RGB(.62f, .78f, .84f); for (int k = 0; k < 6; k++) { float fx = -.6f + 1.2f * H(k, 0, s), fy = -.5f + .9f * H(k, 1, s), dx = Mathf.Abs(x - fx), dy = y - fy; if (dx < .16f && Mathf.Abs(dy - .07f * Mathf.Sin(dx * 20)) < .022f) c = RGB(.12f, .12f, .14f); } if (y < -.6f) c = RGB(.20f, .32f, .18f); } else if (m == 4) { c = RGB(.05f, .06f, .16f); if (H(Fl(u * 40), Fl(v * 40), s) > .955f) c = b; float t = an * 2 + r * 9; if (r < .55f) c = Mix(c, a, (.5f + .5f * Mathf.Sin(t)) * (1 - r / .55f)); } else { if (Mathf.Abs(Mathf.Abs(x) - .82f) < .02f || Mathf.Abs(Mathf.Abs(y) - .88f) < .02f) c = b; float d = Mathf.Abs(x) + Mathf.Abs(y + .15f); if (d < .46f && d > .40f || d < .22f) c = b; if (Mathf.Abs(d - .33f) < .02f) c = Mul(a, .5f); } if (v > .74f && m != 4) c = Mul(a, .6f); if (dT < .022f) c = b; }
                else if (i < 56) { c = RGB(.93f, .90f, .82f); if (Mathf.Abs(Mathf.Abs(x) - .92f) < .03f || Mathf.Abs(Mathf.Abs(y) - .92f) < .03f) c = RGB(.70f, .12f, .10f); if (dT < .024f) c = i % 2 == 0 ? RGB(.74f, .12f, .10f) : RGB(.10f, .10f, .12f); if (v > .12f && v < .32f && u > .12f && u < .62f) c = Fl(u * 110) * 13 % 7 < 3 ? RGB(.08f, .08f, .08f) : c; if (Mathf.Abs(u - .78f) < .07f && v > .12f && v < .22f || Mathf.Abs(u - .78f) < .11f - (v - .22f) && v >= .22f && v < .33f) c = RGB(.10f, .10f, .12f); }
                else if (i < 59)
                {   // cabinet sides: old screen printed vinyl in two or three flat inks, faded and scuffed
                    int k = i - 56; Color paper = RGB(.80f, .74f, .60f); if (k == 0) { float g0 = F(u * .4f, v, 14, 9700, 4); c = Mix(RGB(.34f, .20f, .11f), RGB(.46f, .28f, .15f), g0); float w = x * .55f + y; if (w > -.28f && w < .26f) c = w < -.16f ? RGB(.62f, .24f, .10f) : w < .06f ? RGB(.82f, .52f, .14f) : RGB(.86f, .74f, .40f); float bx = x + .05f, by = y - .52f, ring = Mathf.Sqrt(bx * bx + by * by), outer = Mathf.Abs(ring - .30f), th = .085f * Mathf.Sin(Mathf.Clamp01((Mathf.Atan2(-by, bx) + .35f) / 3.4f) * 3.14159f); if (outer < th) c = RGB(.90f, .74f, .22f); else if (outer < th + .02f && th > .012f) c = RGB(.22f, .12f, .07f); }
                    else if (k == 1) { c = RGB(.13f, .17f, .27f); if (y < -.35f + x * .30f) c = RGB(.66f, .18f, .13f); if (Mathf.Abs(y + .35f - x * .30f) < .035f) c = paper; float px = (x + .02f) * .94f + (y - .42f) * .34f, py = -(x + .02f) * .34f + (y - .42f) * .94f; bool plane = Mathf.Abs(px) < .055f * Mathf.Clamp01((.46f - py) * 6) && py > -.36f && py < .46f || Mathf.Abs(py - .02f + Mathf.Abs(px) * .35f) < .075f && Mathf.Abs(px) < .46f || Mathf.Abs(py + .28f + Mathf.Abs(px) * .25f) < .045f && Mathf.Abs(px) < .18f; if (plane) c = paper; if (Mathf.Sqrt((Mathf.Abs(px) - .29f) * (Mathf.Abs(px) - .29f) + (py + .08f) * (py + .08f)) < .045f) c = RGB(.66f, .18f, .13f); }
                    else { c = RGB(.24f, .15f, .10f); if (y < .02f + .07f * Mathf.Sin(x * 6) + .03f * Mathf.Sin(x * 17)) c = RGB(.42f, .25f, .13f); if (y < -.40f + .06f * Mathf.Sin(x * 7 + 1)) c = RGB(.56f, .35f, .17f); float hx = x, hy = y - .28f; if (hx * hx / .085f + hy * hy / .12f < 1) c = RGB(.30f, .24f, .22f); if (hx * hx / .100f + (hy - .20f) * (hy - .20f) / .030f < 1 && hy > .16f) c = RGB(.86f, .66f, .18f); if (Mathf.Abs(hy - .16f) < .018f && Mathf.Abs(hx) < .37f) c = RGB(.86f, .66f, .18f); if (hx * hx + (hy - .27f) * (hy - .27f) < .0045f) c = paper; if (hx * hx / .010f + (hy + .02f) * (hy + .02f) / .005f < 1) c = RGB(.78f, .44f, .40f); if ((Mathf.Abs(hx) - .13f) * (Mathf.Abs(hx) - .13f) + (hy - .075f) * (hy - .075f) < .0014f) c = RGB(.92f, .88f, .78f); }
                    float fade = F(u, v, 3, 9710 + k, 4); c = Mix(c, RGB(.55f, .52f, .47f), .10f + .22f * fade); if (v < .10f + .05f * F(u, 0, 9, 9720, 3)) c = Mix(c, RGB(.20f, .18f, .16f), .7f); if (F(u, v, 22, 9730 + k, 4) > .70f) c = Mix(c, RGB(.42f, .36f, .30f), .7f); if (N(u * .4f, v * 3, 60, 9740 + k) > .95f) c = Mul(c, 1.25f);
                }
                else if (i == 59) c = Mul(RGB(.34f, .38f, .38f), .7f + .5f * v);
                else if (i == 60) { c = RGB(.01f, .01f, .05f); int gx = Fl(u * 64), gy = Fl(v * 48); if (H(gx, gy, s) > .985f) c = RGB(.6f, .6f, .8f); string[] sp = { "..#..#..", "...##...", "..####..", ".##..##.", "########", "#.####.#", "#.#..#.#", "...##..." }; for (int row = 0; row < 3; row++) for (int k = 0; k < 5; k++) { int ox = gx - 6 - k * 11, oy = gy - 24 - row * 9; if (ox >= 0 && ox < 8 && oy >= 0 && oy < 8 && sp[7 - oy][ox] == '#') c = row == 0 ? RGB(.3f, 1f, .5f) : row == 1 ? RGB(.3f, .8f, 1f) : RGB(1f, .4f, .8f); } if (gy > 2 && gy < 6 && Mathf.Abs(gx - 30) < 7 - gy) c = RGB(1f, .85f, .3f); if (gx == 30 && gy > 7 && gy < 18 && gy % 3 != 0) c = RGB(1f, .3f, .2f); if (gy == 0) c = RGB(.3f, 1f, .5f); }
                else if (i == 61)
                {   // digging game: dirt, tunnels, a little miner and some gems, in chunky pixels
                    int gx = Fl(u * 56), gy = Fl(v * 42); c = gy > 33 ? RGB(.16f, .30f, .52f) : gy == 33 ? RGB(.22f, .52f, .18f) : H(gx, gy, s) > .86f ? RGB(.38f, .22f, .10f) : RGB(.30f, .17f, .08f); bool dug = (gy == 26 || gy == 27 || gy == 25) && gx > 6 && gx < 44 || gx > 28 && gx < 32 && gy > 9 && gy < 34 || (gy > 9 && gy < 13) && gx > 14 && gx < 50; if (dug) c = RGB(.03f, .02f, .02f);
                    string[] man = { ".yyy.", ".ooo.", "rrrrr", ".rrr.", ".b.b." }; int mx = gx - 36, my = gy - 10; if (mx >= 0 && mx < 5 && my >= 0 && my < 3 + 2 && my < 5) { char q = man[4 - my][mx]; if (q == 'y') c = RGB(.95f, .78f, .15f); if (q == 'o') c = RGB(.85f, .62f, .45f); if (q == 'r') c = RGB(.75f, .15f, .12f); if (q == 'b') c = RGB(.20f, .28f, .65f); }
                    for (int k = 0; k < 9; k++) { int ox = 3 + (int)(48 * H(k, 0, s + 1)), oy = 2 + (int)(28 * H(k, 1, s + 1)), dd = Mathf.Abs(gx - ox) + Mathf.Abs(gy - oy); if (dd < 2) c = k % 3 == 0 ? RGB(.30f, .85f, .90f) : k % 3 == 1 ? RGB(.90f, .25f, .25f) : RGB(.95f, .85f, .30f); } if (gy == 39 && gx < 54 && gx > 1 && (gx / 2) % 4 != 0 && (gx < 14 || gx > 40)) c = RGB(.95f, .95f, .90f);
                }
                else if (i == 62) { Color[] bar = { RGB(.85f, .85f, .85f), RGB(.85f, .85f, .12f), RGB(.12f, .80f, .80f), RGB(.12f, .78f, .15f), RGB(.80f, .15f, .78f), RGB(.80f, .13f, .12f), RGB(.13f, .15f, .78f) }; c = v > .28f ? bar[Mathf.Min(6, Fl(u * 7))] : v > .18f ? bar[6 - Mathf.Min(6, Fl(u * 7))] : Mul(RGB(1, 1, 1), Fl(u * 6) / 6f); if (Mathf.Abs(y - .30f) < .16f && Mathf.Abs(x) < .56f) c = RGB(.03f, .03f, .03f); return Mul(c, .82f + .18f * Mathf.Sin(v * 700)); }
                else { float nn = N(u, v, 110, s); return Mul(RGB(.75f, .82f, .90f), nn * (Mathf.Abs(y - .3f) < .08f ? 1.4f : .9f)); }
                return i >= 59 ? c : Mul(c, wear);
            });
        }

        // ------------------------------------------------------------ wall paintings, every one different
        public const int Paintings = 32, PosterCount = 25;
        public static Rect Painting(int i) { return new Rect((i % 4) * .25f + .001f, (i / 4) * .125f + .001f, .248f, .123f); }
        public static Rect Poster(int i) { return new Rect((i % 5) * .2f + .001f, (i / 5) * .2f + .001f, .198f, .198f); }

        static void Line(Pen p, params float[] q) { for (int i = 0; i + 3 < q.Length; i += 2) p.seg.Add(new Vector4(q[i], q[i + 1], q[i + 2], q[i + 3])); }
        static void Loop(Pen p, float x, float y, float rx, float ry, float a0 = 0, float a1 = 360) { int n = Mathf.Max(6, (int)(Mathf.Abs(a1 - a0) / 15)); for (int i = 0; i < n; i++) { float a = (a0 + (a1 - a0) * i / n) * .0174533f, b = (a0 + (a1 - a0) * (i + 1) / n) * .0174533f; p.seg.Add(new Vector4(x + rx * Mathf.Cos(a), y + ry * Mathf.Sin(a), x + rx * Mathf.Cos(b), y + ry * Mathf.Sin(b))); } }

        static Tex Graffiti()
        {   // x runs 0 to 2, y runs 0 to 1 inside each picture
            string[][] say = { new[] { "it hears", "you" }, new[] { "RUN" }, new[] { "don't look up" }, new[] { "stay quiet" }, new[] { "THEY MOVE", "when it's dark" }, new[] { "no exit" }, new[] { "DAY 47" }, new[] { "who turned", "the music on?" }, new[] { "HELP US" }, new[] { "we are not", "alone" }, new[] { "BEHIND YOU" }, new[] { "keep moving" }, new[] { "the doors lie" }, new[] { "it's awake" }, new[] { "COUNT THE", "MANNEQUINS" }, new[] { "closed", "forever" }, new[] { "we waited" }, new[] { "NOT A MALL" }, new[] { "wrong floor" }, new[] { "hide" }, new[] { "last one out", "lock it in" }, new[] { "level 0" } };
            Color[] ink = { RGB(.78f, .75f, .68f), RGB(.58f, .09f, .07f), RGB(.10f, .10f, .11f), RGB(.16f, .30f, .44f), RGB(.62f, .12f, .09f), RGB(.12f, .12f, .12f), RGB(.74f, .70f, .30f), RGB(.44f, .18f, .46f), RGB(.70f, .14f, .10f), RGB(.80f, .78f, .72f), RGB(.09f, .09f, .10f), RGB(.18f, .42f, .30f) };
            var pens = new Pen[Paintings]; var fat = new float[Paintings];
            for (int i = 0; i < Paintings; i++)
            {
                fat[i] = 1; if (i < say.Length) { bool two = say[i].Length > 1; pens[i] = Write(say[i], i % 5 == 3 || i % 7 == 5 ? 'R' : 'T', 1, .52f, 1.72f, two ? .44f : .78f, 40 + i * 7, i % 3 != 2); fat[i] = i % 4 == 1 ? 1.7f : i % 4 == 2 ? .8f : 1.2f; continue; }
                Pen p = pens[i] = new Pen(); switch (i - say.Length)
                {
                    case 0: for (int k = 0; k < 9; k++) { float x = .18f + 1.66f * H(k, 0, 8001), y = .18f + .64f * H(k, 1, 8001), z = .07f + .09f * H(k, 2, 8001); Loop(p, x, y - z * .7f, z * 1.25f, z * 1.25f, 34, 146); Loop(p, x, y + z * .7f, z * 1.25f, z * 1.25f, 214, 326); Loop(p, x, y, z * .22f, z * .34f); } break;
                    case 1: Loop(p, 1.35f, .86f, .055f, .07f); Line(p, 1.35f, .79f, 1.35f, .40f, 1.27f, .05f); Line(p, 1.35f, .40f, 1.43f, .05f); Line(p, 1.35f, .70f, 1.16f, .50f, 1.10f, .16f, 1.05f, .10f); Line(p, 1.10f, .16f, 1.11f, .08f); Line(p, 1.35f, .70f, 1.52f, .48f, 1.60f, .14f, 1.66f, .08f); Line(p, 1.60f, .14f, 1.59f, .06f); for (int k = 0; k < 4; k++) { float x = .25f + k * .19f, h = .26f + .05f * (k % 2); Loop(p, x, h + .05f, .03f, .035f); Line(p, x, h + .01f, x, .16f, x - .04f, .05f); Line(p, x, .16f, x + .04f, .05f); Line(p, x - .06f, h - .07f, x + .06f, h - .05f); } break;
                    case 2: for (int row = 0; row < 3; row++) for (int k = 0; k < 7 - row * 2; k++) { float x = .16f + k * .25f, y = .72f - row * .27f; for (int t = 0; t < 4; t++) Line(p, x + t * .040f, y, x + t * .040f + .008f * (H(k, t, 8010 + row) - .5f), y + .17f); Line(p, x - .035f, y + .03f, x + .155f, y + .14f); } fat[i] = .7f; break;
                    case 3: { float px = 1, py = .5f; for (int k = 1; k < 150; k++) { float a = k * .22f, q = .0031f * k, x = 1 + q * 1.35f * Mathf.Cos(a), y = .5f + q * Mathf.Sin(a); Line(p, px, py, x, y); px = x; py = y; } fat[i] = .75f; break; }
                    case 4: Loop(p, 1, .5f, .85f, .36f, 200, 340); Loop(p, 1, .62f, .85f, .30f, 205, 335); for (int k = 0; k < 11; k++) { float a = (212 + k * 11.6f) * .0174533f; Line(p, 1 + .84f * Mathf.Cos(a), .60f + .31f * Mathf.Sin(a), 1 + .80f * Mathf.Cos(a), .49f + .34f * Mathf.Sin(a)); } Loop(p, .62f, .78f, .10f, .07f); Loop(p, 1.38f, .78f, .10f, .07f); break;
                    case 5: Loop(p, 1, .5f, .36f, .42f); Line(p, .80f, .66f, .90f, .52f); Line(p, .90f, .66f, .80f, .52f); Line(p, 1.10f, .66f, 1.20f, .52f); Line(p, 1.20f, .66f, 1.10f, .52f); Loop(p, 1, .20f, .16f, .12f, 30, 150); Line(p, .45f, .95f, 1.55f, .05f); fat[i] = 1.2f; break;
                    case 6: Line(p, .20f, .5f, 1.45f, .5f); Line(p, 1.20f, .74f, 1.50f, .5f, 1.20f, .26f); Line(p, 1.62f, .85f, 1.62f, .15f, 1.90f, .15f, 1.90f, .85f, 1.62f, .85f); Loop(p, 1.84f, .48f, .012f, .018f); fat[i] = 1.4f; break;
                    case 7: Loop(p, 1, .5f, .40f, .44f); for (int k = 0; k < 12; k++) { float a = k * 30 * .0174533f; Line(p, 1 + .34f * Mathf.Cos(a), .5f + .375f * Mathf.Sin(a), 1 + .39f * Mathf.Cos(a), .5f + .43f * Mathf.Sin(a)); } Line(p, 1, .5f, 1.02f, .80f); Line(p, 1, .5f, .98f, .74f); fat[i] = .9f; break;
                    default: break;
                }
            }
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(3, Fl(U * 4)), cy = Mathf.Min(7, Fl(V * 8)), i = cy * 4 + cx, k = i - say.Length; float x = (U * 4 - cx) * 2, y = V * 8 - cy, u = x * .5f; Color c = ink[(i * 5 + 1) % ink.Length]; if (i == 0) c = ink[0]; int s = 8100 + i * 13;
                float wob = .012f; x += (F(u, y, 7, s, 3) - .5f) * wob * 2; y += (F(u, y, 7, s + 5, 3) - .5f) * wob * 2; float edge = Step(0, .03f, Mathf.Min(Mathf.Min(x, 2 - x), Mathf.Min(y, 1 - y)));
                if (k == 8) { float a = 0; for (int j = 0; j < 5; j++) { float q = .45f + j * .26f + .22f * (y - .5f) + .05f * Mathf.Sin(y * 5 + j * 1.3f), t = (y - .08f - .05f * j) / (.82f - .06f * Mathf.Abs(j - 2)); if (t > 0 && t < 1) a = Mathf.Max(a, Step(.036f * Mathf.Sin(t * 3.14159f) + .003f, .010f * Mathf.Sin(t * 3.14159f), Mathf.Abs(x - q) + .012f * (N(u, y, 90, s) - .5f))); } return RGB(.055f, .050f, .048f, a * .95f * edge); }
                if (k == 9) { float a = 0; for (int h = 0; h < 5; h++) { float px = .25f + h * .38f, py = .42f + .22f * H(h, 0, s), an = (H(h, 1, s) - .5f) * 1.1f, ca = Mathf.Cos(an), sa = Mathf.Sin(an), hx = ((x - px) * ca + (y - py) * sa) / .44f, hy = (-(x - px) * sa + (y - py) * ca) / .44f; float b = Mathf.Sqrt(hx * hx / .055f + (hy + .1f) * (hy + .1f) / .065f) < 1 ? 1 : 0; for (int j = 0; j < 5; j++) { float q = (h % 2 == 0 ? 1 : -1) * (-.92f + j * .42f), dx = Mathf.Sin(q), dy = Mathf.Cos(q), t = hx * dx + (hy + .1f) * dy, z = Mathf.Abs(hx * dy - (hy + .1f) * dx); if (t > 0 && t < .62f - .06f * Mathf.Abs(j - 2) + .04f * Mathf.Sqrt(Mathf.Max(0, 1 - z * z / .0038f)) && z < .060f) b = 1; } a = Mathf.Max(a, b * (.45f + .55f * H(h, 2, s))); if (Mathf.Abs(x - px) < .06f && y < py && y > py - .30f) a = Mathf.Max(a, .35f * Step(.06f, .02f, Mathf.Abs(x - px + .02f * Mathf.Sin(y * 20))) * Step(py - .30f, py, y)); } return RGB(.12f, .085f, .07f, a * Step(.26f, .55f, F(u, y, 22, s + 3)) * edge); }
                float d = Near(pens[i], x, y) / fat[i], al = Step(.026f, .013f, d) * .93f + .24f * Step(.085f, .018f, d) * N(u, y, 150, s); foreach (Vector4 q in pens[i].drip) if (y < q.y && y > q.y - q.z && Mathf.Abs(x - q.x) < .0065f * (1 - .5f * (q.y - y) / q.z)) al = Mathf.Max(al, .8f);
                c.a = Mathf.Clamp01(al) * (.70f + .42f * F(u, y, 26, s + 9, 3)) * edge; return c;
            }, true, true);
        }

        /// <summary>25 different posters: 0-9 missing people, 10-17 adverts, 18-24 films.</summary>
        static Tex Posters()
        {
            string[] who = { "ALEX", "SAM", "JO", "MAX", "RILEY", "CASEY", "DREW", "KIM", "PAT", "TAYLOR" }, where = { "FOOD COURT", "LEVEL 2", "THE ARCADE", "NEAR FOUNTAIN", "CINEMA 6", "EAST HALL", "SHOE SHOP", "CAR PARK", "TOY ATTIC", "ESCALATOR" };
            string[][] ad = { new[] { "SALE", "70% OFF" }, new[] { "ROLLER", "FRIDAYS" }, new[] { "LOST CAT", "MISTER BEANS" }, new[] { "NOW HIRING", "NIGHT GUARD" }, new[] { "GRAND", "OPENING 1987" }, new[] { "PIZZA", "2 FOR 1" }, new[] { "PHOTO DAY", "SMILE" }, new[] { "LIVE BAND", "TONIGHT" } };
            string[][] film = { new[] { "THE LAST", "SHOPPER" }, new[] { "NIGHT", "SHIFT" }, new[] { "ELEVATOR", "13" }, new[] { "THE SMILE" }, new[] { "DEEP", "FREEZE" }, new[] { "AFTER", "CLOSING" }, new[] { "STATIC" } };
            Color[] A = { RGB(.72f, .13f, .10f), RGB(.15f, .22f, .48f), RGB(.88f, .82f, .66f), RGB(.13f, .36f, .33f), RGB(.82f, .55f, .13f), RGB(.70f, .20f, .12f), RGB(.55f, .74f, .78f), RGB(.13f, .11f, .15f) }, B = { RGB(.95f, .88f, .60f), RGB(.98f, .55f, .70f), RGB(.18f, .15f, .13f), RGB(.95f, .90f, .75f), RGB(.45f, .10f, .16f), RGB(.98f, .84f, .42f), RGB(.98f, .97f, .90f), RGB(.95f, .35f, .55f) };
            var big = new Pen[25]; var small = new Pen[25];
            for (int i = 0; i < 25; i++)
            {
                if (i < 10) { big[i] = Write(new[] { "MISSING" }, 'R', .5f, .875f, .62f, .17f, 0, false); small[i] = Write(new[] { who[i], "LAST SEEN", where[i] }, 'R', .5f, .175f, .56f, .088f, 0, false); }
                else if (i < 18) { big[i] = Write(new[] { ad[i - 10][0] }, 'R', .5f, .80f, .62f, .24f, 0, false); small[i] = Write(new[] { ad[i - 10][1] }, 'R', .5f, .16f, .60f, .15f, 0, false); }
                else { big[i] = Write(film[i - 18], 'R', .5f, .225f, .58f, film[i - 18].Length > 1 ? .13f : .19f, 0, false); small[i] = Write(new[] { "ONLY AT CINEMA 6" }, 'R', .5f, .062f, .42f, .04f, 0, false); }
            }
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(4, Fl(U * 5)), cy = Mathf.Min(4, Fl(V * 5)), i = cy * 5 + cx, s = 8600 + i * 17; float u = U * 5 - cx, v = V * 5 - cy, x = u * 2 - 1, y = v * 2 - 1, torn = .95f + .045f * N(u, v, 16, s); float hw = .74f, hh = .96f;
                if (Mathf.Abs(x) > hw * torn || Mathf.Abs(y) > hh * torn) return RGB(0, 0, 0, 0); if (H(i, 5, 8599) > .55f && (H(i, 6, 8599) > .5f ? x : -x) + y > 1.25f + .1f * N(u, v, 9, s)) return RGB(0, 0, 0, 0);
                float dirt = F(u, v, 4, s + 1), crease = Mathf.Min(Mathf.Abs(x - .02f), Mathf.Abs(y + .03f)); Color c; float db = Near(big[i], u, v), ds = Near(small[i], u, v);
                if (i < 10)
                {
                    c = i % 3 == 0 ? RGB(.84f, .80f, .68f) : i % 3 == 1 ? RGB(.80f, .80f, .76f) : RGB(.82f, .76f, .58f); if (db < .0130f) c = i % 2 == 0 ? RGB(.52f, .07f, .06f) : RGB(.12f, .11f, .11f); if (ds < .0052f) c = RGB(.17f, .16f, .15f);
                    float px = x, py = y - .08f; if (Mathf.Abs(px) < .46f && Mathf.Abs(py) < .46f)
                    {
                        c = Mul(RGB(.46f, .45f, .42f), .75f + .4f * v); float fw = .150f + .03f * H(i, 1, s), fh = .20f + .03f * H(i, 2, s), hx = px / fw, hy = (py - .08f) / fh, nk = Mathf.Abs(px) < .065f && py < 0 && py > -.24f ? 1 : 0, sh = px * px / .115f + (py + .46f) * (py + .46f) / .062f; float hair = 9; int hs = i % 5;
                        if (hs == 0) hair = (px * px / (fw * fw * 1.35f) + (py - .13f) * (py - .13f) / (fh * fh * 1.2f)); else if (hs == 1) hair = Mathf.Min((px * px / (fw * fw * 1.7f) + (py - .10f) * (py - .10f) / (fh * fh * 1.35f)), Mathf.Abs(Mathf.Abs(px) - fw) < .06f && py < .1f && py > -.28f ? .5f : 9); else if (hs == 2) hair = px * px / (fw * fw * 2.2f) + (py - .17f) * (py - .17f) / (fh * fh * 1.3f); else if (hs == 3) hair = Mathf.Min(px * px / (fw * fw * 1.25f) + (py - .15f) * (py - .15f) / (fh * fh * 1.1f), (px * px + (py - .37f) * (py - .37f)) / .0058f); else hair = py > .16f && py < .34f && Mathf.Abs(px) < fw * 1.12f ? .5f : py > .13f && py < .17f && px > -fw && px < fw * 1.8f ? .5f : 9;
                        Color hc = RGB(.13f + .2f * H(i, 3, s), .11f + .12f * H(i, 3, s), .10f); if (hair < 1) c = hc; if (sh < 1) c = Mul(RGB(.24f + .2f * H(i, 4, s), .25f, .28f), .8f + .3f * v); if (nk > 0) c = RGB(.50f, .46f, .42f); if (hx * hx + hy * hy < 1 && !(hair < 1 && py > .16f)) { c = Mul(RGB(.68f, .63f, .57f), .82f + .25f * (u - .3f)); float e = Mathf.Sqrt((Mathf.Abs(px) - fw * .42f) * (Mathf.Abs(px) - fw * .42f) + (py - .10f) * (py - .10f) * 2.2f); if (e < .030f) c = RGB(.05f, .05f, .05f); if (Mathf.Abs(py + .035f + 1.2f * px * px) < .007f && Mathf.Abs(px) < .055f) c = RGB(.25f, .20f, .18f); }
                        c = Mul(c, .72f + .5f * N(u, v, 90, s + 2)); if (i == 4 || i == 7) c = Mix(c, RGB(.06f, .06f, .06f), Step(.02f, .012f, Mathf.Abs(px * .8f + py - .1f + .02f * Mathf.Sin(px * 40)))); if (Mathf.Abs(px) > .445f || Mathf.Abs(py) > .445f) c = RGB(.15f, .14f, .13f);
                    }
                }
                else if (i < 18)
                {
                    int k = i - 10; c = A[k]; float py = y + .02f, q = Mathf.Sqrt(x * x + py * py);
                    if (k == 0) { float an = Mathf.Atan2(py, x) * 2.8648f; if (q < .46f + .07f * Mathf.Sin(an * 6.2832f)) c = B[k]; if (Mathf.Abs(x - py) < .05f && q < .3f || (x + .14f) * (x + .14f) + (py - .14f) * (py - .14f) < .009f || (x - .14f) * (x - .14f) + (py + .14f) * (py + .14f) < .009f) c = A[k]; }
                    else if (k == 1) { if (py > -.12f && py < .34f && x > -.26f && x < .02f || py > -.12f && py < .06f && x > -.26f && x < .30f) c = B[k]; if (Mathf.Abs(py + .15f) < .025f && Mathf.Abs(x) < .32f) c = RGB(.95f, .92f, .82f); foreach (float wx in new[] { -.17f, .20f }) { float w = Mathf.Sqrt((x - wx) * (x - wx) + (py + .27f) * (py + .27f)); if (w < .095f) c = w < .035f ? A[k] : RGB(.98f, .82f, .32f); } if (Mathf.Abs(py - .10f) < .012f && x < .02f && x > -.26f || Mathf.Abs(py - .2f) < .012f && x < .02f && x > -.26f) c = A[k]; }
                    else if (k == 2) { float hd = Mathf.Sqrt(x * x + (py - .02f) * (py - .02f) * 1.25f); bool ear = py > .1f && py < .44f && Mathf.Abs(Mathf.Abs(x) - .20f) < (.44f - py) * .42f; if (hd < .30f || ear) c = B[k]; if (Mathf.Sqrt((Mathf.Abs(x) - .12f) * (Mathf.Abs(x) - .12f) * 1.6f + (py - .06f) * (py - .06f)) < .052f) c = RGB(.86f, .78f, .22f); if (Mathf.Abs(Mathf.Abs(x) - .12f) < .012f && Mathf.Abs(py - .06f) < .045f) c = B[k]; if (Mathf.Abs(x) < .03f && Mathf.Abs(py + .05f) < .02f) c = RGB(.75f, .42f, .40f); for (int w = 0; w < 3; w++) if (Mathf.Abs(x) > .10f && Mathf.Abs(x) < .42f && Mathf.Abs(py + .08f + (w - 1) * .05f - (Mathf.Abs(x) - .1f) * (w - 1) * -.15f) < .005f) c = Mathf.Abs(x) < .28f ? RGB(.8f, .78f, .7f) : B[k]; }
                    else if (k == 3) { float beam = Mathf.Abs(x + .10f - (py + .30f) * .10f) - (.05f + (py + .30f) * .36f); if (py > -.30f && py < .44f && beam < 0) c = Mix(B[k], A[k], (py + .3f) * .9f); if (Mathf.Abs(x + .10f) < .060f && py < -.22f && py > -.50f || Mathf.Abs(x + .10f) < .10f && Mathf.Abs(py + .26f) < .05f) c = RGB(.07f, .08f, .08f); if (Mathf.Sqrt((Mathf.Abs(x - .08f) - .07f) * (Mathf.Abs(x - .08f) - .07f) + (py - .22f) * (py - .22f)) < .024f) c = RGB(.72f, .10f, .08f); }
                    else if (k == 4) { float an = Mathf.Atan2(py + .35f, x) * 6.3662f; if (Mathf.Abs(an - Mathf.Round(an)) < .25f && py > -.5f && py < .46f) c = B[k]; if (Mathf.Abs(x) < .36f && py < .06f && py > -.44f || py < .20f && py > .05f && Mathf.Abs(x) < .42f - (py - .05f) * .6f) c = RGB(.94f, .88f, .72f); if (py < -.10f && py > -.44f && Mathf.Abs(x) < .09f || Mathf.Abs(Mathf.Abs(x) - .23f) < .07f && py < -.05f && py > -.30f) c = B[k]; }
                    else if (k == 5) { float w = .36f * (py + .45f) / .75f; if (py > -.45f && py < .30f && Mathf.Abs(x) < w) c = B[k]; if (py > .24f && py < .36f && Mathf.Abs(x) < .40f) c = RGB(.72f, .42f, .16f); foreach (Vector2 t in new[] { new Vector2(-.12f, .12f), new Vector2(.13f, .10f), new Vector2(0, -.10f) }) if ((x - t.x) * (x - t.x) + (py - t.y) * (py - t.y) < .0062f) c = RGB(.62f, .10f, .08f); }
                    else if (k == 6) { if (Mathf.Abs(x) < .40f && Mathf.Abs(py + .04f) < .25f || Mathf.Abs(x) < .15f && Mathf.Abs(py - .24f) < .07f) c = RGB(.14f, .15f, .17f); float w = Mathf.Sqrt(x * x + (py + .04f) * (py + .04f)); if (w < .19f) c = w < .10f ? RGB(.20f, .32f, .44f) : w < .15f ? RGB(.07f, .07f, .08f) : RGB(.75f, .75f, .72f); if (w < .04f) c = RGB(.85f, .92f, .95f); if (x > .24f && x < .35f && py > .10f && py < .17f) c = RGB(.95f, .88f, .55f); }
                    else { for (int b = 0; b < 13; b++) { float bx = -.60f + b * .10f, bh = .10f + .55f * H(b, 0, s) * (1.1f - Mathf.Abs(b - 6) * .09f); if (Mathf.Abs(x - bx) < .036f && py > -.46f && py < -.46f + bh) c = Mix(B[k], RGB(.35f, .80f, .92f), b / 12f); } if (Mathf.Sqrt((x - .04f) * (x - .04f) + (py - .30f) * (py - .30f)) < .075f || Mathf.Abs(x) < .022f && py > -.12f && py < .28f) c = RGB(.92f, .90f, .84f); }
                    if (db < (k == 3 || k == 6 || k == 7 || k == 2 ? .0100f : .0155f)) c = k == 2 ? RGB(.62f, .10f, .08f) : B[k]; if (ds < .0105f) c = k == 4 ? RGB(.95f, .9f, .75f) : B[k]; if (Mathf.Abs(Mathf.Abs(x) - hw + .055f) < .008f || Mathf.Abs(Mathf.Abs(y) - hh + .055f) < .008f) c = B[k];
                }
                else
                {
                    int k = i - 18; float py = y - .22f; c = RGB(.05f, .05f, .07f);
                    if (k == 0) { c = Mix(RGB(.36f, .06f, .04f), RGB(.04f, .04f, .06f), (y + .5f) * .8f); if (Mathf.Abs(x) < .055f + .16f * Mathf.Clamp01(-py + .1f) && py < .22f || x * x + (py - .27f) * (py - .27f) < .006f) c = RGB(.02f, .02f, .02f); if (py < -.18f && py > -.40f && Mathf.Abs(Mathf.Abs(x) - .24f) < .07f) c = RGB(.55f, .42f, .22f); }
                    else if (k == 1) { c = Mix(RGB(.05f, .09f, .18f), RGB(.10f, .22f, .34f), v); float m = Mathf.Sqrt((x - .2f) * (x - .2f) + (py - .34f) * (py - .34f)); if (m < .17f) c = RGB(.90f, .88f, .76f); for (int b = 0; b < 8; b++) { float bx = -.7f + b * .2f; if (Mathf.Abs(x - bx) < .095f && py < -.35f + .5f * H(b, 0, s)) { c = RGB(.03f, .04f, .06f); float wx = (x - bx) * 26, wy = py * 18; if (H(Fl(wx), Fl(wy) + b * 40, s) > .86f && wx - Fl(wx) > .3f && wy - Fl(wy) > .4f) c = RGB(.92f, .76f, .34f); } } }
                    else if (k == 2) { c = RGB(.20f, .19f, .18f); if (Mathf.Abs(x) < .34f && py < .46f && py > -.44f) c = Mul(RGB(.42f, .42f, .40f), .8f + .4f * N(u, .5f, 60, s)); if (Mathf.Abs(x) < .075f && py < .46f && py > -.44f) c = Mix(RGB(.65f, .06f, .05f), RGB(.10f, .01f, .01f), Mathf.Abs(x) * 12); if (x < .11f && x > .02f && py > -.10f && py < .12f && Mathf.Abs(py * 14 - Mathf.Round(py * 14)) < .34f) c = RGB(.55f, .52f, .46f); }
                    else if (k == 3) { c = RGB(.86f, .83f, .72f); float g = Mathf.Sqrt(x * x + (py - .10f) * (py - .10f)); if (py < .02f && g > .30f && g < .44f + .02f * Mathf.Sin(x * 30)) { c = RGB(.55f, .05f, .05f); float t = x * 11; if (Mathf.Abs(t - Mathf.Round(t)) > .10f && g > .325f && g < .415f) c = RGB(.95f, .93f, .86f); } if ((Mathf.Abs(x) - .20f) * (Mathf.Abs(x) - .20f) + (py - .22f) * (py - .22f) < .0065f) c = RGB(.05f, .04f, .04f); }
                    else if (k == 4) { c = Mix(RGB(.05f, .16f, .24f), RGB(.55f, .75f, .82f), v); for (int b = 0; b < 11; b++) { float bx = -.7f + b * .14f, L = .15f + .45f * H(b, 0, s), t = (.70f - py) / L; if (t > 0 && t < 1 && Mathf.Abs(x - bx) < .065f * (1 - t)) c = RGB(.90f, .97f, 1f); } if (Mathf.Abs(x) < .20f && py < .05f && py > -.5f && Mathf.Abs(x) < .20f + .1f * py) c = RGB(.05f, .10f, .15f); if (x * x + (py - .13f) * (py - .13f) < .013f) c = RGB(.05f, .10f, .15f); }
                    else if (k == 5) { float q = Mathf.Max(Mathf.Abs(x) * 1.1f, Mathf.Abs(py)); float t = Mathf.Log(q + .02f) * 3.2f; c = Mathf.Abs(t - Mathf.Round(t)) < .22f ? RGB(.80f, .32f, .10f) : RGB(.12f, .05f, .08f); if (Mathf.Abs(x) < .035f && py < .06f && py > -.10f || x * x + (py - .08f) * (py - .08f) < .0014f) c = RGB(.01f, .01f, .01f); }
                    else { float n = N(u * .5f, v, 120, s) * .5f + N(u, v, 60, s + 1) * .5f; c = Mul(RGB(.72f, .76f, .80f), n * 1.1f); float hd = Mathf.Sqrt(x * x * 1.5f + (py - .06f) * (py - .06f)); if (hd < .36f) c = Mul(c, .35f); if ((Mathf.Abs(x) - .11f) * (Mathf.Abs(x) - .11f) + (py - .12f) * (py - .12f) < .0024f) c = RGB(.95f, .98f, 1f); if (Mathf.Abs(py + .10f) < .05f && n > .4f) c = RGB(.92f, .95f, .98f); }
                    if (y < -.36f && k != 3) c = Mix(c, RGB(.03f, .03f, .04f), .75f); if (db < .0105f) c = k == 3 ? RGB(.50f, .05f, .05f) : k == 4 ? RGB(.85f, .95f, 1f) : RGB(.94f, .86f, .66f); if (ds < .0036f) c = k == 3 ? RGB(.3f, .1f, .1f) : RGB(.70f, .66f, .58f);
                }
                c = Mul(c, 1 - .22f * Step(.03f, 0, crease)); c = Mix(c, RGB(.34f, .28f, .20f), Step(.46f, .80f, dirt) * .55f); return Mul(c, .92f + .14f * N(u, v, 60, s + 6));
            }, true, true);
        }

        /// <summary>Sixteen close-up materials for the cosmetics. The see-through part of the picture stores how shiny each spot is.</summary>
        static Tex Fabrics()
        {
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(3, Fl(U * 4)), cy = Mathf.Min(3, Fl(V * 4)); float u = (U * 4 - cx - .02f) / .96f, v = (V * 4 - cy - .02f) / .96f; const float T = 6.2831853f;
                switch (cy * 4 + cx)
                {
                    case 1: { float n = N(u, v, 90, 6010) * .5f + N(u, v, 160, 6011) * .5f, f = 0; for (int i = 0; i < 3; i++) f = Mathf.Max(f, Crack(u, v, 10 + i * 3, 6020 + i, .012f)); return RGB(.62f + .30f * n + .10f * f, .62f + .30f * n + .10f * f, .62f + .30f * n + .10f * f, .10f); }
                    case 2: { float x = u * 7, y = v * 9; int xi = Fl(x); float fx = x - xi, s = fx < .5f ? 1 : -1, px = Mathf.Abs(fx - .5f) * 2, yy = y + px * .55f, fy = yy - Fl(yy), e = Mathf.Sqrt((px - .5f) * (px - .5f) * 3.4f + (fy - .5f) * (fy - .5f) * 3.0f), k = Mathf.Clamp01(1.15f - e * e * 1.3f), tw = .5f + .5f * Mathf.Sin((yy * 3 + px * 2 * s) * T); float c = .20f + .74f * k * (.80f + .20f * tw) * (.92f + .16f * N(u, v, 120, 6030)); return RGB(c, c, c, .12f); }
                    case 3: { float best = 9, sec = 9; int per = 26; int xi = Fl(u * per), yi = Fl(v * per); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = Mod(xi + i, per), b = Mod(yi + j, per); float dx = xi + i + H(a, b, 6040) - u * per, dy = yi + j + H(a, b, 6041) - v * per, q = Mathf.Sqrt(dx * dx + dy * dy); if (q < best) { sec = best; best = q; } else if (q < sec) sec = q; } float k = Step(0, .28f, sec - best), c = .46f + .42f * k + .10f * F(u, v, 5, 6045); return RGB(c, c * .985f, c * .97f, .30f + .35f * k); }
                    case 4: { float s = N(u, v * .02f + .5f, 200, 6050) * .5f + N(u, v, 130, 6051) * .5f, d = Step(.72f, .80f, F(u, v, 12, 6052, 4)); float c = .84f + .14f * s; return Mix(RGB(c, c, c, .96f), RGB(.55f, .47f, .36f, .60f), d * .45f); }
                    case 5: { float s = N(.5f, v, 240, 6060) * .6f + N(u * .5f, v, 200, 6061) * .4f, r = Step(.70f, .80f, F(u, v, 8, 6062, 5)); return Mix(RGB(.66f + .28f * s, .67f + .28f * s, .69f + .28f * s, .74f), RGB(.44f, .34f, .27f, .22f), r * .55f); }
                    case 6: { float c = .94f + .05f * F(u, v, 5, 6070), k = 0; for (int i = 0; i < 3; i++) { float a = i * 1.05f, x = u * Mathf.Cos(a) + v * Mathf.Sin(a); k = Mathf.Max(k, Step(.975f, 1f, N(x, .3f + i * .2f, 300, 6071 + i)) * Step(.5f, .7f, F(u, v, 5, 6075 + i, 3))); } return RGB(c, c, c, .82f - .5f * k); }
                    case 7: { float k = Mathf.Max(Crack(u, v, 7, 6080, .0050f), Crack(u, v, 11, 6090, .0040f) * .7f) * Step(.36f, .6f, F(u, v, 3, 6085, 3)); return Mix(RGB(.97f, .965f, .95f, .88f), RGB(.42f, .36f, .30f, .25f), k); }
                    case 8: { float w = N(u, v, 230, 6100), a = F(u, v * .3f, 7, 6101, 3); float c = .74f + .18f * a + .10f * w; return RGB(c, c, c, .55f); }
                    case 9: { float n = N(u, v, 200, 6110), k = Step(.52f, .72f, F(u, v, 6, 6111, 5)); return Mix(RGB(.86f + .12f * n, .86f + .12f * n, .86f + .12f * n, .28f), RGB(.36f, .33f, .30f, .08f), k * .55f); }
                    case 10: { float g = F(u, v * 4, 5, 6120, 4), l = .5f + .5f * Mathf.Sin((v * 10 + g * 2.2f) * T); return RGB(.52f + .34f * l, .50f + .33f * l, .47f + .32f * l, .34f); }
                    case 11: { float n = F(u, v, 12, 6130, 5); return RGB(.74f + .30f * n, .74f + .30f * n, .74f + .30f * n, .62f); }
                    case 12: { int per = 34, xi = Fl(u * per), yi = Fl(v * per); float h = H(xi, yi, 6140), fx = u * per - xi - .5f, fy = v * per - yi - .5f, e = Mathf.Max(Mathf.Abs(fx), Mathf.Abs(fy)); float c = e > .44f ? .40f : .58f + .42f * h; return RGB(c, c, c, .55f + .45f * H(xi, yi, 6141)); }
                    case 13: { float n = N(u, v, 210, 6150), a = F(u, v, 6, 6151, 4); float c = .50f + .34f * a + .18f * n; return RGB(c, c, c, .06f); }
                    case 14: { float s = N(u, .5f, 60, 6160) * .5f + N(u, v * .2f + .1f, 30, 6161) * .5f, r = .5f + .5f * Mathf.Sin(v * 9 * T); return RGB(.60f + .30f * s + .10f * r, .59f + .30f * s + .10f * r, .56f + .30f * s + .10f * r, .55f); }
                    case 15: return RGB(.96f, .96f, .97f, 1f);
                    default: { float c = .90f + .10f * N(u, v, 160, 6000); return RGB(c, c, c, .18f); }
                }
            }, true);
        }

        /// <summary>Paints the coloured haze of every neon sign into one picture.</summary>
        public static Tex Halos(List<Geo.Halo> list)
        {
            const int W = 1024, Hh = 2048; int cw = W / Geo.HaloCols, ch = Hh / Geo.HaloRows; var t = new Tex { size = W, tall = Hh, px = new Color32[W * Hh], clamp = true };
            Parallel.For(0, list.Count, i =>
            {
                Geo.Halo q = list[i]; int ox = i % Geo.HaloCols * cw, oy = i / Geo.HaloCols * ch; var p = new Pen(); foreach (Vector2[] l in q.lines) for (int j = 0; j + 1 < l.Length; j++) p.seg.Add(new Vector4(l[j].x, l[j].y, l[j + 1].x, l[j + 1].y));
                for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++)
                    {
                        float u = (x + .5f) / cw, v = (y + .5f) / ch, d = p.seg.Count == 0 ? 9 : Near(p, (u - .5f) * q.w, (v - .5f) * q.h), a = .62f * Mathf.Exp(-d / (q.size * .10f)) + .30f * Mathf.Exp(-d / (q.size * .42f)), e = Mathf.Min(Mathf.Min(u, 1 - u) * q.w, Mathf.Min(v, 1 - v) * q.h);
                        byte b = (byte)(255 * Mathf.Pow(Mathf.Clamp01(a * Step(0, q.size * 1.7f, e)), 1 / 2.2f)); t.px[(oy + y) * W + ox + x] = new Color32(b, b, b, 255);
                    }
            });
            return t;
        }

        static Tex Decals()
        {
            Pen run = Write(new[] { "RUN" }, 'T', .5f, .52f, .80f, .62f, 3, true), hears = Write(new[] { "it hears", "you" }, 'T', .5f, .55f, .86f, .36f, 4, true), up = Write(new[] { "don't", "look up" }, 'T', .5f, .55f, .84f, .36f, 5, true);
            Pen missing = Write(new[] { "MISSING" }, 'R', .5f, .865f, .60f, .17f, 0, false), sale = Write(new[] { "SALE" }, 'R', .5f, .70f, .62f, .34f, 0, false), off = Write(new[] { "70% OFF" }, 'R', .5f, .26f, .56f, .22f, 0, false), film = Write(new[] { "THE LAST", "SHOPPER" }, 'R', .5f, .20f, .58f, .14f, 0, false);
            return Make(2048, (U, V) =>
            {
                int cx = Mathf.Min(3, Fl(U * 4)), cy = Mathf.Min(3, Fl(V * 4)); float u = U * 4 - cx, v = V * 4 - cy, x = u * 2 - 1, y = v * 2 - 1, r = Mathf.Sqrt(x * x + y * y), fade = Step(1, .55f, r);
                switch (cy * 4 + cx)
                {
                    case 0: { float k = Mathf.Max(Crack(u, v, 3, 2000, .016f), Crack(u, v, 6, 2010, .010f)); return RGB(.05f, .045f, .04f, k * fade * .95f); }
                    case 1: { float n = F(u, v * .1f, 14, 2020, 3), a = Step(.40f, .65f, n) * Step(0, .85f, v) * Step(1, .97f, v) * Step(1, .7f, Mathf.Abs(x)); return RGB(.15f, .11f, .07f, a * .8f); }
                    case 2: { float n = F(u, v, 5, 2030); return RGB(.07f, .06f, .05f, Step(.35f, .7f, n) * fade * .85f); }
                    case 3: { float a = 0; for (int i = 0; i < 4; i++) { float c = -.5f + i * .33f + .16f * y + .04f * Mathf.Sin(y * 6 + i), w = .055f * (1 - y * y); if (Mathf.Abs(x - c) < w * (.6f + .8f * N(u, v, 30, 2040))) a = 1; } return RGB(.06f, .05f, .05f, a * .95f); }
                    case 4: { float a = 0; for (int h = 0; h < 2; h++) { float hx = x + .45f - h * .9f, hy = y + (h == 0 ? .1f : -.15f); if (hx * hx / .055f + (hy + .1f) * (hy + .1f) / .06f < 1) a = 1; for (int i = 0; i < 5; i++) { float an = -.95f + i * .42f + (h == 0 ? .1f : -.1f), dx = Mathf.Sin(an), dy = Mathf.Cos(an), t = hx * dx + (hy + .1f) * dy, s = Mathf.Abs(hx * dy - (hy + .1f) * dx); if (t > 0 && t < .50f - .07f * Mathf.Abs(i - 2) && s < .052f) a = 1; } } return RGB(.10f, .08f, .07f, a * Step(.22f, .5f, F(u, v, 10, 2050)) * .9f); }
                    case 5: return Spray(run, u, v, RGB(.55f, .10f, .08f), 2060);
                    case 6: return Spray(hears, u, v, RGB(.75f, .72f, .66f), 2070);
                    case 7: return Spray(up, u, v, RGB(.12f, .12f, .12f), 2080);
                    case 8:
                        {
                            float torn = .92f + .06f * N(u, v, 20, 2090); if (Mathf.Abs(x) > .72f * torn || Mathf.Abs(y) > .95f * torn) return RGB(0, 0, 0, 0);
                            Color c = Mul(RGB(.80f, .76f, .64f), .75f + .35f * F(u, v, 5, 2091)); if (v > .76f && Near(missing, u, v) < .012f) c = RGB(.45f, .07f, .06f);
                            if (Mathf.Abs(x) < .46f && y > -.38f && y < .48f) { c = RGB(.30f, .29f, .27f); float hx = x, hy = y - .15f; if (hx * hx / .035f + hy * hy / .05f < 1 || (hx * hx / .13f + (y + .40f) * (y + .40f) / .10f < 1)) c = RGB(.10f, .10f, .10f); c = Mul(c, .6f + .8f * N(u, v, 60, 2092)); }
                            if (y < -.5f && y > -.85f && Mathf.Abs(x) < .5f && Fl(v * 40) % 2 == 0 && N(u, 0, 40, 2093) > .25f) c = RGB(.2f, .19f, .17f); return c;
                        }
                    case 9: { float torn = .93f + .05f * N(u, v, 20, 2100); if (Mathf.Abs(x) > .78f * torn || Mathf.Abs(y) > .95f * torn) return RGB(0, 0, 0, 0); Color c = y > -.1f ? RGB(.62f, .14f, .11f) : RGB(.80f, .70f, .34f); if (Near(sale, u, v) < .022f || Near(off, u, v) < .012f) c = y > -.1f ? RGB(.88f, .84f, .74f) : RGB(.35f, .08f, .07f); return Mix(c, RGB(.35f, .30f, .22f), Step(.40f, .75f, F(u, v, 4, 2101)) * .8f); }
                    case 10: { float an = .3f, px = x * Mathf.Cos(an) - y * Mathf.Sin(an), py = x * Mathf.Sin(an) + y * Mathf.Cos(an); if (Mathf.Abs(px) > .55f + .03f * N(u, v, 20, 2110) || Mathf.Abs(py) > .72f) return RGB(0, 0, 0, 0); Color c = Mul(RGB(.68f, .65f, .56f), .75f + .4f * F(u, v, 5, 2111)); if (py > .45f && py < .62f && Mathf.Abs(px) < .45f && N(px * 3 + 9, 0, 12, 2112) > .3f) c = Mul(c, .3f); if (py < .38f && Fl((py + 1) * 26) % 2 == 0 && Mathf.Abs(Mathf.Abs(px) - .25f) < .21f) c = Mul(c, .55f); return c; }
                    case 11: { for (int i = 0; i < 26; i++) { float lx = H(i, 0, 2120) * 1.7f - .85f, ly = H(i, 1, 2120) * 1.7f - .85f, an = H(i, 2, 2120) * 6.28f, dx = x - lx, dy = y - ly, a = dx * Mathf.Cos(an) + dy * Mathf.Sin(an), b = -dx * Mathf.Sin(an) + dy * Mathf.Cos(an); if (Mathf.Abs(a) < .12f && Mathf.Abs(b) < .05f * (1 - a * a / .0144f)) { Color c = Mix(RGB(.34f, .20f, .09f), RGB(.24f, .22f, .10f), H(i, 3, 2120)); if (Mathf.Abs(b) < .006f) c = Mul(c, .6f); return c; } } return RGB(.2f, .15f, .1f, 0); }
                    case 12: { float n = r + (F(u, v, 4, 2130) - .5f) * .9f, a = Step(.75f, .68f, n), rim = Step(.55f, .72f, n) * a; Color c = Mix(RGB(.035f, .045f, .05f), RGB(.16f, .20f, .22f), rim); c = Mix(c, RGB(.30f, .38f, .44f), Step(.03f, 0, Mathf.Abs(F(u, v, 5, 2131) - .52f)) * .4f); c.a = a * .88f; return c; }
                    case 13: { float n = F(u, v, 7, 2140); Color c = Mul(RGB(.18f, .25f, .09f), .5f + N(u, v, 50, 2141)); c.a = Step(.42f, .56f, n + (1 - r) * .15f) * fade; return c; }
                    case 14: { if (Mathf.Abs(x) > .7f || Mathf.Abs(y) > .97f) return RGB(0, 0, 0, 0); Color c = Mix(RGB(.05f, .07f, .10f), RGB(.45f, .13f, .08f), Step(.6f, -.5f, y)); float ey = y - .25f; for (int i = -1; i <= 1; i += 2) { float ex = x - i * .2f; if (ex * ex / .012f + ey * ey / .004f < 1) c = RGB(.95f, .75f, .30f); } if (y < -.1f && Mathf.Abs(x) < .09f + .28f * Mathf.Max(0, N(u, 0, 9, 2150) - .1f) * (-.1f - y) * 2) c = RGB(.03f, .03f, .03f); if (Near(film, u, v) < .008f) c = RGB(.85f, .80f, .70f); return Mix(c, RGB(.2f, .18f, .15f), Step(.48f, .8f, F(u, v, 5, 2151)) * .7f); }
                    default: { float a = 0, sh = 1; for (int i = 0; i < 34; i++) { float lx = (H(i, 0, 2160) - H(i, 4, 2160)) * .95f, ly = (H(i, 1, 2160) - H(i, 5, 2160)) * .95f, s = .02f + .07f * H(i, 2, 2160) * H(i, 3, 2160), q = (Mathf.Abs(x - lx) + Mathf.Abs(y - ly) * (.7f + H(i, 6, 2160))) / s; if (q < 1) { a = 1; sh = .6f + .6f * H(i, 7, 2160); } } return Mul(RGB(.42f, .40f, .36f, a), sh); }
                }
            }, true, true);
        }
    }
}
