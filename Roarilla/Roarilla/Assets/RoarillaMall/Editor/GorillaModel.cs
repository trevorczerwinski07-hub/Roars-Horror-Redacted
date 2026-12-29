using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>The gorilla in the mirror and the paws you see in front of you, sculpted to fit the cosmetics.</summary>
    public static class GorillaModel
    {
        const int Felt = 1, Lens = 15;
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector4 K(float r, float g, float b, int mat, float glow = 0) { return new Vector4(r, g, b, mat + .02f + glow * .24f); }
        static readonly Vector4 Fur = K(.140f, .113f, .120f, Felt), Skin = K(.37f, .285f, .275f, Felt);
        static float St(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static Vector4 Blend(Vector4 a, Vector4 b, float t) { Vector4 c = a * (1 - t) + b * t; c.w = Fur.w; return c; }
        static Vector4 Hair(Vector3 p) { Vector4 c = Fur * (.72f + .60f * Clay.F(p * 42)); c.w = Fur.w; return c; }
        static MeshBuf Sculpt(Func<Vector3, float> d, Func<Vector3, Vector3, Vector4> paint, Vector3 lo, Vector3 hi, float cell, float light, Action<Geo> more = null)
        { var g = new Geo(); if (more != null) more(g); Clay.Place(g, "Cos", Clay.Wrap(d, (p, n, o) => paint(p, n), lo, hi, cell, .10f, cell * 2), Xf.Id); return CosmeticModels.Finish(g, light); }

        static float Lip(float x) { return -.090f + x * x * 1.6f; }
        /// <summary>Moves the chin and lower lip down. open runs from 0 to 1.</summary>
        public static Vector3 Jaw(Vector3 p, float open)
        {
            float x = Mathf.Abs(p.x), y = Lip(Mathf.Min(x, .046f)), split = St(y + .0022f, y - .0026f, p.y), soft = St(y + .012f, y - .050f, p.y), w = (split + (soft - split) * St(.034f, .058f, x)) * St(.015f, .085f, p.z) * St(.120f, .070f, x);
            float a = 19f * .0174533f * open * w, s = Mathf.Sin(a), c = Mathf.Cos(a); Vector3 q = p - new Vector3(0, -.040f, .010f); return new Vector3(p.x, -.040f + q.y * c - q.z * s, .010f + q.y * s + q.z * c);
        }

        public static MeshBuf Head(float light)
        {
            Vector3 eye = V(.046f, .019f, .134f);
            return Sculpt(p =>
            {
                Vector3 m = Clay.Mir(p); float fuzz = .0085f * (Clay.F(p * 55) - .5f), d = Clay.Egg(p, V(0, .012f, -.012f), .146f, .156f, .148f); d = Clay.U(d, Clay.Egg(p, V(0, .098f, -.055f), .072f, .074f, .098f), .05f); d = Clay.U(d, Clay.Egg(m, V(.060f, -.080f, .048f), .072f, .076f, .078f), .04f) + fuzz * (1 - St(.05f, .10f, p.z));
                d = Clay.U(d, Clay.Egg(p, V(0, -.072f, .108f), .080f, .056f, .058f), .035f); d = Clay.U(d, Clay.Limb(m, V(0, .060f, .126f), V(.088f, .050f, .096f), .020f, .018f), .030f); d = Clay.Cut(d, Clay.Ball(m, eye + V(0, 0, .012f), .0195f), .012f);
                d = Clay.U(d, Clay.Egg(p, V(0, -.028f, .150f), .026f, .014f, .014f), .020f); d = Clay.Cut(d, Clay.Egg(m, V(.0125f, -.030f, .1655f), .0062f, .0042f, .0055f), .004f); d = Clay.Cut(d, Clay.Box(p, V(0, Lip(p.x), .150f), .044f, .0052f, .044f, .004f), .003f);
                float ear = Clay.Cut(Clay.Egg(m, V(.151f, .008f, -.008f), .015f, .035f, .027f), Clay.Egg(m, V(.166f, .008f, .002f), .012f, .022f, .016f), .006f); return Clay.U(d, ear, .010f);
            }, (p, n) =>
            {
                Vector3 m = Clay.Mir(p); bool ear = m.x > .150f; float fx = p.x / .108f, fy = (p.y + .036f) / .108f, face = St(.040f, .070f, p.z) * St(1.10f, .90f, Mathf.Sqrt(fx * fx + fy * fy) + .06f * (Clay.F(p * 70) - .5f)); if (ear) face = 1;
                float gap = Mathf.Abs(p.y - Lip(p.x)); if (gap < .0062f && Mathf.Abs(p.x) < .046f && p.z > .10f) return K(.15f, .07f, .075f, Felt); Vector4 c = Skin * (.90f + .20f * Clay.F(p * 24)); return Blend(Hair(p), c, face);
            }, V(-.18f, -.18f, -.18f), V(.18f, .19f, .195f), .0080f, light, g =>
            {   // small, dark, friendly eyes with one bright dot
                foreach (float e in new[] { -1f, 1f }) { Xf q = Xf.Id.At(e * eye.x, eye.y, eye.z, e * 8, 0); g.Ball("Cos", q, .0165f, .0175f, .0140f, K(.055f, .038f, .035f, Lens), 16, false); g.Ball("Cos", q.At(-.0050f * e + .0010f, .0068f, .0122f), .0036f, .0036f, .0018f, K(1, 1, 1, Lens, 1.2f), 8, false); }
            });
        }
        public static MeshBuf Torso(float light)
        {
            Func<Vector3, float> bare = p => { float x = p.x / .128f, y = (p.y + .405f) / .185f; return St(.02f, .05f, p.z) * St(1.12f, .90f, Mathf.Sqrt(x * x + y * y) + .05f * (Clay.F(p * 60) - .5f)); };
            return Sculpt(p =>
            {
                Vector3 m = Clay.Mir(p); float d = Clay.Egg(p, V(0, -.400f, -.035f), .180f, .215f, .135f); d = Clay.U(d, Clay.Limb(p, V(0, -.09f, -.035f), V(0, -.24f, -.035f), .090f, .110f), .06f); d = Clay.U(d, Clay.Egg(m, V(.142f, -.240f, -.025f), .088f, .084f, .088f), .06f); d = Clay.U(d, Clay.Egg(m, V(.056f, -.290f, .058f), .066f, .052f, .038f), .035f); d = Clay.U(d, Clay.Egg(p, V(0, -.450f, .030f), .125f, .120f, .092f), .05f); d += .017f * (Clay.F(p * 36) - .5f) * (1 - bare(p));
                d = Clay.Cut(d, Clay.Ball(p, V(0, -.462f, .126f), .0065f), .006f); return Mathf.Max(d, -.598f - p.y);
            }, (p, n) => Blend(Hair(p), Skin * (.90f + .20f * Clay.F(p * 22)), bare(p)), V(-.27f, -.63f, -.20f), V(.27f, -.05f, .16f), .0145f, light);
        }
        /// <summary>Arm piece pointing along +z, .4 long.</summary>
        public static MeshBuf Arm(bool lower, float light)
        { return Sculpt(p => { float d = lower ? Clay.U(Clay.Limb(p, V(0, 0, 0), V(0, 0, .40f), .050f, .038f), Clay.Egg(p, V(0, 0, .14f), .062f, .060f, .13f), .04f) : Clay.U(Clay.Limb(p, V(0, 0, 0), V(0, 0, .40f), .070f, .050f), Clay.Egg(p, V(0, .010f, .19f), .070f, .068f, .14f), .04f); return d + .016f * (Clay.F(p * 38) - .5f); }, (p, n) => Hair(p), V(-.115f, -.115f, -.115f), V(.115f, .115f, .50f), .0140f, light); }
        /// <summary>A paw with furry back, leathery palm, knuckles and nails. Fingers point along +z.</summary>
        public static MeshBuf Paw(bool left, float light)
        {
            float s = left ? 1 : -1; float[] tip = { .062f, .056f, .038f };
            return Sculpt(p =>
            {
                float d = Clay.U(Clay.Egg(p, V(0, 0, -.03f), .052f, .031f, .058f), Clay.Egg(p, V(0, .003f, -.092f), .042f, .036f, .050f), .03f); d += p.y > -.008f && p.z < -.004f ? .006f * (Clay.F(p * 85) - .5f) : 0;
                for (int i = 0; i < 3; i++) { float x = (i - 1) * .033f; Vector3 a = V(x, .001f, .004f), b = V(x * 1.17f, -.004f, tip[i]); float f = Clay.Limb(p, a, b, .0148f, .0132f), k = p.z - Mathf.Lerp(.014f, tip[i], .42f); if (p.y > 0) f -= .0022f * Clay.Bump(k, .008f); else f += .0016f * Clay.Bump(k, .003f); f = Clay.U(f, Clay.Egg(p, V(b.x, b.y + .0082f, b.z + .0040f), .0084f, .0036f, .0092f), .0025f); d = Clay.U(d, f, .0075f); }
                float t = Clay.Limb(p, V(s * .034f, -.004f, -.032f), V(s * .069f, -.008f, .008f), .0175f, .0148f); t = Clay.U(t, Clay.Egg(p, V(s * .073f, .0015f, .013f), .0085f, .0038f, .0088f), .0025f); d = Clay.U(d, t, .012f); d = Clay.Cut(d, Clay.Limb(p, V(-.034f, -.0335f, -.018f), V(.034f, -.0335f, -.024f), .0035f, .0035f), .005f); return d;
            }, (p, n) =>
            {
                for (int i = 0; i < 4; i++) { Vector3 q = i < 3 ? V((i - 1) * .033f * 1.17f, .0060f, tip[i] + .0045f) : V(s * .073f, .0025f, .0135f); Vector3 e = p - q; if (n.y > .35f && e.x * e.x / .000075f + e.z * e.z / .000085f < 1 && p.y > q.y - .003f) return K(.13f, .10f, .11f, Felt); }
                float hair = St(-.012f, .002f, p.y) * St(.014f, -.004f, p.z + .003f * Mathf.Sin(p.x * 300)) * St(.062f, .050f, Mathf.Abs(p.x)); hair = Mathf.Max(hair, St(-.078f, -.092f, p.z)); Vector4 sk = Skin * (.80f + .36f * Clay.F(p * 60)); sk.w = Skin.w; return Blend(sk, Hair(p), hair);
            }, V(-.095f, -.045f, -.150f), V(.095f, .050f, .085f), .0056f, light);
        }
    }
}
