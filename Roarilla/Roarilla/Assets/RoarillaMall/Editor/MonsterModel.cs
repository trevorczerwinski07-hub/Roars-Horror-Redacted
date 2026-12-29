using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    using S = CrawlSkeleton;

    /// <summary>The thing that lives behind the screens. Sculpted on hands and feet: tall face, wide eyes, needle grin, black curls, long bare arms.</summary>
    public static class MonsterModel
    {
        /// <summary>One model with its bones. weights holds up to four bones per corner.</summary>
        public class Rigged { public MeshBuf body = new MeshBuf { mat = "Monster" }, hair = new MeshBuf { mat = "MonsterHair" }; public List<BoneWeight> bodyW = new List<BoneWeight>(), hairW = new List<BoneWeight>(); }
        const float Skin = 0.02f, Cloth = 1.02f, EyeM = 2.02f, Tooth = 3.02f, Wet = 4.02f, Nail = 5.02f;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector4 K(float r, float g, float b, float m = Skin) { return new Vector4(r, g, b, m); }
        internal static float St(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        internal static Vector4 Mix(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); Vector4 c = a * (1 - t) + b * t; c.w = a.w; return c; }
        internal static float G(float x, float w) { x /= w; return Mathf.Exp(-x * x); }
        static System.Random R0;
        static float R(float a, float b) { return a + (float)R0.NextDouble() * (b - a); }

        // ------------------------------------------------------------ the face, in head space: eyes level at y 0, looking along +z
        const float EX = .045f, EZ = .0555f, ER = .0203f;
        static Vector3 Eye(float side) { return V(side * EX, side > 0 ? .004f : 0, EZ); }
        static float LipTop(float x) { float t = x / .0525f; return -.0765f + .0100f * t * t; }
        static float LipLow(float x) { float t = x / .0525f; return -.0905f + .0240f * t * t; }
        /// <summary>Distance to a flat zigzag seen from the front.</summary>
        internal static float Line(float x, float y, float ax, float ay, float bx, float by) { float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)); dx = x - ax - dx * t; dy = y - ay - dy * t; return Mathf.Sqrt(dx * dx + dy * dy); }
        static float Fold(float x, float y) { x = Mathf.Abs(x); return Mathf.Min(Line(x, y, .0175f, -.0500f, .0370f, -.0590f), Line(x, y, .0370f, -.0590f, .0600f, -.0760f)); }
        static void Lids(Vector3 p, out float ex, out float ey) { float side = p.x > 0 ? 1 : -1; Vector3 e = Eye(side); ex = (p.x - e.x) * side; ey = p.y - e.y + ex * .10f; }

        static float Flesh(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, .036f, -.012f), .0790f, .1000f, .0960f); d = Clay.U(d, Clay.Egg(p, V(0, .078f, .004f), .0600f, .0640f, .0740f), .05f);
            d = Clay.U(d, Clay.Egg(p, V(0, -.054f, .014f), .0640f, .0760f, .0660f), .045f); d = Clay.U(d, Clay.Egg(p, V(0, -.1180f, .0520f), .0270f, .0170f, .0230f), .040f);
            d = Clay.U(d, Clay.Egg(m, V(.0465f, -.0350f, .0480f), .0240f, .0200f, .0240f), .034f); d = Clay.U(d, Clay.Limb(m, V(.055f, -.036f, .026f), V(.040f, -.100f, .026f), .021f, .019f), .040f);
            d = Clay.U(d, Clay.Limb(m, V(.012f, .0300f, .0800f), V(.0600f, .0290f, .0560f), .0080f, .0070f), .030f); d = Clay.U(d, Clay.Egg(p, V(0, -.0790f, .0700f), .0440f, .0270f, .0270f), .028f);
            d = Clay.U(d, Clay.Egg(p, V(0, .0350f, .0220f), .0730f, .0560f, .0560f), .030f); d = Clay.Cut(d, Clay.Egg(m, V(.0900f, -.0740f, .0500f), .0180f, .0260f, .0260f), .036f);
            // nose: broad flat bridge, narrow tip
            d = Clay.U(d, Clay.Limb(p, V(0, .0150f, .0830f), V(0, -.0400f, .0975f), .0110f, .0098f), .024f); d = Clay.U(d, Clay.Egg(p, V(0, -.0480f, .1020f), .0112f, .0085f, .0100f), .010f); d = Clay.U(d, Clay.Egg(m, V(.0128f, -.0530f, .0955f), .0070f, .0068f, .0105f), .0075f);
            // neck with its cords
            Vector3 n0 = V(0, -.075f, -.030f), n1 = V(0, -.150f, -.140f); d = Clay.U(d, Clay.Limb(p, n0, n1, .0440f, .0500f), .040f); d = Clay.U(d, Clay.Limb(m, V(.050f, -.060f, -.020f), V(.016f, -.165f, -.082f), .0090f, .0080f), .014f); d = Clay.U(d, Clay.Limb(p, V(0, -.112f, -.004f), V(0, -.150f, -.070f), .0130f, .0100f), .016f);
            return d;
        }
        static float FaceShape(Vector3 p)
        {
            float d = Flesh(p); if (d > .05f) return d; Vector3 m = Clay.Mir(p); float ex, ey; Lids(p, out ex, out ey); float side = p.x > 0 ? 1 : -1; Vector3 eye = Eye(side);
            // sockets, then lids stretched wide round the eyeballs
            d = Clay.Cut(d, Clay.Egg(p, eye + V(side * .001f, .001f, .0270f), .0285f, .0245f, .0190f), .015f); float q = Mathf.Clamp(ex / .0262f, -1, 1), hu = .0172f * (1 - q * q), hl = .0140f * (1 - q * q); float lid = Clay.Ball(p, eye, ER + .0030f); lid = Mathf.Max(lid, .040f - p.z); d = Clay.U(d, lid, .0080f);
            float slit = Mathf.Max(Mathf.Max(ey - hu, -hl - ey) * .82f, Mathf.Abs(ex) - .0262f); slit = Mathf.Max(slit, .055f - p.z); d = Clay.Cut(d, slit, .0016f);
            if (p.z > .03f)
            {
                float cre = ey - (.0232f - 15f * ex * ex), bag = ey + (.0225f - 13f * ex * ex), bag2 = ey + (.0335f - 11f * (ex - .004f) * (ex - .004f)), nearEye = St(.036f, .026f, Mathf.Abs(ex));
                d += nearEye * (.0026f * G(cre, .0034f) - .0022f * G(cre - .0052f, .0036f) + .0020f * G(bag, .0030f) - .0016f * G(bag + .0052f, .0042f) + .0013f * G(bag2, .0030f)); if (ey > -.012f) for (int i = 0; i < 4; i++) d += .0009f * G(ey - .010f + i * .0065f - (ex - .030f) * (.55f - i * .36f), .0012f) * St(.026f, .032f, ex) * St(.050f, .042f, ex);
                // smile folds with the cheek pushed up over them
                float f = Fold(p.x, p.y), above = p.y - Mathf.Lerp(-.050f, -.076f, Mathf.Clamp01((m.x - .0175f) / .0425f)); d += .0030f * G(f, .0040f) - .0034f * G(f - .0065f, .0060f) * St(-.001f, .003f, above) * St(.012f, .022f, m.x) * St(.066f, .054f, m.x); float f2 = Line(m.x, p.y, .061f, -.052f, .066f, -.092f); d += .0013f * G(f2, .0040f);
                // forehead lines, frown and lip edges
                for (int i = 0; i < 4; i++) d += .00075f * G(p.y - .047f - i * .0125f - .10f * m.x * (i - 1.3f) * .5f - .0011f * Mathf.Sin(p.x * 95 + i * 2), .0016f) * St(.050f, .025f, m.x); d += .0016f * G(m.x - .0065f - (p.y - .025f) * .10f, .0015f) * St(.010f, .020f, p.y) * St(.040f, .028f, p.y);
                float lt = LipTop(p.x), ll = LipLow(p.x), inX = St(.0535f, .046f, m.x); d -= inX * (.0020f * G(p.y - lt - .0022f, .0026f) + .0026f * G(p.y - ll + .0034f, .0036f)); d += .0012f * G(p.x, .0035f) * St(-.056f, -.062f, p.y) * St(-.077f, -.070f, p.y); d += .0020f * G(p.y - ll + .0125f, .0040f) * St(.040f, .015f, m.x);
                float gap = Mathf.Max(Mathf.Max(p.y - lt, ll - p.y) * .85f, m.x - .0525f); gap = Mathf.Max(gap, .050f - p.z); d = Clay.Cut(d, gap, .0014f);
            }
            d = Clay.Cut(d, Clay.Egg(p, V(0, -.0830f, .0520f), .0420f, .0270f, .0300f), .003f); d = Clay.Cut(d, Clay.Egg(m, V(.0066f, -.0592f, .1035f), .0034f, .0030f, .0060f), .0022f);
            return d + .0007f * (Clay.F(p * 150) - .5f) + .0012f * (Clay.F(p * 48) - .5f);
        }
        static Vector4 FacePaint(Vector3 p, Vector3 n, float open)
        {
            Vector3 m = Clay.Mir(p); float ex, ey; Lids(p, out ex, out ey); float r = Mathf.Sqrt(ex * ex + ey * ey); Vector4 c = Hide(p); if (Clay.Egg(p, V(0, -.0830f, .0520f), .0420f, .0270f, .0300f) < .0015f && p.z < .070f) return K(.12f, .035f, .035f, Wet) * (.35f + .65f * St(.02f, .06f, p.z)); if (p.z < .03f) return c;
            float lt = LipTop(p.x), ll = LipLow(p.x); bool hole = p.y < lt + .001f && p.y > ll - .001f && m.x < .053f && n.z < .55f || Clay.Egg(p, V(0, -.0830f, .0520f), .0420f, .0270f, .0300f) < .0015f && p.z < .088f; if (hole) return K(.085f, .030f, .030f, Wet);
            float cre = ey - (.0232f - 15f * ex * ex), bag = ey + (.0225f - 13f * ex * ex); c = Mix(c, K(.36f, .27f, .27f), .55f * St(.040f, .022f, r)); c = Mix(c, K(.17f, .125f, .12f), .60f * G(cre, .0032f) * St(.034f, .026f, Mathf.Abs(ex))); c = Mix(c, K(.34f, .22f, .24f), .44f * G(bag, .0055f) * St(.034f, .024f, Mathf.Abs(ex)));
            float q = Mathf.Clamp(ex / .0262f, -1, 1), hu = .0172f * (1 - q * q), hl = .0140f * (1 - q * q); if (Mathf.Abs(ex) < .028f) { c = Mix(c, K(.10f, .065f, .065f), .92f * G(ey - hu - .0008f, .0021f)); c = Mix(c, K(.42f, .20f, .20f), .75f * G(ey + hl + .0008f, .0016f)); }
            c = Mix(c, K(.24f, .17f, .16f), .50f * G(Fold(p.x, p.y), .0036f)); float inX = St(.0540f, .048f, m.x); c = Mix(c, K(.31f, .19f, .19f), inX * (.70f * G(p.y - lt - .0016f, .0026f) + .72f * G(p.y - ll + .0026f, .0034f))); c = Mix(c, K(.12f, .05f, .05f), .85f * inX * (G(p.y - lt, .0011f) + G(p.y - ll, .0011f))); c = Mix(c, K(.17f, .09f, .09f), .8f * G(Line(m.x, p.y, .0505f, -.0672f, .0575f, -.0640f), .0020f));
            c = Mix(c, K(.55f, .40f, .37f), .25f * G(m.x - .0f, .016f) * G(p.y + .050f, .014f)); if (Clay.Egg(m, V(.0066f, -.0592f, .1035f), .0034f, .0030f, .0060f) < .0012f) c = K(.07f, .035f, .035f); return Keep(c * (1 / Mathf.Sqrt(.38f + .62f * open)), Skin);
        }
        /// <summary>Bloodless skin: grey, blotchy, with veins showing through.</summary>
        internal static Vector4 Hide(Vector3 p)
        {
            Vector4 c = K(.655f, .600f, .555f) * (.90f + .18f * Clay.F(p * 26)); c.w = Skin; c = Mix(c, K(.50f, .47f, .40f), .45f * St(.50f, .72f, Clay.F(p * 14 + V(3, 9, 1)))); c = Mix(c, K(.52f, .36f, .36f), .32f * St(.52f, .74f, Clay.F(p * 19 + V(7, 2, 5))));
            float v = Mathf.Abs(Clay.F(p * 17 + V(1, 5, 8)) - .5f), v2 = Mathf.Abs(Clay.F(p * 11 + V(4, 1, 2)) - .47f); c = Mix(c, K(.36f, .37f, .42f), .34f * St(.016f, .004f, v) * St(.44f, .56f, Clay.N(p * 9)) + .22f * St(.012f, .003f, v2)); return Mix(c, K(.33f, .29f, .25f), .5f * St(.62f, .80f, Clay.F(p * 40 + V(2, 2, 9))));
        }

        // ------------------------------------------------------------ arms, hands, legs and dress, in world space
        static float ArmShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p), s = S.Shoulder, e = S.Elbow, w = S.Wrist; float d = Clay.Limb(m, s, e, .0520f, .0345f); d = Clay.U(d, Clay.Egg(m, s + V(-.004f, .002f, 0), .060f, .058f, .058f), .040f); d = Clay.U(d, Clay.Limb(m, Vector3.Lerp(s, e, .25f) + V(-.012f, -.012f, .022f), Vector3.Lerp(s, e, .70f) + V(-.006f, -.006f, .014f), .026f, .022f), .022f); d = Clay.U(d, Clay.Limb(m, Vector3.Lerp(s, e, .20f) + V(.010f, -.010f, -.024f), Vector3.Lerp(s, e, .80f) + V(.004f, 0, -.012f), .026f, .020f), .022f);
            float f = Clay.Limb(m, e, w, .0310f, .0205f); f = Clay.U(f, Clay.Limb(m, Vector3.Lerp(e, w, .08f) + V(.010f, 0, .010f), Vector3.Lerp(e, w, .48f) + V(.004f, 0, .008f), .0250f, .0170f), .022f); f = Clay.U(f, Clay.Limb(m, Vector3.Lerp(e, w, .10f) + V(-.012f, 0, 0), Vector3.Lerp(e, w, .55f) + V(-.004f, 0, 0), .0220f, .0150f), .020f); f = Clay.U(f, Clay.Ball(m, e + V(.012f, -.002f, -.026f), .0150f), .018f); d = Clay.U(d, f, .020f);
            // cords along the inside of the wrist, the bone on the outside
            foreach (float o in new[] { -.007f, .004f }) d = Clay.U(d, Clay.Limb(m, Vector3.Lerp(e, w, .50f) + V(o, .006f, .016f), w + V(o, .008f, .018f), .0045f, .0042f), .008f); d = Clay.U(d, Clay.Ball(m, w + V(.017f, .016f, -.006f), .0085f), .012f);
            // collar bones, breast bone, shoulder blades and the root of the neck
            float c = Clay.Egg(p, V(0, .535f, .055f), .165f, .085f, .100f); c = Clay.U(c, Clay.Limb(p, V(0, .565f, .060f), V(0, .625f, .125f), .062f, .050f), .045f); c = Clay.U(c, Clay.Limb(m, V(.022f, .560f, .150f), V(.165f, .598f, .085f), .0120f, .0110f), .018f); c = Clay.Cut(c, Clay.Egg(m, V(.070f, .612f, .118f), .044f, .016f, .022f), .022f); for (int i = 0; i < 3; i++) c -= .0030f * G(p.y - .530f + i * .022f + m.x * .18f, .0060f) * St(.02f, .05f, m.x) * (p.z > .08f ? 1 : 0); d = Clay.U(d, c, .040f); d = Clay.U(d, Clay.Limb(p, V(0, .610f, .115f), V(0, .662f, .190f), .0470f, .0425f), .030f); d = Clay.U(d, Clay.Limb(m, V(.018f, .572f, .150f), V(.046f, .648f, .205f), .0085f, .0085f), .014f);
            float vein = Mathf.Abs(Clay.F(p * 21 + V(9, 3, 3)) - .5f); return d - .0007f * St(.030f, .006f, vein) + .0010f * (Clay.F(p * 75) - .5f);
        }
        static readonly float[] FX = { -.034f, -.0115f, .0110f, .0315f }, FL = { .108f, .122f, .116f, .094f };
        /// <summary>The right hand, fingers splayed and clawing at the floor, relative to the wrist.</summary>
        static void Finger(int i, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 t) { float s = FX[i], out1 = s * .52f + .002f, l = FL[i]; a = V(s - .006f, -.020f - .010f * Mathf.Abs(i - 1.2f), .082f - .007f * Mathf.Abs(i - 1.3f)); b = a + V(out1 * .42f, .014f, l * .43f); c = b + V(out1 * .30f, -.018f, l * .30f); t = c + V(out1 * .18f, -.030f, l * .17f); t.y = -.062f; }
        static readonly Vector3 T0 = V(-.026f, -.020f, .022f), T1 = V(-.052f, -.028f, .056f), T2 = V(-.066f, -.044f, .084f), T3 = V(-.071f, -.060f, .104f);
        internal static float HandShape(Vector3 p)
        {   // p relative to the wrist
            float d = Clay.U(Clay.Limb(p, V(.0140f, .0400f, -.0230f), V(0, .002f, .002f), .0222f, .0205f), Clay.Limb(p, V(0, .002f, .002f), V(-.003f, -.010f, .034f), .0200f, .0170f), .012f); d = Clay.U(d, Clay.Egg(p, V(-.004f, -.022f, .052f), .0410f, .0165f, .0420f), .018f); d = Clay.U(d, Clay.Egg(p, V(-.026f, -.034f, .036f), .0190f, .0140f, .0290f), .014f); d = Clay.U(d, Clay.Egg(p, V(.024f, -.036f, .034f), .0150f, .0120f, .0260f), .014f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a, b, c, t; Finger(i, out a, out b, out c, out t); float f = Clay.Limb(p, a, b, .0098f, .0080f); f = Clay.U(f, Clay.Ball(p, a + V(0, .0030f, 0), .0098f), .008f); f = Clay.U(f, Clay.Limb(p, b, c, .0082f, .0070f), .004f); f = Clay.U(f, Clay.Ball(p, b + V(0, .0014f, 0), .0090f), .005f); f = Clay.U(f, Clay.Limb(p, c, t, .0070f, .0056f), .004f); f = Clay.U(f, Clay.Ball(p, c + V(0, .0008f, 0), .0076f), .004f); Vector3 k = p - b; f += .0008f * (G(k.z + .0035f, .0011f) + G(k.z - .0010f, .0011f)) * (k.y > 0 ? 1 : 0);
                f = Clay.U(f, NailShape(p, c, t), .0012f); d = Clay.U(d, f, .009f); d = Clay.U(d, Clay.Limb(p, V(FX[i] * .30f, .006f, .012f), a + V(0, .0065f, -.006f), .0030f, .0034f), .0075f);
            }
            float th = Clay.Limb(p, T0, T1, .0150f, .0110f); th = Clay.U(th, Clay.Limb(p, T1, T2, .0108f, .0088f), .005f); th = Clay.U(th, Clay.Limb(p, T2, T3, .0088f, .0066f), .004f); th = Clay.U(th, NailShape(p, T2, T3), .0012f); d = Clay.U(d, th, .012f);
            float vein = Mathf.Abs(Clay.F(p * 34 + V(2, 3, 3)) - .5f); return d - (p.y > -.03f ? .0010f * St(.040f, .008f, vein) : 0) + .0007f * (Clay.F(p * 140) - .5f);
        }
        static float NailShape(Vector3 p, Vector3 c, Vector3 t) { Vector3 d = t - c; float l = d.magnitude; d = d * (1 / l); Vector3 up = V(0, 1, 0) - d * d.y; up = up * (1 / up.magnitude); Vector3 q = t + up * .0044f - d * .0050f; return Clay.Limb(p, q, q + d * .0170f - up * .0030f, .0040f, .0009f); }
        internal static Vector4 HandPaint(Vector3 p, Vector3 n)
        {
            Vector4 c = Dirt(Hide(p + S.Wrist), p + S.Wrist); for (int i = 0; i < 5; i++) { Vector3 a, b, e, t; if (i < 4) Finger(i, out a, out b, out e, out t); else { b = T1; e = T2; t = T3; } if (NailShape(p, e, t) < .0007f) return Mix(K(.22f, .17f, .12f, Nail), K(.06f, .045f, .04f, Nail), Clay.F(p * 160)); c = Mix(c, K(.40f, .25f, .23f), .40f * G((p - b).magnitude, .011f) + .34f * G((p - e).magnitude, .009f)); c = Mix(c, K(.20f, .15f, .12f), .70f * G((p - t).magnitude, .014f)); }
            return Mix(c, K(.17f, .13f, .11f), .55f * St(-.040f, -.064f, p.y));
        }
        static float LegShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p), h = S.Hip, k = S.Knee, a = S.Ankle; float d = Clay.Limb(m, h, k, .064f, .040f); d = Clay.U(d, Clay.Egg(m, k + V(.004f, .008f, .012f), .034f, .032f, .034f), .022f); float s = Clay.Limb(m, k, a, .036f, .0205f); s = Clay.U(s, Clay.Egg(m, Vector3.Lerp(k, a, .34f) + V(0, -.012f, -.018f), .032f, .060f, .046f), .034f); d = Clay.U(d, s, .018f); d = Clay.U(d, Clay.Limb(m, Vector3.Lerp(k, a, .70f) + V(0, -.010f, -.016f), a + V(0, -.020f, -.030f), .0085f, .0095f), .014f); d = Clay.U(d, Clay.Ball(m, a + V(.018f, 0, 0), .0110f), .014f); return d + .0012f * (Clay.F(p * 70) - .5f);
        }
        static float FootShape(Vector3 p)
        {   // p relative to the ankle; up on the ball of the foot, toes spread
            float d = Clay.Limb(p, V(.0075f, .0335f, .0410f), V(0, 0, 0), .0232f, .0235f); d = Clay.U(d, Clay.Ball(p, V(0, -.016f, -.030f), .0230f), .022f); d = Clay.U(d, Clay.Limb(p, V(0, -.006f, .004f), V(-.004f, -.064f, .092f), .0250f, .0190f), .022f); d = Clay.U(d, Clay.Limb(p, V(-.022f, -.074f, .100f), V(.026f, -.078f, .086f), .0190f, .0155f), .018f);
            for (int i = 0; i < 5; i++) { float x = -.027f + i * .0148f, r = i == 0 ? .0118f : .0082f; Vector3 a = V(x, -.078f, .112f - i * .0045f), b = V(x * 1.20f, -.076f, .138f - i * .0075f), c = V(x * 1.30f, -.090f, .160f - i * .0095f); float t = Clay.U(Clay.Limb(p, a, b, r, r * .9f), Clay.Limb(p, b, c, r * .92f, r * .8f), .004f); d = Clay.U(d, t, .006f); d = Clay.U(d, Clay.Limb(p, V(x * .35f, -.020f, .030f), a + V(0, .012f, -.006f), .0030f, .0035f), .008f); }
            return d + .0009f * (Clay.F(p * 110) - .5f);
        }
        static float DressShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float back = St(.10f, -.45f, p.z), d = Clay.Egg(p, V(0, .515f, .015f), .176f, .118f, .155f); d = Clay.U(d, Clay.Limb(p, V(0, .515f, -.060f), V(0, .505f, -.300f), .112f, .088f), .06f); d = Clay.U(d, Clay.Egg(p, V(0, .478f, -.480f), .142f, .102f, .132f), .07f); d = Clay.U(d, Clay.Limb(m, V(.10f, .565f, .035f), V(.185f, .566f, .045f), .064f, .066f), .030f); d = Clay.U(d, Clay.Limb(m, V(.10f, .46f, -.48f), S.Knee + V(-.030f, .010f, -.020f), .090f, .066f), .05f);
            // skirt hanging between the legs
            d = Clay.U(d, Clay.Egg(p, V(0, .375f, -.440f), .200f, .165f, .185f), .06f); d = Clay.U(d, Clay.Egg(p, V(0, .400f, -.180f), .110f, .100f, .200f), .07f);
            // spine and shoulder blades pushing through
            for (int i = 0; i < 9; i++) d = Clay.U(d, Clay.Ball(p, V(0, .612f + .012f * Mathf.Sin(i * .5f) - i * .0035f, .000f - i * .052f), .0125f), .026f); d = Clay.U(d, Clay.Limb(m, V(.050f, .618f, -.030f), V(.105f, .600f, -.130f), .018f, .012f), .035f);
            // cloth: long pulled folds, then fine creases
            float gather = Clay.N(p * 5.5f), run = p.x * 46 + p.z * 21 + 9 * gather, f1 = .5f + .5f * Mathf.Sin(run * 1.6f), f2 = .5f + .5f * Mathf.Sin(p.x * 37 - p.z * 60 + 12 * Clay.N(p * 7 + V(3, 1, 4))), low = St(.60f, .42f, p.y); d -= (.0135f * f1 * f1 * (.35f + .65f * low) + .0085f * f2 * f2 * (1 - .5f * low)) - .0075f; d += .0200f * (Clay.F(p * 9) - .5f) + .0060f * (Clay.F(V(p.x * 44, p.y * 26, p.z * 30)) - .5f);
            // scooped neck, open arms, torn hem
            d = Clay.Cut(d, Clay.Egg(p, V(0, .640f, .175f), .128f, .128f, .118f), .006f); d = Clay.Cut(d, Clay.Limb(m, V(.232f, .545f, .045f), V(.40f, .36f, .030f), .062f, .10f), .006f); float hem = .180f + .050f * Clay.N(V(p.x * 26, 0, p.z * 26)) + .055f * Mathf.Abs(Mathf.Sin(p.x * 23 + p.z * 17)) - .05f * back; return Mathf.Max(d, (hem - p.y) * .75f);
        }

        // ------------------------------------------------------------ bones
        struct Pull { public int a, b; public float t; public Pull(int a, int b, float t) { this.a = a; this.b = b; this.t = Mathf.Clamp01(t); } }
        internal static BoneWeight One(int b) { return new BoneWeight { boneIndex0 = b, weight0 = 1 }; }
        internal static BoneWeight Sum(params float[] v)
        {   // pairs of bone and weight; keeps the strongest four
            var l = new List<Vector2>(); for (int i = 0; i + 1 < v.Length; i += 2) { if (v[i + 1] < .004f) continue; int k = l.FindIndex(q => (int)q.x == (int)v[i]); if (k >= 0) l[k] = new Vector2(v[i], l[k].y + v[i + 1]); else l.Add(new Vector2(v[i], v[i + 1])); } l.Sort((p, q) => q.y.CompareTo(p.y)); while (l.Count > 4) l.RemoveAt(4); float s = 0; foreach (Vector2 q in l) s += q.y; while (l.Count < 4) l.Add(Vector2.zero);
            return new BoneWeight { boneIndex0 = (int)l[0].x, weight0 = l[0].y / s, boneIndex1 = (int)l[1].x, weight1 = l[1].y / s, boneIndex2 = (int)l[2].x, weight2 = l[2].y / s, boneIndex3 = (int)l[3].x, weight3 = l[3].y / s };
        }
        internal static float Along(Vector3 p, Vector3 a, Vector3 b) { Vector3 d = b - a; return Vector3.Dot(p - a, d) / Vector3.Dot(d, d); }
        static BoneWeight HeadW(Vector3 q)
        {   // q in head space
            float neck = St(-.085f, -.135f, q.y + (q.z < .02f ? (q.z - .02f) * .55f : .05f)), mid = LipTop(q.x) - .004f, x = Mathf.Abs(q.x); float jaw = q.y < mid ? 1 : 0; jaw = Mathf.Lerp(jaw, St(-.060f, -.105f, q.y), St(.046f, .062f, x)) * St(-.010f, .035f, q.z); jaw *= 1 - neck; return Sum(S.Jaw, jaw, S.Neck, neck, S.Head, Mathf.Max(0, 1 - neck - jaw));
        }
        static BoneWeight TrunkW(Vector3 p)
        {
            float z = p.z; float a = St(-.42f, -.32f, z), b = St(-.20f, -.10f, z), n = St(.080f, .135f, z) * St(.575f, .625f, p.y); float hd = St(.645f, .680f, p.y) * St(.12f, .18f, z); return Sum(S.Pelvis, 1 - a, S.Spine, a * (1 - b), S.Chest, a * b * (1 - n), S.Neck, a * b * n * (1 - hd), S.Head, a * b * n * hd);
        }
        static BoneWeight ArmW(Vector3 p)
        {
            bool r = p.x > 0; Vector3 m = Clay.Mir(p); int u = r ? S.ArmR : S.ArmL, f = r ? S.ForeR : S.ForeL, h = r ? S.HandR : S.HandL; float sh = St(.135f, .215f, m.x + (p.y < .53f ? .02f : 0)), e1 = Along(m, S.Shoulder, S.Elbow), e2 = Along(m, S.Elbow, S.Wrist), el = St(.86f, 1.10f, e1) * St(-.16f, .12f, e2 + .02f), wr = St(.84f, 1.02f, e2); if (sh < 1 && el <= 0) { BoneWeight t = TrunkW(p); return Sum(u, sh, t.boneIndex0, t.weight0 * (1 - sh), t.boneIndex1, t.weight1 * (1 - sh), t.boneIndex2, t.weight2 * (1 - sh)); } return Sum(u, 1 - el, f, el * (1 - wr), h, el * wr);
        }
        static BoneWeight LegW(Vector3 p)
        { bool r = p.x > 0; Vector3 m = Clay.Mir(p); int t = r ? S.ThighR : S.ThighL, s = r ? S.ShinR : S.ShinL, f = r ? S.FootR : S.FootL; float b = Along(m, S.Knee, S.Ankle), k = St(-.028f, .028f, Clay.Limb(m, S.Hip, S.Knee, 0, 0) - Clay.Limb(m, S.Knee, S.Ankle, 0, 0)), w = St(.88f, 1.03f, b); return Sum(t, 1 - k, s, k * (1 - w), f, k * w); }
        static BoneWeight DressW(Vector3 p)
        { BoneWeight t = TrunkW(p); Vector3 m = Clay.Mir(p); float leg = St(.10f, .24f, m.x) * St(-.20f, -.27f, p.z) * .85f, arm = St(.165f, .225f, m.x) * St(-.10f, -.02f, p.z) * .8f; int l = p.x > 0 ? S.ThighR : S.ThighL, a = p.x > 0 ? S.ArmR : S.ArmL; float k = 1 - Mathf.Max(leg, arm); return Sum(l, leg, a, arm, t.boneIndex0, t.weight0 * k, t.boneIndex1, t.weight1 * k, t.boneIndex2, t.weight2 * k); }

        // ------------------------------------------------------------ putting it together
        internal static void Add(MeshBuf b, List<BoneWeight> w, Clay.Skin s, Vector3 at, Func<Vector3, BoneWeight> pull, bool flip = false)
        {
            int o = b.v.Count; for (int i = 0; i < s.v.Count; i++) { Vector3 q = s.v[i], n = s.n[i]; if (flip) { q.x = -q.x; n.x = -n.x; } b.v.Add(q + at); b.n.Add(n); b.uv.Add(s.uv[i]); b.tint.Add(s.tint[i]); w.Add(pull(q)); }
            for (int i = 0; i < s.t.Count; i += 3) { b.t.Add(o + s.t[i]); b.t.Add(o + s.t[flip ? i + 2 : i + 1]); b.t.Add(o + s.t[flip ? i + 1 : i + 2]); }
        }
        internal static void Pour(MeshBuf b, List<BoneWeight> w, Geo g, Vector3 at, Func<Vector3, BoneWeight> pull)
        { foreach (MeshBuf q in g.bufs.Values) { int o = b.v.Count; for (int i = 0; i < q.v.Count; i++) { b.v.Add(q.v[i] + at); b.n.Add(q.n[i]); b.uv.Add(q.uv[i]); b.tint.Add(q.tint[i]); w.Add(pull(q.v[i])); } foreach (int t in q.t) b.t.Add(o + t); } }
        internal static Vector4 Keep(Vector4 c, float m) { c.w = m; return c; }

        /// <summary>rough above 1 makes a lighter copy for when she is far away.</summary>
        public static Rigged Make(float rough = 1, Action<float> progress = null)
        {
            R0 = new System.Random(13); var r = new Rigged(); Action<float> say = progress ?? (x => { }); MeshBuf b = r.body; List<BoneWeight> w = r.bodyW;
            // the crease value darkens tint.w too, so the material number is put back afterwards
            Add(b, w, Front(Clay.Wrap(FaceShape, FacePaint, V(-.10f, -.170f, -.055f), V(.10f, .150f, .125f), .0032f * rough, .11f, .010f)), S.Face, HeadW); say(.25f);
            Add(b, w, Covered(Clay.Wrap(ArmShape, (p, n, o) => Dirt(Hide(Clay.Mir(p)), Clay.Mir(p)), V(-.41f, .070f, -.08f), V(.41f, .700f, .235f), .0098f * rough, .16f, .025f)), Vector3.zero, ArmW); say(.45f);
            Clay.Skin hand = Clay.Wrap(HandShape, (p, n, o) => HandPaint(p, n), V(-.105f, -.080f, -.060f), V(.075f, .070f, .245f), .0045f * rough, .11f, .010f); BoneWeight[] hw = { One(S.HandR), One(S.HandL) };
            for (int s = 0; s < 2; s++) { bool left = s == 1; int h = left ? S.HandL : S.HandR; Add(b, w, hand, V(left ? -S.Wrist.x : S.Wrist.x, S.Wrist.y, S.Wrist.z), q => { float f = St(.072f, .096f, q.z), k = St(.012f, .040f, q.y - q.z * .6f) * .5f; return Sum(h, (1 - f) * (1 - k), h - 1, (1 - f) * k, h + 1, f); }, left); } say(.60f);
            Add(b, w, Covered(Clay.Wrap(LegShape, (p, n, o) => Dirt(Hide(Clay.Mir(p)), Clay.Mir(p)), V(-.36f, .085f, -.70f), V(.36f, .50f, -.24f), .0112f * rough, .16f, .025f)), Vector3.zero, LegW);
            Clay.Skin foot = Clay.Wrap(FootShape, (p, n, o) => Mix(Dirt(Hide(p + S.Ankle), p + S.Ankle), K(.15f, .12f, .10f), .80f * St(-.02f, -.10f, p.y)), V(-.055f, -.108f, -.060f), V(.055f, .070f, .180f), .0066f * rough, .13f, .012f); for (int s = 0; s < 2; s++) { int f = s == 1 ? S.FootL : S.FootR; Add(b, w, foot, V(s == 1 ? -S.Ankle.x : S.Ankle.x, S.Ankle.y, S.Ankle.z), q => One(f), s == 1); } say(.75f);
            Add(b, w, Clay.Wrap(DressShape, (p, n, o) => { Vector4 c = K(.165f, .155f, .165f, Cloth) * (.70f + .60f * Clay.F(p * 13)); c = Mix(c, K(.30f, .27f, .23f), .45f * St(.55f, .75f, Clay.F(p * 9 + V(4, 4, 4))) + .35f * St(.34f, .22f, p.y)); return Keep(c, Cloth); }, V(-.37f, .155f, -.68f), V(.37f, .69f, .21f), .0118f * rough, .13f, .035f), Vector3.zero, DressW); say(.90f);
            Eyes(b, w); Teeth(b, w); HairAll(r, rough); say(1);
            for (int i = 0; i < b.tint.Count; i++) { Vector4 c = b.tint[i]; c.w = Mathf.Floor(c.w) + .02f; b.tint[i] = c; } return r;
        }
        /// <summary>Drops skin that is covered by the dress, so it can't poke through when she moves.</summary>
        static Clay.Skin Covered(Clay.Skin s)
        { var o = new List<int>(); var hid = new bool[s.v.Count]; for (int i = 0; i < hid.Length; i++) hid[i] = DressShape(s.v[i]) < -.006f; for (int i = 0; i < s.t.Count; i += 3) if (!(hid[s.t[i]] && hid[s.t[i + 1]] && hid[s.t[i + 2]])) { o.Add(s.t[i]); o.Add(s.t[i + 1]); o.Add(s.t[i + 2]); } var id = new int[hid.Length]; for (int i = 0; i < id.Length; i++) id[i] = -1; var k = new Clay.Skin(); foreach (int i in o) { if (id[i] < 0) { id[i] = k.v.Count; k.v.Add(s.v[i]); k.n.Add(s.n[i]); k.uv.Add(s.uv[i]); k.tint.Add(s.tint[i]); } k.t.Add(id[i]); } return k; }
        /// <summary>Only the part of the head that shows. The rest is under the hair.</summary>
        static Clay.Skin Front(Clay.Skin s)
        {
            var o = new Clay.Skin(); var id = new int[s.v.Count]; for (int i = 0; i < id.Length; i++) { id[i] = -1; Vector3 p = s.v[i]; if (p.z < -.045f || p.y > .112f && p.z < .045f || p.z < -.020f && p.y > .055f) continue; id[i] = o.v.Count; o.v.Add(p); o.n.Add(s.n[i]); o.uv.Add(s.uv[i]); o.tint.Add(s.tint[i]); } for (int i = 0; i < s.t.Count; i += 3) { int a = id[s.t[i]], b = id[s.t[i + 1]], c = id[s.t[i + 2]]; if (a < 0 || b < 0 || c < 0) continue; o.t.Add(a); o.t.Add(b); o.t.Add(c); } return o;
        }
        static Vector4 Dirt(Vector4 c, Vector3 p) { return Mix(c, K(.20f, .16f, .13f), .50f * St(.30f, .08f, p.y) * St(.35f, .65f, Clay.F(p * 24)) + .30f * St(.60f, .80f, Clay.F(p * 12 + V(5, 5, 1)))); }

        static void Eyes(MeshBuf b, List<BoneWeight> w)
        {   // rings land exactly on the edges of the pupil, iris and white
            float[] rr = { 0, .0050f, .0056f, .0085f, .0122f, .0134f, .0146f, .0170f, .0190f, .0202f, .0190f }; Vector4[] cc = { K(.015f, .012f, .012f), K(.02f, .015f, .015f), K(.20f, .19f, .20f), K(.30f, .29f, .30f), K(.21f, .20f, .22f), K(.09f, .08f, .09f), K(.60f, .57f, .54f), K(.66f, .62f, .58f), K(.56f, .46f, .44f), K(.42f, .28f, .27f), K(.35f, .22f, .22f) };
            for (int s = 0; s < 2; s++)
            {
                Vector3 e = S.Rest[s == 0 ? S.EyeL : S.EyeR]; int o = b.v.Count; const int seg = 24; for (int i = 0; i < rr.Length; i++) for (int k = 0; k <= seg; k++) { float a = k * 6.2831853f / seg, z = Mathf.Sqrt(Mathf.Max(0, ER * ER - rr[i] * rr[i])) * (i == rr.Length - 1 ? -1 : 1), bulge = i < 6 ? .0009f * (1 - i / 6f) : 0; Vector3 d = V(rr[i] * Mathf.Cos(a), rr[i] * Mathf.Sin(a), z), n = d * (1 / ER); Vector4 c = cc[i]; if (i == 3 || i == 4) c = c * (.75f + .5f * Clay.N(V(k * 1.7f, i, s))); if (i > 6) c = Mix(c, K(.50f, .16f, .15f), .55f * St(.55f, .75f, Clay.N(V(k * 2.3f, i * .6f, s + 5)))); b.v.Add(e + d + V(0, 0, bulge)); b.n.Add(n); b.uv.Add(new Vector2(d.x, d.y) * 9); b.tint.Add(Keep(c, EyeM)); w.Add(One(s == 0 ? S.EyeL : S.EyeR)); }
                for (int i = 0; i + 1 < rr.Length; i++) for (int k = 0; k < seg; k++) { int q = o + i * (seg + 1) + k; if (i > 0) { b.t.Add(q); b.t.Add(q + seg + 2); b.t.Add(q + 1); } b.t.Add(q); b.t.Add(q + seg + 1); b.t.Add(q + seg + 2); }
            }
        }
        static void Teeth(MeshBuf b, List<BoneWeight> w)
        {
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 17 : 15; for (int i = 0; i < n; i++)
                {
                    float u = (i - (n - 1) * .5f) / (n * .5f), x = u * .0485f, k = 1 - .62f * u * u, len = (row == 0 ? .0104f : .0056f) * k * R(.86f, 1.12f), wide = .0485f / n * .84f * R(.9f, 1.08f), y = row == 0 ? LipTop(x) + .0022f : LipLow(x) - .0026f, dir = row == 0 ? -1 : 1; float z = Front(x, y) - .0085f; var g = new Geo(); float lean = -u * 9 + R(-5, 5); Xf f = Xf.Id.At(x, y, z, u * 46, 0, lean);
                    MeshBuf m = g.Raw("t"); const int seg = 7; float[] hh = { 0, .30f, .62f, .86f, 1 }, rad = { .92f, 1f, .62f, .24f, .0f }; for (int j = 0; j < 5; j++) for (int a = 0; a <= seg; a++) { float an = a * 6.2831853f / seg; Vector3 c = V(wide * rad[j] * Mathf.Cos(an), dir * len * hh[j], wide * .72f * rad[j] * Mathf.Sin(an) + (row == 0 ? -.0010f : .0006f) * hh[j] * hh[j]), nn = V(Mathf.Cos(an), dir * .35f, Mathf.Sin(an)); m.v.Add(f.Pt(c)); m.n.Add(f.Dir(nn * (1 / nn.magnitude))); m.uv.Add(new Vector2(an, hh[j])); Vector4 col = Mix(K(.30f, .19f, .13f, Tooth), K(.80f, .75f, .62f, Tooth), St(0, .62f, hh[j])); m.tint.Add(Keep(col * R(.90f, 1.04f), Tooth)); }
                    for (int j = 0; j < 4; j++) for (int a = 0; a < seg; a++) { int q = j * (seg + 1) + a; int[] t = { q, q + 1, q + seg + 2, q, q + seg + 2, q + seg + 1 }; for (int e = 0; e < 6; e += 3) { Vector3 cr = Vector3.Cross(m.v[t[e + 1]] - m.v[t[e]], m.v[t[e + 2]] - m.v[t[e]]); bool ok = Vector3.Dot(cr, m.n[t[e]] + m.n[t[e + 1]] + m.n[t[e + 2]]) > 0; m.t.Add(t[e]); m.t.Add(ok ? t[e + 1] : t[e + 2]); m.t.Add(ok ? t[e + 2] : t[e + 1]); } }
                    int bone = row == 0 ? S.Head : S.Jaw; Pour(b, w, g, S.Face, q => One(bone));
                }
            }
        }
        /// <summary>How far forward the face is at a point, ignoring the mouth.</summary>
        static float Front(float x, float y) { float z = .16f; for (int i = 0; i < 60; i++) { float d = Flesh(V(x, y, z)); if (d < .0002f) break; z -= d * .9f; } return z; }

        // ------------------------------------------------------------ hair
        /// <summary>The dark mass under the curls.</summary>
        static float HairShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, .048f, -.050f), .128f, .138f, .118f); d = Clay.U(d, Clay.Egg(m, V(.105f, -.030f, -.055f), .068f, .110f, .078f), .06f); d = Clay.U(d, Clay.Egg(p, V(0, -.060f, -.135f), .135f, .120f, .075f), .06f); d = Clay.U(d, Clay.Egg(m, V(.112f, -.120f, -.060f), .055f, .070f, .062f), .05f);
            d += .030f * (Clay.F(p * 21) - .5f) + .016f * (Clay.N(p * 62) - .5f) + .006f * Mathf.Sin(p.y * 190 + 9 * Clay.N(p * 30));
            // open oval for the face
            float yy = Mathf.Clamp01(p.y / .11f), x = p.x / (.0800f * (1 - .42f * yy * yy)), y = (p.y + .012f) / (p.y > -.012f ? .0980f : .1700f), o = (Mathf.Sqrt(x * x + y * y) - 1) * .075f; float face = Mathf.Max(o, -.020f - p.z + .25f * Mathf.Max(0, p.y)); return Clay.Cut(d, face, .012f);
        }
        static BoneWeight HairW(Vector3 q, float loose)
        { float l = St(.045f, .110f, -q.x) * St(.10f, -.02f, q.y), r = St(.045f, .110f, q.x) * St(.10f, -.02f, q.y), b = St(-.06f, -.14f, q.z) * St(.10f, 0, q.y), s = Mathf.Max(1, l + r + b); loose = Mathf.Clamp01(loose); l *= loose / s; r *= loose / s; b *= loose / s; return Sum(S.HairL, l, S.HairR, r, S.HairB, b, S.Head, 1 - l - r - b); }
        static void HairAll(Rigged r, float rough)
        {
            Clay.Skin cap = Clay.Wrap(HairShape, (p, n, o) => K(.075f, .066f, .068f, 0) * (.7f + .6f * o), V(-.200f, -.215f, -.225f), V(.200f, .205f, .085f), .0120f * rough, .06f, .025f);
            // the mass is solid, so it uses the part of the sheet with no gaps
            for (int i = 0; i < cap.uv.Count; i++) { cap.uv[i] = new Vector2(.75f + .24f * Mathf.Abs(Mathf.Repeat(cap.uv[i].x, 2) - 1), cap.uv[i].y); } Add(r.hair, r.hairW, cap, S.Face, q => HairW(q, .85f));
            // ringlets grown out of the surface, falling under their own weight
            MeshBuf b = r.hair; int made = 0; for (int tries = 0; tries < 9000 && made < 620 / rough; tries++)
            {
                float a = R(0, 6.2831853f), y = R(-1f, 1f), c = Mathf.Sqrt(1 - y * y); Vector3 dir = V(c * Mathf.Sin(a), y, c * Mathf.Cos(a)), p = V(0, -.01f, -.05f) + dir * .33f; bool hit = false; for (int i = 0; i < 70; i++) { float d = HairShape(p); if (d < .0015f) { hit = true; break; } p -= dir * Mathf.Max(.002f, d * .6f); } if (!hit) continue; if (Mathf.Abs(p.x) < .078f * (p.y > 0 ? 1 - 4f * p.y : 1) + .013f && p.y < .092f && p.z > -.03f || p.y < -.05f && Mathf.Abs(p.x) < .100f && p.z > -.105f) continue;
                Vector3 g = V(HairShape(p + V(.01f, 0, 0)) - HairShape(p - V(.01f, 0, 0)), HairShape(p + V(0, .01f, 0)) - HairShape(p - V(0, .01f, 0)), HairShape(p + V(0, 0, .01f)) - HairShape(p - V(0, 0, .01f))); g = g * (1 / Mathf.Max(1e-6f, g.magnitude)); made++; bool front = p.z > -.02f; float side = Mathf.Sign(p.x + .0001f);
                float len = Mathf.Lerp(.11f, .23f, St(.15f, -.08f, p.y)) * R(.6f, 1.15f), coil = R(.0050f, .0120f), turns = len / R(.034f, .058f), wide = R(.0060f, .0120f), ph = R(0, 6.28f), bend = R(-.5f, .5f); int seg = Mathf.Clamp((int)(turns * 7.5f / rough), 6, 28); Vector3 at = p - g * .012f, go = g * R(.55f, 1.0f) + V(0, -.35f, 0) + V(R(-.2f, .2f), 0, R(-.2f, .2f)); if (front) go += V(side * .75f, 0, -.35f); go = go * (1 / go.magnitude); int o = b.v.Count; float u0 = R(0, .5f);
                var mid = new Vector3[seg + 1]; var dirs = new Vector3[seg + 1]; bool over = false; for (int i = 0; i <= seg; i++) { mid[i] = at; dirs[i] = go; if (at.z > -.005f && Mathf.Abs(at.x) < .068f - .25f * Mathf.Max(0, at.y) && at.y < .072f && at.y > -.20f) over = true; at += go * (len / seg); go += V(bend * .02f, -2.1f * len / seg / .10f * .20f, 0); go = go * (1 / go.magnitude); }
                if (over) { made--; continue; }
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg, an = ph + turns * 6.2831853f * t, rad = coil * St(0, .18f, t) * (1 - .35f * t); Vector3 f = dirs[i], s = Vector3.Cross(f, Mathf.Abs(f.y) < .9f ? V(0, 1, 0) : V(0, 0, 1)); s = s * (1 / s.magnitude); Vector3 q = Vector3.Cross(s, f), outw = s * Mathf.Cos(an) + q * Mathf.Sin(an), c0 = mid[i] + outw * rad, half = f * (wide * .5f * (1 - .75f * t * t)) + (s * -Mathf.Sin(an) + q * Mathf.Cos(an)) * (wide * -.16f); Vector4 col = K(.090f, .079f, .080f, 0) * (.55f + .75f * t) * R(.96f, 1.04f); BoneWeight bw = HairW(p + (c0 - p) * .6f, .55f + .6f * t);
                    foreach (float e in new[] { -1f, 1f }) { b.v.Add(S.Face + c0 + half * e); b.n.Add(outw); b.uv.Add(new Vector2(u0 + (e + 1) * .11f, t * len / .10f)); b.tint.Add(Keep(col, .02f)); r.hairW.Add(bw); }
                }
                for (int i = 0; i < seg; i++) { int q = o + i * 2; b.t.Add(q); b.t.Add(q + 1); b.t.Add(q + 3); b.t.Add(q); b.t.Add(q + 3); b.t.Add(q + 2); }
            }
        }

        // ------------------------------------------------------------ textures
        static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1103515245u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float Tn(float u, float v, int f, int s) { float x = u * f, y = v * f; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float a = x - ix, b = y - iy; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); Func<int, int> w = i => ((i % f) + f) % f; return Mathf.Lerp(Mathf.Lerp(H(w(ix), w(iy), s), H(w(ix + 1), w(iy), s), a), Mathf.Lerp(H(w(ix), w(iy + 1), s), H(w(ix + 1), w(iy + 1), s), a), b); }
        /// <summary>Pores and tiny crossing skin lines. Colour in rgb, height in alpha.</summary>
        public static MallTextures.Tex SkinSheet()
        {
            const int n = 1024; var t = new MallTextures.Tex { size = n, px = new Color32[n * n], alpha = true }; System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n, best = 9, next = 9; const int F = 84; float px = u * F, py = v * F; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = (int)Math.Floor(px) + i, cy = (int)Math.Floor(py) + j, wx = ((cx % F) + F) % F, wy = ((cy % F) + F) % F; float dx = px - cx - H(wx, wy, 1), dy = py - cy - H(wx, wy, 2), d = Mathf.Sqrt(dx * dx + dy * dy); if (d < best) { next = best; best = d; } else if (d < next) next = d; }
                    float line = St(.0f, .22f, next - best), pore = St(.05f, .17f, best), soft = Tn(u, v, 9, 3) * .5f + Tn(u, v, 23, 4) * .3f + Tn(u, v, 60, 5) * .2f, fine = Tn(u, v, 256, 6), h = .52f * line + .20f * pore + .18f * soft + .10f * fine, c = .80f + .16f * soft + .06f * line - .05f * (1 - pore); float red = .5f + .5f * Tn(u, v, 14, 7); byte B(float k) { return (byte)(Mathf.Clamp01(k) * 255); } t.px[y * n + x] = new Color32(B(c * (1 + .03f * red)), B(c * (.98f)), B(c * .965f), B(h));
                }
            }); return t;
        }
        /// <summary>Blood on glass. Red = how soon each spot appears as it gets worse, green = how thick it is. Heaviest in the corners, with runs down from the top.</summary>
        public static MallTextures.Tex BloodSheet()
        {
            const int n = 1024; var t = new MallTextures.Tex { size = n, px = new Color32[n * n], alpha = true, clamp = true }; var rn = new System.Random(31); var blots = new List<Vector4>(); for (int i = 0; i < 260; i++) { float a = (float)rn.NextDouble() * 6.2831853f, r = Mathf.Lerp(.62f, 1.38f, Mathf.Pow((float)rn.NextDouble(), .75f)); blots.Add(new Vector4(r * Mathf.Cos(a), r * Mathf.Sin(a), Mathf.Lerp(.004f, .046f, Mathf.Pow((float)rn.NextDouble(), 4f)), (float)rn.NextDouble())); }
            System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n, X = u * 2 - 1, Y = v * 2 - 1, w1 = Clay.F(V(u * 5, v * 5, 1)) - .5f, w2 = Clay.F(V(u * 5, v * 5, 9)) - .5f, px = X + w1 * .34f, py = Y + w2 * .34f; float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(px), 2.3f) + Mathf.Pow(Mathf.Abs(py), 2.3f), 1 / 2.3f), corner = Mathf.Abs(px * py), web = Clay.F(V(u * 13, v * 13, 4)), s = (r - .62f) * .95f + corner * .42f + (web - .5f) * .50f + (Clay.F(V(u * 40, v * 40, 2)) - .5f) * .16f;
                    // runs: narrow streams that start at the top edge and stop at different heights, with a bead at the end
                    for (int k = 0; k < 3; k++) { float cells = 13 + k * 9, cx = u * cells + .22f * Mathf.Sin(v * 9 + k * 2) + .10f * Mathf.Sin(v * 31), id = Mathf.Floor(cx), f = cx - id - .5f, h1 = H((int)id, k, 21), h2 = H((int)id, k, 22); if (h1 > .42f) continue; float len = .10f + .52f * h2 * (.4f + .6f * Mathf.Abs(id / cells - .5f) * 2), top = 1 - v, end = top - len, wd = Mathf.Lerp(.05f, .17f, H((int)id, k, 23)) * (1 + .3f * Mathf.Sin(v * 50 + id)); float run = St(wd, wd * .35f, Mathf.Abs(f)) * St(.012f, -.012f, end), bead = St(1.5f, .6f, Mathf.Sqrt(f * f / (wd * wd) + end * end * cells * cells / (wd * wd * 3.2f))); s = Mathf.Max(s, Mathf.Max(run, bead) * (.72f - .55f * top)); }
                    foreach (Vector4 b in blots) { float dx = X - b.x, dy = Y - b.y; if (dx > .2f || dx < -.2f || dy > .2f || dy < -.2f) continue; float an = Mathf.Atan2(dy, dx) - Mathf.Atan2(b.y, b.x), d = Mathf.Sqrt(dx * dx + dy * dy) / (1 + .55f * Mathf.Abs(Mathf.Cos(an)) + .16f * Mathf.Sin(an * 5 + b.w * 40) + .10f * Mathf.Sin(an * 9 + b.w * 90)) + (Clay.F(V(u * 60, v * 60, 5)) - .5f) * b.z * .9f, m = St(b.z, b.z * .55f, d); if (m > 0) s = Mathf.Max(s, m * (.30f + .45f * b.w) * St(.45f, .95f, Mathf.Sqrt(b.x * b.x + b.y * b.y))); }
                    float thick = Mathf.Clamp01(s * .9f + (Clay.F(V(u * 22, v * 14, 7)) - .5f) * .7f); s *= St(.18f, .55f, Mathf.Sqrt(X * X + Y * Y)); t.px[y * n + x] = new Color32((byte)(Mathf.Clamp01(s) * 255), (byte)(thick * 255), 0, 255);
                }
            }); return t;
        }
        /// <summary>Strands of hair with gaps between. The right quarter has no gaps.</summary>
        public static MallTextures.Tex HairSheet()
        {
            const int n = 512; var t = new MallTextures.Tex { size = n, px = new Color32[n * n], alpha = true }; System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n, bend = .010f * Mathf.Sin(v * 6.2831853f + 2) + .006f * Mathf.Sin(v * 12.566371f), q = u + bend, a = Tn(q, v * .125f * 0 + .3f, 64, 11), fine = Tn(q, .7f, 170, 12), body = .55f * a + .45f * fine, wave = Tn(q, v, 24, 13); float solid = u > .74f ? 1 : 0, al = Mathf.Max(solid, St(.36f, .52f, body + .16f * (wave - .5f))); float c = .45f + .75f * fine * (.6f + .4f * a); byte k = (byte)(Mathf.Clamp01(c) * 255); t.px[y * n + x] = new Color32(k, k, k, (byte)(al * 255));
                }
            }); return t;
        }
    }
}
