using UnityEngine;

namespace Roarilla
{
    /// <summary>Small rotation helpers.</summary>
    public static class Turn
    {
        const float H = .0174532925f * .5f;
        public static Quaternion X(float deg) { return new Quaternion(Mathf.Sin(deg * H), 0, 0, Mathf.Cos(deg * H)); }
        public static Quaternion Y(float deg) { return new Quaternion(0, Mathf.Sin(deg * H), 0, Mathf.Cos(deg * H)); }
        public static Quaternion Z(float deg) { return new Quaternion(0, 0, Mathf.Sin(deg * H), Mathf.Cos(deg * H)); }
        public static Quaternion Undo(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        public static Quaternion Blend(Quaternion a, Quaternion b, float t)
        { float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -1 : 1, x = a.x + (b.x * s - a.x) * t, y = a.y + (b.y * s - a.y) * t, z = a.z + (b.z * s - a.z) * t, w = a.w + (b.w * s - a.w) * t, l = 1 / Mathf.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x * l, y * l, z * l, w * l); }
        /// <summary>Points z along f with y as close to up as it can be.</summary>
        public static Quaternion Face(Vector3 f, Vector3 up)
        {
            f = f.normalized; Vector3 r = Vector3.Cross(up, f); if (r.sqrMagnitude < 1e-8f) r = Vector3.Cross(Mathf.Abs(f.y) > .9f ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0), f); r = r.normalized; Vector3 u = Vector3.Cross(f, r); float t = r.x + u.y + f.z, s;
            if (t > 0) { s = Mathf.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, .25f * s); }
            if (r.x > u.y && r.x > f.z) { s = Mathf.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(.25f * s, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { s = Mathf.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((u.x + r.y) / s, .25f * s, (f.y + u.z) / s, (f.x - r.z) / s); }
            s = Mathf.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, .25f * s, (r.y - u.x) / s);
        }
        public static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z) * 57.29578f; }
        /// <summary>Shortest way from a to b in degrees.</summary>
        public static float Gap(float a, float b) { float d = Mathf.Repeat(b - a + 180, 360) - 180; return d; }
        public static float Soft(float rate, float dt) { return 1 - Mathf.Exp(-rate * dt); }
    }
}
