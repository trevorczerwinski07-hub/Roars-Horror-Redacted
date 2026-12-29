using System;
using UnityEngine;

namespace Roarilla.Mall
{
    /// <summary>Surfaces for the hidden hallways: painted blockwork as tall as the wall, a worn concrete floor and a board-marked concrete ceiling.</summary>
    public static class ServiceTextures
    {
        const int N = 1024;
        static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1103515245u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float T(float u, float v, int fx, int fy, int s) { float x = u * fx, y = v * fy; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float a = x - ix, b = y - iy; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); int X(int i) { return ((i % fx) + fx) % fx; } int Y(int i) { return ((i % fy) + fy) % fy; } return Mathf.Lerp(Mathf.Lerp(H(X(ix), Y(iy), s), H(X(ix + 1), Y(iy), s), a), Mathf.Lerp(H(X(ix), Y(iy + 1), s), H(X(ix + 1), Y(iy + 1), s), a), b); }
        static float F(float u, float v, int f, int s) { return T(u, v, f, f, s) * .53f + T(u, v, f * 2, f * 2, s + 1) * .27f + T(u, v, f * 5, f * 5, s + 2) * .20f; }
        static float St(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static Vector3 V(float r, float g, float b) { return new Vector3(r, g, b); }
        /// <summary>col gives the colour, high gives the height; light from above picks out the edges.</summary>
        static MallTextures.Tex Bake(Func<float, float, float> high, Func<float, float, Vector3> col, float relief)
        {
            var h = new float[N * N]; System.Threading.Tasks.Parallel.For(0, N, y => { for (int x = 0; x < N; x++) h[y * N + x] = high(x / (float)N, y / (float)N); }); var t = new MallTextures.Tex { size = N, px = new Color32[N * N] };
            System.Threading.Tasks.Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { float up = h[((y + 1) % N) * N + x] - h[((y + N - 1) % N) * N + x], side = h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N], k = Mathf.Clamp(1 - up * relief - side * relief * .4f, .45f, 1.6f); Vector3 c = col(x / (float)N, y / (float)N) * k; byte B(float q) { return (byte)(Mathf.Clamp01(q) * 255); } t.px[y * N + x] = new Color32(B(c.x), B(c.y), B(c.z), 255); } }); return t;
        }

        // ---- wall: one tile is 2.7 m square, so up and down it is exactly one wall
        static void Block(float u, float v, out float edge, out int id) { const int cols = 7, rows = 14; float y = v * rows; int r = (int)y; float x = u * cols + (r % 2) * .5f; int c = (int)Math.Floor(x); float fx = x - c, fy = y - r; edge = Mathf.Min(Mathf.Min(fx, 1 - fx) * 386, Mathf.Min(fy, 1 - fy) * 193); id = ((c % cols) + cols) % cols * 31 + r; }
        /// <summary>How chipped the paint is: worst low down, along the joints and under the leaks.</summary>
        static float Chip(float u, float v, float edge) { return F(u, v, 5, 40) + .30f * (T(u, v, 90, 90, 44) - .5f) + .10f * St(.40f, 0, v) + .10f * St(14, 0, edge) - .74f; }
        static float WallHigh(float u, float v) { float e; int id; Block(u, v, out e, out id); float chip = St(-.004f, .012f, Chip(u, v, e)); return .9f * St(1.5f, 6.5f, e) + .16f * F(u, v, 60, 3) + .10f * H(id, 3, 5) - .30f * chip - .25f * St(.76f, .86f, T(u, v, 150, 150, 9)); }
        static Vector3 WallCol(float u, float v)
        {
            float e; int id; Block(u, v, out e, out id); float tone = .93f + .12f * H(id, 1, 7), wob = .0022f * Mathf.Sin(u * 6.2831853f * 5) + .003f * (T(u, v, 40, 40, 12) - .5f), q = v + wob; Vector3 c = q < .430f ? V(.235f, .295f, .255f) : q < .446f ? V(.115f, .108f, .100f) : V(.610f, .575f, .480f); c *= tone * (.86f + .26f * F(u, v, 6, 20)); c *= Mathf.Lerp(.60f, 1, St(.5f, 5.5f, e));
            // yellowing near the top, damp creeping up from the floor, scuffs where trolleys have hit it
            c = Vector3.Scale(c, Vector3.Lerp(V(1, 1, 1), V(.80f, .72f, .54f), .75f * St(.70f, 1.0f, v + .16f * (F(u, v, 5, 60) - .5f)))); float damp = St(.24f, .02f, v + .20f * (F(u, v, 6, 70) - .5f)); c *= 1 - .58f * damp; c = Vector3.Lerp(c, V(.16f, .19f, .12f), .35f * damp * St(.45f, .65f, F(u, v, 14, 77))); float scuff = St(.72f, .80f, T(u, v, 5, 260, 80)) * St(.62f, .74f, T(u, v, 9, 7, 81)) * St(.10f, .16f, v) * St(.42f, .34f, v); c = Vector3.Lerp(c, V(.10f, .10f, .10f), .55f * scuff);
            // leaks running down from the ceiling
            float run = St(.66f, .84f, T(u, v, 30, 2, 90) * .75f + .25f * T(u, v, 110, 3, 91)) * St(.25f + .6f * T(u, 0, 24, 1, 93), 1.0f, v); c = Vector3.Lerp(c, Vector3.Scale(c, V(.50f, .36f, .24f)), .85f * run);
            float chip = Chip(u, v, e); if (chip > -.012f) { Vector3 bare = V(.385f, .370f, .345f) * (.72f + .5f * F(u, v, 70, 30)) * Mathf.Lerp(.55f, 1, St(.5f, 5, e)); bare *= 1 - .4f * damp; c = Vector3.Lerp(Vector3.Lerp(c, c * .62f, St(-.012f, .000f, chip)), bare, St(.000f, .008f, chip)); } return c;
        }
        public static MallTextures.Tex Wall() { return Bake(WallHigh, WallCol, .85f); }

        // ---- floor: u runs across the hallway, one tile is 2.1 m
        static float Crack(float u, float v) { float a = Mathf.Abs(F(u, v, 3, 5) - .5f), b = Mathf.Abs(F(u, v, 4, 15) - .47f); return Mathf.Min(a, b + .004f) + .010f * T(u, v, 60, 60, 8); }
        static float FloorHigh(float u, float v) { return .35f * F(u, v, 50, 3) + .5f * St(.004f, .010f, Crack(u, v)) + .9f * St(.0f, .005f, Mathf.Min(v, 1 - v)) - .4f * St(.74f, .84f, T(u, v, 120, 120, 9)); }
        static Vector3 FloorCol(float u, float v)
        {
            float worn = St(.12f, .34f, u) * St(.88f, .66f, u); Vector3 c = Vector3.Lerp(V(.275f, .268f, .255f), V(.440f, .425f, .395f), worn * (.55f + .6f * F(u, v, 4, 33))) * (.80f + .36f * F(u, v, 9, 30)); c *= Mathf.Lerp(.45f, 1, St(.003f, .010f, Crack(u, v))); c *= Mathf.Lerp(.42f, 1, St(.0f, .0045f, Mathf.Min(v, 1 - v))); c *= 1 - .60f * St(.13f, 0, Mathf.Min(u, 1 - u) + .06f * (F(u, v, 8, 50) - .5f));
            // what is left of a painted line down each side
            float line = Mathf.Min(Mathf.Abs(u - .135f), Mathf.Abs(u - .865f)); if (line < .015f) c = Vector3.Lerp(c, V(.52f, .43f, .15f) * (.7f + .4f * F(u, v, 40, 61)), .85f * St(.42f, .56f, F(u, v, 11, 60)));
            float oil = St(.66f, .78f, F(u, v, 3, 70)); c = Vector3.Lerp(c, c * .42f, oil); float drag = St(.78f, .86f, T(u, v, 200, 4, 71)) * worn; return Vector3.Lerp(c, c * .70f, drag);
        }
        public static MallTextures.Tex Floor() { return Bake(FloorHigh, FloorCol, .9f); }

        // ---- ceiling: concrete poured against planks
        static float CeilHigh(float u, float v) { float y = v * 10, f = y - (int)y; return .10f * H((int)y, 1, 2) + .6f * St(0, .03f, Mathf.Min(f, 1 - f)) + .25f * T(u, v, 4, 160, 3) + .2f * F(u, v, 40, 4) - .5f * St(.78f, .86f, T(u, v, 70, 70, 9)); }
        static Vector3 CeilCol(float u, float v) { float y = v * 10; Vector3 c = V(.400f, .388f, .362f) * (.84f + .22f * H((int)y, 7, 2)) * (.82f + .34f * F(u, v, 7, 20)); float wet = St(.60f, .74f, F(u, v, 3, 30)), rim = St(.05f, 0, Mathf.Abs(F(u, v, 3, 30) - .61f)); c = Vector3.Lerp(c, Vector3.Scale(c, V(.50f, .42f, .32f)), .8f * wet); return Vector3.Lerp(c, V(.52f, .47f, .38f), .25f * rim); }
        public static MallTextures.Tex Ceil() { return Bake(CeilHigh, CeilCol, .8f); }
    }
}
