using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// Your reflection in the dressing room mirror: it copies your head and hands and wears whatever you have on.
    /// It is one light model behind the glass, because a real mirror would draw the whole mall twice.
    /// This object sits on the glass with its z pointing into the mirror.
    /// </summary>
    public class MirrorGorilla : MonoBehaviour
    {
        public GorillaRig player; public CosmeticShop shop;
        [Header("Filled in by the mall builder")]
        public Transform body;                         // flipped, so left stays left
        public Transform head, torso; public Transform[] upperArms, foreArms, hands; public MeshFilter wornHead, wornFace, wornNeck; public MeshFilter[] wornHands;
        [Tooltip("How far back you can stand and still see yourself")] public float reach = 4.1f;
        [Tooltip("How long the arm models are")] public float armModel = .4f;

        static readonly Vector3 Eyes = new Vector3(0, .020f, .115f);
        float yaw; bool shown = true;

        void OnEnable() { Locker.Changed += Dress; }
        void OnDisable() { Locker.Changed -= Dress; }
        void Start() { Dress(); }

        void Dress()
        {
            if (shop == null || shop.items == null) return;
            wornHead.sharedMesh = Find(CosmeticSlot.Head, false); wornFace.sharedMesh = Find(CosmeticSlot.Face, false); wornNeck.sharedMesh = Find(CosmeticSlot.Neck, false);
            for (int i = 0; i < 2; i++) wornHands[i].sharedMesh = Find(CosmeticSlot.Hands, i == 1);
        }
        Mesh Find(CosmeticSlot s, bool right) { string id = Locker.Worn(s); if (id.Length > 0) foreach (Cosmetic c in shop.items) if (c.id == id && c.slot == s) return right && c.rightMesh != null ? c.rightMesh : c.mesh; return null; }

        void LateUpdate()
        {
            if (player == null) return;
            Vector3 eye = transform.InverseTransformPoint(player.head.position); bool see = eye.z < -.12f && eye.z > -reach && Mathf.Abs(eye.x) < 2.2f;
            if (see != shown) { shown = see; body.gameObject.SetActive(see); } if (!see) return;
            Quaternion back = Quaternion.Inverse(transform.rotation), look = back * player.head.rotation; Vector3 mid = eye - look * Eyes;
            Vector3 ahead = look * Vector3.forward; if (ahead.x * ahead.x + ahead.z * ahead.z > .06f) { float to = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg; yaw = Mathf.LerpAngle(yaw, to, 1 - Mathf.Exp(-9 * Time.deltaTime)); }
            Quaternion turn = Quaternion.Euler(0, yaw, 0); head.localPosition = mid; head.localRotation = look; torso.localPosition = mid; torso.localRotation = turn;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1; Transform h = i == 0 ? player.leftHand : player.rightHand; Vector3 to = player.InHeadset ? transform.InverseTransformPoint(h.position) : mid + turn * new Vector3(s * .30f, -.46f, .16f); Quaternion r = player.InHeadset ? back * h.rotation : turn * Quaternion.Euler(18, 0, 0);
                hands[i].localPosition = to; hands[i].localRotation = r;
                Vector3 from = mid + turn * new Vector3(s * .185f, -.235f, -.02f), wrist = to - r * new Vector3(0, 0, .10f), d = wrist - from; float len = Mathf.Max(d.magnitude, .02f), bone = Mathf.Max(.27f, len * .52f);
                Vector3 pole = turn * new Vector3(s * .80f, -.30f, -.55f), dir = d / len; pole -= dir * Vector3.Dot(pole, dir); pole = pole.sqrMagnitude > 1e-4f ? pole.normalized : Vector3.up; Vector3 elbow = (from + wrist) * .5f + pole * Mathf.Sqrt(Mathf.Max(0, bone * bone - len * len * .25f));
                Limb(upperArms[i], from, elbow); Limb(foreArms[i], elbow, wrist);
            }
        }
        void Limb(Transform t, Vector3 a, Vector3 b) { Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) return; t.localPosition = a; t.localRotation = Quaternion.LookRotation(d, Mathf.Abs(d.y) > l * .98f ? Vector3.forward : Vector3.up); t.localScale = new Vector3(1, 1, l / armModel); }
    }
}
