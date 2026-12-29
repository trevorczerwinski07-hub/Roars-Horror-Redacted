using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>
    /// The cosmetics themselves. Head, face and neck items are built around the middle of the head, looking along +z.
    /// Hand items are built around the paw, with the fingers pointing along +z.
    /// </summary>
    public static class CosmeticModels
    {
        const string M = "Cos";
        // materials on the close-up sheet
        const int Matte = 0, Felt = 1, Knit = 2, Leather = 3, Gold = 4, Steel = 5, Plastic = 6, China = 7, Satin = 8, Rubber = 9, Wood = 10, Cap = 11, Foil = 12, Velvet = 13, Horn = 14, Lens = 15;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        /// <summary>Colour + which material + glow (0 to 3.9).</summary>
        static Vector4 K(float r, float g, float b, int mat, float glow = 0) { return new Vector4(r, g, b, mat + .02f + Mathf.Min(glow, 3.9f) * .24f); }
        static Vector4 Mix(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w); }
        static float St(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static readonly Vector4 Au = K(1f, .80f, .36f, Gold), Ag = K(.93f, .94f, .97f, Steel);

        static Vector3[] Ring(float x, float y, float z, float r, char axis, float from = 0, float to = 360, int n = 32)
        {
            var v = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float a = (from + (to - from) * i / n) * .0174533f, c = r * Mathf.Cos(a), s = r * Mathf.Sin(a); v[i] = axis == 'y' ? V(x + c, y, z + s) : axis == 'z' ? V(x + c, y + s, z) : V(x, y + s, z + c); }
            return v;
        }
        static void Clayed(Geo g, Func<Vector3, float> d, Func<Vector3, Vector3, Vector4> paint, Vector3 lo, Vector3 hi, float cell, float crease = .02f, Xf? at = null)
        { Clay.Place(g, M, Clay.Wrap(d, (p, n, o) => paint(p, n), lo, hi, cell, .10f, crease), at ?? Xf.Id); }
        static float Star(float x, float y, float r, float rf)
        {
            x = Mathf.Abs(x); float d = Mathf.Max(x * .809017f + y * -.587785f, 0) * 2; x -= d * .809017f; y -= d * -.587785f; d = Mathf.Max(x * -.809017f + y * -.587785f, 0) * 2; x -= d * -.809017f; y -= d * -.587785f; x = Mathf.Abs(x); y -= r;
            float bx = rf * .587785f, by = rf * .809017f - 1, h = Mathf.Clamp((x * bx + y * by) / (bx * bx + by * by), 0, r); float ex = x - bx * h, ey = y - by * h; return Mathf.Sqrt(ex * ex + ey * ey) * (y * bx - x * by >= 0 ? 1 : -1);
        }
        static void Temples(Geo g, float x, Vector4 c, float r) { foreach (float s in new[] { -1f, 1f }) g.Tube(M, Xf.Id, new[] { V(s * x, .024f, .180f), V(s * (x + .018f), .026f, .165f), V(s * .158f, .030f, .05f), V(s * .160f, .028f, -.03f), V(s * .156f, .005f, -.065f), V(s * .150f, -.025f, -.078f) }, r, c, 8); }
        /// <summary>A flat cut stone with a table and four sloped sides. Square stones sit straight, others stand on a point.</summary>
        static void Jewel(Geo g, Xf f, float w, float h, float d, Vector4 c, bool square = false)
        {
            Vector3[] o = square ? new[] { V(-w, -h, 0), V(w, -h, 0), V(w, h, 0), V(-w, h, 0) } : new[] { V(0, -h, 0), V(w, 0, 0), V(0, h, 0), V(-w, 0, 0) }; var t = new Vector3[4]; for (int i = 0; i < 4; i++) t[i] = V(o[i].x * .58f, o[i].y * .58f, d); Vector2 z = Vector2.zero;
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Vector3 n = Vector3.Cross(o[j] - o[i], t[i] - o[i]); n = n * (1 / n.magnitude); if (n.z < 0) n = n * -1f; Vector4 k = c * (i % 2 == 0 ? .82f : 1.1f); k.w = c.w; g.Quad(M, f.Pt(o[i]), f.Pt(o[j]), f.Pt(t[j]), f.Pt(t[i]), f.Dir(n), z, Vector2.right * .3f, Vector2.one * .3f, Vector2.up * .3f, k, 9); g.Bar(M, f, o[i], o[j], .0024f, Au, 5); }
            g.Quad(M, f.Pt(t[0]), f.Pt(t[1]), f.Pt(t[2]), f.Pt(t[3]), f.z, z, Vector2.right * .3f, Vector2.one * .3f, Vector2.up * .3f, c, 9);
            if (square) foreach (Vector3 q in o) g.Box(M, f, q.x, q.y, .001f, .0065f, .0065f, .0070f, Au, 9, false);
        }
        /// <summary>A pointed gold petal with a ridge down the middle.</summary>
        static void Petal(Geo g, Xf f, float w, float h, Vector4 c)
        {
            const int n = 12; Func<float, float> W = t => t >= 1 ? 0 : w * (.42f + .58f * Mathf.Sin(Mathf.Min(1, t / .42f) * 1.5708f)) * Mathf.Pow(Mathf.Clamp01((1 - t) / .58f), t > .42f ? .80f : 0), R = t => .0080f * (1 - .55f * t);
            for (int i = 0; i < n; i++) { float a = i / (float)n, b = (i + 1f) / n; foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) { Vector3 p = V(0, a * h, z * R(a)), q = V(0, b * h, z * R(b)), e = V(s * W(a), a * h, z * .0014f), d = V(s * W(b), b * h, z * .0014f), k = Vector3.Cross(q - p, e - p); if (k.magnitude < 1e-12f) continue; k = k * (1 / k.magnitude); if (k.z * z < 0) k = k * -1f; g.Quad(M, f.Pt(p), f.Pt(e), f.Pt(d), f.Pt(q), f.Dir(k), new Vector2(0, a), new Vector2(.2f, a), new Vector2(.2f, b), new Vector2(0, b), c, 9); } foreach (float s in new[] { -1f, 1f }) g.Bar(M, f, V(s * W(a), a * h, 0), V(s * W(b), b * h, 0), .0021f, c, 5); }
        }
        static void Gem(Geo g, Xf f, float r, Vector4 c) { g.Lathe(M, f, 8, c, false, r * .70f, -r * .15f, r, .0f, r * .62f, r * .42f, 0, r * .46f); }

        public static MeshBuf Make(string id, bool right = false)
        {
            var g = new Geo(); Xf o = Xf.Id; float side = right ? -1 : 1;
            switch (id)
            {
                case "party_hat":
                    {
                        g.Lathe(M, o, 36, K(.88f, .16f, .48f, Foil), false, .130f, .115f, .096f, .215f, .062f, .315f, .030f, .405f, .006f, .460f);
                        for (int k = 0; k < 4; k++) { var v = new Vector3[22]; for (int i = 0; i < 22; i++) { float t = i / 21f, a = k * 1.5708f + t * 5.2f, rr = .131f - .125f * t; v[i] = V(rr * Mathf.Cos(a), .118f + .335f * t, rr * Mathf.Sin(a)); } g.Tube(M, o, v, .0065f, k % 2 == 0 ? Au : K(.25f, .85f, .95f, Foil), 6); }
                        for (int i = 0; i < 22; i++) { float t = .08f + .75f * ((i * .381966f) % 1f), a = i * 2.4f, rr = .131f - .125f * t; Gem(g, o.At(rr * Mathf.Cos(a), .118f + .335f * t, rr * Mathf.Sin(a), 90 - a * 57.2958f, 70), .0085f, i % 3 == 0 ? K(1f, .95f, .4f, Plastic, .15f) : K(.95f, .95f, 1f, Plastic, .1f)); }
                        var fr = new Vector3[73]; for (int i = 0; i < 73; i++) { float a = i * 5 * .0174533f, w = Mathf.Sin(i * 1.5708f); fr[i] = V((.137f + .012f * w) * Mathf.Cos(a), .117f + .010f * Mathf.Cos(i * 1.5708f), (.137f + .012f * w) * Mathf.Sin(a)); } g.Tube(M, o, fr, .0085f, K(.98f, .95f, .88f, Satin), 6);
                        var rnd = new System.Random(4); for (int i = 0; i < 46; i++) { float a = i * 2.39996f, y = 1 - 1.6f * i / 46f, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)); Vector3 dir = V(q * Mathf.Cos(a), y, q * Mathf.Sin(a)); float L = .036f + .016f * (float)rnd.NextDouble(); g.Bar(M, o.At(0, .462f, 0), dir * .004f, dir * L, .0024f, i % 3 == 0 ? Au : i % 3 == 1 ? K(.95f, .30f, .60f, Foil) : K(.35f, .85f, .95f, Foil), 4); } break;
                    }
                case "bucket":
                    Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z), t = (p.y - .10f) / .30f, rr = .192f - .052f * t, d = Mathf.Max(Mathf.Abs(q - rr + .006f) - .0125f, Mathf.Abs(p.y - .25f) - .150f); d = Clay.U(d, Mathf.Max(q - .142f, Mathf.Abs(p.y - .392f) - .012f), .012f); d = Clay.U(d, Clay.RingY(p, V(0, .102f, 0), .194f, .0105f), .008f); d -= .004f * (Clay.Bump(p.y - .19f, .008f) + Clay.Bump(p.y - .215f, .008f) + Clay.Bump(p.y - .335f, .008f)); return d + .0095f * Clay.Bump(Clay.Ball(p, V(.12f, .27f, .11f), .02f), .035f) + .0080f * Clay.Bump(Clay.Ball(p, V(-.15f, .22f, .05f), .01f), .03f); }, (p, n) => Mix(K(.80f, .83f, .87f, Steel), K(.42f, .27f, .17f, Steel), St(.56f, .72f, Clay.F(p * 14)) * .85f), V(-.22f, .08f, -.22f), V(.22f, .42f, .22f), .0140f);
                    foreach (float s in new[] { -1f, 1f }) { g.Lathe(M, o.At(s * .186f, .150f, 0, 0, 0, s * -90), 14, Ag, false, .018f, 0, .018f, .006f, .009f, .010f, .009f, .018f, 0, .019f); } g.Tube(M, o, Ring(0, .150f, 0, .200f, 'z', 184, 356, 20), .0050f, Ag, 7); g.Lathe(M, o.At(-.045f, -.050f, 0, 0, 0, -90), 14, K(.62f, .40f, .22f, Wood), false, .008f, 0, .015f, .006f, .0165f, .045f, .015f, .084f, .008f, .090f); break;
                case "traffic_cone":
                    Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z); float d = Clay.Box(p, V(0, .128f, 0), .185f, .016f, .185f, .012f); float t = Mathf.Clamp01((p.y - .14f) / .41f); d = Clay.U(d, Mathf.Max((q - (.140f - .110f * t)) * .96f, Mathf.Max(.13f - p.y, p.y - .55f)), .022f); foreach (int i in new[] { 0, 1, 2, 3 }) d = Clay.Cut(d, Clay.Box(p, V(i < 2 ? (i * 2 - 1) * .19f : 0, .115f, i < 2 ? 0 : ((i - 2) * 2 - 1) * .19f), .045f, .010f, .045f, .004f), .004f); d = Clay.Cut(d, Mathf.Max(q - .018f, .50f - p.y), .006f); return d + .003f * (Clay.F(p * 22) - .5f); }, (p, n) => Mix(K(1f, .40f, .07f, Rubber), K(.40f, .20f, .12f, Rubber), St(.52f, .74f, Clay.F(p * 12 + V(1, 4, 2)))), V(-.21f, .10f, -.21f), V(.21f, .57f, .21f), .0128f);
                    foreach (var b in new[] { new[] { .245f, .345f }, new[] { .405f, .470f } }) { Func<float, float> R = y => .1405f - .110f * ((y - .14f) / .41f) + .0022f; g.Lathe(M, o, 32, K(.95f, .96f, .98f, Foil), false, R(b[0]) - .002f, b[0] - .001f, R(b[0]), b[0], R(b[1]), b[1], R(b[1]) - .002f, b[1] + .001f); } break;
                case "top_hat":
                    Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z), a = q > 1e-4f ? p.x * p.x / (q * q) : 0, curl = .040f * St(.16f, .262f, q) * a + .010f * St(.235f, .262f, q); float brim = Mathf.Max(Mathf.Abs(p.y - .125f - curl) - .0115f, q - (.262f - .022f * (1 - a))) * .92f; brim = Clay.U(brim, Mathf.Sqrt(Mathf.Pow(q - (.258f - .022f * (1 - a)), 2) + Mathf.Pow(p.y - .128f - curl, 2)) - .0135f, .006f); float t = Mathf.Clamp01((p.y - .125f) / .32f), rr = .148f - .010f * Mathf.Sin(t * 3.1416f) + .026f * t * t; float body = Mathf.Max(q - rr, Mathf.Max(.12f - p.y, p.y - .445f + .05f * q * q)); body = Clay.Both(body, p.y - .452f, .02f); return Clay.U(brim, body, .012f) + .006f * (Clay.F(p * 9) - .5f); }, (p, n) => Mix(K(.20f, .19f, .24f, Felt), K(.33f, .30f, .32f, Felt), St(.5f, .75f, Clay.F(p * 8))), V(-.285f, .08f, -.285f), V(.285f, .47f, .285f), .0160f);
                    g.Lathe(M, o, 40, K(.62f, .08f, .13f, Satin), false, .150f, .140f, .1535f, .143f, .1505f, .196f, .147f, .199f); { var bk = new[] { V(-.026f, .146f, .158f), V(-.026f, .194f, .156f), V(.026f, .194f, .156f), V(.026f, .146f, .158f), V(-.026f, .146f, .158f) }; g.Tube(M, o, bk, .0052f, Au, 7); g.Bar(M, o, V(0, .146f, .160f), V(0, .194f, .158f), .0032f, Au, 6); }
                    { Vector3 pv = V(.128f, .150f, .078f); for (int i = 0; i < 26; i++) { float t = i / 25f; Vector3 q = V(.128f + .050f * t, .150f + .235f * t, .078f - .075f * t * t); if (i > 0) g.Bar(M, o, pv, q, .0028f * (1.1f - t), K(.95f, .92f, .84f, Horn), 5); float w = .040f * Mathf.Sin(Mathf.Clamp01(t * 1.05f + .06f) * 3.1416f); foreach (float s in new[] { -1f, 1f }) g.Bar(M, o, q, q + V(-s * w * .35f, w * .75f, s * w), .0030f, i > 19 ? K(.12f, .30f, .36f, Satin) : i % 5 == 4 ? K(.72f, .22f, .14f, Satin) : K(.86f, .40f, .16f, Satin), 4); pv = q; } }
                    foreach (int i in new[] { 0, 1 }) g.Box(M, o.At(-.120f - i * .012f, .205f + i * .008f, .098f, -46, 0, 14 + i * 16), 0, 0, 0, .046f, .066f, .0016f, K(.96f, .94f, .88f, Matte), 9, false); break;
                case "mushroom":
                    Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z), a = Mathf.Atan2(p.z, p.x), R = .305f + .012f * Mathf.Sin(a * 3 + 1) + .008f * Mathf.Sin(a * 7), t = q / R; float top = .345f - .195f * t * t - .035f * t * t * t * t * t * t, bot = .150f - .035f * t * t + .004f * Mathf.Sin(a * 46) * St(.10f, .16f, q); float d = Mathf.Max(p.y - top, bot - p.y) * .72f; d = Clay.Both(d, q - R, .035f); return d; }, (p, n) => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (n.y < -.12f) return Mix(K(.93f, .84f, .68f, Cap), K(.60f, .45f, .34f, Cap), .5f + .5f * Mathf.Sin(Mathf.Atan2(p.z, p.x) * 46)); return Mix(Mix(K(.90f, .16f, .10f, Cap), K(.52f, .05f, .06f, Cap), St(.12f, .32f, q)), K(.98f, .45f, .22f, Cap), St(.60f, .8f, Clay.F(p * 9)) * .5f); }, V(-.34f, .09f, -.34f), V(.34f, .37f, .34f), .0172f, .03f);
                    { var rnd = new System.Random(7); for (int i = 0; i < 19; i++) { float t = i == 0 ? .05f : .20f + .72f * ((i * .618f) % 1f), a = i * 2.39996f, R = .305f, q = t * R, y = .345f - .195f * t * t - .035f * Mathf.Pow(t, 6), sl = (.39f * t + .21f * Mathf.Pow(t, 5)) / R, z = .014f + .026f * (float)rnd.NextDouble() * (1.15f - t * .5f); Xf f = o.At(q * Mathf.Cos(a), y - .004f, q * Mathf.Sin(a), 90 - a * 57.2958f, Mathf.Atan(sl) * 57.2958f); g.Lathe(M, f, 11, K(.98f, .95f, .86f, Cap), false, z, 0, z * .92f, z * .22f, z * .6f, z * .40f, 0, z * .46f); } }
                    foreach (var b in new[] { new[] { .150f, .205f, .6f }, new[] { .105f, -.215f, .42f } }) { Xf f = o.At(b[0], b[1] > 0 ? .245f : .235f, b[1] * .8f, 0, b[1] > 0 ? 16 : -14); float k = b[2]; g.Lathe(M, f, 14, K(.95f, .88f, .74f, Cap), false, .022f * k, 0, .017f * k, .05f * k, .020f * k, .11f * k); g.Lathe(M, f, 18, K(.88f, .18f, .12f, Cap), false, .012f * k, .095f * k, .070f * k, .098f * k, .074f * k, .108f * k, .056f * k, .140f * k, .026f * k, .158f * k, 0, .162f * k); } break;
                case "horns":
                    Clayed(g, p => { Vector3 m = Clay.Mir(p); float d = 9; Vector3 a = V(.108f, .145f, .015f); for (int i = 0; i < 13; i++) { float t = (i + 1) / 13f, an = t * 2.35f; Vector3 b = V(.108f + .150f * Mathf.Sin(an * .92f), .145f + .300f * t * t + .055f * t, .015f - .085f * Mathf.Sin(t * 2.2f) + .10f * t * t); float ra = .046f * Mathf.Pow(1.03f - (i / 13f), .85f) + .002f, rb = .046f * Mathf.Pow(1.03f - t, .85f) + .001f; d = Clay.U(d, Clay.Limb(m, a, b, ra + .0035f * (1 - t), rb), .0045f); a = b; } return d; }, (p, n) => Mix(K(.52f, .16f, .12f, Horn), K(.98f, .90f, .74f, Horn), St(.22f, .44f, p.y)), V(-.30f, .08f, -.12f), V(.30f, .53f, .13f), .0085f);
                    g.Tube(M, o, Ring(0, .075f, .01f, .168f, 'z', 4, 176, 26), .0125f, K(.24f, .16f, .13f, Leather), 9); foreach (float s in new[] { -1f, 1f }) { g.Lathe(M, o.At(s * .108f, .125f, .014f, 0, 0, s * -20), 22, K(.30f, .20f, .16f, Leather), false, .052f, 0, .054f, .008f, .053f, .026f, .046f, .031f); for (int i = 0; i < 9; i++) { float a = i * 40 * .0174533f; g.Ball(M, o.At(s * .108f, .125f, .014f, 0, 0, s * -20).At(.053f * Mathf.Cos(a), .017f, .053f * Mathf.Sin(a)), .0060f, .0060f, .0060f, Ag, 7, false); } } break;
                case "headphones":
                    Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + (p.y - .02f) * (p.y - .02f)) - .197f, d = Clay.Box(V(q, 0, p.z), Vector3.zero, .010f, .01f, .026f, .009f); d = Mathf.Max(d, .085f - p.y); float a = Mathf.Atan2(p.y - .02f, p.x); return d + .0028f * Mathf.Abs(Mathf.Sin(a * 14)) * (q < 0 ? 1.6f : .3f); }, (p, n) => K(.90f, .88f, .84f, Leather), V(-.23f, .07f, -.04f), V(.23f, .24f, .04f), .0080f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        g.Bar(M, o, V(s * .192f, .095f, -.010f), V(s * .178f, .035f, -.010f), .0045f, Ag, 7); g.Bar(M, o, V(s * .192f, .095f, .010f), V(s * .178f, .035f, .010f), .0045f, Ag, 7); Xf e = o.At(s * .148f, -.005f, 0, 0, 0, s * -90);
                        g.Lathe(M, e, 30, K(.17f, .16f, .19f, Leather), false, .036f, .004f, .046f, -.006f, .060f, -.007f, .070f, .002f, .071f, .013f, .063f, .021f); g.Lathe(M, e, 30, K(.95f, .94f, .92f, Plastic), false, .064f, .018f, .070f, .024f, .071f, .042f, .063f, .054f, .049f, .058f); g.Lathe(M, e, 30, Ag, false, .050f, .056f, .047f, .063f, .041f, .061f); g.Lathe(M, e, 24, K(.15f, .16f, .20f, Steel), false, .043f, .057f, .02f, .060f, 0, .061f); g.Tube(M, e, Ring(0, .0595f, 0, .0555f, 'y'), .0038f, K(.15f, .85f, 1f, Plastic, 2.2f), 7); for (int i = 0; i < 6; i++) { float a = i * 60 * .0174533f; g.Bar(M, e, V(0, .062f, 0), V(.040f * Mathf.Cos(a), .061f, .040f * Mathf.Sin(a)), .0018f, Ag, 4); }
                    }
                    g.Tube(M, o, new[] { V(-.200f, -.030f, .030f), V(-.198f, -.085f, .085f), V(-.150f, -.120f, .165f), V(-.085f, -.125f, .215f) }, .0038f, K(.13f, .13f, .15f, Rubber), 7); g.Ball(M, o.At(-.072f, -.125f, .222f), .017f, .014f, .014f, K(.12f, .12f, .14f, Felt), 12, false); g.Ball(M, o.At(-.198f, -.046f, .045f), .0045f, .0045f, .0045f, K(1f, .2f, .15f, Plastic, 2f), 6, false); break;
                case "crown":
                    {
                        // one smooth band of white fur with little black tails in it
                        Clayed(g, p => { float a = Mathf.Atan2(p.z, p.x), q = Mathf.Sqrt(p.x * p.x + p.z * p.z); return Clay.Egg(V(q, p.y, 0), V(.1605f, .121f, 0), .0215f, .0195f, 1) * .92f + .0050f * (Clay.F(V(a * 13, p.y * 60, q * 60)) - .5f) + .0012f * Mathf.Sin(a * 70 + p.y * 160); }, (p, n) =>
                        {
                            float a = Mathf.Atan2(p.z, p.x) * 57.2958f + 360, best = 0; for (int row = 0; row < 2; row++) { float st = 30, u = (a + row * 15) / st, dx = (u - Mathf.Floor(u) - .5f) * st * .0174533f * .17f, dy = p.y - (row == 0 ? .128f : .114f); if (Mathf.Sqrt(p.x * p.x + p.z * p.z) < .165f) continue; float wide = .0052f * Mathf.Clamp01((.0105f - dy) / .016f); if (Mathf.Abs(dy) < .0105f) best = Mathf.Max(best, St(wide + .0018f, wide - .0008f, Mathf.Abs(dx))); }
                            return Mix(K(.98f, .96f, .92f, Felt), K(.07f, .06f, .07f, Felt), best);
                        }, V(-.19f, .094f, -.19f), V(.19f, .148f, .19f), .0062f, .03f);
                        g.Lathe(M, o, 48, Au, false, .158f, .134f, .1635f, .138f, .1645f, .143f, .1615f, .147f, .1625f, .184f, .1660f, .188f, .1680f, .192f, .1660f, .196f, .160f, .196f); g.Lathe(M, o, 48, K(.80f, .60f, .24f, Gold), false, .160f, .196f, .154f, .134f);
                        Clayed(g, p => { float q = Mathf.Sqrt(p.x * p.x + p.z * p.z), a = Mathf.Atan2(p.z, p.x), d = Clay.Egg(p, V(0, .165f, 0), .146f, .112f, .146f); return Mathf.Max(d + .007f * Mathf.Abs(Mathf.Sin(a * 6)) * St(0, .1f, q), .15f - p.y); }, (p, n) => K(.52f, .05f, .14f, Velvet), V(-.16f, .14f, -.16f), V(.16f, .29f, .16f), .0100f);
                        Vector4 dark = K(.72f, .52f, .20f, Gold);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 45; Xf f = o.At(0, 0, 0, a).At(0, 0, .163f, 0, -7), b = o.At(0, 0, 0, a).At(0, .1655f, .1615f); bool tall = i % 2 == 0;
                            if (tall)
                            {   // lily: a sharp middle petal, two curling side petals and a clasp
                                Petal(g, f.At(0, .192f, .003f), .017f, .106f, Au); foreach (float s in new[] { -1f, 1f }) { g.Tube(M, f, new[] { V(s * .012f, .192f, .002f), V(s * .017f, .216f, .004f), V(s * .034f, .236f, .006f), V(s * .047f, .232f, .006f), V(s * .049f, .218f, .005f) }, .0056f, Au, 7); g.Lathe(M, f.At(s * .049f, .218f, .005f, 0, 0, 180), 7, Au, false, .0056f, 0, .0040f, .007f, 0, .014f); } g.Box(M, f, 0, .207f, .005f, .032f, .009f, .014f, dark, 9, false); Jewel(g, f.At(0, .232f, .0125f), .0105f, .0175f, .006f, K(.88f, .04f, .14f, Lens, .35f));
                            }
                            else { Petal(g, f.At(0, .192f, .002f), .021f, .050f, Au); Jewel(g, f.At(0, .210f, .0115f), .0080f, .0110f, .005f, K(.30f, .75f, .95f, Lens, .25f)); foreach (float s in new[] { -1f, 1f }) g.Tube(M, f, new[] { V(s * .062f, .194f, -.010f), V(s * .044f, .203f, -.003f), V(s * .024f, .196f, .002f) }, .0042f, Au, 6); }
                            // cut stones in square settings, with engraved lines between them
                            Jewel(g, b, tall ? .0185f : .0145f, .0150f, .0085f, tall ? K(.05f, .20f, .88f, Lens, .35f) : K(.05f, .60f, .28f, Lens, .30f), true);
                            for (int k = 1; k < 6; k++) { Xf e = o.At(0, 0, 0, a + 7.5f * k + (k == 3 ? 0 : k < 3 ? 2.0f : -2.0f)).At(0, .1655f, .1622f, 0, 0, k == 3 ? 0 : k < 3 ? 24 : -24); g.Box(M, e, 0, 0, 0, .0034f, k == 3 ? .030f : .024f, .0032f, k == 3 ? Au : dark, 9, false); }
                        }
                        break;
                    }
                case "halo":
                    g.Tube(M, o, Ring(0, .335f, 0, .165f, 'y', 0, 360, 44), .0085f, K(1f, .90f, .55f, Plastic, 3.2f), 8); g.Lathe(M, o.At(0, .335f, 0), 48, Au, false, .183f, -.005f, .192f, 0, .183f, .005f); g.Lathe(M, o.At(0, .335f, 0), 48, Au, false, .147f, .005f, .139f, 0, .147f, -.005f);
                    for (int i = 0; i < 24; i++) { Xf f = o.At(0, .335f, 0, i * 15); bool big = i % 3 == 0; g.Lathe(M, f.At(0, 0, .190f, 0, 90), 5, Au, false, big ? .0085f : .0050f, 0, big ? .0050f : .0028f, big ? .030f : .014f, 0, big ? .062f : .026f); g.Bar(M, f, V(0, 0, .144f), V(0, 0, .186f), .0022f, Au, 4); if (big) g.Ball(M, f.At(0, .010f, .188f), .0055f, .0055f, .0055f, K(.75f, .92f, 1f, Lens, 1.4f), 7, false); } break;
                case "clown_nose":
                    Clayed(g, p => Clay.Ball(p, V(0, -.035f, .245f), .052f) + .0030f * (Clay.F(p * 60) - .5f) + .005f * Clay.Bump(p.x + .3f * (p.y + .035f), .004f) * (p.z < .245f ? 1 : 0), (p, n) => Mix(K(.95f, .07f, .06f, Plastic, .04f), K(.50f, .02f, .03f, Plastic), St(.55f, .75f, Clay.F(p * 24))), V(-.062f, -.098f, .185f), V(.062f, .028f, .305f), .0058f); g.Tube(M, o, new[] { V(-.045f, -.035f, .225f), V(-.110f, -.020f, .165f), V(-.158f, .000f, .05f), V(-.160f, .010f, -.05f) }, .0022f, K(.85f, .83f, .80f, Rubber), 5); g.Tube(M, o, new[] { V(.045f, -.035f, .225f), V(.110f, -.020f, .165f), V(.158f, .000f, .05f), V(.160f, .010f, -.05f) }, .0022f, K(.85f, .83f, .80f, Rubber), 5); break;
                case "round_glasses":
                    { Vector4 t = K(.46f, .24f, .10f, Plastic), t2 = K(.80f, .52f, .20f, Plastic); foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 12; i++) g.Tube(M, o, Ring(s * .068f, .020f, .190f, .0490f, 'z', i * 30, i * 30 + 32, 4), .0078f, (i * 7 % 5) < 2 ? t2 : t, 9); g.Lathe(M, o.At(s * .068f, .020f, .186f, 0, 90), 28, K(.16f, .24f, .24f, Lens), false, .047f, 0, .030f, .0045f, 0, .0065f); g.Ball(M, o.At(s * .020f, -.004f, .183f, s * 24), .0048f, .0105f, .0038f, K(.9f, .88f, .82f, Lens), 8, false); g.Ball(M, o.At(s * .118f, .024f, .186f), .0045f, .0045f, .0030f, Ag, 7, false); } g.Tube(M, o, new[] { V(-.022f, .028f, .192f), V(-.010f, .037f, .196f), V(.010f, .037f, .196f), V(.022f, .028f, .192f) }, .0055f, Au, 8); Temples(g, .117f, t, .0055f); break; }
                case "monocle":
                    g.Lathe(M, o.At(.066f, .020f, .186f, 0, 90), 44, Au, false, .047f, .004f, .049f, .010f, .054f, .0115f, .0575f, .006f, .0575f, -.004f, .053f, -.008f, .047f, -.005f); for (int i = 0; i < 40; i++) { float a = i * 9 * .0174533f; g.Bar(M, o.At(.066f, .020f, .186f), V(.0572f * Mathf.Cos(a), .0572f * Mathf.Sin(a), -.004f), V(.0572f * Mathf.Cos(a), .0572f * Mathf.Sin(a), .006f), .0021f, Au, 5); } g.Lathe(M, o.At(.066f, .020f, .186f, 0, 90), 28, K(.16f, .24f, .28f, Lens), false, .047f, .002f, .028f, .0055f, 0, .0070f); g.Tube(M, o, Ring(.128f, .000f, .186f, .0065f, 'z', 0, 360, 12), .0022f, Au, 6);
                    { Vector3 P(float t) { return V(.130f + .026f * Mathf.Sin(t * 3.1f), -.008f - .205f * t, .184f - .040f * t); } for (int i = 0; i < 20; i++) { Vector3 a = P(i / 20f), b = P((i + 1) / 20f), d = b - a; float L = d.magnitude * .74f; d = d * (1 / d.magnitude); Vector3 q = i % 2 == 0 ? V(.0042f, 0, 0) : V(0, 0, .0042f), c = (a + b) * .5f; g.Tube(M, o, new[] { c - d * L, c - d * L * .5f + q, c + d * L * .5f + q, c + d * L, c + d * L * .5f - q, c - d * L * .5f - q, c - d * L }, .0014f, Au, 5); } } g.Box(M, o.At(.132f, -.222f, .143f, 0, 0, 12), 0, 0, 0, .012f, .022f, .006f, Au, 9, false); break;
                case "star_shades":
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Clayed(g, p => { float e = Star(p.x - s * .073f, p.y - .020f, .082f, .50f), z = Mathf.Abs(p.z - .190f + .10f * (p.x * p.x) * 1.5f); return Clay.Both(Clay.Both(e, -(e + .0165f), .004f), z - .0068f, .007f); }, (p, n) => Mix(K(1f, .22f, .62f, Plastic, .05f), K(.55f, .16f, .95f, Plastic, .05f), St(-.05f, .09f, p.y)), V(s * .073f - .092f, -.072f, .172f), V(s * .073f + .092f, .110f, .204f), .0058f, .01f);
                        for (int i = 0; i < 10; i++) { float a0 = (90 + i * 36) * .0174533f, a1 = (126 + i * 36) * .0174533f, r0 = i % 2 == 0 ? .064f : .031f, r1 = i % 2 == 0 ? .031f : .064f; Vector3 c = V(s * .073f, .020f, .1905f), a = c + V(r0 * Mathf.Cos(a0), r0 * Mathf.Sin(a0), -.004f), b = c + V(r1 * Mathf.Cos(a1), r1 * Mathf.Sin(a1), -.004f); Vector3 n = Vector3.Cross(a - c, b - c); n = n * ((n.z < 0 ? -1 : 1) / n.magnitude); g.Quad(M, c, a, b, c, n, Vector2.zero, Vector2.right, Vector2.up, Vector2.zero, K(.12f, .05f, .22f, Lens), 9); g.Quad(M, c, a, b, c, n * -1f, Vector2.zero, Vector2.right, Vector2.up, Vector2.zero, K(.05f, .04f, .06f, Matte), 9); }
                        for (int i = 0; i < 10; i++) { float a = (90 + i * 36) * .0174533f, q = i % 2 == 0 ? .069f : .0365f; Gem(g, o.At(s * .073f + q * Mathf.Cos(a), .020f + q * Mathf.Sin(a), .1955f, 0, 90), .0042f, K(.95f, .97f, 1f, Lens, .5f)); }
                    }
                    Temples(g, .128f, K(.62f, .18f, .85f, Plastic), .0060f); break;
                case "mannequin_mask":
                    Clayed(g, p =>
                    {
                        Vector3 h = V(p.x, p.y + .012f, p.z - .020f), m = Clay.Mir(h); float f = Clay.Egg(h, V(0, .030f, .055f), .150f, .165f, .125f); f = Clay.U(f, Clay.Egg(h, V(0, -.090f, .075f), .098f, .110f, .105f), .08f); f = Clay.U(f, Clay.Egg(m, V(.070f, -.022f, .135f), .038f, .030f, .030f), .045f);
                        f = Clay.U(f, Clay.Limb(m, V(.018f, .068f, .176f), V(.095f, .070f, .135f), .012f, .008f), .028f); f = Clay.Cut(f, Clay.Egg(m, V(.055f, .032f, .190f), .040f, .024f, .026f), .028f); f = Clay.U(f, Clay.Limb(h, V(0, .058f, .176f), V(0, -.028f, .204f), .0095f, .0170f), .022f); f = Clay.U(f, Clay.Egg(m, V(.0155f, -.034f, .190f), .0125f, .0095f, .0130f), .009f);
                        f = Clay.U(f, Clay.Limb(m, V(0, -.080f, .1865f), V(.032f, -.087f, .165f), .0085f, .0045f), .008f); f = Clay.U(f, Clay.Limb(m, V(0, -.099f, .1830f), V(.026f, -.092f, .166f), .0100f, .0045f), .008f); f = Clay.Cut(f, Clay.Limb(m, V(0, -.0895f, .1950f), V(.034f, -.089f, .172f), .0022f, .0016f), .004f); f = Clay.Cut(f, Clay.Egg(h, V(0, -.058f, .200f), .0055f, .012f, .006f), .008f); f = Clay.U(f, Clay.Egg(h, V(0, -.140f, .150f), .026f, .022f, .020f), .03f);
                        float shell = Mathf.Max(f, -(f + .0190f)); shell = Mathf.Max(shell, .058f - h.z);
                        float ex = m.x - .056f, ey = h.y - .030f - .010f * ex / .03f, eye = Mathf.Sqrt(ex * ex / 1.0f + ey * ey * (ey > 0 ? 3.6f : 6.5f)) - .029f; shell = Clay.Both(shell, -eye, .004f);
                        // a broken corner and the break lines running from it
                        float brk = Vector3.Dot(h - V(.080f, .130f, .10f), V(.66f, .75f, 0)) + .030f * (Clay.F(h * 24) - .5f); shell = Mathf.Max(shell, brk); return shell;
                    }, (p, n) =>
                    {
                        Vector3 h = V(p.x, p.y + .012f, p.z - .020f), m = Clay.Mir(h); if (n.z < -.2f) return K(.42f, .38f, .34f, China); Vector4 c = K(.97f, .95f, .91f, China); float lip = Clay.Egg(m, V(.010f, -.090f, .175f), .024f, .0165f, .03f); c = Mix(c, K(.58f, .06f, .10f, China), St(.0035f, -.001f, lip)); float ex = m.x - .056f, ey = h.y - .030f, e = Mathf.Sqrt(ex * ex + ey * ey * 3.8f); c = Mix(c, K(.07f, .06f, .08f, China), St(.043f, .032f, e)); c = Mix(c, K(.90f, .55f, .50f, China), Clay.Bump((m - V(.092f, -.035f, .13f)).magnitude, .026f) * .45f);
                        return c;
                    }, V(-.17f, -.225f, .050f), V(.17f, .200f, .250f), .0074f, .012f);
                    // gold mending, the Japanese way, plus painted marks under the eyes
                    foreach (var q in new[] { new[] { V(.035f, .155f, 0), V(.020f, .115f, 0), V(.034f, .085f, 0), V(.012f, .062f, 0) }, new[] { V(.098f, .085f, 0), V(.108f, .045f, 0), V(.096f, .005f, 0), V(.108f, -.030f, 0), V(.090f, -.068f, 0) }, new[] { V(.034f, .085f, 0), V(-.010f, .098f, 0), V(-.040f, .090f, 0) } }) { var v = new Vector3[q.Length]; for (int i = 0; i < v.Length; i++) v[i] = V(q[i].x, q[i].y - .012f, .020f + Surf(q[i].x, q[i].y)); g.Tube(M, o, v, .0026f, Au, 6); }
                    foreach (float s in new[] { -1f, 1f }) { g.Lathe(M, o.At(s * .062f, -.030f, .021f + Surf(s * .062f, -.018f), 0, 90 - 10, 0), 4, K(.55f, .05f, .09f, China), false, .0055f, 0, 0, .0010f); g.Tube(M, o, new[] { V(s * .138f, .02f, .095f), V(s * .160f, .025f, .02f), V(s * .150f, .03f, -.06f) }, .0045f, K(.50f, .06f, .10f, Satin), 6); } break;
                case "bow_tie":
                    Clayed(g, p => { Vector3 q = V(p.x, p.y + .20f, p.z - .172f) * 1.18f; return Clay.BowOnly(q) / 1.18f; }, (p, n) => { float a = (p.x + p.y + .2f) * 27, b = (p.x - p.y - .2f) * 27; float dx = a - Mathf.Round(a), dy = b - Mathf.Round(b); return Mix(K(.62f, .05f, .12f, Satin), K(.96f, .90f, .78f, Satin), St(.070f, .030f, dx * dx + dy * dy)); }, V(-.15f, -.265f, .13f), V(.15f, -.135f, .215f), .0052f, .012f);
                    g.Tube(M, o, Ring(0, -.200f, -.01f, .166f, 'y', 0, 360, 36), .0085f, K(.40f, .04f, .09f, Satin), 7); Gem(g, o.At(0, -.194f, .196f, 0, 90), .0085f, K(.95f, .80f, .40f, Gold)); break;
                case "scarf":
                    {
                        Vector4 a = K(.13f, .40f, .30f, Knit), b = K(.94f, .86f, .70f, Knit), c = K(.72f, .20f, .14f, Knit);
                        Func<float, Vector4> stripe = t => { t = t - Mathf.Floor(t); return t < .42f ? a : t < .60f ? b : t < .74f ? c : b; };
                        Clayed(g, p => { float an = Mathf.Atan2(p.z + .01f, p.x), q = Mathf.Sqrt(p.x * p.x + (p.z + .01f) * (p.z + .01f)); float y1 = -.192f + .022f * Mathf.Sin(an + .6f), y2 = -.232f - .020f * Mathf.Sin(an * 1f - .5f); float d = Clay.Box(V(q - .160f, p.y - y1, 0), Vector3.zero, .024f, .040f, 1, .022f); d = Clay.U(d, Clay.Box(V(q - .172f, p.y - y2, 0), Vector3.zero, .025f, .038f, 1, .022f), .010f); return d + .006f * Mathf.Sin(an * 9 + p.y * 30) * .6f; }, (p, n) => stripe(Mathf.Atan2(p.z + .01f, p.x) * .95f), V(-.215f, -.305f, -.225f), V(.215f, -.130f, .205f), .0145f, .02f);
                        foreach (var t in new[] { new[] { .058f, -.245f, .30f, .0f }, new[] { .108f, -.235f, .215f, .5f } }) { float x0 = t[0], y0 = t[1], L = t[2]; Clayed(g, p => { float s = Mathf.Clamp01((y0 - p.y) / L); return Clay.Box(V(p.x - x0 - .02f * Mathf.Sin(s * 5 + t[3] * 4), p.y - y0 + L / 2, p.z - .205f - .020f * s - .008f * Mathf.Sin(s * 9 + t[3] * 6) + t[3] * .05f), Vector3.zero, .046f, L / 2, .0115f, .010f); }, (p, n) => stripe((y0 - p.y) * 8 + t[3]), V(x0 - .075f, y0 - L - .02f, .14f), V(x0 + .075f, y0 + .02f, .255f), .0085f, .015f); for (int i = 0; i < 8; i++) { float x = x0 + .02f * Mathf.Sin(5 + t[3] * 4) - .040f + i * .0114f, z = .225f + .008f * Mathf.Sin(9 + t[3] * 6) - t[3] * .05f; g.Bar(M, o, V(x, y0 - L + .004f, z), V(x + .004f * Mathf.Sin(i * 2.3f), y0 - L - .040f, z + .005f), .0036f, i % 2 == 0 ? a : b, 5); } } break;
                    }
                case "gold_chain":
                    {
                        Vector3 P(float t) { float a = t * 6.2831853f, f = Mathf.Max(0, Mathf.Sin(a)); return V(.168f * Mathf.Cos(a), -.190f - .115f * f * f, .180f * Mathf.Sin(a) + .024f * f); }
                        const int n = 44; for (int i = 0; i < n; i++) { Vector3 a = P(i / (float)n), b = P((i + 1f) / n), d = b - a, c = (a + b) * .5f; float L = d.magnitude * .80f; d = d * (1 / d.magnitude); Vector3 up = Vector3.Cross(d, V(c.x, 0, c.z)); up = up * (1 / up.magnitude); Vector3 q = (i % 2 == 0 ? up : Vector3.Cross(d, up)) * .0088f; g.Tube(M, o, new[] { c - d * L, c - d * L * .55f + q, c + d * L * .55f + q, c + d * L, c + d * L * .55f - q, c - d * L * .55f - q, c - d * L }, .0036f, Au, 6); }
                        Xf m = o.At(0, -.375f, .214f, 0, 90); g.Tube(M, o, Ring(0, -.315f, .210f, .0095f, 'x', 0, 360, 12), .0032f, Au, 6); g.Lathe(M, m, 44, Au, false, 0, -.008f, .056f, -.008f, .064f, -.004f, .064f, .004f, .058f, .009f, .051f, .009f, .049f, .005f, 0, .005f); for (int i = 0; i < 30; i++) { float a = i * 12 * .0174533f; g.Ball(M, m.At(.0610f * Mathf.Cos(a), .007f, .0610f * Mathf.Sin(a)), .0042f, .0042f, .0042f, i % 5 == 0 ? K(.95f, .97f, 1f, Lens, .5f) : Au, 6, false); }
                        float w; foreach (List<Vector2[]> l in StrokeFont.Lay("R", 'R', .056f, 0, out w)) foreach (Vector2[] s in l) { var v = new Vector3[s.Length]; for (int k = 0; k < v.Length; k++) v[k] = V(-s[k].x, s[k].y, 0); g.Tube(M, o.At(0, -.375f, .2205f), v, .0058f, K(1f, .88f, .52f, Gold), 7); } break;
                    }
                case "mittens":
                    Clayed(g, p => { float d = Clay.Egg(p, V(0, -.002f, .004f), .062f, .040f, .080f); d = Clay.U(d, Clay.Egg(p, V(0, -.002f, -.045f), .050f, .040f, .045f), .04f); d = Clay.U(d, Clay.Limb(p, V(side * .040f, -.004f, -.030f), V(side * .078f, -.008f, .018f), .023f, .019f), .018f); return d + .0022f * (Clay.F(p * 30) - .5f); }, (p, n) => p.z > .058f ? K(.94f, .90f, .82f, Knit) : K(.70f, .10f, .13f, Knit), V(-.105f, -.050f, -.095f), V(.105f, .046f, .092f), .0060f, .015f);
                    Clayed(g, p => { float a = Mathf.Atan2(p.y, p.x), q = Mathf.Sqrt(p.x * p.x + p.y * p.y * 1.25f); return Clay.Box(V(q - .046f, 0, p.z + .102f), Vector3.zero, .0095f, 1, .026f, .009f) - .0022f * Mathf.Abs(Mathf.Sin(a * 13)); }, (p, n) => K(.95f, .92f, .85f, Knit), V(-.066f, -.062f, -.134f), V(.066f, .062f, -.070f), .0060f, .01f);
                    for (int i = 0; i < 6; i++) { float a = i * 60 * .0174533f; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)), c = V(0, .0412f, -.002f); Vector3 e = c + d * .026f + V(0, -.0035f, 0); g.Bar(M, o, c, e, .0024f, K(.96f, .94f, .90f, Matte), 5); foreach (float s in new[] { -1f, 1f }) { Vector3 q = V(Mathf.Cos(a + s * .8f), 0, Mathf.Sin(a + s * .8f)); g.Bar(M, o, c + d * .015f + V(0, -.0012f, 0), c + d * .015f + q * .009f + V(0, -.003f, 0), .0019f, K(.96f, .94f, .90f, Matte), 5); } } break;
                case "spiked_bands":
                    g.Lathe(M, o.At(0, 0, -.120f, 0, 90), 36, K(.20f, .16f, .16f, Leather), false, .046f, .002f, .0505f, 0, .0535f, .004f, .0535f, .046f, .0505f, .050f, .046f, .048f); foreach (float z in new[] { -.1135f, -.0765f }) for (int i = 0; i < 26; i++) { float a = i * 360f / 26 * .0174533f, b = a + .13f; g.Bar(M, o, V(.0540f * Mathf.Cos(a), .0540f * Mathf.Sin(a), z), V(.0540f * Mathf.Cos(b), .0540f * Mathf.Sin(b), z), .0014f, K(.86f, .78f, .62f, Matte), 4); }
                    for (int i = 0; i < 10; i++) { float a = i * 36f + 18, r = a * .0174533f; Xf f = o.At(Mathf.Cos(r) * .0530f, Mathf.Sin(r) * .0530f, -.095f, 0, 0, a - 90); g.Lathe(M, f, 14, Ag, false, .0115f, 0, .0118f, .003f, .0092f, .005f, .0060f, .018f, .0022f, .034f, 0, .037f); } g.Tube(M, o, new[] { V(-.013f, .0565f, -.112f), V(.013f, .0565f, -.112f), V(.013f, .0565f, -.078f), V(-.013f, .0565f, -.078f), V(-.013f, .0565f, -.112f) }, .0026f, Au, 6); break;
                case "glow_bands":
                    for (int i = 0; i < 9; i++) { float a = i * 40f, r = a * .0174533f; Xf f = o.At(Mathf.Cos(r) * .0510f, Mathf.Sin(r) * .0510f, -.090f, 0, 0, a - 90); var sg = Clay.Wrap(p => Clay.Box(p, Vector3.zero, .0158f, .0068f, .022f, .005f), (p, n, q) => K(.16f, .17f, .21f, Plastic), V(-.020f, -.011f, -.027f), V(.020f, .011f, .027f), .0052f, .10f, .008f); Clay.Place(g, M, sg, f); g.Box(M, f, 0, .0070f, -.010f, .022f, .0018f, .0042f, K(.15f, 1f, .55f, Plastic, 2.4f), 9, false); g.Box(M, f, 0, .0070f, .010f, .022f, .0018f, .0042f, K(1f, .18f, .75f, Plastic, 2.4f), 9, false); g.Ball(M, f.At(.0168f, -.001f, 0), .0030f, .0045f, .012f, Ag, 6, false); } g.Tube(M, o, Ring(0, 0, -.090f, .0465f, 'z'), .0040f, K(.10f, .10f, .12f, Rubber), 7); { Xf f = o.At(0, .0565f, -.090f); g.Box(M, f, 0, .001f, 0, .026f, .006f, .034f, Ag, 9, false); g.Box(M, f, 0, .0045f, 0, .021f, .0016f, .028f, K(.10f, .55f, .85f, Lens, 1.1f), 9, false); } break;
                default: throw new Exception("No model for " + id);
            }
            return Finish(g, .20f, true);
        }
        /// <summary>How far forward the mask surface is at a spot, for the gold lines.</summary>
        static float Surf(float x, float y)
        {
            float best = 0; for (float z = .06f; z < .24f; z += .001f) { Vector3 h = V(x, y, z), m = Clay.Mir(h); float f = Clay.Egg(h, V(0, .030f, .055f), .150f, .165f, .125f); f = Clay.U(f, Clay.Egg(h, V(0, -.090f, .075f), .098f, .110f, .105f), .08f); f = Clay.U(f, Clay.Egg(m, V(.070f, -.022f, .135f), .038f, .030f, .030f), .045f); f = Clay.U(f, Clay.Limb(m, V(.018f, .068f, .176f), V(.095f, .070f, .135f), .012f, .008f), .028f); if (f < 0) best = z; }
            return best + .001f;
        }

        /// <summary>Joins the pieces and gives them a soft light of their own, because these models can move.</summary>
        public static MeshBuf Finish(Geo g, float bright, bool even = false)
        {
            MeshBuf b = null; foreach (MeshBuf q in g.bufs.Values) { if (b != null) throw new Exception("Moving models must use one material"); b = q; }
            b.light = new Color[b.v.Count]; for (int i = 0; i < b.light.Length; i++) { float k = even ? bright : bright * (1 + .55f * b.n[i].y + .20f * b.n[i].z); b.light[i] = new Color(k * 1.02f, k, k * .98f, 0); }
            return b;
        }

        /// <summary>The five looks of a shop button: buy, not enough, sure?, wear, take off.</summary>
        public static MeshBuf[] Buttons(Vector3 size)
        {
            string[] t = { "BUY", "NOT ENOUGH", "SURE?", "WEAR", "TAKE OFF" }; Vector4[] c = { C(.18f, .62f, .28f, .10f), C(.30f, .30f, .32f), C(.92f, .70f, .15f, .20f), C(.18f, .42f, .85f, .12f), C(.85f, .42f, .15f, .10f) }; var r = new MeshBuf[5];
            for (int i = 0; i < 5; i++) { var g = new Geo(); g.Box("Glow", Xf.Id, 0, 0, 0, size.x, size.y, size.z, c[i], 9, false); TextFit(g, Xf.Id.At(0, 0, -size.z / 2), t[i], size.y * .52f, size.x * .84f, i == 2 ? C(.12f, .12f, .14f) : C(.92f, .91f, .88f), .002f, "Glow"); r[i] = Finish(g, .26f); }
            return r;
        }

        /// <summary>A chunky push button for the wardrobe, facing local -z, with pixel lettering. word can be &lt; or &gt; for arrows.</summary>
        public static MeshBuf PushButton(string word, float w, float h, Vector4 c, Vector4 ink)
        {
            var g = new Geo(); const float d = .030f, e = .010f; Xf o = Xf.Id; Vector4 side = c * .55f, lip = c * 1.22f, low = c * .72f; side.w = lip.w = low.w = c.w;
            Vector3[] a = { V(-w / 2, -h / 2, 0), V(w / 2, -h / 2, 0), V(w / 2, h / 2, 0), V(-w / 2, h / 2, 0) }, m = new Vector3[4], f = new Vector3[4]; for (int i = 0; i < 4; i++) { m[i] = a[i] + V(0, 0, -d + e); f[i] = V(a[i].x - Mathf.Sign(a[i].x) * e, a[i].y - Mathf.Sign(a[i].y) * e, -d); a[i].z = .02f; }
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Vector3 n = i == 0 ? V(0, -1, 0) : i == 1 ? V(1, 0, 0) : i == 2 ? V(0, 1, 0) : V(-1, 0, 0), k = (n + V(0, 0, -1)) * .7071f; g.Quad("Glow", a[i], a[j], m[j], m[i], n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, side, 9); g.Quad("Glow", m[i], m[j], f[j], f[i], k, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, i == 2 ? lip : i == 0 ? low : c, 9); }
            g.Quad("Glow", f[0], f[1], f[2], f[3], V(0, 0, -1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up, c, 9);
            float dot = word.Length == 1 && (word == "<" || word == ">") ? h * .085f : Mathf.Min(h * .068f, (w - .06f) / (word.Length * 6 - 1)); Xf t = o.At(0, 0, -d - .0006f);
            if (word == "<" || word == ">") { int s = word == "<" ? -1 : 1; for (int y = -3; y <= 3; y++) g.Box("Glow", t, s * (1.5f - Mathf.Abs(y)) * dot, y * dot, 0, dot * 2, dot, .001f, ink, 9, false, false, "Z"); } else { float x0 = -(word.Length * 6 - 1) * dot / 2; for (int i = 0; i < word.Length; i++) for (int y = 0; y < PixelFont.H; y++) for (int x = 0; x < PixelFont.W; x++) { if (!PixelFont.On(word[i], x, y)) continue; int z = x; while (z + 1 < PixelFont.W && PixelFont.On(word[i], z + 1, y)) z++; g.Box("Glow", t, x0 + (i * 6 + (x + z + 1) * .5f) * dot, (3 - y) * dot, 0, (z - x + 1) * dot, dot, .001f, ink, 9, false, false, "Z"); x = z; } }
            return Finish(g, .30f, true);
        }

        public static void TextFit(Geo g, Xf f, string s, float h, float maxW, Vector4 c, float depth, string mat = "Paint", float bold = .07f)
        { float w; StrokeFont.Lay(s, 'R', h, .05f, out w); if (w > maxW) h *= maxW / w; g.Text(mat, f, s, h, c, depth, 0, 'R', bold); }

        static Vector4 C(float r, float g, float b, float glow = 0) { return Geo.C(r, g, b, glow); }

        /// <summary>8-bit numbers 0 to 9 made of little lit squares, for the coin counter.</summary>
        public static MeshBuf[] Numerals(float dot)
        { var r = new MeshBuf[10]; for (int i = 0; i < 10; i++) { var g = new Geo(); Dots(g, Xf.Id, i.ToString(), dot, C(1f, .72f, .12f, 1.35f)); r[i] = Finish(g, .2f); } return r; }

        /// <summary>8-bit lettering made of lit squares, centred, facing local -z.</summary>
        public static void Dots(Geo g, Xf f, string s, float dot, Vector4 c)
        { float w = (s.Length * 6 - 1) * dot; for (int i = 0; i < s.Length; i++) for (int y = 0; y < PixelFont.H; y++) for (int x = 0; x < PixelFont.W; x++) if (PixelFont.On(s[i], x, y)) g.Box("Glow", f, -w / 2 + (i * 6 + x + .5f) * dot, (3 - y) * dot, 0, dot * .84f, dot * .84f, dot * .35f, c, 9, false, false, "Z"); }
    }
}
