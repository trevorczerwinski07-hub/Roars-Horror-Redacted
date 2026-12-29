using UnityEngine;

namespace Roarilla
{
    using S = RunSkeleton;

    /// <summary>
    /// The worker behind the popcorn counter. While the lights are on he stands there in his uniform and only watches you.
    /// When the power goes, so do his clothes: he comes out from behind the counter and hunts whoever is closest until the lights are back.
    /// </summary>
    public class WorkerMonster : MonoBehaviour
    {
        [Header("Parts (filled in by the mall builder)")]
        public GorillaRig player; public PlayerVoice voice; public CinemaPower power; public NavMapAsset ground; public Transform[] bones; public SkinnedMeshRenderer dressedNear, dressedFar, bareNear, bareFar; public GameObject cap; public Renderer screen; public AudioClip music; public float scale = 1.16f; public Vector3 home; public float homeYaw;

        [Header("How he behaves in the dark")]
        public CrawlerBrain brain = new CrawlerBrain { wander = true, roamSpeed = 1.5f, listenSpeed = 2.6f, chaseSpeed = 6.2f, windUp = 2.4f, chaseStart = 2.6f, goBackSpeed = 1.6f, noticeRange = 17, shoutRange = 30, touchRange = 1.8f, catchRange = 1.0f, sightRange = 22, loseAfter = 5 };
        [Tooltip("Shortest and longest wait after the lights go out before he moves, in seconds")] public Vector2 comesOut = new Vector2(3, 7);
        [Tooltip("Send the player back to the spawn point when he catches them")] public bool sendBack = true;

        [Header("Chase music")]
        [Range(0, 1)] public float musicVolume = 1; [Tooltip("The breathing has faded to nothing this far from him")] public float musicReach = 38;

        [Header("Static while he is chasing you")]
        public float chaseReach = 26; [Range(0, 1)] public float darkness = .10f, grain = .10f;

        /// <summary>True while the lights are out and he is loose.</summary>
        public bool Loose { get { return loose; } }
        public bool Hunting { get { return loose && brain.State == CrawlerBrain.Mood.Chase; } }

        readonly RunPose pose = new RunPose(); AudioSource song; Vector3 root, lastHead, grabFrom; float yaw, rush, tension, dread, fade, grabbing = -1, dark, wait; bool loose, bare, shown;

        void Start()
        {
            if (ground == null || ground.map == null || ground.map.route == null || ground.map.route.Length < 2 || player == null || power == null) { enabled = false; Debug.LogWarning("The counter worker has no floor map. Run Roarilla > Build Abandoned Mall again."); return; }
            brain.Begin(ground.map, Random.Range(1, 100000)); pose.scale = scale; pose.rest = S.Worker; pose.wallEye = 2.5f; pose.floor = p => grabbing >= 0 ? root.y : ground.map.Height(p, root.y); lastHead = player.head.position; song = Hunted.Speaker("Chase breathing", bones[S.Chest], music, musicReach); Dress(false); GoHome(); Show(false);
        }
        void OnDisable() { Hunted.Static(2, screen, Vector4.zero); Hunted.Clear(2); }

        void GoHome() { loose = false; dark = 0; wait = Random.Range(comesOut.x, comesOut.y); root = home; yaw = homeYaw; pose.Reset(root, yaw); }
        void Dress(bool off) { bare = off; if (cap != null) cap.SetActive(!off && shown); if (shown) Show(true); }
        void Show(bool on) { shown = on; foreach (SkinnedMeshRenderer r in new[] { dressedNear, dressedFar, bareNear, bareFar }) if (r != null) r.enabled = false; if (cap != null) cap.SetActive(on && !bare); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; Vector3 head = player.head.position; float v = new Vector2(head.x - lastHead.x, head.z - lastHead.z).magnitude / dt; lastHead = head; rush = Mathf.Lerp(rush, v > 15 ? 0 : v, Turn.Soft(6, dt)); bool upstairs = head.y > -4.5f, inside = upstairs && head.y < 9 && head.x < -46.8f; Vector3 speed = Vector3.zero;
            if (grabbing < 0)
            {
                // everything changes while it is pitch black, so nobody ever sees it happen
                if (power.LightsOut) { dark += dt; if (!bare && dark > .5f) Dress(true); if (!loose && dark > wait) { loose = true; brain.Place(home, homeYaw); } } else if (bare || loose) { Dress(false); GoHome(); }
                if (loose) { brain.Think(head, inside && !Hunted.Taken, voice != null ? voice.Loudness : 0, rush, dt); root = brain.Position; yaw = brain.Yaw; speed = brain.Velocity; if (brain.Caught && !Hunted.Taken) { Hunted.Taken = true; grabbing = 0; grabFrom = root; player.Buzz(true, 1, .8f); player.Buzz(false, 1, .8f); } }
            }
            if (grabbing >= 0) Grab(head, dt); bool hunting = Hunting || grabbing >= 0; tension = Mathf.MoveTowards(tension, hunting ? 1 : 0, dt * (hunting ? 2.6f : loose && upstairs ? .30f : 1.2f)); float far = Vector3.Distance(head, root + Vector3.up * 1.3f); Body(head, speed, upstairs, inside, far, dt);
            Hunted.Play(song, tension, musicVolume, upstairs || grabbing >= 0); Hunted.Say(2, upstairs ? tension * Mathf.Clamp01(1.2f - far / musicReach) : 0);
            float want = upstairs ? tension * Mathf.Pow(Mathf.Clamp01(1 - far / chaseReach), .8f) : 0; if (grabbing >= 0) want = 1; dread = Mathf.Lerp(dread, want, Turn.Soft(want > dread ? 3 : 1.6f, dt)); if (dread < .004f) dread = 0; if (grabbing < 0) fade = Mathf.MoveTowards(fade, 0, dt * .9f); Hunted.Static(2, screen, new Vector4(Mathf.Max(dread * darkness, fade), Mathf.Max(dread * grain, Mathf.Sin(fade * 3.14159f) * .4f), dread, fade));
        }
        void Body(Vector3 head, Vector3 speed, bool upstairs, bool inside, float far, float dt)
        {
            bool on = upstairs && far < 55; if (on != shown) { Show(on); if (on) pose.Reset(root, yaw); } if (!on) return;
            // on duty he follows you with his eyes as soon as you are inside; in the dark he looks where he is going until he has found you
            bool stare = loose ? grabbing >= 0 || brain.State != CrawlerBrain.Mood.Roam && brain.State != CrawlerBrain.Mood.GoBack : inside && far < 22; Vector3 look = loose && !(Hunting && far < 18) && grabbing < 0 ? brain.Interest + Vector3.up * .9f : head; pose.stoop = Mathf.MoveTowards(pose.stoop, Hunting ? 13 : loose ? 7 : 2, dt * 14); pose.Step(root, yaw, speed, look, stare, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(pose.pos[i], pose.rot[i]); SkinnedMeshRenderer a = bare ? bareNear : dressedNear, b = bare ? bareFar : dressedFar; bool near = far < (a.enabled ? 9.5f : 8.5f) || grabbing >= 0; if (a.enabled != near) a.enabled = near; if (b.enabled == near) b.enabled = !near;
        }
        /// <summary>His face stops right in front of yours, the picture dies, and you wake up at the start.</summary>
        void Grab(Vector3 head, float dt)
        {
            grabbing += dt; Vector3 f = player.head.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; float t = Mathf.Clamp01(grabbing / .18f); Vector3 at = head + f * (Mathf.Lerp(1.0f, .50f, Mathf.Clamp01(grabbing / .6f)) + S.Face.z * scale); at.y = head.y - S.Face.y * scale + .03f; root = Vector3.Lerp(grabFrom, at, t * t); yaw = Turn.Yaw(-f); fade = Mathf.Clamp01((grabbing - .75f) / .4f);
            if (grabbing < 1.2f) return; if (sendBack) player.Respawn(); lastHead = player.head.position; grabbing = -1; Hunted.Taken = false; tension = 0; dread = 0; fade = 1; root = brain.Position; yaw = brain.Yaw; pose.Reset(root, yaw);
        }
        /// <summary>For testing: puts you in front of the popcorn counter.</summary>
        public void BringPlayer() { Vector3 to = home + Turn.Y(homeYaw) * new Vector3(0, 1.1f, 3.4f); if (player.InHeadset) player.transform.position += to - player.head.position; else { player.head.position = to; player.head.rotation = Turn.Y(homeYaw + 180); } lastHead = player.head.position; }
    }
}
