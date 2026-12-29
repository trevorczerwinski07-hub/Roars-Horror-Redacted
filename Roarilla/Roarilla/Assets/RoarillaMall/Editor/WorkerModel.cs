using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    using S = RunSkeleton;
    using M = MonsterModel;

    /// <summary>
    /// The worker behind the popcorn counter. Long pale face from the reference picture, no arms at all. By day he has a uniform and a cap;
    /// when the power goes both are gone and there is only a body on two legs.
    /// </summary>
    public static class WorkerModel
    {
        const float Skin = .02f, Cloth = 1.02f, EyeM = 2.02f, Tooth = 3.02f, Wet = 4.02f, Hard = 5.02f;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector4 K(float r, float g, float b, float m = Skin) { return new Vector4(r, g, b, m); }
        static float St(float a, float b, float x) { return M.St(a, b, x); }
        static float G(float x, float w) { return M.G(x, w); }
        static Vector4 Mix(Vector4 a, Vector4 b, float t) { return M.Mix(a, b, t); }

        // ------------------------------------------------------------ head, in face space: eyes level at y 0, looking along +z. Everything is a little off centre, as in the picture
        const float EX = .047f, EZ = .0540f, ER = .0185f;
        static Vector3 Eye(float side) { return V(side * EX, 0, EZ); }
        static float LipTop(float x) { float t = (x + .002f) / .050f; return -.0945f - .060f * x + .0030f * t * t; }
        static float LipLow(float x) { float t = (x + .002f) / .050f; return -.1190f - .060f * x + .0195f * t * t; }
        static float Flesh(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, .050f, -.024f), .0770f, .1050f, .0980f); d = Clay.U(d, Clay.Egg(p, V(0, .080f, .006f), .0660f, .0740f, .0760f), .05f); d = Clay.U(d, Clay.Egg(p, V(0, -.040f, .008f), .0700f, .1060f, .0730f), .05f); d = Clay.U(d, Clay.Egg(p, V(-.002f, -.1080f, .0460f), .0560f, .0420f, .0420f), .04f); d = Clay.U(d, Clay.Egg(p, V(-.004f, -.1480f, .0480f), .0360f, .0220f, .0290f), .035f);
            d = Clay.U(d, Clay.Egg(m, V(.0460f, -.0500f, .0480f), .0240f, .0230f, .0260f), .030f); d = Clay.U(d, Clay.Limb(m, V(.0120f, .0300f, .0760f), V(.0580f, .0300f, .0500f), .0100f, .0090f), .028f);
            // nose: a long smooth ridge with hardly any nostril, leaning to one side
            d = Clay.U(d, Clay.Limb(p, V(-.001f, .0240f, .0800f), V(-.0085f, -.0600f, .0960f), .0105f, .0120f), .028f); d = Clay.U(d, Clay.Egg(p, V(-.0095f, -.0680f, .0990f), .0125f, .0100f, .0105f), .012f); d = Clay.U(d, Clay.Egg(p, V(.0050f, -.0700f, .0890f), .0070f, .0065f, .0090f), .010f); d = Clay.U(d, Clay.Egg(p, V(-.0230f, -.0700f, .0880f), .0070f, .0065f, .0090f), .010f);
            d = Clay.U(d, Clay.Limb(p, V(0, -.090f, -.034f), V(0, -.235f, -.060f), .0470f, .0480f), .045f); d = Clay.U(d, Clay.Limb(m, V(.050f, -.075f, -.032f), V(.016f, -.215f, -.010f), .0085f, .0085f), .016f); d = Clay.U(d, Clay.Limb(p, V(0, -.165f, .000f), V(0, -.195f, -.010f), .0105f, .0095f), .018f); return d;
        }
        static float HeadShape(Vector3 p)
        {
            float d = Flesh(p); if (d > .06f) return d; Vector3 m = Clay.Mir(p); float side = p.x > 0 ? 1 : -1; Vector3 e = Eye(side); float ex = (p.x - e.x) * side;
            if (p.z > .02f)
            {
                d = Clay.Cut(d, Clay.Egg(p, e + V(0, .001f, .0210f), .0290f, .0275f, .0200f), .016f); float lid = Mathf.Max(Clay.Ball(p, e, ER + .0026f), .030f - p.z); d = Clay.U(d, lid, .0080f); float r = Mathf.Sqrt(ex * ex * .92f + p.y * p.y * 1.10f), slit = Mathf.Max(r - .0162f, .046f - p.z); d = Clay.Cut(d, slit, .0016f); d += .0016f * G(r - .0245f, .0028f) + .0012f * G(r - .0300f, .0030f) * St(.004f, -.008f, p.y);
                float lt = LipTop(p.x), ll = LipLow(p.x), inX = St(.0560f, .0460f, Mathf.Abs(p.x + .002f)); d -= inX * (.0020f * G(p.y - lt - .0032f, .0034f) + .0032f * G(p.y - ll + .0046f, .0044f)); d += .0030f * G(M.Line(m.x, p.y, .0250f, -.0660f, .0580f, -.0860f), .0060f); d += .0020f * G(p.y + .1385f + .060f * p.x, .0050f) * St(.040f, .015f, m.x);
                float gap = Mathf.Max(Mathf.Max(p.y - lt, ll - p.y) * .85f, Mathf.Abs(p.x + .002f) - .0500f); gap = Mathf.Max(gap, .040f - p.z); d = Clay.Cut(d, gap, .0016f);
            }
            d = Clay.Cut(d, Clay.Egg(p, V(-.002f, -.1070f, .0480f), .0430f, .0240f, .0300f), .003f);
            Vector3 a = V(m.x - .0750f, p.y + .0200f, p.z + .0200f); float ear = Clay.Egg(a, Vector3.zero, .0070f, .0300f, .0170f); ear = Clay.Cut(ear, Clay.Egg(a, V(.0062f, .002f, .002f), .0058f, .0215f, .0105f), .003f); d = Clay.U(d, ear, .008f);
            return d + .0014f * (Clay.F(p * 34) - .5f) + .0006f * (Clay.F(p * 130) - .5f);
        }
        static bool Inside(Vector3 p) { return Clay.Egg(p, V(-.002f, -.1070f, .0480f), .0430f, .0240f, .0300f) < .0015f; }
        static Vector4 HeadPaint(Vector3 p, Vector3 n, float open)
        {
            if (Inside(p) && p.z < .074f) return K(.10f, .040f, .035f, Wet) * (.4f + .6f * St(.02f, .06f, p.z)); float lit = 1 / (.38f + .62f * open); Vector4 c = Flesh2(p), f = WorkerFace.At(p.x, p.y); f.w = Skin; float ox = p.x / .070f, oy = p.y > 0 ? p.y / .150f : p.y / .172f, face = St(1.02f, .80f, Mathf.Sqrt(ox * ox + oy * oy)) * St(.12f, .45f, n.z) * St(.005f, .035f, p.z);
            c = c * Mathf.Sqrt(lit); c = Mix(c, f * (1.02f * Mathf.Lerp(1, Mathf.Sqrt(lit), .6f)), face); float lt = LipTop(p.x), ll = LipLow(p.x), inX = St(.0540f, .0480f, Mathf.Abs(p.x + .002f)); c = Mix(c, K(.10f, .055f, .050f) * lit, .8f * inX * Mathf.Max(G(p.y - lt, .0016f), .5f * G(p.y - ll, .0016f)) * St(.03f, .05f, p.z));
            c = Mix(c, K(.105f, .085f, .080f) * lit, face * .80f * (G((V(p.x + .046f, (p.y - LipTop(p.x) + .008f) * 1.5f, 0)).magnitude, .0150f) + G((V(p.x - .050f, (p.y - LipTop(p.x) + .010f) * 1.5f, 0)).magnitude, .0165f)));
            // dark wet rims, sinking into the sockets
            float side = p.x > 0 ? 1 : -1; Vector3 e = Eye(side); float r = Mathf.Sqrt((p.x - e.x) * (p.x - e.x) * .92f + p.y * p.y * 1.10f); c = Mix(c, K(.135f, .090f, .098f) * lit, St(.03f, .05f, p.z) * .72f * St(.0400f, .0215f, r + .006f * (Clay.F(p * 50) - .5f))); c = Mix(c, K(.050f, .022f, .028f) * lit, St(.028f, .045f, p.z) * St(.0225f, .0172f, r)); return M.Keep(c, Skin);
        }
        /// <summary>His skin away from the face: sick grey green with yellow in it.</summary>
        static Vector4 Flesh2(Vector3 p)
        {
            Vector4 c = K(.555f, .535f, .455f) * (.86f + .26f * Clay.F(p * 15)); c.w = Skin; c = Mix(c, K(.42f, .44f, .36f), .45f * St(.48f, .70f, Clay.F(p * 9 + V(3, 9, 1)))); c = Mix(c, K(.50f, .36f, .36f), .28f * St(.54f, .74f, Clay.F(p * 13 + V(7, 2, 5)))); float v = Mathf.Abs(Clay.F(p * 11 + V(1, 5, 8)) - .5f), v2 = Mathf.Abs(Clay.F(p * 19 + V(4, 1, 2)) - .47f); return Mix(c, K(.30f, .32f, .38f), .36f * St(.016f, .004f, v) + .20f * St(.012f, .003f, v2));
        }
        /// <summary>Two rows of narrow yellow teeth.</summary>
        static float TeethShape(Vector3 p)
        {
            float d = 1; for (int row = 0; row < 2; row++) for (int i = -5; i <= 5; i++)
                {
                    float w = row == 0 ? .0060f : .0053f, x = .0020f + i * w + .0004f * Mathf.Sin(i * 5.1f + row), z = .0815f - 9.0f * x * x - row * .0008f, top = LipTop(x) + .0030f, low = LipLow(x) - .0030f, bite = Mathf.Lerp(low, top, .47f) + .0005f * Mathf.Sin(i * 3.7f), a = row == 0 ? bite : low, b = row == 0 ? top : bite - .0004f; if (Mathf.Abs(p.x - x) > .010f) continue;
                    float dx = p.x - x + (p.y - bite) * .06f * Mathf.Sin(i * 2.3f + row); d = Mathf.Min(d, Clay.Box(V(dx, p.y, p.z), V(0, (a + b) / 2, z - .0020f), w * .485f, (b - a) / 2, .0042f, .0019f));
                } return d + .0004f * (Clay.F(p * 300) - .5f);
        }

        // ------------------------------------------------------------ body, in world space. Nothing where the arms should be
        static float Trunk(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, 1.360f, -.014f), .150f, .190f, .102f); d = Clay.U(d, Clay.Limb(m, V(.030f, 1.505f, -.024f), V(.142f, 1.488f, -.022f), .050f, .050f), .05f); d = Clay.U(d, Clay.Limb(m, V(.020f, 1.610f, -.045f), V(.110f, 1.520f, -.030f), .034f, .040f), .05f); d = Clay.U(d, Clay.Egg(p, V(0, 1.130f, -.006f), .114f, .170f, .080f), .07f); d = Clay.U(d, Clay.Egg(p, V(0, 1.000f, -.010f), .124f, .105f, .090f), .06f); return d;
        }
        static float Legs(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Limb(m, S.Hip, S.Knee, .0640f, .0450f); d = Clay.U(d, Clay.Egg(m, V(.108f, .790f, .016f), .056f, .170f, .064f), .05f); d = Clay.U(d, Clay.Egg(m, V(.066f, .950f, -.044f), .058f, .070f, .054f), .05f); d = Clay.U(d, Clay.Egg(m, S.Knee + V(.001f, .006f, .022f), .034f, .040f, .034f), .026f); float s = Clay.Limb(m, S.Knee + V(0, -.02f, -.004f), S.Ankle, .0410f, .0285f); s = Clay.U(s, Clay.Egg(m, V(.112f, .385f, -.026f), .037f, .112f, .046f), .04f); s = Clay.U(s, Clay.Limb(m, V(.112f, .440f, .044f), V(.114f, .140f, .004f), .0110f, .0100f), .030f); d = Clay.U(d, s, .03f); d = Clay.U(d, Clay.Limb(m, V(.114f, .260f, -.050f), V(.114f, .080f, -.052f), .0095f, .0110f), .018f); d = Clay.U(d, Clay.Ball(m, S.Ankle + V(.026f, .006f, 0), .0130f), .016f); d = Clay.U(d, Clay.Ball(m, S.Ankle + V(-.026f, .012f, .004f), .0135f), .016f); return d;
        }
        // ------------------------------------------------------------ stitches: he has been cut up and sewn back together
        class Seam { public Vector3[] p, n; public bool loop; public float gap = .0165f, wide = .0125f; }
        static List<Seam> seams;
        static Vector3 Out(Func<Vector3, float> f, Vector3 p) { const float h = .003f; Vector3 g = V(f(p + V(h, 0, 0)) - f(p - V(h, 0, 0)), f(p + V(0, h, 0)) - f(p - V(0, h, 0)), f(p + V(0, 0, h)) - f(p - V(0, 0, h))); return g * (1 / Mathf.Max(1e-7f, g.magnitude)); }
        /// <summary>Lays a line on his skin. at gives a point inside him and a direction to come out in.</summary>
        static void Sew(Func<float, KeyValuePair<Vector3, Vector3>> at, float length, bool loop, float wide = .0125f, float reach = .30f)
        {
            int n = Mathf.Max(6, Mathf.RoundToInt(length / .0055f)); var s = new Seam { p = new Vector3[n + 1], n = new Vector3[n + 1], loop = loop, wide = wide }; for (int i = 0; i <= n; i++) { KeyValuePair<Vector3, Vector3> k = at(i / (float)n); Vector3 d = k.Value * (1 / k.Value.magnitude), p = k.Key + d * reach; for (int j = 0; j < 90; j++) { float q = Bare(p); if (q < .0004f) break; p -= d * Mathf.Max(.0006f, q * .7f); } s.p[i] = p; s.n[i] = Out(Bare, p); } seams.Add(s);
        }
        static KeyValuePair<Vector3, Vector3> At(Vector3 c, Vector3 d) { return new KeyValuePair<Vector3, Vector3>(c, d); }
        static void SewAll()
        {
            if (seams != null) return; var made = new List<Seam>(); seams = made; const float Tau = 6.2831853f; Vector3 end = V(.150f, 1.487f, -.022f); foreach (float s in new[] { -1f, 1f })
            {   // the stump pulled shut over the end of the shoulder, and a ring where the arm was taken off
                float k = s; Sew(t => { float a = Mathf.Lerp(-58, 100, t) * .0174533f; return At(V(k * .128f, end.y, end.z), V(k * Mathf.Cos(a), Mathf.Sin(a), .16f * Mathf.Sin(a * 3))); }, .17f, false, .0165f, .16f);
                Sew(t => { float a = Mathf.Lerp(-112, 112, t) * .0174533f; return At(V(k * (.118f + .006f * Mathf.Sin(a * 2)), 1.480f, -.022f), V(k * (.10f - .35f * Mathf.Max(0, -Mathf.Cos(a))), Mathf.Cos(a), Mathf.Sin(a))); }, .24f, false, .0125f, .13f);
                Sew(t => At(V(k * Mathf.Lerp(.112f, .004f, t), Mathf.Lerp(1.490f, 1.335f, t) - .012f * Mathf.Sin(t * 3.14f), 0), V(0, .10f, 1)), .19f, false);
            }
            // down the front, round the waist, round one thigh and the other calf, and down the back
            Sew(t => At(V(.004f * Mathf.Sin(t * 9), Mathf.Lerp(1.332f, 1.060f, t), 0), V(0, 0, 1)), .28f, false, .0150f); Sew(t => { float a = t * Tau; return At(V(0, 1.052f + .010f * Mathf.Sin(a * 2 + 1), -.008f), V(Mathf.Sin(a), 0, Mathf.Cos(a))); }, .66f, true); Sew(t => { float a = t * Tau; return At(V(.107f, .770f + .018f * Mathf.Sin(a + .6f), .012f), V(Mathf.Sin(a), 0, Mathf.Cos(a))); }, .38f, true, .0125f, .098f); Sew(t => { float a = t * Tau; return At(V(-.112f, .340f + .012f * Mathf.Sin(a + 2), -.018f), V(Mathf.Sin(a), 0, Mathf.Cos(a))); }, .27f, true, .0125f, .085f); Sew(t => At(V(.052f + .006f * Mathf.Sin(t * 7), Mathf.Lerp(1.44f, 1.16f, t), 0), V(.12f, 0, -1)), .29f, false);
        }
        /// <summary>How far a point is from the nearest seam.</summary>
        static float SeamGap(Vector3 p) { float b = 1; if (seams == null) return b; foreach (Seam s in seams) for (int i = 0; i < s.p.Length; i += 2) { Vector3 d = p - s.p[i]; float q = d.x * d.x + d.y * d.y + d.z * d.z; if (q < b) b = q; } return Mathf.Sqrt(b); }
        static void Thread(MeshBuf b, List<BoneWeight> w, float rough)
        {
            var rn = new System.Random(6); float R(float x, float y) { return x + (float)rn.NextDouble() * (y - x); } bool far = rough > 2; int round = far ? 3 : 5; var g = new Geo(); Vector4 thread = K(.045f, .038f, .036f, Hard), hole = K(.10f, .020f, .022f, Wet); foreach (Seam s in seams)
            {
                int step = far ? 4 : 2; var line = new List<Vector3>(); Action cutOff = () => { if (line.Count > 2) g.Tube("t", Xf.Id, line.ToArray(), .0021f, K(.13f, .022f, .024f, Wet), round); line.Clear(); }; for (int i = 0; i < s.p.Length; i = i + step < s.p.Length || i == s.p.Length - 1 ? i + step : s.p.Length - 1) { Vector3 q = s.p[i] - s.n[i] * .0012f; if (line.Count > 0 && (q - line[line.Count - 1]).magnitude > .012f * step) cutOff(); line.Add(q); } cutOff(); float run = 0, next = .006f; for (int i = 1; i < s.p.Length; i++)
                {
                    Vector3 along = s.p[i] - s.p[i - 1]; float l = along.magnitude; run += l; if (run < next || l < 1e-5f || l > .012f) continue; next = run + s.gap * R(.80f, 1.25f); along = along * (1 / l); Vector3 n = s.n[i], c = Vector3.Cross(n, along); c = c * (1 / Mathf.Max(1e-5f, c.magnitude)); float slant = R(-.35f, .35f), half = s.wide * R(.80f, 1.25f); Vector3 dir = c + along * slant; dir = dir * (1 / dir.magnitude); var v = new Vector3[5]; for (int k = 0; k < 5; k++) { float u = k * .5f - 1; Vector3 q = s.p[i] + dir * (u * half); for (int e = 0; e < 3; e++) q -= n * Mathf.Clamp(Bare(q), -.01f, .01f); v[k] = q + n * (Mathf.Abs(u) > .9f ? -.0022f : .0017f + .0016f * (1 - u * u)); }
                    g.Tube("t", Xf.Id, v, .0017f * R(.9f, 1.15f), thread, round); if (far) continue; foreach (int e in new[] { 0, 4 }) g.Ball("t", Xf.Id.At(v[e].x, v[e].y, v[e].z), .0030f, .0030f, .0030f, hole, 6, false); if (R(0, 1) < .10f) { Vector3 q = v[4] + n * .003f; g.Tube("t", Xf.Id, new[] { q - n * .003f, q + n * .010f + dir * .006f, q + n * .012f + dir * .010f - V(0, .016f, 0), q + n * .006f + dir * .012f - V(0, .034f, 0) }, .0013f, thread, 4); }
                }
            }
            foreach (MeshBuf m in g.bufs.Values) M.Pour(b, w, g, Vector3.zero, BodyW);
        }

        static float BodyShape(Vector3 p) { float d = Bare(p); if (d > .03f || d < -.03f) return d; float s = SeamGap(p); return d + .0042f * G(s, .0045f) - .0022f * G(s - .0095f, .0060f); }
        static float Bare(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.U(Trunk(p), Legs(p), .045f);
            if (p.y > 1.0f)
            {   // starved: ribs, breastbone, collarbones, hip bones and spine all showing
                float rib = Mathf.Sin((p.y - 1.17f + m.x * (p.z > 0 ? .62f : .30f) + .10f * p.z) * 158), on = St(1.165f, 1.215f, p.y) * St(1.465f, 1.41f, p.y) * St(.018f, .055f, m.x); d -= .0027f * (rib + .35f * rib * rib) * on; d += .0060f * G(p.x, .012f) * St(1.20f, 1.26f, p.y) * St(1.48f, 1.44f, p.y) * (p.z > 0 ? 1 : 0); d += .0100f * G(p.y - 1.165f - .55f * m.x * m.x * 4 + .05f, .030f) * (p.z > 0 ? 1 : 0) * St(.12f, .06f, m.x);
                d = Clay.U(d, Clay.Limb(m, V(.014f, 1.520f, .052f), V(.142f, 1.535f, .006f), .0095f, .0085f), .018f); d = Clay.Cut(d, Clay.Egg(m, V(.070f, 1.548f, .030f), .040f, .013f, .018f), .020f); d = Clay.U(d, Clay.Egg(m, V(.090f, 1.070f, .058f), .020f, .034f, .018f), .040f); d = Clay.U(d, Clay.Limb(m, V(.060f, 1.440f, -.098f), V(.100f, 1.330f, -.094f), .013f, .009f), .035f); for (int i = 0; i < 9; i++) d = Clay.U(d, Clay.Ball(p, V(0, 1.50f - i * .050f, -.108f + .0011f * i * i + (i > 4 ? .010f * (i - 4) * .4f : 0)), .0100f), .024f);
                // smooth pinched skin where the arms would start
                Vector3 s = m - V(.192f, 1.486f, -.022f); float r = Mathf.Sqrt(s.y * s.y + s.z * s.z); if (m.x > .13f) d += .0070f * G(r, .013f) + .0022f * Mathf.Sin(Mathf.Atan2(s.y, s.z) * 9 + 3 * Clay.N(p * 30)) * G(r - .020f, .016f);
            }
            else d += .0060f * G(p.x, .010f) * St(.93f, .99f, p.y) * (p.z < -.02f ? 1 : 0);
            float vein = Mathf.Abs(Clay.F(p * 13 + V(9, 3, 3)) - .5f); return Mathf.Max(d - .0012f * St(.030f, .006f, vein), .085f - p.y) + .0013f * (Clay.F(p * 26) - .5f) + .0010f * (Clay.F(p * 90) - .5f);
        }
        /// <summary>The right foot, relative to the ankle.</summary>
        static float FootShape(Vector3 p)
        {
            float d = Clay.Limb(p, V(0, .050f, 0), V(0, .004f, -.004f), .0290f, .0310f); d = Clay.U(d, Clay.Egg(p, V(0, -.056f, -.032f), .0300f, .0330f, .0330f), .030f); d = Clay.U(d, Clay.Limb(p, V(0, -.012f, .012f), V(-.004f, -.058f, .104f), .0310f, .0215f), .030f); d = Clay.U(d, Clay.Limb(p, V(.018f, -.066f, .010f), V(.024f, -.070f, .090f), .0170f, .0165f), .022f); d = Clay.U(d, Clay.Limb(p, V(-.026f, -.066f, .118f), V(.030f, -.070f, .094f), .0200f, .0165f), .018f);
            for (int i = 0; i < 5; i++) { float x = -.027f + i * .0150f, r = i == 0 ? .0132f : .0092f; Vector3 a = V(x, -.068f, .122f - i * .0060f), b = V(x * 1.08f, -.066f, .148f - i * .0090f), c = V(x * 1.10f, -.077f, (i == 0 ? .176f : .172f) - i * .0118f); float t = Clay.U(Clay.Limb(p, a, b, r, r * .92f), Clay.Limb(p, b, c, r * .94f, r * .86f), .004f); d = Clay.U(d, t, .0055f); Vector3 q = c + V(0, r * .72f, .001f); d = Clay.Cut(d, Clay.Egg(p, q, r * .62f, .0018f, r * .72f), .0010f); d = Clay.U(d, Clay.Limb(p, V(x * .35f, -.010f, .035f), a + V(0, .012f, -.006f), .0030f, .0034f), .008f); }
            return Mathf.Max(d, -.0885f - p.y) + .0010f * (Clay.F(p * 100) - .5f);
        }

        // ------------------------------------------------------------ uniform
        static float Creases(Vector3 p, float amount) { float drag = 1 - Mathf.Abs(Mathf.Sin(p.x * 17 + p.y * 11 * (p.x > 0 ? 1 : -1) + 6 * Clay.N(p * 6))); return -amount * St(0, 1, drag) + amount * 1.1f * (Clay.F(p * 14) - .5f); }
        static float ShirtShape(Vector3 p)
        {   // cream shirt, sewn neatly shut over the shoulders where sleeves would go
            Vector3 m = Clay.Mir(p); float d = Trunk(p) - .0110f, seam = m.x - .150f - .10f * (1.488f - p.y); d += St(1.37f, 1.41f, p.y) * (.0032f * G(seam, .0030f) - .0016f * G(seam - .0070f, .0045f)); d += Creases(p, .0040f * St(.17f, .12f, m.x) + .0008f); d = Mathf.Max(d, .925f - p.y); return Mathf.Max(d, p.y - 1.590f + .35f * Mathf.Max(0, p.z));
        }
        static float VestShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Trunk(p) - .0205f + Creases(p, .0030f); d = Mathf.Max(d, -(Trunk(p) - .0040f)); d = Mathf.Max(d, 1.015f - .030f * St(.05f, 0, m.x) * (p.z > 0 ? 1 : 0) - p.y); d = Mathf.Max(d, m.x - .128f - .030f * St(1.34f, 1.24f, p.y) + .016f * St(1.40f, 1.50f, p.y)); if (p.z > 0) d = Clay.Cut(d, (m.x - .100f * Mathf.Clamp01((p.y - 1.300f) / .24f)) * .9f + (p.y < 1.30f ? .1f : 0), .004f); d = Mathf.Max(d, p.y - 1.560f); if (p.z > 0 && p.y < 1.31f) d += .0030f * G(p.x - .014f, .0030f); return d;
        }
        static Vector4 VestPaint(Vector3 p)
        { float m = Mathf.Abs(p.x), v = p.z > 0 && p.y > 1.28f ? Mathf.Abs(m - .100f * Mathf.Clamp01((p.y - 1.300f) / .24f)) : 1; Vector4 c = K(.46f, .050f, .055f, Cloth) * (.80f + .34f * Clay.F(p * 13)); return M.Keep(c, Cloth); }
        static float CollarShape(Vector3 p)
        {
            float z = p.z + .012f, r = Mathf.Sqrt(p.x * p.x + z * z), an = Mathf.Abs(Mathf.Atan2(p.x, z)) * 57.29578f, up = p.y - 1.576f - .10f * Mathf.Min(0, z); float d = Mathf.Abs(r - .0615f - .10f * up) - .0042f; d = Mathf.Max(d, up - .034f); d = Mathf.Max(d, -.026f - up); float wing = Mathf.Abs(r - .0750f + .22f * up) - .0040f; wing = Mathf.Max(wing, up - .034f); wing = Mathf.Max(wing, -.012f - .030f * St(55, 12, an) - up); wing = Mathf.Max(wing, (7 - an) * .0012f); return Clay.U(d, wing, .006f) + .0014f * (Clay.F(p * 60) - .5f);
        }

        // ------------------------------------------------------------ bones
        static BoneWeight TrunkW(Vector3 p) { return TallManModel.Trunk(p); }
        static BoneWeight BodyW(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); if (p.y > 1.05f) return TrunkW(p); int t = p.x > 0 ? S.ThighR : S.ThighL, o = p.x > 0 ? S.ThighL : S.ThighR; float k = St(-.030f, .030f, Clay.Limb(m, S.Hip, S.Knee, 0, 0) - Clay.Limb(m, S.Knee, S.Ankle, 0, 0)), f = St(.125f, .085f, p.y), up = St(.86f, 1.00f, p.y), half = .5f * St(.050f, 0, m.x) * St(.74f, .88f, p.y); if (p.y < .7f) up = half = 0; return M.Sum(S.Pelvis, up, t, (1 - up) * (1 - k) * (1 - half), o, (1 - up) * (1 - k) * half, t + 1, k * (1 - f), t + 2, k * f);
        }
        static BoneWeight HeadW(Vector3 q) { float n = St(-.140f, -.190f, q.y + (q.z < 0 ? 0 : .03f)), c = St(-.200f, -.232f, q.y); return M.Sum(S.Head, 1 - n, S.Neck, n * (1 - c), S.Chest, n * c); }

        /// <summary>uniform = dressed for work, otherwise nothing at all.</summary>
        public static M.Rigged Make(float rough, bool uniform)
        {
            var r = new M.Rigged(); MeshBuf b = r.body; List<BoneWeight> w = r.bodyW; WorkerFace.At(0, 0);
            M.Add(b, w, Clay.Wrap(HeadShape, HeadPaint, V(-.100f, -.240f, -.140f), V(.100f, .170f, .118f), .0031f * rough, .13f, .012f), S.Face, HeadW);
            M.Add(b, w, Clay.Wrap(TeethShape, (p, n, o) => { float edge = Mathf.Min(LipTop(p.x) - p.y, p.y - LipLow(p.x)); Vector4 c = Mix(K(.26f, .13f, .09f, Tooth), K(.66f, .53f, .30f, Tooth), St(-.0015f, .0040f, edge) * St(.040f, .018f, Mathf.Abs(p.x - .002f))); c = c * (.50f + .60f * o) * (.88f + .24f * Clay.F(p * 90)); return M.Keep(c, Tooth); }, V(-.046f, -.137f, .045f), V(.046f, -.076f, .088f), .0021f * rough, .05f, .003f), S.Face, q => M.One(S.Head));
            Eyes(b, w); Hair(r, rough);
            if (uniform)
            {
                M.Add(b, w, Clay.Wrap(ShirtShape, (p, n, o) => M.Keep(K(.70f, .665f, .585f, Cloth) * (.80f + .30f * Clay.F(p * 13)), Cloth), V(-.23f, .915f, -.16f), V(.23f, 1.60f, .14f), .0098f * rough, .12f, .025f), Vector3.zero, TrunkW);
                M.Add(b, w, Clay.Wrap(VestShape, (p, n, o) => VestPaint(p), V(-.17f, .97f, -.16f), V(.17f, 1.58f, .15f), .0072f * rough, .10f, .015f), Vector3.zero, TrunkW);
                M.Add(b, w, Clay.Wrap(CollarShape, (p, n, o) => K(.76f, .73f, .65f, Cloth) * (.86f + .2f * Clay.F(p * 30)), V(-.11f, 1.52f, -.15f), V(.11f, 1.635f, .075f), .0052f * rough, .10f, .012f), Vector3.zero, p => { float n = St(1.545f, 1.60f, p.y) * .6f; return M.Sum(S.Chest, 1 - n, S.Neck, n); });
                M.Add(b, w, Clay.Wrap(p => { Vector3 q = p - V(0, 1.556f, .0740f), m = Clay.Mir(q); float k = Mathf.Clamp01(m.x / .052f), half = .0075f + .0165f * k - .004f * k * k * k; m.y = Mathf.Abs(q.y); float wing = Mathf.Max((m.y - half) * .8f, m.x - .052f); wing = Mathf.Max(wing, Mathf.Abs(q.z + .10f * m.x) - .0055f - .003f * k) - .0016f * Mathf.Sin(q.y * 420) * (1 - k); return Clay.U(wing, Clay.Egg(q, V(0, 0, .003f), .0088f, .0110f, .0095f), .004f); }, (p, n, o) => K(.055f, .050f, .055f, Cloth), V(-.066f, 1.520f, .052f), V(.066f, 1.592f, .102f), .0044f * rough, .08f, .010f), Vector3.zero, p => M.One(S.Chest));
                M.Add(b, w, Clay.Wrap(TallManModel.LegShape, (p, n, o) => M.Keep(K(.085f, .080f, .085f, Cloth) * (.75f + .5f * Clay.F(p * 12)), Cloth), V(-.25f, .05f, -.17f), V(.25f, 1.12f, .17f), .0165f * rough, .15f, .03f), Vector3.zero, TallManModel.LegW);
                M.Add(b, w, Clay.Wrap(TallManModel.ShoeShape, (p, n, o) => K(.075f, .070f, .070f, Hard), V(-.175f, 0, -.10f), V(.175f, .165f, .215f), .0110f * rough, .13f, .02f), Vector3.zero, TallManModel.ShoeW);
                // name tag and buttons
                float Z(float x, float y) { float z = .2f; for (int i = 0; i < 60; i++) { float d = VestShape(V(x, y, z)); if (d < .0003f) break; z -= d * .8f; } return z; }
                Vector3 tag = V(.076f, 1.385f, 0); tag.z = Z(tag.x, tag.y); M.Add(b, w, Clay.Wrap(p => { Vector3 q = p - tag; q.z += q.x * .42f; return Clay.Box(q, V(0, 0, .0035f), .0280f, .0105f, .0030f, .0025f); }, (p, n, o) => { Vector3 q = p - tag; bool ink = Mathf.Abs(q.x) < .019f && Mathf.Abs(q.y) < .0035f && Mathf.Sin(q.x * 900) + .6f * Mathf.Sin(q.x * 2100 + 1) > -.2f; return ink ? K(.10f, .09f, .10f, Hard) : K(.80f, .76f, .66f, Hard); }, tag - V(.036f, .016f, .016f), tag + V(.036f, .016f, .022f), .0024f * rough, .05f, .004f), Vector3.zero, TrunkW);
                for (int i = 0; i < 3; i++) { Vector3 c = V(-.003f, 1.262f - i * .078f, 0); c.z = Z(c.x, c.y); M.Add(b, w, Clay.Wrap(p => Clay.Egg(p, c + V(0, 0, .0012f), .0082f, .0082f, .0040f), (p, n, o) => K(.60f, .45f, .20f, Hard), c - V(.010f, .010f, .005f), c + V(.010f, .010f, .008f), .0026f * rough, .05f, .004f), Vector3.zero, TrunkW); }
            }
            else
            {
                SewAll(); M.Add(b, w, Clay.Wrap(BodyShape, (p, n, o) => { Vector4 c = Flesh2(p) * .94f; float sew = SeamGap(p); c = Mix(c, K(.36f, .27f, .25f), .35f * St(.55f, .25f, o)); c = Mix(c, K(.42f, .28f, .27f), .45f * G((Clay.Mir(p) - V(.192f, 1.486f, -.022f)).magnitude, .030f)); c = Mix(c, K(.40f, .17f, .17f), .62f * St(.026f, .004f, sew + .010f * (Clay.F(p * 45) - .5f))); c = Mix(c, K(.12f, .03f, .035f), .9f * G(sew, .0036f)); c = Mix(c, K(.24f, .20f, .17f), .55f * St(.40f, .08f, p.y) * St(.38f, .64f, Clay.F(p * 14))); return M.Keep(c * Mathf.Sqrt(1 / (.38f + .62f * o)), Skin); }, V(-.215f, .08f, -.17f), V(.215f, 1.63f, .15f), .0078f * rough, .17f, .030f), Vector3.zero, BodyW); Thread(b, w, rough);
                Clay.Skin foot = Clay.Wrap(FootShape, (p, n, o) => { Vector4 c = Mix(Flesh2(p + S.Ankle) * .9f, K(.17f, .14f, .12f), .75f * St(-.040f, -.084f, p.y)); for (int i = 0; i < 5; i++) { float x = -.027f + i * .0150f, q = i == 0 ? .0132f : .0092f; if (Clay.Egg(p, V(x * 1.10f, -.077f + q * .72f, (i == 0 ? .176f : .172f) - i * .0118f + .001f), q * .66f, .0030f, q * .76f) < .0006f) return K(.30f, .25f, .17f, Hard); } return M.Keep(c, Skin); }, V(-.055f, -.090f, -.070f), V(.055f, .056f, .195f), .0056f * rough, .13f, .012f);
                for (int s = 0; s < 2; s++) { int f = s == 1 ? S.FootL : S.FootR; M.Add(b, w, foot, V(s == 1 ? -S.Ankle.x : S.Ankle.x, S.Ankle.y, S.Ankle.z), q => { float t = St(.108f, .140f, q.z), up = St(.010f, .050f, q.y) * .5f; return M.Sum(f, (1 - t) * (1 - up), f + 1, t, f - 1, (1 - t) * up); }, s == 1); }
            }
            for (int i = 0; i < b.tint.Count; i++) { Vector4 c = b.tint[i]; c.w = Mathf.Floor(c.w) + .02f; b.tint[i] = c; } return r;
        }

        static void Eyes(MeshBuf b, List<BoneWeight> w)
        {   // big black pupil, a rusty ring round it, and a white gone dark and bloodshot
            float[] rr = { 0, .0058f, .0064f, .0082f, .0104f, .0114f, .0130f, .0152f, .0170f, .0182f, .0170f }; Vector4[] cc = { K(.014f, .010f, .012f), K(.03f, .015f, .018f), K(.24f, .10f, .08f), K(.46f, .25f, .17f), K(.44f, .27f, .22f), K(.30f, .17f, .16f), K(.24f, .13f, .14f), K(.16f, .08f, .09f), K(.09f, .04f, .05f), K(.05f, .02f, .03f), K(.04f, .02f, .02f) };
            for (int s = 0; s < 2; s++)
            {
                Vector3 e = S.Worker[s == 0 ? S.EyeL : S.EyeR]; int o = b.v.Count; const int seg = 26; for (int i = 0; i < rr.Length; i++) for (int k = 0; k <= seg; k++) { float a = k * 6.2831853f / seg, z = Mathf.Sqrt(Mathf.Max(0, ER * ER - rr[i] * rr[i])) * (i == rr.Length - 1 ? -1 : 1); Vector3 d = V(rr[i] * Mathf.Cos(a), rr[i] * Mathf.Sin(a), z), n = d * (1 / ER); Vector4 c = cc[i]; int kk = k % seg; if (i > 1 && i < 5) c = c * (.70f + .6f * Clay.N(V(kk * 1.7f, i, s))); if (i > 5) c = Mix(c, K(.46f, .10f, .10f), .35f * St(.50f, .72f, Clay.N(V(kk * 2.1f, i * .7f, s + 5)))); b.v.Add(e + d); b.n.Add(n); b.uv.Add(new Vector2(d.x, d.y) * 9); b.tint.Add(M.Keep(c, EyeM)); w.Add(M.One(s == 0 ? S.EyeL : S.EyeR)); }
                for (int i = 0; i + 1 < rr.Length; i++) for (int k = 0; k < seg; k++) { int q = o + i * (seg + 1) + k; if (i > 0) { b.t.Add(q); b.t.Add(q + seg + 2); b.t.Add(q + 1); } b.t.Add(q); b.t.Add(q + seg + 1); b.t.Add(q + seg + 2); }
            }
        }
        /// <summary>A few long thin strands hanging down each side of an almost bald head.</summary>
        static void Hair(M.Rigged r, float rough)
        {
            var rnd = new System.Random(12); float R(float a, float c) { return a + (float)rnd.NextDouble() * (c - a); } MeshBuf b = r.hair; int made = 0; for (int tries = 0; tries < 4000 && made < 84 / Mathf.Sqrt(rough); tries++)
            {
                float side = made % 2 == 0 ? 1 : -1, yaw = R(40, 170) * .0174533f, y = R(.03f, .16f); Vector3 dir = V(side * Mathf.Sin(yaw), R(.1f, .8f), Mathf.Cos(yaw)); dir = dir * (1 / dir.magnitude); Vector3 p = V(0, y * .5f + .02f, -.02f) + dir * .20f; for (int i = 0; i < 60; i++) { float d = Flesh(p); if (d < .001f) break; p -= dir * d * .8f; } if (p.z > .040f || p.y < .02f || Mathf.Abs(p.x) < .035f && p.z > -.03f) continue; made++;
                float len = R(.24f, .40f), wide = R(.0012f, .0042f) * Mathf.Sqrt(rough), wave = R(-1, 1), u0 = R(0, .55f); const int seg = 13; Vector3 at = p + dir * .002f, go = V(side * .10f, -.8f, p.z > -.02f ? .10f : -.10f); go = go * (1 / go.magnitude); int o = b.v.Count; for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg; Vector3 g = V(Flesh(at + V(.004f, 0, 0)) - Flesh(at - V(.004f, 0, 0)), Flesh(at + V(0, .004f, 0)) - Flesh(at - V(0, .004f, 0)), Flesh(at + V(0, 0, .004f)) - Flesh(at - V(0, 0, .004f))); g = g * (1 / Mathf.Max(1e-6f, g.magnitude)); float d = Flesh(at); if (d < .0025f) at += g * (.0025f - d); Vector3 out1 = V(at.x, 0, at.z + .02f); out1 = out1 * (1 / Mathf.Max(.001f, out1.magnitude)); Vector3 across = Vector3.Cross(out1, V(0, 1, 0)); float hw = wide * (1 - .7f * t * t); BoneWeight bw = M.Sum(S.Head, 1 - .55f * St(.5f, 1, t), S.Neck, .55f * St(.5f, 1, t));
                    foreach (float e in new[] { -1f, 1f }) { b.v.Add(S.Face + at + across * (e * hw)); b.n.Add(out1); b.uv.Add(new Vector2(u0 + (e + 1) * wide * 9, t * len / .14f)); b.tint.Add(K(.060f, .052f, .050f, .02f) * (.8f + .5f * t)); r.hairW.Add(bw); }
                    at += go * (len / seg); go += V(-Mathf.Sign(at.x) * .05f + .05f * wave * Mathf.Sin(t * 7), -.9f, .04f * wave); go = go * (1 / go.magnitude);
                }
                for (int i = 0; i < seg; i++) { int q = o + i * 2; b.t.Add(q); b.t.Add(q + 1); b.t.Add(q + 3); b.t.Add(q); b.t.Add(q + 3); b.t.Add(q + 2); }
            }
        }

        // ------------------------------------------------------------ the cap, made of the same stuff as the shop's cosmetics
        /// <summary>A red and cream concession cap, in face space. Uses the cosmetics material.</summary>
        public static void Cap(Geo g)
        {
            const int CapM = 11, Felt = 1, Gold = 4; Vector4 C(float r, float gg, float bb, int m) { return new Vector4(r, gg, bb, m + .02f); } Vector4 red = C(.70f, .07f, .07f, CapM), cream = C(.95f, .90f, .78f, CapM), dark = C(.36f, .03f, .035f, CapM); Vector3 mid = V(0, .078f, -.021f);
            Func<Vector3, float> dome = p => { Vector3 q = p - mid; float an = Mathf.Atan2(q.x, q.z), d = Clay.Egg(p, mid + V(0, .004f, 0), .0880f, .0980f, .1090f); d = Clay.U(d, Clay.Egg(p, mid + V(0, .030f, .030f), .0760f, .0640f, .0680f), .03f); float seam = Mathf.Abs(Mathf.Repeat(an / 1.0471976f + .5f, 1) - .5f) * 1.0471976f * Mathf.Sqrt(q.x * q.x + q.z * q.z); d += .0016f * G(seam, .0018f) - .0008f * (G(seam - .0050f, .0016f)); return d + .0024f * (Clay.F(p * 24) - .5f); };
            Clay.Place(g, "Cos", Clay.Wrap(p => { float d = dome(p); d = Mathf.Max(d, -(d + .0050f)); d = Mathf.Max(d, .074f + .05f * Mathf.Max(0, -p.z - .02f) * 0 - p.y); return Clay.U(d, Mathf.Max(Mathf.Abs(dome(p) + .0005f) - .0030f, Mathf.Abs(p.y - .0800f) - .0065f), .003f); }, (p, n, o) => { Vector3 q = p - mid; float an = Mathf.Atan2(q.x, q.z), s = Mathf.Repeat(an / 1.0471976f + .5f, 2); if (dome(p) < -.0025f) return dark; if (p.y < .0868f) return dark; Vector4 c = s < 1 ? cream : red; float seam = Mathf.Abs(Mathf.Repeat(an / 1.0471976f + .5f, 1) - .5f) * 1.0471976f * Mathf.Sqrt(q.x * q.x + q.z * q.z); bool stitch = Mathf.Abs(seam - .0050f) < .0011f && Mathf.Repeat(p.y * 190 + q.z * 60, 1) < .62f; return stitch ? (s < 1 ? C(.72f, .60f, .45f, Felt) : C(.92f, .70f, .55f, Felt)) : c * (.90f + .14f * Clay.F(p * 40)); }, V(-.094f, .070f, -.135f), V(.094f, .186f, .096f), .0034f, .07f, .008f), Xf.Id);
            // the peak grows out of the bottom edge of the cap: level where it joins, bending down the further out it goes
            Func<float, float, float> dip = (x, z) => { float ex = x / .0880f, ez = (z + .021f) / .1090f, off = Mathf.Max(0, Mathf.Sqrt(ex * ex + ez * ez) - 1) * .098f, s = x / .070f; return .0790f - off * (.20f + .62f * s * s); };
            Func<Vector3, float> peak = p => { float z = p.z - .034f, r = Mathf.Sqrt(p.x * p.x / (.0830f * .0830f) + z * z / (.1200f * .1200f)); float d = Mathf.Abs(p.y - dip(p.x, p.z)) - .0032f; d = Mathf.Max(d, (r - 1) * .083f); d = Mathf.Max(d, .026f - p.z); return d - .0004f * Mathf.Sin(r * 75) * St(1.00f, .95f, r); };
            Clay.Place(g, "Cos", Clay.Wrap(p => Mathf.Max(peak(p) * .8f, -(dome(p) + .0060f)), (p, n, o) => n.y < -.2f ? C(.14f, .13f, .13f, Felt) : red * (.92f + .12f * Clay.F(p * 40)), V(-.090f, .020f, .024f), V(.090f, .092f, .160f), .0032f, .07f, .008f), Xf.Id);
            { var rim = new Vector3[37]; for (int i = 0; i < 37; i++) { float a = Mathf.Lerp(-90, 90, i / 36f) * .0174533f, x = .0830f * Mathf.Sin(a), z = .034f + .1200f * Mathf.Cos(a); rim[i] = V(x, dip(x, z), z); } g.Tube("Cos", Xf.Id, rim, .0036f, dark, 8); }
            // button, and an embroidered popcorn box on the front panel
            float top = .2f; while (dome(V(0, top, -.018f)) > 0) top -= .0005f; g.Ball("Cos", Xf.Id.At(0, top + .001f, -.018f), .0085f, .0045f, .0085f, red, 12, false);
            float Front(float x, float y) { float z = .16f; for (int i = 0; i < 60; i++) { float d = dome(V(x, y, z)); if (d < .0002f) break; z -= d * .9f; } return z; }
            Func<float, float, float> box = (x, y) => { float k = (y - .098f) / .030f, half = .0125f + .0040f * k; return Mathf.Max(Mathf.Abs(x) - half, Mathf.Abs(y - .113f) - .0150f - .0012f * Mathf.Abs(Mathf.Sin(x * 380)) * (y > .113f ? 1 : 0)); };
            Func<Vector3, float> badge = p => { float d = Mathf.Max(Mathf.Abs(dome(p)) - .0024f, box(p.x, p.y)); for (int i = 0; i < 7; i++) { float x = (i - 3) * .0048f, y = .1315f + .0038f * Mathf.Cos(i * 2.1f) - .0006f * (i - 3) * (i - 3); d = Clay.U(d, Clay.Ball(p, V(x, y, Front(x, y)), .0044f), .0012f); } return p.z > 0 ? d : .05f; };
            Clay.Place(g, "Cos", Clay.Wrap(badge, (p, n, o) => p.y > .1265f && box(p.x, p.y) > -.0004f ? C(.98f, .84f, .46f, Felt) * (.78f + .4f * Clay.N(p * 260)) : Mathf.Repeat(p.x / .0098f + .5f, 1) < .5f ? C(.80f, .08f, .08f, Felt) : C(.97f, .94f, .86f, Felt), V(-.024f, .094f, .050f), V(.024f, .142f, .102f), .0016f, .03f, .004f), Xf.Id);
            // strap at the back
            var strap = new Vector3[15]; for (int i = 0; i < 15; i++) { float a = Mathf.Lerp(140, 220, i / 14f) * .0174533f; strap[i] = V(.0885f * Mathf.Sin(a), .0800f, -.021f + .1095f * Mathf.Cos(a)); } g.Tube("Cos", Xf.Id, strap, .0040f, dark, 6); g.Box("Cos", Xf.Id.At(0, .0800f, -.1330f), 0, 0, 0, .018f, .013f, .004f, C(1f, .80f, .36f, Gold), 9, false);
        }
    }
}
