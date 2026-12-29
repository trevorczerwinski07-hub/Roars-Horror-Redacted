using UnityEngine;

namespace Roarilla
{
    /// <summary>What the monsters share: chase music that gets louder as they get closer, and making sure only one of them can take you at a time.</summary>
    public static class Hunted
    {
        /// <summary>True while a monster has hold of you.</summary>
        public static bool Taken;
        static readonly float[] loud = new float[4];
        /// <summary>How much chase music is playing, 0 to 1. Other music makes way for it.</summary>
        public static float Music { get { float m = 0; foreach (float l in loud) m = Mathf.Max(m, l); return m; } }
        public static void Say(int who, float amount) { loud[who] = amount; }
        public static void Clear(int who) { loud[who] = 0; Taken = false; }

        static readonly int Fear = Shader.PropertyToID("_RoarillaFear"); static readonly Vector4[] fuzz = new Vector4[4];
        /// <summary>Darkness and static over the view, shared by everything that uses it: the strongest wins. x = dark, y = static, w = blackout.</summary>
        public static void Static(int who, Renderer screen, Vector4 v)
        {
            fuzz[who] = v; Vector4 m = Vector4.zero; foreach (Vector4 f in fuzz) m = Vector4.Max(m, f); bool on = m.x > .004f || m.y > .004f || m.w > .004f; if (screen != null && screen.enabled != on) screen.enabled = on; Shader.SetGlobalVector(Fear, m);
        }

        /// <summary>Full volume when it is on top of you, fading to nothing at reach.</summary>
        public static AudioSource Speaker(string name, Transform at, AudioClip clip, float reach)
        {
            var g = new GameObject(name); g.transform.SetParent(at, false); var a = g.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 1; a.dopplerLevel = 0; a.spread = 140; a.priority = 0; a.minDistance = 1; a.maxDistance = reach; a.rolloffMode = AudioRolloffMode.Custom;
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(.20f, 1, 0, -.4f), new Keyframe(.55f, .52f, -1.5f, -1.5f), new Keyframe(1, 0, -.3f, 0))); return a;
        }
        public static void Play(AudioSource a, float tension, float volume, bool heard)
        {
            if (a == null || a.clip == null) return; if (tension > .001f && heard && !a.isPlaying) { a.time = 0; a.Play(); } else if ((tension <= .001f || !heard) && a.isPlaying) a.Stop(); a.volume = Mathf.Clamp01(tension * tension * volume);
        }
    }
}
