using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Roarilla
{
    /// <summary>
    /// Opens a gorilla's mouth when its player talks. On your own gorilla it listens to your microphone; the sound is only measured,
    /// never saved, played or sent anywhere. For other players later on, turn off Listen To My Mic and set Loudness (0 to 1) from your voice chat.
    /// </summary>
    public class MouthMover : MonoBehaviour
    {
        public SkinnedMeshRenderer face;
        [Tooltip("On for your own gorilla. Off for other players, then set Loudness from voice chat")] public bool listenToMyMic = true;
        [Tooltip("Higher = the mouth opens for quieter talking")] [Range(.2f, 4f)] public float sensitivity = 1f;
        [Tooltip("Only listen while the player is this close, in metres")] public float listenRange = 9f;
        public Transform listener;

        /// <summary>How loud this player is right now, 0 to 1.</summary>
        [NonSerialized] public float Loudness;

        readonly float[] sound = new float[512];
        AudioClip mic; string device; float quiet = .004f, open, nextTry;
#if UNITY_ANDROID && !UNITY_EDITOR
        bool asked;
#endif

        void OnDisable() { StopMic(); Loudness = 0; }
        void OnApplicationPause(bool paused) { if (paused) StopMic(); }

        void Update()
        {
            if (listenToMyMic)
            {
                bool near = listener == null || (listener.position - transform.position).sqrMagnitude < listenRange * listenRange;
                if (!near) { StopMic(); Loudness = 0; } else if (mic == null) StartMic(); else Hear();
            }
            open = Mathf.Lerp(open, Mathf.Clamp01(Loudness), 1 - Mathf.Exp((Loudness > open ? -26f : -13f) * Time.deltaTime));
            if (face != null && face.sharedMesh != null && face.sharedMesh.blendShapeCount > 0) face.SetBlendShapeWeight(0, open * 100f);
        }

        void StartMic()
        {
            if (Time.unscaledTime < nextTry) return; nextTry = Time.unscaledTime + 2f;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) { if (!asked) { asked = true; Permission.RequestUserPermission(Permission.Microphone); } return; }
#endif
            if (Microphone.devices.Length == 0) return;
            device = null; mic = Microphone.Start(device, true, 1, 16000);
        }

        void StopMic() { if (mic == null) return; Microphone.End(device); Destroy(mic); mic = null; }

        void Hear()
        {
            if (!Microphone.IsRecording(device)) { StopMic(); return; }
            int at = Microphone.GetPosition(device) - sound.Length; if (at < 0) at += mic.samples; if (!mic.GetData(sound, at)) return;
            Loudness = Measure(sound, ref quiet, sensitivity, Time.deltaTime);
        }

        /// <summary>Turns a slice of sound into 0 to 1, learning how loud the room is so a fan doesn't move the mouth.</summary>
        public static float Measure(float[] s, ref float quiet, float sensitivity, float dt)
        {
            float sum = 0; for (int i = 0; i < s.Length; i++) sum += s[i] * s[i]; float level = Mathf.Sqrt(sum / s.Length);
            quiet = level < quiet ? Mathf.Lerp(quiet, level, 1 - Mathf.Exp(-6 * dt)) : Mathf.Min(quiet + .0015f * dt, .03f);
            float above = level * sensitivity - quiet * 2.2f - .003f; return above <= 0 ? 0 : Mathf.Clamp01(Mathf.Pow(above / .09f, .6f));
        }
    }
}
