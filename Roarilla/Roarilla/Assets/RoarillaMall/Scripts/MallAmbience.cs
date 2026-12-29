using UnityEngine;

namespace Roarilla
{
    /// <summary>Flickering lights and signs, plus quiet wind made by code.</summary>
    public class MallAmbience : MonoBehaviour
    {
        [Range(0, 1)] public float volume = .6f;

        static readonly int Dim = Shader.PropertyToID("_RoarillaDim"), SignDim = Shader.PropertyToID("_RoarillaSignDim");
        const int Rate = 22050;
        float outage, signOutage, dim, signDim;

        void Start()
        {
            var a = gameObject.AddComponent<AudioSource>(); a.clip = Wind(); a.loop = true; a.spatialBlend = 0; a.volume = .45f * volume; a.Play();
        }

        void Update()
        {
            float t = Time.time;
            if (t > outage && Random.value < Time.deltaTime * .12f) outage = t + Random.Range(.4f, 1.8f);
            float want = t < outage ? (Mathf.PerlinNoise(t * 9, 3) > .62f ? .25f : .95f) : (Mathf.PerlinNoise(t * 5, 0) > .68f ? .55f : .04f * Mathf.PerlinNoise(t * 20, 8));
            dim = Mathf.MoveTowards(dim, want, Time.deltaTime * 14); Shader.SetGlobalFloat(Dim, dim);
            // broken neon signs: quick stutters, then steady for a while
            if (t > signOutage && Random.value < Time.deltaTime * .22f) signOutage = t + Random.Range(.25f, 1.3f);
            float sign = t < signOutage ? (Mathf.PerlinNoise(t * 15, 20) > .5f ? .92f : .15f) : .06f * Mathf.PerlinNoise(t * 24, 30);
            signDim = Mathf.MoveTowards(signDim, sign, Time.deltaTime * 22); Shader.SetGlobalFloat(SignDim, signDim);
        }
        void OnDisable() { Shader.SetGlobalFloat(Dim, 0); Shader.SetGlobalFloat(SignDim, 0); }

        static AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
        static AudioClip Wind()
        {   // soft filtered noise, blended at the ends so it loops cleanly
            int n = Rate * 12, fade = Rate * 2; var r = new System.Random(5); var raw = new float[n + fade]; float a = 0, b = 0;
            for (int i = 0; i < raw.Length; i++) { float t = i / (float)Rate, w = (float)r.NextDouble() * 2 - 1; a += (w - a) * (.012f + .008f * Mathf.Sin(t * .9f)); b += (a - b) * .05f; raw[i] = b * 6f * (.6f + .4f * Mathf.Sin(t * .52f)); }
            var d = new float[n]; for (int i = 0; i < n; i++) { float k = i < fade ? i / (float)fade : 1; d[i] = Mathf.Clamp(raw[i] * k + (i < fade ? raw[n + i] * (1 - k) : 0), -1, 1); } return Clip("Wind", d);
        }
    }
}
