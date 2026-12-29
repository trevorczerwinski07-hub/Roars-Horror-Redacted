using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// Background music for Cinema 6. Lights on: an old song echoing round the building. Lights out: something worse.
    /// In the wrecked cinema underneath you always hear that second song, muffled, as if it were playing upstairs.
    /// </summary>
    public class CinemaMusic : MonoBehaviour
    {
        public GorillaRig player; public CinemaPower power; public AudioClip lightsOn, lightsOff, fromBelow;
        [Range(0, 1)] public float onVolume = .50f, offVolume = .42f, belowVolume = .26f;
        [Tooltip("The front doors. The music fades out over this many metres into the mall")] public float doors = -44; public float spill = 9;
        AudioSource on, off, below; float inside, deep, lit = 1, duck;

        void Start() { on = Make(lightsOn, "Lights on"); off = Make(lightsOff, "Lights off"); below = Make(fromBelow, "From below"); }
        AudioSource Make(AudioClip c, string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 60; return a; }

        void Update()
        {
            if (player == null) return; float dt = Time.deltaTime; Vector3 p = player.head.position; bool dark = power != null && power.LightsOut;
            float near = p.y > 4.2f && p.x > doors ? 0 : Mathf.Clamp01(1 - (p.x - doors) / spill) * (Mathf.Abs(p.z) < 7 || p.x < doors - .3f ? 1 : 0), down = Mathf.Clamp01((-2.2f - p.y) / 7f);
            inside = Mathf.MoveTowards(inside, near, dt * 1.5f); deep = Mathf.MoveTowards(deep, down, dt); lit = Mathf.MoveTowards(lit, dark ? 0 : 1, dt * (dark ? 1.2f : .35f)); duck = Mathf.MoveTowards(duck, Hunted.Music, dt * 1.5f); float room = 1 - .9f * duck;
            // the record drags to a stop when the power goes
            on.pitch = Mathf.Lerp(.55f, 1, Mathf.Clamp01(lit * 1.6f)); Set(on, inside * (1 - deep) * lit * onVolume * room, true); Set(off, inside * (1 - deep) * (1 - lit) * offVolume * room, dark); Set(below, inside * deep * belowVolume * room, true);
        }
        static void Set(AudioSource a, float v, bool wanted) { if (a.clip == null) return; if (v > .002f && !a.isPlaying) a.Play(); else if (v <= .002f && a.isPlaying) { if (wanted) a.Pause(); else a.Stop(); } a.volume = v; }
    }
}
