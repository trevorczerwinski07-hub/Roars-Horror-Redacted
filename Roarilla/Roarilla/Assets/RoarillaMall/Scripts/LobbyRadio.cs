using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// The radio by the tent. The round button is green while the music can be heard and red while it is muted.
    /// The song keeps going while muted, like a real radio. How far it reaches is Max Distance on the Audio Source.
    /// </summary>
    public class LobbyRadio : MonoBehaviour
    {
        public GorillaRig player; public AudioSource speaker; public MeshFilter button; public Mesh green, red;
        readonly bool[] down = new bool[2]; float push; Vector3 rest;

        public bool Muted { get { return speaker.mute; } }

        void Start() { rest = button.transform.localPosition; Show(); }

        void Update()
        {
            push = Mathf.MoveTowards(push, 0, Time.deltaTime * 5); button.transform.localPosition = rest + button.transform.localRotation * new Vector3(0, 0, .011f * push);
            if (player == null || !player.InHeadset) return;
            Touch(0, player.LeftPos); Touch(1, player.RightPos);
        }

        void Touch(int hand, Vector3 at)
        {
            Vector3 p = button.transform.InverseTransformPoint(at); float side = Mathf.Sqrt(p.x * p.x + p.y * p.y); bool near = side < .085f && p.z > -.115f && p.z < .08f;
            if (!near) { down[hand] = false; return; }         // take your hand away before the next press counts
            if (down[hand] || side > .070f || p.z < -.090f) return;
            down[hand] = true; Press(); player.Buzz(hand == 0, .5f, .05f);
        }

        /// <summary>Lets you click the button with the mouse when testing without a headset.</summary>
        public void ClickRay(Ray r) { Vector3 to = button.transform.position - r.origin; float along = Vector3.Dot(to, r.direction); if (along > 0 && along < 5 && (to - r.direction * along).magnitude < .045f) Press(); }

        public void Press() { speaker.mute = !speaker.mute; push = 1; Show(); }
        void Show() { button.sharedMesh = speaker.mute ? red : green; }
    }
}
