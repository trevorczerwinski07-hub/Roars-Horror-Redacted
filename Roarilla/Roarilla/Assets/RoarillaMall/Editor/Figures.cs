using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>The sculpted figures: statue, mannequins, teddy bears and coin rides. They all look along local -z.</summary>
    public static class Figures
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector4 K(float r, float g, float b, float glow = 0) { return Geo.C(r, g, b, glow); }
        static Vector4 Mix(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); return a * (1 - t) + b * t; }
        static float St(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        // ------------------------------------------------------------ statue
        static float Roar(Vector3 p)
        {
            Vector3 m = Clay.Mir(p);
            // body
            float d = Clay.Egg(p, V(0, .44f, .14f), .33f, .28f, .30f); d = Clay.U(d, Clay.Egg(p, V(0, .70f, .03f), .33f, .32f, .29f), .16f); d = Clay.U(d, Clay.Egg(p, V(0, 1.02f, .05f), .48f, .32f, .32f), .16f);
            d = Clay.U(d, Clay.Limb(p, V(0, 1.14f, .14f), V(0, 1.44f, .02f), .37f, .215f), .16f); d = Clay.U(d, Clay.Egg(m, V(.19f, 1.06f, -.20f), .17f, .125f, .075f), .05f); d = Clay.U(d, Clay.Ball(m, V(.46f, 1.17f, .05f), .195f), .12f);
            d = Clay.U(d, Clay.Egg(p, V(0, .62f, -.10f), .27f, .22f, .22f), .10f);
            d = Clay.Cut(d, Clay.Egg(p, V(0, 1.05f, -.31f), .012f, .10f, .05f), .05f);
            // legs and feet
            d = Clay.U(d, Clay.Limb(m, V(.20f, .42f, -.02f), V(.44f, .58f, -.38f), .20f, .135f), .08f); d = Clay.U(d, Clay.Limb(m, V(.44f, .58f, -.38f), V(.40f, .15f, -.46f), .128f, .080f), .045f); d = Clay.U(d, Clay.Egg(m, V(.42f, .36f, -.36f), .09f, .16f, .09f), .06f);
            float ft = Clay.Egg(m, V(.40f, .075f, -.54f), .090f, .060f, .155f); for (int i = 0; i < 4; i++) ft = Clay.U(ft, Clay.Limb(m, V(.35f + i * .036f, .070f, -.62f), V(.340f + i * .045f, .040f, -.715f + .012f * i * i * .5f), .027f, .021f), .018f); ft = Clay.U(ft, Clay.Limb(m, V(.33f, .08f, -.52f), V(.275f, .045f, -.62f), .032f, .025f), .025f); d = Clay.U(d, ft, .035f);
            // left arm planted on its knuckles
            float arm = Clay.Limb(p, V(-.45f, 1.16f, .02f), V(-.68f, .74f, -.14f), .150f, .112f); arm = Clay.U(arm, Clay.Egg(p, V(-.53f, 1.00f, -.10f), .10f, .15f, .10f), .07f); arm = Clay.U(arm, Clay.Limb(p, V(-.68f, .74f, -.14f), V(-.60f, .24f, -.46f), .118f, .070f), .06f); arm = Clay.U(arm, Clay.Egg(p, V(-.67f, .58f, -.23f), .100f, .15f, .105f), .06f);
            float fist = Clay.Egg(p, V(-.59f, .145f, -.50f), .092f, .085f, .085f); for (int i = 0; i < 4; i++) fist = Clay.U(fist, Clay.Limb(p, V(-.655f + i * .044f, .150f, -.555f), V(-.650f + i * .042f, .045f, -.525f), .030f, .027f), .014f); fist = Clay.U(fist, Clay.Limb(p, V(-.51f, .16f, -.50f), V(-.500f, .07f, -.565f), .030f, .024f), .02f); arm = Clay.U(arm, fist, .04f);
            // right arm: snapped off, rough break
            float stump = Clay.Limb(p, V(.45f, 1.16f, .02f), V(.72f, .86f, -.10f), .150f, .118f), brk = Vector3.Dot(p - V(.63f, .96f, -.06f), V(.70f, -.68f, -.20f)) + .05f * (Clay.F(p * 13) - .5f) + .025f * (Clay.N(p * 34) - .5f); stump = Mathf.Max(stump, brk);
            d = Clay.U(d, arm, .07f); d = Clay.U(d, stump, .07f);
            // head, thrown back and roaring
            Vector3 q = Clay.TurnX(p, V(0, 1.42f, -.02f), 24), h = V(q.x, q.y - 1.60f, q.z + .16f) * .86f, a = Clay.Mir(h);
            float s = Clay.Egg(h, V(0, .015f, .03f), .165f, .165f, .185f); s = Clay.U(s, Clay.Egg(h, V(0, .165f, .075f), .055f, .105f, .150f), .11f); s = Clay.U(s, Clay.Limb(a, V(0, .060f, -.150f), V(.115f, .040f, -.118f), .046f, .036f), .040f); s = Clay.U(s, Clay.Egg(a, V(.105f, -.055f, -.110f), .050f, .042f, .060f), .045f);
            s = Clay.U(s, Clay.Egg(h, V(0, -.070f, -.170f), .102f, .062f, .100f), .055f); s = Clay.U(s, Clay.Egg(h, V(0, .005f, -.185f), .040f, .055f, .045f), .035f); s = Clay.U(s, Clay.Egg(a, V(.034f, -.022f, -.252f), .032f, .024f, .024f), .016f);
            s = Clay.U(s, Clay.Limb(a, V(.125f, -.040f, .010f), V(.088f, -.235f, -.070f), .052f, .046f), .05f); s = Clay.U(s, Clay.Egg(h, V(0, -.262f, -.130f), .098f, .040f, .115f), .045f);
            s = Clay.Cut(s, Clay.Egg(h, V(0, -.165f, -.205f), .074f, .070f, .140f), .018f); s = Clay.Cut(s, Clay.Egg(a, V(.064f, .000f, -.182f), .031f, .021f, .034f), .016f); s = Clay.U(s, Clay.Ball(a, V(.062f, -.001f, -.153f), .023f), .004f); s = Clay.Cut(s, Clay.Ball(a, V(.034f, -.026f, -.277f), .0135f), .008f);
            s = Clay.U(s, Clay.Limb(a, V(.056f, -.105f, -.232f), V(.053f, -.172f, -.240f), .0165f, .003f), .006f); s = Clay.U(s, Clay.Limb(a, V(.060f, -.240f, -.212f), V(.057f, -.178f, -.216f), .0155f, .003f), .006f); for (int i = 0; i < 2; i++) { s = Clay.U(s, Clay.Box(a, V(.012f + i * .022f, -.116f, -.250f + i * .004f), .0095f, .017f, .006f, .004f), .003f); s = Clay.U(s, Clay.Box(a, V(.012f + i * .022f, -.238f, -.228f + i * .004f), .009f, .015f, .006f, .004f), .003f); }
            s = Clay.U(s, Clay.Egg(h, V(0, -.232f, -.120f), .045f, .017f, .080f), .02f); s = Clay.U(s, Clay.Egg(a, V(.172f, .005f, .040f), .017f, .044f, .032f), .012f); for (int i = 0; i < 2; i++) s = Clay.Cut(s, Clay.Limb(a, V(0, .025f - i * .022f, -.232f + i * -.012f), V(.05f, .010f - i * .022f, -.210f - i * .012f), .004f, .002f), .010f);
            d = Clay.U(d, s * 1.16f, .08f);
            // hair, everywhere but the face, chest, hands and feet
            float skin = Mathf.Max(St(.10f, -.06f, h.z + .10f) * St(-.34f, -.28f, h.y) * St(.24f, .10f, h.y), Mathf.Max(Clay.Bump(Mathf.Max(0, Clay.Egg(p, V(0, 1.0f, -.30f), .27f, .22f, .16f)), .06f), Mathf.Max(St(.26f, .16f, p.y), stump < .02f && brk > -.03f ? 1 : 0)));
            float strand = Clay.N(V(p.x * 34 + 3 * Mathf.Sin(p.y * 7), p.y * 7.5f, p.z * 34)); d += (strand - .5f) * .036f * (1 - skin); d += (Clay.F(p * 5) - .5f) * .02f;
            // rock seat
            float rock = Clay.Egg(p, V(0, .10f, .10f), .56f, .25f, .52f) + (Clay.F(p * 6) - .5f) * .13f; rock = Mathf.Max(rock, -p.y); d = Clay.U(d, rock, .025f);
            // weather damage
            return d + .030f * St(.78f, .88f, Clay.F(p * 7 + V(9, 2, 4))) + .010f * Clay.Bump(Clay.F(p * 3.1f + V(4, 7, 1)) - .5f, .010f);
        }
        public static void Statue(Geo g, Xf f)
        {
            var s = Clay.Keep("statue", () => Clay.Wrap(Roar, (p, n, o) =>
            {
                Vector4 c = K(.98f, .98f, .95f); c = Mix(c, K(.80f, .81f, .79f), St(.45f, .7f, Clay.F(p * 4))); c = Mix(c, K(.36f, .43f, .24f), St(.25f, .85f, n.y) * St(.42f, .62f, Clay.F(p * 5 + V(3, 3, 3))) * .85f); c = Mix(c, K(.55f, .56f, .54f), St(.58f, .80f, Clay.F(V(p.x * 9, p.y * 1.4f, p.z * 9))) * .5f);
                return Mix(c, K(.40f, .41f, .40f), St(.7f, .25f, o));
            }, V(-.88f, -.02f, -.84f), V(.84f, 2.04f, .68f), .0325f, .7f, .10f)); Clay.Place(g, "Stone", s, f);
            g.ColBox(f, 0, .75f, 0, .9f, 1.5f, .7f); g.ColBox(f, -.6f, .55f, -.25f, .3f, 1.1f, .5f); g.Block(f, V(0, .55f, .05f), V(.16f, .5f, .12f));
        }
        /// <summary>The arm that fell off the statue.</summary>
        public static void StoneArm(Geo g, Xf f)
        {
            var s = Clay.Keep("arm", () => Clay.Wrap(p =>
            {
                float d = Clay.Limb(p, V(0, .30f, 0), V(.03f, -.12f, 0), .105f, .068f); d = Clay.U(d, Clay.Egg(p, V(.01f, .16f, -.02f), .095f, .13f, .095f), .05f); d = Mathf.Max(d, p.y - .30f + .06f * (Clay.F(p * 13) - .5f));
                float h = Clay.Egg(p, V(.03f, -.20f, 0), .080f, .085f, .045f); for (int i = 0; i < 4; i++) h = Clay.U(h, Clay.Limb(p, V(-.025f + i * .037f, -.25f, 0), V(-.05f + i * .052f, -.355f + .008f * (i - 1.5f) * (i - 1.5f), -.05f), .021f, .017f), .012f); h = Clay.U(h, Clay.Limb(p, V(-.03f, -.18f, 0), V(-.10f, -.25f, -.05f), .023f, .018f), .02f); d = Clay.U(d, h, .03f);
                return d + (Clay.N(V(p.x * 34, p.y * 8, p.z * 34)) - .5f) * .018f * St(-.12f, -.05f, p.y);
            }, (p, n, o) => Mix(K(.76f, .78f, .75f), K(.32f, .38f, .24f), St(.45f, .68f, Clay.F(p * 6)) * .8f), V(-.19f, -.42f, -.16f), V(.20f, .36f, .16f), .0185f, .7f, .03f)); Clay.Place(g, "Stone", s, f); g.ColBox(f, 0, -.02f, 0, .2f, .66f, .18f);
        }

        // ------------------------------------------------------------ mannequins
        public static readonly string[] Poses = { "stand", "noHead", "reach", "hip", "point", "stare" };
        static float Dummy(Vector3 p, int pose)
        {
            Vector3 m = Clay.Mir(p); float hipx = pose == 3 ? .015f * St(.4f, 1f, p.y) : 0; Vector3 t = V(p.x - hipx, p.y, p.z), tm = Clay.Mir(t);
            float d = Clay.Egg(t, V(0, 1.315f, .008f), .152f, .165f, .098f); d = Clay.U(d, Clay.Egg(t, V(0, 1.115f, .004f), .112f, .13f, .080f), .07f); d = Clay.U(d, Clay.Egg(tm, V(.045f, .945f, .010f), .115f, .105f, .102f), .06f); d = Clay.U(d, Clay.Egg(tm, V(.072f, 1.345f, -.066f), .060f, .042f, .022f), .06f); d = Clay.U(d, Clay.Egg(tm, V(.05f, .93f, .060f), .08f, .075f, .055f), .09f);
            d = Clay.U(d, Clay.Limb(tm, V(.03f, 1.425f, .012f), V(.180f, 1.415f, .008f), .046f, .050f), .05f); d = Clay.Cut(d, Clay.Limb(tm, V(.02f, 1.452f, -.062f), V(.13f, 1.462f, -.044f), .006f, .004f), .022f); d = Clay.Cut(d, Clay.Limb(t, V(0, 1.30f, .108f), V(0, 1.02f, .092f), .006f, .006f), .045f);
            // legs
            float step = pose == 2 || pose == 4 ? .10f : .025f, z = p.x > 0 ? -step : step * .7f; float leg = Clay.Limb(m, V(.088f, .90f, .004f), V(.094f, .505f, z * .55f), .083f, .050f); leg = Clay.U(leg, Clay.Egg(m, V(.092f, .72f, z * .25f - .020f), .066f, .17f, .060f), .06f); leg = Clay.U(leg, Clay.Limb(m, V(.094f, .505f, z * .55f), V(.098f, .095f, z + .012f), .048f, .031f), .03f); leg = Clay.U(leg, Clay.Egg(m, V(.096f, .365f, z * .72f + .024f), .043f, .115f, .043f), .05f); leg = Clay.U(leg, Clay.Egg(m, V(.094f, .512f, z * .55f - .030f), .030f, .036f, .022f), .025f);
            float foot = Clay.Limb(m, V(.098f, .040f, z + .030f), V(.112f, .026f, z - .135f), .036f, .025f); foot = Clay.U(foot, Clay.Egg(m, V(.108f, .042f, z - .075f), .034f, .032f, .060f), .03f); leg = Clay.U(leg, foot, .035f); leg = Mathf.Max(leg, .006f - p.y); d = Clay.U(d, leg, .035f);
            // arms
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = V(s * .198f + hipx, 1.405f, .010f), el = V(s * .258f, 1.135f, .035f), wr = V(s * .252f, .895f, -.045f), dir = V(s * .01f, -.98f, -.20f);
                if (s > 0) { if (pose == 2) { el = V(.275f, 1.215f, -.160f); wr = V(.175f, 1.320f, -.385f); dir = V(-.30f, .45f, -.84f); } else if (pose == 3) { el = V(.345f, 1.165f, .055f); wr = V(.190f, 1.010f, -.035f); dir = V(-.72f, -.62f, -.30f); } else if (pose == 4) { el = V(.300f, 1.320f, -.215f); wr = V(.280f, 1.395f, -.450f); dir = V(-.05f, .10f, -.99f); } else if (pose == 5) { el = V(.225f, 1.17f, -.09f); wr = V(.10f, 1.33f, -.22f); dir = V(-.45f, .80f, -.38f); } }
                dir = dir * (1 / dir.magnitude); float a = Clay.Limb(p, sh, el, .046f, .036f); a = Clay.U(a, Clay.Ball(p, sh, .052f), .03f); a = Clay.U(a, Clay.Limb(p, el, wr, .036f, .0215f), .02f); Vector3 mid = Vector3.Lerp(el, wr, .28f); a = Clay.U(a, Clay.Ball(p, mid, .036f), .035f);
                // flat hand with separate fingers
                Vector3 side = Vector3.Cross(dir, V(0, 0, 1)); if (side.magnitude < .4f) side = Vector3.Cross(dir, V(0, 1, 0)); side = side * (1 / side.magnitude); Vector3 palm = wr + dir * .050f, nn = Vector3.Cross(side, dir), q = p - palm; float px = Vector3.Dot(q, side), py = Vector3.Dot(q, dir), pz = Vector3.Dot(q, nn); float h = Clay.Box(V(px, py, pz), Vector3.zero, .034f, .043f, .013f, .012f);
                for (int i = 0; i < 4; i++) { bool curl = pose == 4 && s > 0 && i != 1; float len = (.074f - .006f * (i - 1.4f) * (i - 1.4f)) * (curl ? .45f : 1); h = Clay.U(h, Clay.Limb(V(px, py, pz), V(-.026f + i * .0172f, .038f, 0), V(-.029f + i * .0190f, .038f + len, curl ? .035f : .010f), .0088f, .0068f), .006f); } h = Clay.U(h, Clay.Limb(V(px, py, pz), V(-s * .026f, -.015f, .004f), V(-s * .060f, .040f, .018f), .0115f, .0080f), .014f); a = Clay.U(a, h, .018f); d = Clay.U(d, a, .012f);
            }
            // neck and head
            d = Clay.U(d, Clay.Limb(p, V(hipx, 1.43f, .012f), V(hipx, 1.570f, -.004f), .049f, .043f), .035f); if (pose == 1) return Mathf.Max(d, p.y - 1.545f);
            float turn = pose == 3 ? .5f : pose == 5 ? -.35f : pose == 0 ? .2f : 0; float c = Mathf.Cos(turn), sn = Mathf.Sin(turn); Vector3 h0 = V(p.x - hipx, p.y - 1.685f, p.z + .012f), hh = V(c * h0.x + sn * h0.z, h0.y, -sn * h0.x + c * h0.z), hm = Clay.Mir(hh);
            float e = Clay.Egg(hh, V(0, .028f, .012f), .074f, .088f, .092f); e = Clay.U(e, Clay.Egg(hh, V(0, -.030f, -.030f), .056f, .078f, .060f), .05f); e = Clay.U(e, Clay.Egg(hh, V(0, -.088f, -.058f), .022f, .018f, .022f), .025f); e = Clay.U(e, Clay.Egg(hm, V(.040f, -.018f, -.058f), .022f, .018f, .020f), .03f);
            e = Clay.Cut(e, Clay.Egg(hm, V(.030f, .012f, -.098f), .021f, .013f, .018f), .020f); e = Clay.U(e, Clay.Limb(hh, V(0, .018f, -.080f), V(0, -.026f, -.103f), .0060f, .0105f), .016f); e = Clay.U(e, Clay.Egg(hm, V(.009f, -.030f, -.094f), .008f, .006f, .009f), .008f); e = Clay.U(e, Clay.Egg(hm, V(.009f, -.050f, -.087f), .014f, .0052f, .009f), .007f); e = Clay.U(e, Clay.Egg(hh, V(0, -.0605f, -.084f), .017f, .0062f, .010f), .006f); e = Clay.U(e, Clay.Egg(hm, V(.073f, -.004f, .014f), .008f, .026f, .016f), .006f);
            return Clay.U(d, e, .030f);
        }
        public static void Mannequin(Geo g, Xf f, int pose, bool lying = false)
        {
            pose = pose % Poses.Length;
            var s = Clay.Keep("man" + pose, () => Clay.Wrap(p => Dummy(p, pose), (p, n, o) =>
            {
                Vector4 c = K(.90f, .86f, .80f); c = Mix(c, K(.62f, .56f, .49f), St(.50f, .74f, Clay.F(p * 6 + V(pose * 3, 0, 0))) * .7f); float ax = Mathf.Abs(p.x);
                float seam = Mathf.Max(ax < .19f ? Clay.Bump(p.y - 1.045f, .006f) : 0, Mathf.Max(p.y > 1.25f && p.y < 1.5f ? Clay.Bump(ax - .176f, .006f) : 0, Mathf.Max(Clay.Bump(p.y - 1.522f, .005f) * (ax < .07f ? 1 : 0), ax < .16f ? Clay.Bump(p.y - .83f + ax * .5f, .006f) : 0))); c = Mix(c, K(.20f, .18f, .16f), seam * .85f);
                c = Mix(c, K(.38f, .33f, .28f), St(.70f, .76f, Clay.F(p * 13 + V(pose, 5, 2)))); return Mix(c, K(.30f, .25f, .21f), St(.25f, 0f, p.y) * .5f);
            }, V(-.42f, -.01f, -.62f), V(.42f, 1.82f, .20f), .0212f, .8f, .02f)); Clay.Place(g, "Fiber", s, f);
            if (pose == 1) { g.Lathe("Metal", f.At(0, 1.543f, .004f), 12, K(.6f, .6f, .62f), false, .036f, 0, .036f, .006f, .012f, .010f, .012f, .035f, 0, .037f); }
            if (!lying) { g.Lathe("Metal", f, 24, K(.52f, .53f, .56f), false, .215f, 0, .215f, .010f, .200f, .018f, .02f, .022f); g.Bar("Metal", f, V(.045f, .01f, .10f), V(.045f, .80f, .085f), .008f, K(.6f, .6f, .62f), 6); }
            g.ColBox(f, 0, .9f, 0, .4f, 1.8f, .26f); g.Block(f, V(0, 1.15f, 0), V(.13f, .32f, .08f));
        }

        // ------------------------------------------------------------ teddy bears
        static float Teddy(Vector3 p, int kind)
        {
            Vector3 m = Clay.Mir(p); float tilt = kind == 1 ? .22f : kind == 2 ? -.18f : .08f, c = Mathf.Cos(tilt), s = Mathf.Sin(tilt); Vector3 q0 = V(p.x, p.y - .80f, p.z), q = V(c * q0.x + s * q0.y, -s * q0.x + c * q0.y + .80f, q0.z), h = Clay.Mir(q);
            float d = Clay.Egg(p, V(0, .44f, .03f), .315f, .36f, .275f); d = Clay.U(d, Clay.Egg(p, V(0, .34f, -.05f), .29f, .25f, .25f), .10f);
            float a = Clay.Limb(m, V(.27f, .66f, -.02f), V(.41f, .37f, -.21f), .085f, .102f); d = Clay.U(d, a, .025f);
            float l = Clay.Limb(m, V(.18f, .19f, -.10f), V(.285f, .150f, -.47f), .130f, .118f); l = Clay.U(l, Clay.Egg(m, V(.295f, .165f, -.52f), .115f, .150f, .060f), .035f); d = Clay.U(d, l, .025f); d = Clay.U(d, Clay.Ball(p, V(0, .22f, .29f), .07f), .02f);
            float e = Clay.Egg(q, V(0, 1.035f, -.015f), .280f, .250f, .245f); e = Clay.U(e, Clay.Egg(h, V(.13f, .965f, -.13f), .115f, .10f, .10f), .08f); e = Clay.U(e, Clay.Egg(q, V(0, .960f, -.225f), .122f, .092f, .095f), .035f);
            float ear = Clay.Egg(h, V(.215f, 1.245f, .005f), .100f, .098f, .046f); ear = Clay.Cut(ear, Clay.Egg(h, V(.215f, 1.240f, -.050f), .062f, .060f, .030f), .015f); e = Clay.U(e, ear, .02f); d = Clay.U(d, e, .02f);
            // sewn seams pull the fabric in
            float seam = Clay.Bump(p.x, .010f) * (p.z < 0 && p.y < .82f ? 1 : 0) + Clay.Bump(q.x, .009f) * (q.y > 1.03f ? 1 : 0); d += .013f * seam; d += .010f * (Clay.F(p * 7) - .5f) + .006f * (Clay.N(p * 26) - .5f);
            for (int i = 0; i < 2; i++) d = Clay.Cut(d, Clay.Limb(m, V(.245f + i * .045f, .245f, -.585f), V(.255f + i * .040f, .285f, -.560f), .004f, .004f), .012f);
            return d;
        }
        public static void Bear(Geo g, Xf f, float height, int kind)
        {
            float k = height / 1.36f; Vector4[] fur = { K(.50f, .345f, .215f), K(.70f, .60f, .45f), K(.42f, .40f, .42f), K(.36f, .23f, .17f) }; Vector4 c0 = fur[kind % 4], pad = Mix(c0, K(.86f, .74f, .56f), .62f);
            bool big = height > 1; var s = Clay.Keep("bear" + kind + big, () => Clay.Wrap(p => Teddy(p, kind), (p, n, o) =>
            {
                Vector4 c = Mix(c0, c0 * .62f, St(.42f, .72f, Clay.F(p * 5 + V(kind * 4, 0, 0)))); float ax = Mathf.Abs(p.x);
                if (n.z < -.35f && p.z < -.50f && p.y < .32f) c = Mix(c, pad, St(.108f, .090f, Mathf.Sqrt((ax - .295f) * (ax - .295f) + (p.y - .165f) * (p.y - .165f) * .62f))); float mz = Mathf.Sqrt(p.x * p.x + (p.y - .955f) * (p.y - .955f) * 1.7f); if (p.z < -.20f && p.y > .8f) c = Mix(c, pad, St(.135f, .115f, mz));
                if (p.y > 1.14f && ax > .1f && n.z < -.2f) c = Mix(c, pad, St(.085f, .055f, Mathf.Sqrt((ax - .215f) * (ax - .215f) + (p.y - 1.24f) * (p.y - 1.24f)))); if (n.z < 0 && p.y < .75f && p.y > .15f && p.z < -.12f) c = Mix(c, Mix(c0, pad, .45f), St(.23f, .19f, Mathf.Sqrt(p.x * p.x + (p.y - .44f) * (p.y - .44f) * .7f)));
                return Mix(c, K(.14f, .11f, .09f), St(.52f, .78f, Clay.F(p * 3.3f + V(2, kind * 7, 5))) * .75f);
            }, V(-.56f, -.01f, -.62f), V(.56f, 1.38f, .40f), big ? .035f : .054f, .55f, .05f)); Clay.Place(g, "Plush", s, f, k);
            Func<float, float, float, Xf> P = (x, y, z) => f.At(x * k, y * k, z * k); float tl = kind == 1 ? .22f : kind == 2 ? -.18f : .08f; Func<float, float, float, Xf> H = (x, y, z) => { float yy = y - .80f; return f.At((x * Mathf.Cos(tl) - yy * Mathf.Sin(tl)) * k, (x * Mathf.Sin(tl) + yy * Mathf.Cos(tl) + .80f) * k, z * k, 0, 0, tl * 57.3f); };
            Vector4 thread = K(.10f, .07f, .06f), ink = K(.07f, .055f, .05f);
            // nose and stitched mouth
            var nose = Clay.Keep("bearnose", () => Clay.Wrap(p => Clay.U(Clay.Egg(p, V(0, .008f, 0), .044f, .022f, .022f), Clay.Egg(p, V(0, -.010f, 0), .020f, .024f, .020f), .02f), (p, n, o) => K(1, 1, 1), V(-.06f, -.05f, -.04f), V(.06f, .05f, .04f), .008f, .3f, .02f)); Clay.Place(g, "Gloss", nose, H(0, .998f, -.318f), k, ink);
            g.Tube("Paint", H(0, .96f, -.322f), Pts(k, V(0, .02f, 0), V(0, -.022f, .002f), V(.022f, -.040f, .008f), V(.050f, -.036f, .022f)), .005f * k, thread, 5); g.Tube("Paint", H(0, .96f, -.322f), Pts(k, V(0, -.022f, .002f), V(-.022f, -.040f, .008f), V(-.050f, -.036f, .022f)), .005f * k, thread, 5);
            // eyes: one button, one torn out on the old ones
            for (int e = -1; e <= 1; e += 2)
            {
                bool gone = e == (kind == 1 ? 1 : -1) && kind != 2; Xf y = H(e * .098f, 1.075f, -.232f).At(0, 0, 0, e * -22, 6);
                if (!gone) { g.Lathe("Gloss", y.At(0, 0, 0, 0, -90), 20, kind == 0 ? K(.62f, .45f, .16f) : ink, false, .034f * k, 0, .037f * k, .006f * k, .034f * k, .013f * k, .026f * k, .015f * k, .022f * k, .010f * k, 0, .010f * k); for (int i = 0; i < 4; i++) g.Lathe("Paint", y.At((i % 2 * 2 - 1) * .008f * k, (i / 2 * 2 - 1) * .008f * k, -.0095f * k, 0, -90), 6, thread, false, .0035f * k, 0, .0035f * k, .0015f * k, 0, .0016f * k); }
                else { g.Tube("Paint", y, Pts(k, V(-.026f, -.026f, -.006f), V(.026f, .026f, -.006f)), .0045f * k, thread, 5); g.Tube("Paint", y, Pts(k, V(-.026f, .026f, -.006f), V(.026f, -.026f, -.006f)), .0045f * k, thread, 5); g.Tube("Paint", y, Pts(k, V(.004f, -.004f, -.006f), V(.012f, -.05f, -.02f), V(-.004f, -.095f, -.035f), V(.010f, -.140f, -.062f)), .0022f * k, thread, 4); }
            }
            // belly patch with stitches
            if (kind != 2) { Vector4 pc = kind == 0 ? K(.55f, .16f, .15f) : K(.25f, .36f, .50f); Xf b = P(.095f, .43f, -.295f).At(0, 0, 0, -16, 4, 9); g.Box("Carpet", b, 0, 0, 0, .15f * k, .13f * k, .012f * k, pc, .5f, false); for (int i = 0; i < 16; i++) { bool hz = i < 8; float t = -.056f + (i % 4) * .037f; float sx = i % 8 < 4 ? -1 : 1; Vector3 a = hz ? V(t, sx * .053f, -.010f) : V(sx * .063f, t * .86f, -.010f), c = hz ? V(t + .004f, sx * .077f, .004f) : V(sx * .088f, t * .86f + .004f, .006f); g.Bar("Paint", b, a * k, c * k, .0032f * k, thread, 4); } }
            // stuffing coming out of the shoulder
            if (kind == 0 || kind == 3) { var fl = Clay.Keep("fluff", () => Clay.Wrap(p => Clay.Egg(p, Vector3.zero, .085f, .055f, .060f) + .060f * (Clay.F(p * 22) - .5f), (p, n, o) => K(.90f, .87f, .80f), V(-.13f, -.10f, -.10f), V(.13f, .10f, .10f), .013f, .3f, .03f)); Clay.Place(g, "Plush", fl, P(-.285f, .735f, -.045f), k); }
            // ribbon
            Vector4 rb = kind == 0 ? K(.58f, .10f, .13f) : kind == 1 ? K(.18f, .38f, .55f) : kind == 2 ? K(.62f, .48f, .16f) : K(.24f, .42f, .28f);
            var bow = Clay.Keep("bow", () => Clay.Wrap(BowShape, (p, n, o) => K(1, 1, 1), V(-.17f, -.19f, -.05f), V(.17f, .09f, .06f), .0105f, .3f, .025f)); Clay.Place(g, "Carpet", bow, P(0, .782f, -.285f).At(0, 0, 0, 0, 14), k * 1.15f, rb);
            var ring = new Vector3[25]; for (int i = 0; i < 25; i++) { float a = i * 15 * .0174533f; ring[i] = V(Mathf.Cos(a) * .238f, .790f - .018f * Mathf.Sin(a), .012f + Mathf.Sin(a) * .238f) * k; } g.Tube("Carpet", f, ring, .021f * k, rb, 7);
            g.ColBox(f, 0, .42f * k, 0, .55f * k, .84f * k, .5f * k); g.ColBox(f, 0, 1.03f * k, -.02f * k, .5f * k, .46f * k, .46f * k); g.ColBox(f, 0, .16f * k, -.35f * k, .75f * k, .3f * k, .45f * k); if (big) g.Block(f, V(0, .6f * k, 0), V(.22f, .5f, .18f));
        }
        static Vector3[] Pts(float k, params Vector3[] p) { var v = new Vector3[p.Length]; for (int i = 0; i < v.Length; i++) v[i] = p[i] * k; return v; }
        public static float BowShape(Vector3 p)
        {
            Vector3 m = Clay.Mir(p); float loop = Clay.Egg(m, V(.085f, .012f, 0), .078f, .052f, .032f); loop = Clay.Cut(loop, Clay.Egg(m, V(.108f, .012f, 0), .040f, .024f, .06f), .012f); loop += .004f * Mathf.Sin(m.y * 260) * St(.12f, .03f, m.x);
            float tail = Clay.Box(V(m.x - .045f + (m.y + .02f) * .42f, m.y, m.z + .006f * Mathf.Sin(m.y * 40)), V(0, -.095f, .004f), .024f, .075f, .0065f, .004f); return Clay.U(Clay.U(loop, tail, .012f), Clay.Egg(p, V(0, .008f, -.006f), .026f, .032f, .030f), .010f);
        }

        // ------------------------------------------------------------ coin rides
        static void RideBase(Geo g, Xf f, Vector4 main, string name)
        {
            Vector4 cream = K(.86f, .80f, .66f), dark = K(.16f, .15f, .16f);
            var b = Clay.Keep("ridebase", () => Clay.Wrap(p => Clay.U(Clay.Box(p, V(0, .09f, 0), .43f, .09f, .72f, .05f), Clay.Box(p, V(0, .20f, 0), .37f, .05f, .64f, .045f), .015f), (p, n, o) => p.y > .165f ? K(.30f, .30f, .32f) : K(1, 1, 1), V(-.46f, -.01f, -.75f), V(.46f, .28f, .75f), .062f, 1f, .03f)); Clay.Place(g, "Paint", b, f, 1, main);
            g.Tube("Metal", f, new[] { V(-.44f, .035f, -.66f), V(-.385f, .035f, -.725f), V(.385f, .035f, -.725f), V(.44f, .035f, -.66f), V(.44f, .035f, .66f), V(.385f, .035f, .725f), V(-.385f, .035f, .725f), V(-.44f, .035f, .66f), V(-.44f, .035f, -.66f) }, .012f, K(.8f, .8f, .82f), 6);
            g.Lathe("Paint", f.At(0, .24f, .02f), 16, dark, false, .15f, 0, .13f, .03f, .085f, .05f, .10f, .08f, .078f, .11f, .10f, .14f, .078f, .17f, .10f, .20f, .075f, .24f);
            // coin box on a post
            Xf c = f.At(.35f, .22f, -.56f, -14); g.Bar("Metal", c, V(0, 0, 0), V(0, .48f, 0), .028f, K(.75f, .75f, .77f), 10); var bx = Clay.Keep("coinbox", () => Clay.Wrap(p => Clay.Box(p, Vector3.zero, .095f, .13f, .065f, .022f), (p, n, o) => K(1, 1, 1), V(-.12f, -.15f, -.09f), V(.12f, .15f, .09f), .024f, .6f, .02f)); Clay.Place(g, "Paint", bx, c.At(0, .58f, 0), 1, K(.72f, .16f, .14f));
            g.Box("Metal", c, 0, .61f, -.066f, .11f, .12f, .008f, K(.85f, .85f, .86f), 9, false); g.Box("Paint", c, 0, .625f, -.071f, .007f, .040f, .004f, K(.02f, .02f, .02f), 9, false); g.Lathe("Metal", c.At(0, .575f, -.070f, 0, -90), 12, K(.7f, .7f, .72f), false, .012f, 0, .011f, .010f, 0, .011f); CosmeticModels.TextFit(g, c.At(0, .505f, -.066f), "1 COIN", .026f, .13f, cream, .001f);
            CosmeticModels.TextFit(g, f.At(0, .105f, -.721f), name, .072f, .66f, cream, .002f); g.ColBox(f, 0, .13f, 0, .86f, .26f, 1.44f); g.ColBox(c, 0, .4f, 0, .2f, .8f, .14f);
        }

        public static void Rocket(Geo g, Xf f)
        {
            RideBase(g, f, K(.16f, .24f, .46f), "STAR HOPPER"); Xf r = f.At(0, .80f, .04f, 0, 13); Vector4 red = K(.80f, .13f, .11f), wht = K(.93f, .91f, .86f), chrome = K(.86f, .87f, .90f);
            var hull = Clay.Keep("rocket", () => Clay.Wrap(p =>
            {
                float t = Mathf.Clamp(p.z, -.62f, .60f), rad = .285f * Mathf.Sqrt(Mathf.Max(.02f, 1 - Mathf.Pow(Mathf.Abs(t + .04f) / .78f, 2.3f))); float d = (Mathf.Sqrt(p.x * p.x + p.y * p.y) - rad) * .86f; d = Mathf.Max(d, Mathf.Max(-p.z - .60f, p.z - .57f));
                d = Clay.Cut(d, Clay.Egg(p, V(0, .27f, .06f), .175f, .235f, .29f), .030f); d = Clay.Cut(d, Clay.Limb(p, V(0, .27f, -.14f), V(0, .30f, -.30f), .10f, .06f), .02f); return d + .005f * (Clay.Bump(p.z + .345f, .007f) + Clay.Bump(p.z - .40f, .007f));
            }, (p, n, o) =>
            {
                bool inside = p.y > -.02f && Clay.Egg(p, V(0, .27f, .06f), .172f, .232f, .287f) < .004f; if (inside) return K(.15f, .14f, .17f); Vector4 c = p.z < -.345f ? red : p.z > .40f ? red : wht; if (p.z >= -.345f && p.z <= .40f && Mathf.Abs(p.y + .10f) < .030f) c = K(.95f, .66f, .14f);
                float chip = St(.66f, .70f, Clay.F(p * 11)); c = Mix(c, K(.42f, .40f, .38f), chip); return Mix(c, c * .55f, St(.5f, .75f, Clay.F(p * 5)) * .7f);
            }, V(-.32f, -.32f, -.64f), V(.32f, .32f, .61f), .0290f, 1f, .05f)); Clay.Place(g, "Gloss", hull, r);
            g.Lathe("Gloss", r.At(0, 0, -.60f, 0, -90), 26, red, false, .185f, 0, .150f, .07f, .095f, .15f, .040f, .22f, .018f, .25f); g.Ball("Gloss", r.At(0, 0, -.865f), .034f, .034f, .034f, K(.95f, .70f, .18f), 14, false); g.Tube("Metal", r, Around(.186f, -.60f), .010f, chrome, 6);
            // engine
            g.Lathe("Metal", r.At(0, 0, .56f, 0, 90), 26, chrome, false, .150f, 0, .165f, .03f, .115f, .06f, .125f, .10f, .20f, .20f, .215f, .205f, .205f, .195f, .10f, .10f, 0, .09f); g.Lathe("Glow", r.At(0, 0, .655f, 0, 90), 18, K(1f, .42f, .08f, .22f), false, .11f, 0, 0, .001f);
            for (int i = 0; i < 3; i++)
            {
                var fin = Clay.Keep("fin", () => Clay.Wrap(p => { float a = Vector3.Dot(p, V(0, .80f, -.60f)) - .245f, b = -(p.y - .10f), c = p.z - .30f + p.y * -.35f, e = p.y - .46f; float d = Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, e)); return Clay.Both(d, Mathf.Abs(p.x) - .022f + p.y * .02f, .022f); }, (p, n, o) => Mix(red, K(.44f, .40f, .38f), St(.66f, .70f, Clay.F(p * 11))), V(-.05f, .06f, -.30f), V(.05f, .50f, .52f), .024f, 1f, .03f));
                Clay.Place(g, "Gloss", fin, r.At(0, 0, .27f, 0, 0, 60 + i * 120 + (i == 0 ? 0 : 0)));
            }
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 2; i++) { Xf w = r.At(s * (.262f - i * .012f), .02f, -.17f - i * -.44f, s * 90); g.Lathe("Metal", w.At(0, 0, 0, 0, 90), 20, chrome, false, .072f, -.03f, .072f, .012f, .060f, .018f, .050f, .010f); g.Lathe("Gloss", w.At(0, 0, 0, 0, 90), 18, K(.10f, .20f, .30f), false, .052f, .008f, .03f, .018f, 0, .021f); }
            Clay.Place(g, "Gloss", Seat(), r.At(0, .07f, .10f));
            g.Tube("Metal", r, new[] { V(0, .12f, -.16f), V(0, .27f, -.13f), V(0, .31f, -.10f) }, .013f, chrome, 7); g.Tube("Metal", r, new[] { V(-.12f, .30f, -.06f), V(-.10f, .325f, -.10f), V(.10f, .325f, -.10f), V(.12f, .30f, -.06f) }, .012f, chrome, 7); foreach (float s in new[] { -1f, 1f }) g.Bar("Paint", r, V(s * .105f, .318f, -.09f), V(s * .125f, .293f, -.045f), .018f, K(.08f, .08f, .08f), 8);
            g.ColBox(r, 0, -.02f, 0, .5f, .42f, 1.3f); g.Block(r, V(0, 0, 0), V(.2f, .18f, .55f));
        }
        static Clay.Skin Seat() { return Clay.Keep("seat", () => Clay.Wrap(p => Clay.U(Clay.Box(p, V(0, 0, 0), .125f, .035f, .14f, .03f), Clay.Box(p, V(0, .13f, .13f), .12f, .13f, .035f, .032f), .04f) + .004f * Clay.Bump(Mathf.Abs(p.x) - .045f, .006f), (p, n, o) => Mix(K(.66f, .12f, .12f), K(.24f, .07f, .06f), St(.5f, .7f, Clay.F(p * 14))), V(-.15f, -.06f, -.17f), V(.15f, .29f, .19f), .014f, .4f, .03f)); }
        static Vector3[] Around(float r, float z) { var v = new Vector3[29]; for (int i = 0; i < 29; i++) { float a = i / 28f * 6.2831853f; v[i] = V(r * Mathf.Cos(a), r * Mathf.Sin(a), z); } return v; }

        public static void Racer(Geo g, Xf f)
        {
            RideBase(g, f, K(.62f, .46f, .14f), "TURBO 7"); Xf r = f.At(0, .52f, 0, 0, 5); Vector4 body = K(.10f, .42f, .40f), chrome = K(.86f, .87f, .90f), blk = K(.07f, .07f, .075f);
            var hull = Clay.Keep("racer", () => Clay.Wrap(p =>
            {
                Vector3 m = Clay.Mir(p); float w = .265f - .05f * St(.1f, -.62f, p.z), d = Clay.Box(p, V(0, .10f, .02f), w, .145f, .60f, .10f); d = Clay.Both(d, Vector3.Dot(p - V(0, .245f, -.20f), V(0, .955f, -.296f)), .10f); d = Clay.U(d, Clay.Egg(m, V(.225f, .075f, -.40f), .085f, .145f, .175f), .05f); d = Clay.U(d, Clay.Egg(m, V(.235f, .10f, .36f), .090f, .170f, .200f), .05f); d = Clay.U(d, Clay.Egg(p, V(0, .27f, .36f), .11f, .10f, .22f), .07f);
                d = Clay.Cut(d, Clay.Box(p, V(0, .30f, .10f), .165f, .22f, .185f, .07f), .025f); foreach (float z in new[] { -.40f, .36f }) d = Clay.Cut(d, Mathf.Max(Mathf.Sqrt((p.y + .02f) * (p.y + .02f) + (p.z - z) * (p.z - z)) - .142f, .165f - m.x), .015f);
                d = Clay.Cut(d, Clay.Egg(p, V(0, .06f, -.60f), .125f, .050f, .06f), .012f); return d + .005f * (Clay.Bump(m.x - .115f, .006f) * (p.z < -.12f && p.y > .1f ? 1 : 0) + Clay.Bump(p.z + .115f, .006f) * (p.y > .05f ? 1 : 0));
            }, (p, n, o) =>
            {
                if (Clay.Box(p, V(0, .30f, .10f), .162f, .217f, .182f, .07f) < .004f) return K(.16f, .13f, .12f); Vector4 c = body; float ax = Mathf.Abs(p.x); if (n.y > .25f && ax < .075f && ax > .022f) c = K(.92f, .89f, .80f); if (p.y < -.01f) c = blk * 2; c = Mix(c, K(.45f, .43f, .40f), St(.67f, .71f, Clay.F(p * 12))); return Mix(c, c * .5f, St(.52f, .78f, Clay.F(p * 5)) * .7f);
            }, V(-.36f, -.08f, -.68f), V(.36f, .44f, .68f), .0285f, 1f, .05f)); Clay.Place(g, "Gloss", hull, r);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -.40f, .36f }) { Xf w = r.At(s * .235f, -.02f, z, 0, 0, s * -90); g.Lathe("Plastic", w, 24, blk * 1.6f, false, .065f, -.055f, .110f, -.055f, .126f, -.040f, .128f, .030f, .118f, .050f, .078f, .056f, .070f, .040f); g.Lathe("Metal", w, 20, chrome, false, .074f, .040f, .066f, .050f, .030f, .044f, .026f, .060f, 0, .066f); for (int i = 0; i < 5; i++) { float a = i * 72 * .0174533f; g.Lathe("Metal", w.At(Mathf.Cos(a) * .045f, .044f, Mathf.Sin(a) * .045f), 6, K(.5f, .5f, .52f), false, .007f, 0, .006f, .008f, 0, .009f); } }
                Xf h = r.At(s * .175f, .125f, -.565f, 0, -90 - 8); g.Lathe("Metal", h, 18, chrome, false, .062f, -.05f, .062f, .012f, .054f, .020f, .046f, .010f); g.Lathe("Gloss", h, 16, K(.88f, .84f, .66f), false, .047f, .010f, .03f, .024f, 0, .029f); g.Tube("Metal", r, new[] { V(s * .285f, .015f, .10f), V(s * .300f, .010f, -.02f), V(s * .285f, .015f, -.14f) }, .014f, chrome, 7);
            }
            for (int i = 0; i < 7; i++) g.Bar("Metal", r, V(-.09f + i * .03f, .02f, -.575f), V(-.09f + i * .03f, .10f, -.572f), .0055f, chrome, 5); g.Tube("Metal", r, new[] { V(-.24f, -.01f, -.60f), V(-.12f, -.02f, -.655f), V(.12f, -.02f, -.655f), V(.24f, -.01f, -.60f) }, .020f, chrome, 8);
            Xf q = r.At(0, .245f, -.055f, 0, 28); var wh = new Vector3[25]; for (int i = 0; i < 25; i++) { float a = i * 15 * .0174533f; wh[i] = V(.080f * Mathf.Cos(a), .080f * Mathf.Sin(a), 0); } g.Tube("Paint", q, wh, .011f, blk, 7); for (int i = 0; i < 3; i++) { float a = (90 + i * 120) * .0174533f; g.Bar("Metal", q, V(0, 0, 0), V(.076f * Mathf.Cos(a), .076f * Mathf.Sin(a), 0), .007f, chrome, 5); } g.Bar("Metal", q, V(0, 0, 0), V(0, 0, -.12f), .012f, chrome, 7);
            g.Tube("Metal", r, new[] { V(-.155f, .235f, -.085f), V(-.130f, .345f, -.060f), V(.130f, .345f, -.060f), V(.155f, .235f, -.085f) }, .009f, chrome, 6); g.Card("Glass", r.At(0, .29f, -.072f, 0, 14), .27f, .11f, K(.7f, .85f, .9f), new Rect(.1f, .1f, .2f, .1f), 9); Clay.Place(g, "Gloss", Seat(), r.At(0, .095f, .14f), .95f);
            foreach (float s in new[] { -1f, 1f }) { Xf n = r.At(s * .278f, .125f, .06f, s * -90); g.Lathe("Paint", n.At(0, 0, 0, 0, -90), 20, K(.93f, .90f, .82f), false, .062f, 0, .062f, .003f, 0, .0035f); CosmeticModels.TextFit(g, n.At(0, 0, -.0035f), "7", .072f, 1, K(.08f, .08f, .09f), .001f, "Paint", .10f); }
            g.ColBox(r, 0, .06f, 0, .56f, .32f, 1.25f); g.Block(r, V(0, .05f, 0), V(.2f, .1f, .5f));
        }
    }
}
