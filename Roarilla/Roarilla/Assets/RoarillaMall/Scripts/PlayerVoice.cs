using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Roarilla
{
    /// <summary>
    /// Measures how loud you are talking while you are underground, so the crawler can hear you. The sound is only measured, never saved, played or sent anywhere.
    /// Testing on a PC with no microphone: hold V to talk, hold B to shout.
    /// </summary>
    public class PlayerVoice : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Higher = quieter talking counts")] [Range(.2f, 4f)] public float sensitivity = 1f;
        [Tooltip("Only listens below this height")] public float listenBelow = -5f;

        /// <summary>How loud you are, 0 (silent) to 1 (shouting).</summary>
        public float Loudness { get; private set; }

        readonly float[] sound = new float[1024]; AudioClip mic; float quiet = .004f, nextTry, held;
#if UNITY_ANDROID && !UNITY_EDITOR
        bool asked;
#endif
        void OnDisable() { Stop(); }
        void OnApplicationPause(bool paused) { if (paused) Stop(); }
        void Stop() { Loudness = 0; if (mic == null) return; Microphone.End(null); Destroy(mic); mic = null; }

        void Update()
        {
            if (head == null || head.position.y > listenBelow) { Stop(); return; }
            float now = 0; if (mic == null) Open(); else if (!Microphone.IsRecording(null)) Stop(); else { int at = Microphone.GetPosition(null) - sound.Length; if (at < 0) at += mic.samples; if (mic.GetData(sound, at)) now = MouthMover.Measure(sound, ref quiet, sensitivity, Time.deltaTime); }
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current; if (k != null) { if (k.bKey.isPressed) now = 1; else if (k.vKey.isPressed) now = Mathf.Max(now, .45f); }
#endif
            // one stray pop or click is not a word
            held = now > .06f ? held + Time.deltaTime : 0; float want = held > .08f ? now : 0; Loudness = Mathf.Lerp(Loudness, want, Turn.Soft(want > Loudness ? 18 : 7, Time.deltaTime));
        }
        void Open()
        {
            if (Time.unscaledTime < nextTry) return; nextTry = Time.unscaledTime + 2;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) { if (!asked) { asked = true; Permission.RequestUserPermission(Permission.Microphone); } return; }
#endif
            if (Microphone.devices.Length > 0) mic = Microphone.Start(null, true, 1, 16000);
        }
    }
}
