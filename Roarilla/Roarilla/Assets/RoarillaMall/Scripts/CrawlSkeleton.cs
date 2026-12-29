using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The crawler's bones. Every bone sits unrotated at its rest position in the sculpted pose: standing on hands and feet at the origin, looking along +z.
    /// Left is -x. The model builder and the animation both read this, so they always agree.
    /// </summary>
    public static class CrawlSkeleton
    {
        public const int Pelvis = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, Jaw = 5, EyeL = 6, EyeR = 7, ArmL = 8, ForeL = 9, HandL = 10, FingersL = 11, ArmR = 12, ForeR = 13, HandR = 14, FingersR = 15,
            ThighL = 16, ShinL = 17, FootL = 18, ThighR = 19, ShinR = 20, FootR = 21, HairL = 22, HairR = 23, HairB = 24, Count = 25;
        public static readonly string[] Names = { "Pelvis", "Spine", "Chest", "Neck", "Head", "Jaw", "Eye L", "Eye R", "Upper Arm L", "Forearm L", "Hand L", "Fingers L", "Upper Arm R", "Forearm R", "Hand R", "Fingers R", "Thigh L", "Shin L", "Foot L", "Thigh R", "Shin R", "Foot R", "Hair L", "Hair R", "Hair Back" };

        /// <summary>Middle of the face, level with the eyes. The head is sculpted around this point.</summary>
        public static readonly Vector3 Face = new Vector3(0, .715f, .230f);
        public static readonly Vector3 Shoulder = new Vector3(.185f, .565f, .060f), Elbow = new Vector3(.335f, .335f, .010f), Wrist = new Vector3(.240f, .072f, .165f), Knuckles = new Vector3(.232f, .046f, .250f),
            Hip = new Vector3(.100f, .470f, -.500f), Knee = new Vector3(.300f, .350f, -.300f), Ankle = new Vector3(.245f, .105f, -.600f);
        public static readonly Vector3[] Rest = {
            new Vector3(0, .490f, -.480f), new Vector3(0, .530f, -.270f), new Vector3(0, .545f, -.060f), new Vector3(0, .585f, .095f), new Vector3(0, .672f, .195f), Face + new Vector3(0, -.052f, .012f), Face + new Vector3(-.045f, 0, .0555f), Face + new Vector3(.045f, .004f, .0555f),
            L(Shoulder), L(Elbow), L(Wrist), L(Knuckles), Shoulder, Elbow, Wrist, Knuckles, L(Hip), L(Knee), L(Ankle), Hip, Knee, Ankle,
            Face + new Vector3(-.105f, -.040f, -.050f), Face + new Vector3(.105f, -.040f, -.050f), Face + new Vector3(0, .030f, -.115f) };
        static Vector3 L(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }
    }
}
