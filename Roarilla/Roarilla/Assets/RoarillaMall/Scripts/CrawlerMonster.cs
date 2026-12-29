using UnityEngine;

namespace Roarilla
{
    using S = CrawlSkeleton;

    /// <summary>
    /// The crawler in the wrecked cinema. CrawlerBrain decides where she goes, CrawlPose moves her body, and this connects them to the game:
    /// what she can hear, her chase music, the darkness and static on your screen, and what happens when she reaches you.
    /// </summary>
    public class CrawlerMonster : MonoBehaviour
    {
        [Header("Parts (filled in by the mall builder)")]
        public GorillaRig player; public PlayerVoice voice; public NavMapAsset ground; public Transform[] bones; public SkinnedMeshRenderer closeUp, farAway; public Renderer screen; public AudioClip music; public float scale = 1.2f;

        [Header("How she behaves")]
        public CrawlerBrain brain = new CrawlerBrain();
        [Tooltip("She only bothers with you below this height, so the stairs are the way out")] public float herLevel = -11.5f;
        [Tooltip("Send the player back to the spawn point when she catches them")] public bool sendBack = true;

        [Header("Chase music")]
        [Range(0, 1)] public float musicVolume = 1f; [Tooltip("The music has faded to nothing this far from her")] public float musicReach = 80;

        [Header("Darkness and static")]
        [Tooltip("Starts this far away while she is just wandering")] public float dreadReach = 12; [Tooltip("Starts this far away while she is chasing")] public float chaseReach = 28; [Range(0, 1)] public float darkness = .52f, grain = .17f;

        /// <summary>True while she is hunting somebody.</summary>
        public bool Hunting { get { return brain.State == CrawlerBrain.Mood.Chase; } }

        const float Below = -5f;
        readonly CrawlPose pose = new CrawlPose(); AudioSource song; Vector3 lastHead, grabFrom; float rush, tension, dread, mood, jaw, grabbing = -1, sinceCry = 99, fade; bool shown; Vector3 root; float yaw;

        void Start()
        {
            if (ground == null || ground.map == null || ground.map.route == null || ground.map.route.Length < 2 || player == null) { enabled = false; Debug.LogWarning("The crawler has no floor map. Run Roarilla > Build Abandoned Mall again."); return; }
            brain.Begin(ground.map, Random.Range(1, 100000)); pose.scale = scale; pose.floor = Floor; root = brain.Position; yaw = brain.Yaw; pose.Reset(root, yaw); lastHead = player.head.position;
            song = Hunted.Speaker("Chase music", bones[S.Chest], music, musicReach); Show(false);
        }
        void OnDisable() { Hunted.Static(0, screen, Vector4.zero); Hunted.Clear(0); }

        float Floor(Vector3 p) { return grabbing >= 0 ? root.y : ground.map.Height(p, root.y); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; Vector3 head = player.head.position; float v = new Vector2(head.x - lastHead.x, head.z - lastHead.z).magnitude / dt; lastHead = head; rush = Mathf.Lerp(rush, v > 15 ? 0 : v, Turn.Soft(6, dt)); bool below = head.y < Below; sinceCry += dt;
            CrawlerBrain.Mood was = brain.State; Vector3 speed;
            if (grabbing < 0)
            {
                brain.Think(head, head.y < herLevel, voice != null ? voice.Loudness : 0, rush, dt); root = brain.Position; yaw = brain.Yaw; speed = brain.Velocity;
                if (brain.State == CrawlerBrain.Mood.Chase && was != CrawlerBrain.Mood.Chase && sinceCry > 6) sinceCry = 0;
                if (brain.Caught && !Hunted.Taken) { Hunted.Taken = true; grabbing = 0; grabFrom = root; player.Buzz(true, 1, .8f); player.Buzz(false, 1, .8f); }
            }
            else speed = Vector3.zero;
            if (grabbing >= 0) Grab(head, dt);

            bool hunting = Hunting || grabbing >= 0; tension = Mathf.MoveTowards(tension, hunting ? 1 : 0, dt * (hunting ? 1.6f : below ? .30f : .8f)); mood = Mathf.Lerp(mood, hunting ? 1 : brain.State == CrawlerBrain.Mood.Listen ? .45f : brain.State == CrawlerBrain.Mood.Search ? .3f : 0, Turn.Soft(4, dt));
            float far = Vector3.Distance(head, root + Vector3.up * .8f); Body(head, speed, below, far, dt); Sound(below, far, dt); Screen(below, far, dt);
        }

        // ------------------------------------------------------------ body
        void Show(bool on) { shown = on; if (closeUp != null) closeUp.enabled = false; if (farAway != null) farAway.enabled = false; }
        void Body(Vector3 head, Vector3 speed, bool below, float far, float dt)
        {
            bool on = below && far < 60; if (on != shown) { Show(on); if (on) pose.Reset(root, yaw); } if (!on) return;
            float open = grabbing >= 0 ? 1 : Hunting ? .42f + .30f * Mathf.Sin(Time.time * 9) * Mathf.Sin(Time.time * 2.3f) : brain.State == CrawlerBrain.Mood.Listen ? .12f : .03f + .03f * Mathf.Sin(Time.time * 1.7f); if (sinceCry < 1) open = Mathf.Max(open, .95f); jaw = Mathf.Lerp(jaw, open, Turn.Soft(14, dt));
            bool stare = grabbing >= 0 || brain.State != CrawlerBrain.Mood.Roam && brain.State != CrawlerBrain.Mood.GoBack; Vector3 look = Hunting && far < 14 || grabbing >= 0 ? head : brain.Interest + Vector3.up * .8f; pose.Step(root, yaw, speed, look, stare, mood, jaw, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(pose.pos[i], pose.rot[i]);
            bool near = far < (closeUp.enabled ? 9f : 8f) || grabbing >= 0; if (closeUp.enabled != near) closeUp.enabled = near; if (farAway.enabled == near) farAway.enabled = !near;
        }

        /// <summary>She throws herself at your face, the picture dies, and you wake up at the start.</summary>
        void Grab(Vector3 head, float dt)
        {
            grabbing += dt; Vector3 f = player.head.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; float t = Mathf.Clamp01(grabbing / .16f), close = Mathf.Lerp(.95f, .60f, Mathf.Clamp01(grabbing / .5f)); Vector3 at = head + f * close; at.y = head.y - S.Face.y * scale + .05f; at -= f * -1f * (S.Face.z * scale); root = Vector3.Lerp(grabFrom, at, t * t); yaw = Turn.Yaw(-f); pose.grab = Mathf.Clamp01(grabbing / .2f);
            fade = Mathf.Clamp01((grabbing - .55f) / .45f); if (grabbing < 1.05f) return; if (sendBack) player.Respawn(); lastHead = player.head.position; grabbing = -1; Hunted.Taken = false; pose.grab = 0; dread = 1; tension = 0; root = brain.Position; yaw = brain.Yaw; pose.Reset(root, yaw);
        }

        // ------------------------------------------------------------ sound and screen
        void Sound(bool below, float far, float dt) { Hunted.Play(song, tension, musicVolume, below || grabbing >= 0); Hunted.Say(0, below ? tension * Mathf.Clamp01(1.2f - far / musicReach) : 0); }
        void Screen(bool below, float far, float dt)
        {
            float calm = Mathf.Pow(Mathf.Clamp01(1 - far / dreadReach), 1.5f) * .50f, hunt = tension * Mathf.Pow(Mathf.Clamp01(1 - far / chaseReach), .8f), want = below ? Mathf.Max(calm, hunt) : 0; if (grabbing >= 0) want = 1; dread = Mathf.Lerp(dread, want, Turn.Soft(want > dread ? 3.5f : 1.8f, dt)); if (grabbing < 0) fade = Mathf.MoveTowards(fade, 0, dt * .9f);
            Hunted.Static(0, screen, new Vector4(Mathf.Max(dread * darkness, fade), Mathf.Max(dread * grain, Mathf.Sin(fade * 3.14159f) * .45f), dread, fade));
        }
        /// <summary>For testing: puts you in her passage, a little way in front of her.</summary>
        public void BringPlayer()
        {
            Vector3 a = brain.Position, best = ground.map.route[0]; float want = 9, miss = 1e9f; foreach (Vector3 r in ground.map.route) { float m = Mathf.Abs((r - a).magnitude - want); if (m < miss) { miss = m; best = r; } } Vector3 to = best + Vector3.up * 1.0f; if (player.InHeadset) { player.transform.position += to - player.head.position; } else player.head.position = to; lastHead = player.head.position;
        }
    }
}
