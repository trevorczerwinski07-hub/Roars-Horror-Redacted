using UnityEngine;

namespace Roarilla
{
    /// <summary>The tall man's bones. Every bone sits unrotated in the sculpted pose: standing at the origin, arms a little out, looking along +z. Left is -x.</summary>
    public static class RunSkeleton
    {
        public const int Pelvis = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, EyeL = 5, EyeR = 6, ArmL = 7, ForeL = 8, HandL = 9, FingersL = 10, ArmR = 11, ForeR = 12, HandR = 13, FingersR = 14,
            ThighL = 15, ShinL = 16, FootL = 17, ToeL = 18, ThighR = 19, ShinR = 20, FootR = 21, ToeR = 22, TailL = 23, TailR = 24, Count = 25;
        public static readonly string[] Names = { "Pelvis", "Spine", "Chest", "Neck", "Head", "Eye L", "Eye R", "Upper Arm L", "Forearm L", "Hand L", "Fingers L", "Upper Arm R", "Forearm R", "Hand R", "Fingers R", "Thigh L", "Shin L", "Foot L", "Toes L", "Thigh R", "Shin R", "Foot R", "Toes R", "Coat L", "Coat R" };
        /// <summary>Middle of the face, level with the eyes.</summary>
        public static readonly Vector3 Face = new Vector3(0, 1.750f, .045f);
        public static readonly Vector3 Shoulder = new Vector3(.224f, 1.496f, -.015f), Elbow = new Vector3(.352f, 1.192f, -.030f), Wrist = new Vector3(.442f, .892f, .015f), Knuckles = new Vector3(.462f, .810f, .020f), Hip = new Vector3(.104f, .985f, 0), Knee = new Vector3(.112f, .530f, .030f), Ankle = new Vector3(.114f, .090f, -.020f), Ball = new Vector3(.118f, .022f, .105f);
        public static readonly Vector3[] Rest = {
            new Vector3(0, 1.000f, 0), new Vector3(0, 1.140f, -.005f), new Vector3(0, 1.330f, -.015f), new Vector3(0, 1.545f, -.015f), new Vector3(0, 1.655f, .005f), Face + new Vector3(-.0345f, 0, .0640f), Face + new Vector3(.0345f, 0, .0640f),
            L(Shoulder), L(Elbow), L(Wrist), L(Knuckles), Shoulder, Elbow, Wrist, Knuckles, L(Hip), L(Knee), L(Ankle), L(Ball), Hip, Knee, Ankle, Ball, new Vector3(-.090f, 1.000f, -.080f), new Vector3(.090f, 1.000f, -.080f) };
        /// <summary>The counter worker: the same bones, but his eyes are further apart.</summary>
        public static readonly Vector3[] Worker = MakeWorker(); static Vector3[] MakeWorker() { var r = (Vector3[])Rest.Clone(); r[EyeL] = Face + new Vector3(-.047f, 0, .0540f); r[EyeR] = Face + new Vector3(.047f, 0, .0540f); return r; }
        static Vector3 L(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }
    }
}
