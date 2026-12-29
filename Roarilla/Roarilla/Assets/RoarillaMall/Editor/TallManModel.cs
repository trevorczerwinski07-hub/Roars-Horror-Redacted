using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    using S = RunSkeleton;
    using M = MonsterModel;

    /// <summary>The tall man in the wrecked lobby: long bald mask of a face, black rimmed eyes with pinprick pupils, torn collar and a long black coat.</summary>
    public static class TallManModel
    {
        const float Skin = .02f, Cloth = 1.02f, EyeM = 2.02f, Leather = 5.02f;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector4 K(float r, float g, float b, float m = Skin) { return new Vector4(r, g, b, m); }
        static float St(float a, float b, float x) { return M.St(a, b, x); }
        static float G(float x, float w) { return M.G(x, w); }
        static Vector4 Mix(Vector4 a, Vector4 b, float t) { return M.Mix(a, b, t); }

        // ------------------------------------------------------------ head, in face space: eyes level at y 0, looking along +z
        // ordinary human proportions, as if a mask maker had copied somebody. Only the eyes are wrong
        const float EX = .0345f, EZ = .0640f, ER = .0165f;
        static Vector3 Eye(float side) { return V(side * EX, 0, EZ); }
        static float Mouth(float x) { return -.0715f + 1.6f * x * x; }
        static float Flesh(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, .036f, -.022f), .0765f, .0800f, .0985f); d = Clay.U(d, Clay.Egg(p, V(0, .050f, .012f), .0640f, .0560f, .0700f), .04f); d = Clay.U(d, Clay.Egg(p, V(0, -.022f, .012f), .0670f, .0780f, .0700f), .04f);
            // jaw: angle below the ear, running forward to a proper chin
            d = Clay.U(d, Clay.Limb(m, V(.0540f, -.0480f, -.0080f), V(.0475f, -.0760f, .0020f), .0160f, .0140f), .030f); d = Clay.U(d, Clay.Limb(m, V(.0475f, -.0760f, .0020f), V(.0150f, -.1070f, .0600f), .0145f, .0145f), .030f); d = Clay.U(d, Clay.Egg(p, V(0, -.1060f, .0640f), .0230f, .0165f, .0185f), .022f); d = Clay.U(d, Clay.Egg(p, V(0, -.0700f, .0520f), .0400f, .0330f, .0360f), .030f);
            // cheekbones, brow, eye corners
            d = Clay.U(d, Clay.Limb(m, V(.0400f, -.0260f, .0580f), V(.0640f, -.0140f, .0200f), .0150f, .0110f), .028f); d = Clay.U(d, Clay.Limb(m, V(.0100f, .0215f, .0800f), V(.0500f, .0215f, .0560f), .0095f, .0085f), .022f);
            // nose
            d = Clay.U(d, Clay.Limb(p, V(0, .0100f, .0800f), V(0, -.0330f, .0990f), .0078f, .0085f), .018f); d = Clay.U(d, Clay.Egg(p, V(0, -.0385f, .1030f), .0100f, .0088f, .0100f), .010f); d = Clay.U(d, Clay.Egg(m, V(.0112f, -.0430f, .0925f), .0066f, .0064f, .0095f), .008f); d = Clay.U(d, Clay.Limb(p, V(0, -.0440f, .0960f), V(0, -.0520f, .0890f), .0038f, .0045f), .008f);
            // neck
            d = Clay.U(d, Clay.Limb(p, V(0, -.070f, -.034f), V(0, -.235f, -.062f), .0540f, .0560f), .035f); d = Clay.U(d, Clay.Limb(m, V(.056f, -.055f, -.032f), V(.016f, -.215f, -.008f), .0100f, .0090f), .018f); d = Clay.U(d, Clay.Limb(p, V(0, -.140f, .010f), V(0, -.180f, -.004f), .0110f, .0100f), .018f); return d;
        }
        static float HeadShape(Vector3 p)
        {
            float d = Flesh(p); if (d > .06f) return d; Vector3 m = Clay.Mir(p); float side = p.x > 0 ? 1 : -1; Vector3 e = Eye(side); float ex = (p.x - e.x) * side, ey = p.y;
            if (p.z > .025f)
            {   // sockets, then lids held wide open so white shows all the way round
                d = Clay.Cut(d, Clay.Egg(p, e + V(side * .001f, .001f, .0240f), .0250f, .0205f, .0170f), .013f); float q = Mathf.Clamp(ex / .0212f, -1, 1), hu = .0140f * (1 - q * q), hl = .0122f * (1 - q * q), lid = Mathf.Max(Clay.Ball(p, e, ER + .0026f), .046f - p.z); d = Clay.U(d, lid, .0070f);
                float slit = Mathf.Max(Mathf.Max(ey - hu, -hl - ey) * .85f, Mathf.Abs(ex) - .0212f); slit = Mathf.Max(slit, .060f - p.z); d = Clay.Cut(d, slit, .0014f); float near = St(.030f, .021f, Mathf.Abs(ex)); d += near * (.0018f * G(ey - (.0188f - 14f * ex * ex), .0026f) - .0010f * G(ey - (.0230f - 14f * ex * ex), .0030f) + .0013f * G(ey + (.0185f - 12f * ex * ex), .0026f));
                // lips, very slightly apart, and the folds either side
                float my = Mouth(p.x), lx = St(.0265f, .0180f, m.x); d -= lx * (.0036f * G(p.y - my - .0046f - .0016f * G(m.x - .0065f, .005f), .0038f) + .0044f * G(p.y - my + .0062f, .0044f)); d += St(.0275f, .0215f, m.x) * .0042f * G(p.y - my, .0014f); d += .0016f * G(p.y - my + .0150f, .0045f) * St(.028f, .010f, m.x); d += .0013f * G(p.x, .0030f) * St(-.052f, -.056f, p.y) * St(-.068f, -.063f, p.y); d += .0014f * G(M.Line(m.x, p.y, .0170f, -.0440f, .0330f, -.0700f), .0050f);
                d = Clay.Cut(d, Clay.Egg(m, V(.0060f, -.0462f, .0965f), .0032f, .0026f, .0055f), .0020f);
            }
            // ears, sitting between brow and nose where they belong
            Vector3 a = V(m.x - .0790f, p.y + .0140f, p.z + .0160f); { float t = a.x - .30f * -a.z, ear = Clay.Egg(V(t, a.y, a.z + .12f * a.y), Vector3.zero, .0070f, .0315f, .0185f); ear = Clay.Cut(ear, Clay.Egg(V(t, a.y, a.z + .12f * a.y), V(.0060f, .0020f, .0025f), .0060f, .0225f, .0115f), .0030f); ear = Clay.U(ear, Clay.Limb(V(t, a.y, a.z), V(.0010f, .0130f, -.0010f), V(.0010f, -.0120f, -.0050f), .0026f, .0026f), .003f); ear = Clay.U(ear, Clay.Ball(V(t, a.y, a.z), V(.0010f, -.0270f, .0060f), .0070f), .006f); d = Clay.U(d, ear, .008f); }
            return d + .0010f * (Clay.F(p * 40) - .5f) + .0005f * (Clay.F(p * 130) - .5f);
        }
        static Vector4 HeadPaint(Vector3 p, Vector3 n, float open)
        {
            Vector3 m = Clay.Mir(p); float side = p.x > 0 ? 1 : -1; Vector3 e = Eye(side), q = p - e; float r = Mathf.Sqrt(q.x * q.x * .86f + q.y * q.y * 1.18f), front = St(.02f, .05f, p.z); Vector4 c = Mix(Pale(p), K(.70f, .675f, .635f), .55f);
            // waxy: a touch of old make-up colour on the cheeks, nose and ears, greyer round the skull
            c = Mix(c, K(.60f, .47f, .44f), .28f * front * G((p - V(side * .046f, -.036f, .055f)).magnitude, .022f) + .22f * front * G((p - V(0, -.040f, .105f)).magnitude, .014f)); c = Mix(c, K(.50f, .485f, .465f), .40f * St(.055f, .105f, p.y + .03f * (Clay.F(p * 17) - .5f))); c = Mix(c, K(.52f, .44f, .42f), .35f * St(.074f, .084f, m.x) * St(.03f, 0, p.y)); c = Mix(c, K(.40f, .39f, .38f), .5f * St(-.140f, -.190f, p.y));
            float my = Mouth(p.x), lx = St(.0270f, .0190f, m.x); c = Mix(c, K(.43f, .335f, .325f), front * .62f * lx * St(.0115f, .0070f, Mathf.Abs(p.y - my + .0010f))); c = Mix(c, K(.40f, .36f, .35f), front * .30f * G(M.Line(m.x, p.y, .0170f, -.0440f, .0330f, -.0700f), .0045f)); float lit = 1 / (.38f + .62f * open); c = c * Mathf.Sqrt(lit);
            if (front > .4f && Clay.Egg(m, V(.0060f, -.0462f, .0965f), .0032f, .0026f, .0055f) < .0011f) c = K(.06f, .045f, .045f);
            // black rubbed into the eyelids, smudged out into the sockets
            float soot = r + .0045f * (Clay.F(p * 62) - .5f); c = Mix(c, K(.20f, .18f, .18f) * lit, front * .72f * St(.0365f, .0250f, soot)); c = Mix(c, K(.024f, .022f, .022f) * lit, front * St(.0262f, .0205f, soot)); c = Mix(c, K(.05f, .035f, .035f) * lit, front * .95f * St(.0265f, .0215f, m.x) * G(p.y - my, .0016f)); return M.Keep(c, Skin);
        }
        /// <summary>Grey white, like old plaster or something kept out of the light.</summary>
        static Vector4 Pale(Vector3 p)
        { Vector4 c = K(.720f, .708f, .688f) * (.80f + .34f * Clay.F(p * 19)); c.w = Skin; c = Mix(c, K(.43f, .42f, .41f), .62f * St(.50f, .72f, Clay.F(p * 13 + V(2, 7, 4)))); c = Mix(c, K(.56f, .50f, .49f), .30f * St(.54f, .74f, Clay.F(p * 27 + V(8, 1, 3)))); float v = Mathf.Abs(Clay.F(p * 15 + V(6, 2, 9)) - .49f); return Mix(c, K(.42f, .43f, .46f), .30f * St(.014f, .003f, v)); }

        // ------------------------------------------------------------ clothes, in world space
        const float A0 = .0820f, A1 = .0640f, A2 = .0560f;
        static float Sleeve(Vector3 m) { return Mathf.Min(Clay.Limb(m, S.Shoulder, S.Elbow, A0, A1), Clay.Limb(m, S.Elbow, S.Wrist + V(.004f, -.018f, 0), A1, A2)); }
        static float CoatShape(Vector3 p)
        {   // a big frame gone to ruin: wide shoulders, deep chest and a heavy back under a thick wool coat
            Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, 1.365f, -.018f), .214f, .205f, .146f); d = Clay.U(d, Clay.Egg(m, V(.092f, 1.400f, .052f), .098f, .088f, .070f), .05f); d = Clay.U(d, Clay.Egg(m, V(.098f, 1.420f, -.092f), .100f, .125f, .062f), .05f); d = Clay.U(d, Clay.Limb(m, V(.040f, 1.522f, -.026f), V(.214f, 1.503f, -.015f), .066f, .080f), .06f); d = Clay.U(d, Clay.Egg(p, V(0, 1.120f, -.004f), .176f, .230f, .134f), .09f);
            // the coat hangs to just above the knee, open at the front and split up the back
            float dn = Mathf.Clamp01((1.04f - p.y) / .40f), top = St(1.02f, 1.26f, p.y), rx = .172f + .062f * dn - .050f * top, rz = .134f + .052f * dn - .040f * top, an = Mathf.Atan2(p.x / rx, p.z / rz), fold = .5f + .5f * Mathf.Sin(an * 7 + 4f * Clay.N(V(p.x * 6, p.y * 2, p.z * 6))), sk = (Mathf.Sqrt(p.x * p.x / (rx * rx) + p.z * p.z / (rz * rz)) - 1) * rz; sk -= .016f * dn * fold * fold; sk = Mathf.Max(sk, p.y - 1.26f); d = Clay.U(d, sk, .10f);
            float slit = p.z > 0 ? Mathf.Abs(p.x - .012f) - .012f - .125f * St(1.00f, .66f, p.y) : Mathf.Abs(p.x + .012f * Mathf.Sin(p.y * 13)) - .008f - .022f * St(.92f, .66f, p.y); if (p.y < 1.03f) d = Clay.Cut(d, Mathf.Max(slit, p.y - (p.z > 0 ? 1.000f : .93f)), .010f);
            float arm = Clay.U(Clay.Limb(m, S.Shoulder, S.Elbow, A0, A1), Clay.Limb(m, S.Elbow, S.Wrist + V(.004f, -.018f, 0), A1, A2), .03f), e = -.0095f * (.5f + .5f * Mathf.Sin(p.y * 44 + m.x * 30 + 7 * Clay.N(p * 6))) * (.35f + .65f * G(p.y - 1.20f, .11f)); arm += e; d = Clay.U(d, arm, .022f);
            // the front edge laps over and buttons down one side
            if (p.z > .04f && p.y < 1.47f && p.y > .98f) { float lap = p.x - .030f - .010f * Mathf.Sin(p.y * 9); d -= .0050f * St(.004f, -.004f, lap) * St(-.10f, -.02f, lap); d += .0045f * G(lap - .003f, .0045f); }
            // heavy cloth: drag lines, creases and frayed edges
            float drag = 1 - Mathf.Abs(Mathf.Sin(p.x * 11 + p.y * 7 * (p.x > 0 ? 1 : -1) + 7 * Clay.N(p * 4.5f))); drag = St(0, 1, drag); d -= .0100f * drag * St(1.56f, 1.42f, p.y) * (1 - .75f * St(.225f, .260f, m.x)); d += .0090f * (Clay.F(p * 11) - .5f) + .0036f * (Clay.F(p * 52) - .5f);
            float hem = .665f + .030f * Clay.N(V(p.x * 30, 1, p.z * 30)) + .022f * Mathf.Abs(Mathf.Sin(an * 9)); d = Mathf.Max(d, (hem - p.y) * .8f); Vector3 cut = S.Wrist + V(.010f, -.030f, 0), dir = (S.Wrist - S.Elbow).normalized; if (m.x > .33f) d = Mathf.Max(d, Vector3.Dot(m - cut, dir) + .016f * (Clay.N(p * 90) - .5f)); return d;
        }
        /// <summary>Turned-up collar, torn into points: a tall one leaning out on his right, a small spike beside it, one tall point on his left.</summary>
        static float CollarShape(Vector3 p)
        {
            float x = -p.x, z = p.z + .012f, an = Mathf.Atan2(x, z) * 57.29578f, up = p.y - 1.556f, r = Mathf.Sqrt(x * x + z * z * 1.12f), far = Mathf.Abs(an), lean = .20f; Func<float, float, float> tri = (at, wide) => { float k = Mathf.Max(0, 1 - Mathf.Abs(Turn.Gap(at, an)) / wide); return Mathf.Pow(k, .8f); }; float edge = .032f + .050f * St(100, 160, far) + .070f * tri(-78, 48) + .040f * tri(-36, 13) + .086f * tri(60, 36) + .006f * Clay.N(V(an * .3f, 2, 0)); if (Mathf.Abs(Turn.Gap(-78, an)) < 40) lean = Mathf.Lerp(.62f, .20f, Mathf.Clamp01(Mathf.Abs(Turn.Gap(-78, an)) / 40)); float wall = .0860f + Mathf.Max(0, up) * lean + .0035f * Mathf.Sin(an * .16f + up * 60);
            float d = Mathf.Abs(r - wall) - .0068f; d = Mathf.Max(d, (up - edge) * .75f); d = Mathf.Max(d, -.035f - up); float under = Mathf.Abs(r - .0640f) - .0070f; under = Mathf.Max(under, Mathf.Max(up - .070f - .008f * Clay.N(V(an * .2f, 5, 1)), -.035f - up)); return Clay.U(d, under, .004f) + .0022f * (Clay.F(p * 70) - .5f);
        }
        internal static float LegShape(Vector3 p)
        {   // loose heavy trousers over solid legs: thigh, knee, calf, and cloth bunched on the shoe
            Vector3 m = Clay.Mir(p); float d = Clay.Limb(m, S.Hip, S.Knee, .1040f, .0760f); d = Clay.U(d, Clay.Egg(m, V(.114f, .800f, .020f), .096f, .190f, .104f), .05f); d = Clay.U(d, Clay.Egg(p, V(0, .985f, -.012f), .165f, .105f, .125f), .05f); d = Clay.U(d, Clay.Limb(m, S.Knee, S.Ankle + V(0, .010f, 0), .0740f, .0640f), .04f); d = Clay.U(d, Clay.Egg(m, V(.114f, .375f, -.018f), .072f, .150f, .080f), .04f);
            d += -.0100f * St(.35f, 1, .5f + .5f * Mathf.Sin(p.y * 44 + p.x * 36 + 13 * Clay.N(p * 6))) * (.3f + .7f * G(p.y - .53f, .09f) + .9f * G(p.y - .13f, .07f)) + .0070f * (Clay.F(p * 13) - .5f) + .0030f * G(m.x - S.Knee.x, .004f) * (p.z > 0 ? -1 : 0); return Mathf.Max(d, .062f + .010f * Clay.N(p * 40) - p.y);
        }
        internal static float ShoeShape(Vector3 p)
        { Vector3 m = Clay.Mir(p) - V(S.Ankle.x + .002f, 0, 0); float d = Clay.Limb(m, V(0, .115f, -.024f), V(0, .062f, -.026f), .0420f, .0440f); d = Clay.U(d, Clay.Limb(m, V(0, .048f, -.036f), V(.002f, .036f, .100f), .0420f, .0370f), .03f); d = Clay.U(d, Clay.Egg(m, V(.002f, .032f, .148f), .0390f, .0310f, .0520f), .03f); d = Mathf.Max(d, -m.y); float sole = Clay.Box(m, V(.001f, .010f, .052f), .0430f, .0100f, .1440f, .012f); sole = Mathf.Max(sole, (new Vector2(m.x, Mathf.Max(0, m.z - .150f) * 1.1f)).magnitude - .046f); d = Clay.U(d, sole, .003f); d += .0026f * Mathf.Sin(m.z * 150 + 4 * Clay.N(p * 30)) * G(m.z - .092f, .028f) * (m.y > .04f ? 1 : 0); return d; }

        // ------------------------------------------------------------ bones
        internal static BoneWeight Trunk(Vector3 p) { float a = St(1.03f, 1.14f, p.y), b = St(1.20f, 1.33f, p.y), n = St(1.545f, 1.60f, p.y); return M.Sum(S.Pelvis, 1 - a, S.Spine, a * (1 - b), S.Chest, a * b * (1 - n), S.Neck, a * b * n); }
        static BoneWeight CoatW(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); bool r = p.x > 0; float arm = St(Mathf.Lerp(.070f, .035f, St(1.33f, 1.46f, p.y)), Mathf.Lerp(.030f, .004f, St(1.33f, 1.46f, p.y)), Sleeve(m)) * St(Mathf.Lerp(.204f, .150f, St(1.33f, 1.46f, p.y)), Mathf.Lerp(.232f, .240f, St(1.33f, 1.46f, p.y)), m.x); float up = Clay.Limb(m, S.Shoulder, S.Elbow, 0, 0) - Clay.Limb(m, S.Elbow, S.Wrist, 0, 0), k = St(-.030f, .030f, up); BoneWeight t = Trunk(p); int a = r ? S.ArmR : S.ArmL;
            float low = St(1.03f, .86f, p.y) * (1 - arm), back = St(.035f, -.045f, p.z), half = St(-.060f, .060f, p.x), body = (1 - arm) * (1 - low); return M.Sum(a, arm * (1 - k), a + 1, arm * k, S.Pelvis, low * (1 - back) * .32f, S.ThighL, low * (1 - back) * (1 - half) * .68f, S.ThighR, low * (1 - back) * half * .68f, S.TailL, low * back * (1 - half), S.TailR, low * back * half, t.boneIndex0, t.weight0 * body, t.boneIndex1, t.weight1 * body, t.boneIndex2, t.weight2 * body);
        }
        internal static BoneWeight LegW(Vector3 p) { Vector3 m = Clay.Mir(p); int t = p.x > 0 ? S.ThighR : S.ThighL; float k = St(-.040f, .040f, Clay.Limb(m, S.Hip, S.Knee, 0, 0) - Clay.Limb(m, S.Knee, S.Ankle, 0, 0)), f = St(.150f, .085f, p.y) * .6f; float up = St(.90f, 1.03f, p.y), half = St(-.045f, .045f, p.x) , mid = St(.72f, .86f, p.y) * (1 - up); if (k < .01f) return M.Sum(S.Pelvis, up, S.ThighR, (1 - up) * Mathf.Lerp(p.x > 0 ? 1 : 0, half, mid), S.ThighL, (1 - up) * (1 - Mathf.Lerp(p.x > 0 ? 1 : 0, half, mid))); return M.Sum(t, 1 - k, t + 1, k * (1 - f), t + 2, k * f); }
        internal static BoneWeight ShoeW(Vector3 p) { int f = p.x > 0 ? S.FootR : S.FootL; float t = St(.075f, .125f, p.z); return M.Sum(f, 1 - t, f + 1, t); }
        static BoneWeight HeadW(Vector3 q) { float n = St(-.120f, -.175f, q.y + (q.z < 0 ? 0 : .03f)), c = St(-.190f, -.225f, q.y); return M.Sum(S.Head, 1 - n, S.Neck, n * (1 - c), S.Chest, n * c); }

        public static M.Rigged Make(float rough = 1)
        {
            var r = new M.Rigged(); MeshBuf b = r.body; List<BoneWeight> w = r.bodyW; Func<Vector3, float, Vector4> black = (p, k) => { Vector4 c = K(.100f, .098f, .104f, Cloth) * k * (.72f + .56f * Clay.F(p * 12)); return M.Keep(Mix(c, K(.20f, .19f, .185f), .28f * St(.58f, .78f, Clay.F(p * 8 + V(1, 6, 2)))), Cloth); };
            M.Add(b, w, Clay.Wrap(HeadShape, HeadPaint, V(-.104f, -.240f, -.140f), V(.104f, .124f, .118f), .0029f * rough, .13f, .012f), S.Face, HeadW);
            M.Add(b, w, Clay.Wrap(CoatShape, (p, n, o) => black(p, 1), V(-.53f, .62f, -.25f), V(.53f, 1.64f, .25f), .0145f * rough, .15f, .035f), Vector3.zero, CoatW);
            M.Add(b, w, Clay.Wrap(CollarShape, (p, n, o) => black(p, .92f), V(-.21f, 1.515f, -.19f), V(.21f, 1.765f, .19f), .0066f * rough, .15f, .015f), Vector3.zero, p => { float n = St(1.53f, 1.60f, p.y) * .45f; return M.Sum(S.Chest, 1 - n, S.Neck, n); });
            M.Add(b, w, Clay.Wrap(LegShape, (p, n, o) => black(p, .85f), V(-.25f, .05f, -.17f), V(.25f, 1.12f, .17f), .0160f * rough, .15f, .03f), Vector3.zero, LegW);
            M.Add(b, w, Clay.Wrap(ShoeShape, (p, n, o) => K(.075f, .072f, .072f, Leather) * (.75f + .5f * Clay.F(p * 40)), V(-.175f, 0, -.10f), V(.175f, .165f, .215f), .0100f * rough, .13f, .02f), Vector3.zero, ShoeW);
            // the same long clawed hands, hanging down: palm in, thumb forward
            Clay.Skin hand = Clay.Wrap(M.HandShape, (p, n, o) => { Vector4 c = M.HandPaint(p, n); if (c.w > 4) return c; float g = (c.x + c.y + c.z) / 3; return Mix(K(g * 1.12f, g * 1.10f, g * 1.07f), c, .15f); }, V(-.105f, -.080f, -.060f), V(.075f, .070f, .245f), .0047f * rough, .11f, .010f); Quaternion turn = Hang; var hung = new Clay.Skin { uv = hand.uv, tint = hand.tint, t = new List<int>() }; for (int i = 0; i < hand.t.Count; i += 3) if (hand.v[hand.t[i]].z > -.004f && hand.v[hand.t[i]].y < .022f) { hung.t.Add(hand.t[i]); hung.t.Add(hand.t[i + 1]); hung.t.Add(hand.t[i + 2]); } const float big = 1.20f; for (int i = 0; i < hand.v.Count; i++) { hung.v.Add(turn * (hand.v[i] * big)); hung.n.Add(turn * hand.n[i]); }
            for (int s = 0; s < 2; s++) { bool left = s == 1; int h = left ? S.HandL : S.HandR; M.Add(b, w, hung, V(left ? -S.Wrist.x : S.Wrist.x, S.Wrist.y, S.Wrist.z), q => { float f = St(-.082f, -.110f, q.y), up = St(.000f, .040f, q.y) * .5f; return M.Sum(h, (1 - f) * (1 - up), h - 1, (1 - f) * up, h + 1, f); }, left); }
            Eyes(b, w); for (int i = 0; i < b.tint.Count; i++) { Vector4 c = b.tint[i]; c.w = Mathf.Floor(c.w) + .02f; b.tint[i] = c; } return r;
        }
        /// <summary>Turns a planted hand so it hangs from a right arm, following the slope of the forearm.</summary>
        public static readonly Quaternion Hang = Turn.Z(14) * Turn.Face(V(0, -1, 0), V(1, 0, 0));

        static void Eyes(MeshBuf b, List<BoneWeight> w)
        {   // no iris: a dull white ball and one black pinprick
            float[] rr = { 0, .0022f, .0029f, .0044f, .0080f, .0115f, .0138f, .0154f, .0162f, .0145f }; Vector4[] cc = { K(.012f, .012f, .012f), K(.02f, .02f, .02f), K(.44f, .43f, .42f), K(.64f, .625f, .60f), K(.69f, .675f, .65f), K(.66f, .64f, .61f), K(.55f, .52f, .50f), K(.36f, .33f, .32f), K(.15f, .13f, .13f), K(.05f, .05f, .05f) };
            for (int s = 0; s < 2; s++)
            {
                Vector3 e = S.Rest[s == 0 ? S.EyeL : S.EyeR]; int o = b.v.Count; const int seg = 26; for (int i = 0; i < rr.Length; i++) for (int k = 0; k <= seg; k++) { float a = k * 6.2831853f / seg, z = Mathf.Sqrt(Mathf.Max(0, ER * ER - rr[i] * rr[i])) * (i == rr.Length - 1 ? -1 : 1); Vector3 d = V(rr[i] * Mathf.Cos(a), rr[i] * Mathf.Sin(a), z); Vector4 c = cc[i]; if (i > 3) c = Mix(c, K(.34f, .30f, .29f), .45f * St(.50f, .72f, Clay.F(d * 95 + V(s * 3, 1, 2)))); b.v.Add(e + d); b.n.Add(d * (1 / ER)); b.uv.Add(new Vector2(d.x, d.y) * 9); b.tint.Add(M.Keep(c, EyeM)); w.Add(M.One(s == 0 ? S.EyeL : S.EyeR)); }
                for (int i = 0; i + 1 < rr.Length; i++) for (int k = 0; k < seg; k++) { int q = o + i * (seg + 1) + k; if (i > 0) { b.t.Add(q); b.t.Add(q + seg + 2); b.t.Add(q + 1); } b.t.Add(q); b.t.Add(q + seg + 1); b.t.Add(q + seg + 2); }
            }
        }
    }
}
