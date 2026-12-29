using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// Draws a flat touch screen out of boxes and pixel lettering. Everything is one shape with a different roundness,
    /// so the whole screen is a single draw call. Sizes are in millimetres from the middle of the screen, y up.
    /// </summary>
    public class SleekUi
    {
        public enum Side { Left, Middle, Right }
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector4> shape = new List<Vector4>(), style = new List<Vector4>(), low = new List<Vector4>();
        public readonly List<Color> top = new List<Color>();
        public readonly List<int> t = new List<int>();

        public void Clear() { v.Clear(); shape.Clear(); style.Clear(); low.Clear(); top.Clear(); t.Clear(); }

        /// <summary>blur above 0 makes a soft glow, border above 0 draws only the outline.</summary>
        public void Box(float x, float y, float w, float h, float round, Color a, Color b, float blur = 0, float border = 0, float angle = 0)
        {
            float hw = w * .5f, hh = h * .5f, pad = blur * 1.2f + 2.5f, c = Mathf.Cos(angle), s = Mathf.Sin(angle); round = Mathf.Min(round, Mathf.Min(hw, hh)); int n = v.Count;
            for (int i = 0; i < 4; i++)
            {
                float lx = (i == 0 || i == 3 ? -1 : 1) * (hw + pad), ly = (i < 2 ? -1 : 1) * (hh + pad);
                v.Add(new Vector3((x + lx * c - ly * s) * .001f, (y + lx * s + ly * c) * .001f, 0)); shape.Add(new Vector4(lx, ly, hw, hh)); style.Add(new Vector4(round, blur, border, 0)); top.Add(a); low.Add(new Vector4(b.r, b.g, b.b, b.a));
            }
            t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n); t.Add(n + 3); t.Add(n + 2);
        }
        public void Box(float x, float y, float w, float h, float round, Color a) { Box(x, y, w, h, round, a, a); }
        public void Line(float x0, float y0, float x1, float y1, float thick, Color a)
        { float dx = x1 - x0, dy = y1 - y0, l = Mathf.Sqrt(dx * dx + dy * dy); Box((x0 + x1) * .5f, (y0 + y1) * .5f, l + thick, thick, thick * .5f, a, a, 0, 0, Mathf.Atan2(dy, dx)); }

        /// <summary>Chunky pixel lettering. dot is the size of one pixel; it shrinks to fit maxW.</summary>
        public void Pixels(string s, float x, float y, float dot, Color c, Side side = Side.Left, float maxW = 9999)
        {
            float w = (s.Length * (PixelFont.W + 1) - 1) * dot; if (w > maxW) { dot *= maxW / w; w = maxW; } float x0 = side == Side.Left ? x : side == Side.Middle ? x - w * .5f : x - w;
            for (int i = 0; i < s.Length; i++) for (int r = 0; r < PixelFont.H; r++)
                for (int k = 0; k < PixelFont.W; k++)
                {
                    if (!PixelFont.On(s[i], k, r)) continue; int e = k; while (e + 1 < PixelFont.W && PixelFont.On(s[i], e + 1, r)) e++;
                    Box(x0 + (i * (PixelFont.W + 1) + (k + e + 1) * .5f) * dot, y + ((PixelFont.H - 1) * .5f - r) * dot, (e - k + 1) * dot, dot, 0, c); k = e;
                }
        }

        public void Send(Mesh m) { m.Clear(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetColors(top); m.SetUVs(0, shape); m.SetUVs(1, style); m.SetUVs(2, low); m.SetTriangles(t, 0); m.RecalculateBounds(); }
    }
}
