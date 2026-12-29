using UnityEngine;

namespace Roarilla
{
    /// <summary>
    /// Runs the electricity in Cinema 6. Every few minutes the lights upstairs cut out for a while, then stutter back on.
    /// Theaters 1 and 4 still have a projector: now and then it throws one of the pictures onto the screen.
    /// </summary>
    public class CinemaPower : MonoBehaviour
    {
        [Header("Blackouts")]
        [Tooltip("Shortest wait between blackouts, in minutes")] public float shortestWait = 3;
        [Tooltip("Longest wait between blackouts, in minutes")] public float longestWait = 5;
        [Tooltip("Shortest blackout, in seconds")] public float shortestBlackout = 285;
        [Tooltip("Longest blackout, in seconds")] public float longestBlackout = 315;
        [Header("Projectors")]
        [Tooltip("Shortest and longest wait between flickers, in seconds")] public Vector2 flickerWait = new Vector2(12, 40);
        [Tooltip("How bright the pictures get when they flicker")] [Range(0, 1)] public float brightness = .62f;
        [Range(0, 1)] public float volume = .8f;

        public GorillaRig player;
        public Renderer[] screens;
        public Texture2D[] photos;
        public Vector3[] booths;

        /// <summary>True while the lights are out. Monsters can check this later.</summary>
        public bool LightsOut { get; private set; }

        static readonly int Cine = Shader.PropertyToID("_RoarillaCine"), Tex = Shader.PropertyToID("_MainTex");
        const int Rate = 22050; const float Idle = .16f;
        class Projector { public float next, end, swap, level = Idle, want = Idle; public int photo; public AudioSource rattle; }
        Projector[] reels; AudioSource thump; AudioClip off, on; MaterialPropertyBlock block; float change, dark, backOn; bool stutter;

        void Start()
        {
            off = Thump(52, 1.6f, 11); on = Thump(84, .9f, 12); thump = Speaker(transform, 4, 60); block = new MaterialPropertyBlock(); reels = new Projector[screens.Length]; AudioClip run = Rattle();
            for (int i = 0; i < reels.Length; i++)
            {
                var go = new GameObject("Projector " + (i + 1)); go.transform.SetParent(transform, false); go.transform.position = booths[i]; var r = reels[i] = new Projector { next = Time.time + Random.Range(4f, flickerWait.y), photo = i * 3 }; r.rattle = Speaker(go.transform, 1, 15); r.rattle.clip = run; r.rattle.loop = true; r.rattle.volume = 0; r.rattle.Play();
            }
            change = Time.time + Wait();
        }
        float Wait() { return Random.Range(shortestWait, Mathf.Max(shortestWait, longestWait)) * 60; }
        static AudioSource Speaker(Transform t, float near, float far) { var a = t.gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = near; a.maxDistance = far; return a; }

        public void BlackoutNow() { if (!LightsOut) change = Time.time; }
        public void FlickerNow() { foreach (Projector r in reels) r.next = Time.time; }

        void Update()
        {
            float t = Time.time; if (t >= change)
            {
                LightsOut = !LightsOut; change = t + (LightsOut ? Random.Range(shortestBlackout, Mathf.Max(shortestBlackout, longestBlackout)) : Wait()); stutter = !LightsOut; backOn = t;
                // only heard upstairs
                if (player == null || player.head.position.y > -6) thump.PlayOneShot(LightsOut ? off : on, volume);
            }
            // off almost at once; back on with a couple of slow dips
            if (LightsOut) dark = Mathf.MoveTowards(dark, 1, Time.deltaTime * 7);
            else { float want = 0; if (stutter) { float since = t - backOn; if (since < 1.5f) want = Mathf.PerlinNoise(since * 3.2f, 7) > .5f ? .75f : .2f; else stutter = false; } dark = Mathf.MoveTowards(dark, want, Time.deltaTime * 4); }
            float a = 0, b = 0; for (int i = 0; i < reels.Length; i++) { Reel(i, t); if (i == 0) a = reels[i].level; else b = reels[i].level; }
            Shader.SetGlobalVector(Cine, new Vector4(dark, a, b, 0));
        }

        void Reel(int i, float t)
        {
            Projector r = reels[i]; if (LightsOut) { r.want = 0; r.end = 0; r.next = Mathf.Max(r.next, change + 3); }
            else if (t < r.end)
            {   // kept to about two changes a second: unsettling, but not a strobe
                if (t >= r.swap) { r.swap = t + Random.Range(.40f, .95f); bool show = r.want < .3f || Random.value < .55f; r.want = show ? brightness * Random.Range(.6f, 1f) : .05f; if (show) Picture(i, r, Random.Range(1, Mathf.Max(2, photos.Length))); }
            }
            else if (t >= r.next) { r.end = t + Random.Range(1.2f, 4.5f); r.swap = t; r.next = r.end + Random.Range(flickerWait.x, flickerWait.y); }
            else r.want = Idle + .05f * Mathf.PerlinNoise(t * 2.2f, i * 9);
            r.level = Mathf.MoveTowards(r.level, r.want, Time.deltaTime * 6); r.rattle.volume = Mathf.MoveTowards(r.rattle.volume, LightsOut ? 0 : (t < r.end ? .34f : .13f) * volume, Time.deltaTime * .6f);
        }
        void Picture(int i, Projector r, int step)
        {
            if (photos.Length == 0 || screens[i] == null) return; r.photo = (r.photo + step) % photos.Length; if (photos[r.photo] == null) return;
            screens[i].GetPropertyBlock(block); block.SetTexture(Tex, photos[r.photo]); screens[i].SetPropertyBlock(block);
        }
        void OnDisable() { Shader.SetGlobalVector(Cine, Vector4.zero); }

        // ------------------------------------------------------------ sounds made by code
        static AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
        static AudioClip Thump(float hz, float len, int seed)
        {   // a heavy breaker, then the hum dying away
            var r = new System.Random(seed); var d = new float[(int)(Rate * len)]; float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, k = t / len; lp += ((float)r.NextDouble() * 2 - 1 - lp) * .22f; d[i] = Mathf.Clamp(lp * 1.5f * Mathf.Exp(-t * 34) + .75f * Mathf.Sin(6.2831853f * hz * (t - .25f * t * t / len)) * Mathf.Exp(-t * 7) + .10f * Mathf.Sin(6.2831853f * 120 * t * (1 - .25f * k)) * (1 - k) * (1 - k), -1, 1); } return Clip("Breaker", d);
        }
        static AudioClip Rattle()
        {   // film running through an old projector, 18 clicks a second
            var r = new System.Random(77); var d = new float[Rate * 2]; float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, c = Mathf.Repeat(t * 18, 1) / 18; int n = (int)(t * 18); lp += ((float)r.NextDouble() * 2 - 1 - lp) * .35f; d[i] = lp * ((n % 2 == 0 ? .9f : .65f) * Mathf.Exp(-c * 190) + .06f) + .05f * Mathf.Sin(6.2831853f * 60 * t); } return Clip("Projector", d);
        }
    }
}
